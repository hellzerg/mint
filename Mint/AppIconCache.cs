using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Mint
{
    // Menu access is memory-only. Disk validation, PNG decoding and shell icon extraction
    // are performed by one background worker so a large launcher never blocks the UI.
    internal static class AppIconCache
    {
        private const int MaximumCachedIconBytes = 512 * 1024;
        private const int MaximumIconDimension = 512;
        private const int MaximumMemoryIcons = 2048;
        private const long MaximumMemoryIconBytes = 32L * 1024 * 1024;
        private static readonly TimeSpan FailedExtractionRetryDelay = TimeSpan.FromSeconds(30);

        private static readonly string CacheDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mint", "IconCache");

        private static readonly object BitmapCacheSync = new object();
        private static readonly Dictionary<string, BitmapCacheEntry> BitmapCache =
            new Dictionary<string, BitmapCacheEntry>(StringComparer.OrdinalIgnoreCase);
        private static readonly LinkedList<string> BitmapCacheLru = new LinkedList<string>();
        private static readonly ConcurrentQueue<string> Pending = new ConcurrentQueue<string>();
        private static readonly ConcurrentDictionary<string, byte> Scheduled =
            new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, string> CacheKeys =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, string> Paths =
            new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, long> RetryAfterUtcTicks =
            new ConcurrentDictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private static long _memoryIconBytes;
        private static int _workerActive;
        private static int _stopping;

        internal static event Action<string> IconUpdated;

        internal static string GetPathIdentity(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            try
            {
                return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    .ToUpperInvariant();
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        // Deliberately performs no file I/O or image decoding. A cache miss is filled asynchronously.
        internal static Bitmap GetCachedIcon(string executablePath)
        {
            return GetCachedIconByIdentity(GetPathIdentity(executablePath));
        }

        internal static Bitmap GetCachedIconByIdentity(string identity)
        {
            if (string.IsNullOrEmpty(identity))
                return null;

            string key = GetCacheKeyForIdentity(identity);
            lock (BitmapCacheSync)
            {
                BitmapCacheEntry entry;
                if (!BitmapCache.TryGetValue(key, out entry))
                    return null;

                BitmapCacheLru.Remove(entry.Node);
                BitmapCacheLru.AddFirst(entry.Node);
                return new Bitmap(entry.Image);
            }
        }

        internal static void QueueRefresh(string executablePath)
        {
            QueueRefreshByIdentity(GetPathIdentity(executablePath));
        }

        internal static string GetCacheKeyForIdentity(string identity)
        {
            if (string.IsNullOrEmpty(identity))
                return string.Empty;

            string key = CacheKeys.GetOrAdd(identity, CreateKey);
            if (CacheKeys.Count > 16384)
                CacheKeys.Clear();
            return key;
        }

        internal static void QueueRefreshByIdentity(string identity)
        {
            QueueRefreshByIdentity(identity, GetCacheKeyForIdentity(identity));
        }

        internal static void QueueRefreshByIdentity(string identity, string key)
        {
            if (Thread.VolatileRead(ref _stopping) != 0 ||
                string.IsNullOrEmpty(identity) || string.IsNullOrEmpty(key))
                return;

            if (IsRecentlyValidated(key) || IsRetrySuppressed(key) || !Scheduled.TryAdd(key, 0))
                return;

            Paths[key] = identity;
            Pending.Enqueue(key);
            StartWorker();
        }

        // Draw while holding the cache lock so eviction/replacement cannot dispose the
        // bitmap during GDI+ rendering. Unlike GetCachedIconByIdentity this does not clone.
        internal static bool DrawCachedIconByKey(Graphics graphics, string key, Rectangle bounds)
        {
            if (graphics == null || string.IsNullOrEmpty(key) || bounds.Width <= 0 || bounds.Height <= 0)
                return false;

            lock (BitmapCacheSync)
            {
                BitmapCacheEntry entry;
                if (!BitmapCache.TryGetValue(key, out entry))
                    return false;

                try
                {
                    graphics.DrawImage(entry.Image, bounds);
                    BitmapCacheLru.Remove(entry.Node);
                    BitmapCacheLru.AddFirst(entry.Node);
                    return true;
                }
                catch (ArgumentException) { return false; }
                catch (System.Runtime.InteropServices.ExternalException) { return false; }
            }
        }

        internal static void Shutdown()
        {
            if (Interlocked.Exchange(ref _stopping, 1) != 0)
                return;

            string key;
            while (Pending.TryDequeue(out key))
            {
                byte ignoredValue;
                Scheduled.TryRemove(key, out ignoredValue);
                string ignoredPath;
                Paths.TryRemove(key, out ignoredPath);
            }

            lock (BitmapCacheSync)
            {
                foreach (BitmapCacheEntry entry in BitmapCache.Values)
                    entry.Image.Dispose();

                BitmapCache.Clear();
                BitmapCacheLru.Clear();
                _memoryIconBytes = 0;
            }

            CacheKeys.Clear();
            Paths.Clear();
            Scheduled.Clear();
            RetryAfterUtcTicks.Clear();
        }

        private static void StartWorker()
        {
            if (Thread.VolatileRead(ref _stopping) != 0 ||
                Interlocked.CompareExchange(ref _workerActive, 1, 0) != 0)
                return;

            if (!ThreadPool.QueueUserWorkItem(delegate { ProcessQueue(); }))
            {
                // QueueUserWorkItem can fail only when the runtime cannot accept more work.
                // A dedicated background thread keeps queued icons retryable without blocking the UI.
                try
                {
                    Thread worker = new Thread(ProcessQueue)
                    {
                        IsBackground = true,
                        Name = "Mint icon cache"
                    };
                    worker.Start();
                }
                catch
                {
                    Interlocked.Exchange(ref _workerActive, 0);
                }
            }
        }

        private static void ProcessQueue()
        {
            string key;
            while (Thread.VolatileRead(ref _stopping) == 0 && Pending.TryDequeue(out key))
            {
                string path;
                bool refreshed = false;
                try
                {
                    if (Paths.TryGetValue(key, out path))
                        refreshed = RefreshIcon(path, key);
                }
                catch
                {
                    // Icons are decorative. A failed extraction or cache read must not affect Mint.
                }
                finally
                {
                    if (Thread.VolatileRead(ref _stopping) == 0)
                    {
                        if (refreshed)
                        {
                            long ignoredTicks;
                            RetryAfterUtcTicks.TryRemove(key, out ignoredTicks);
                        }
                        else
                        {
                            RetryAfterUtcTicks[key] = DateTime.UtcNow.Add(FailedExtractionRetryDelay).Ticks;
                            if (RetryAfterUtcTicks.Count > 8192)
                                RetryAfterUtcTicks.Clear();
                        }
                    }

                    string ignoredPath;
                    Paths.TryRemove(key, out ignoredPath);
                    byte ignoredValue;
                    Scheduled.TryRemove(key, out ignoredValue);
                }
            }

            Interlocked.Exchange(ref _workerActive, 0);
            if (Thread.VolatileRead(ref _stopping) == 0 && !Pending.IsEmpty)
                StartWorker();
        }

        private static bool IsRetrySuppressed(string key)
        {
            long retryAfterTicks;
            if (!RetryAfterUtcTicks.TryGetValue(key, out retryAfterTicks))
                return false;

            if (DateTime.UtcNow.Ticks < retryAfterTicks)
                return true;

            long ignoredTicks;
            RetryAfterUtcTicks.TryRemove(key, out ignoredTicks);
            return false;
        }

        private static bool RefreshIcon(string executablePath, string key)
        {
            FileInfo sourceInfo = new FileInfo(executablePath);
            sourceInfo.Refresh();
            if (!sourceInfo.Exists)
                return false;

            long sourceLength = sourceInfo.Length;
            long sourceWriteTicks = sourceInfo.LastWriteTimeUtc.Ticks;
            string iconPath = GetIconPath(key);
            string metadataPath = GetMetadataPath(key);

            if (MarkValidatedIfUnchanged(key, sourceLength, sourceWriteTicks))
                return true;

            if (File.Exists(iconPath) && MetadataMatches(metadataPath, sourceLength, sourceWriteTicks))
            {
                Bitmap cachedBitmap = TryLoadCachedBitmap(iconPath);
                if (cachedBitmap != null)
                {
                    if (!StoreBitmap(key, cachedBitmap, sourceLength, sourceWriteTicks))
                        return false;

                    RaiseIconUpdated(executablePath);
                    return true;
                }

                DeleteCachedFiles(iconPath, metadataPath);
            }

            byte[] png;
            try
            {
                using (Icon icon = Icon.ExtractAssociatedIcon(executablePath))
                {
                    if (icon == null)
                        return false;

                    using (Bitmap bitmap = icon.ToBitmap())
                    using (MemoryStream stream = new MemoryStream())
                    {
                        bitmap.Save(stream, ImageFormat.Png);
                        png = stream.ToArray();
                    }
                }
            }
            catch
            {
                return false;
            }

            if (png.Length == 0 || png.Length > MaximumCachedIconBytes)
                return false;

            // Do not associate an icon with newer metadata if the executable changed while it was read.
            FileInfo finalInfo = new FileInfo(executablePath);
            finalInfo.Refresh();
            if (!finalInfo.Exists || finalInfo.Length != sourceLength ||
                finalInfo.LastWriteTimeUtc.Ticks != sourceWriteTicks)
                return false;

            try
            {
                Directory.CreateDirectory(CacheDirectory);
                WriteAtomically(iconPath, png);
                string metadata = sourceLength.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
                    sourceWriteTicks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                WriteAtomically(metadataPath, Encoding.ASCII.GetBytes(metadata));
            }
            catch (OutOfMemoryException)
            {
                throw;
            }
            catch
            {
                // Persistent caching is best-effort. Keep the decoded icon in memory even when
                // the cache directory is unavailable, rather than retrying extraction each time.
            }

            Bitmap refreshedBitmap = TryDecodeBitmap(png);
            if (refreshedBitmap == null)
                return false;

            if (!StoreBitmap(key, refreshedBitmap, sourceLength, sourceWriteTicks))
                return false;

            RaiseIconUpdated(executablePath);
            return true;
        }

        private static Bitmap TryLoadCachedBitmap(string iconPath)
        {
            try
            {
                FileInfo info = new FileInfo(iconPath);
                if (!info.Exists || info.Length <= 0 || info.Length > MaximumCachedIconBytes)
                    return null;

                byte[] png = File.ReadAllBytes(iconPath);
                if (png.Length == 0 || png.Length > MaximumCachedIconBytes)
                    return null;

                return TryDecodeBitmap(png);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static Bitmap TryDecodeBitmap(byte[] png)
        {
            try
            {
                using (MemoryStream stream = new MemoryStream(png, false))
                using (Image source = Image.FromStream(stream, false, true))
                {
                    if (source.Width <= 0 || source.Height <= 0 ||
                        source.Width > MaximumIconDimension || source.Height > MaximumIconDimension ||
                        (long)source.Width * source.Height > (long)MaximumIconDimension * MaximumIconDimension)
                        return null;

                    return new Bitmap(source);
                }
            }
            catch (ArgumentException) { return null; }
            catch (OutOfMemoryException) { return null; }
            catch (System.Runtime.InteropServices.ExternalException) { return null; }
        }

        private static bool IsRecentlyValidated(string key)
        {
            lock (BitmapCacheSync)
            {
                BitmapCacheEntry entry;
                if (!BitmapCache.TryGetValue(key, out entry))
                    return false;

                if (DateTime.UtcNow - entry.LastValidatedUtc >= TimeSpan.FromMinutes(5))
                    return false;

                BitmapCacheLru.Remove(entry.Node);
                BitmapCacheLru.AddFirst(entry.Node);
                return true;
            }
        }

        private static bool MarkValidatedIfUnchanged(string key, long sourceLength, long sourceWriteTicks)
        {
            lock (BitmapCacheSync)
            {
                BitmapCacheEntry entry;
                if (!BitmapCache.TryGetValue(key, out entry) ||
                    entry.SourceLength != sourceLength || entry.SourceWriteTicks != sourceWriteTicks)
                    return false;

                entry.LastValidatedUtc = DateTime.UtcNow;
                BitmapCacheLru.Remove(entry.Node);
                BitmapCacheLru.AddFirst(entry.Node);
                return true;
            }
        }

        private static bool StoreBitmap(string key, Bitmap bitmap, long sourceLength, long sourceWriteTicks)
        {
            if (bitmap == null)
                return false;

            long estimatedBytes = Math.Max(1L, (long)bitmap.Width * bitmap.Height * 4L);
            lock (BitmapCacheSync)
            {
                if (Thread.VolatileRead(ref _stopping) != 0)
                {
                    bitmap.Dispose();
                    return false;
                }

                BitmapCacheEntry existing;
                if (BitmapCache.TryGetValue(key, out existing))
                {
                    _memoryIconBytes -= existing.EstimatedBytes;
                    existing.Image.Dispose();
                    existing.Image = bitmap;
                    existing.EstimatedBytes = estimatedBytes;
                    existing.SourceLength = sourceLength;
                    existing.SourceWriteTicks = sourceWriteTicks;
                    existing.LastValidatedUtc = DateTime.UtcNow;
                    _memoryIconBytes += estimatedBytes;
                    BitmapCacheLru.Remove(existing.Node);
                    BitmapCacheLru.AddFirst(existing.Node);
                }
                else
                {
                    LinkedListNode<string> node = BitmapCacheLru.AddFirst(key);
                    BitmapCache.Add(key, new BitmapCacheEntry(bitmap, node, sourceLength, sourceWriteTicks, estimatedBytes));
                    _memoryIconBytes += estimatedBytes;
                }

                while (BitmapCache.Count > MaximumMemoryIcons || _memoryIconBytes > MaximumMemoryIconBytes)
                {
                    LinkedListNode<string> last = BitmapCacheLru.Last;
                    if (last == null)
                        break;

                    BitmapCacheLru.RemoveLast();
                    BitmapCacheEntry expired;
                    if (BitmapCache.TryGetValue(last.Value, out expired))
                    {
                        BitmapCache.Remove(last.Value);
                        _memoryIconBytes -= expired.EstimatedBytes;
                        expired.Image.Dispose();
                    }
                }
            }

            return true;
        }

        private static bool MetadataMatches(string metadataPath, long length, long lastWriteTicks)
        {
            try
            {
                string[] parts = File.ReadAllText(metadataPath, Encoding.ASCII).Split('|');
                long cachedLength;
                long cachedWriteTicks;
                return parts.Length == 2 &&
                    long.TryParse(parts[0], System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture, out cachedLength) &&
                    long.TryParse(parts[1], System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture, out cachedWriteTicks) &&
                    cachedLength == length && cachedWriteTicks == lastWriteTicks;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static void DeleteCachedFiles(string iconPath, string metadataPath)
        {
            try { if (File.Exists(iconPath)) File.Delete(iconPath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            try { if (File.Exists(metadataPath)) File.Delete(metadataPath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void WriteAtomically(string destinationPath, byte[] content)
        {
            string directory = Path.GetDirectoryName(destinationPath);
            Directory.CreateDirectory(directory);
            string temporaryPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                // This cache is regenerable. Atomic replacement matters; forcing a durable
                // disk flush for every icon adds substantial startup I/O without protecting user data.
                using (FileStream stream = new FileStream(temporaryPath, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None, 4096, FileOptions.SequentialScan))
                {
                    stream.Write(content, 0, content.Length);
                    stream.Flush();
                }

                if (File.Exists(destinationPath))
                    File.Replace(temporaryPath, destinationPath, null);
                else
                {
                    try { File.Move(temporaryPath, destinationPath); }
                    catch (IOException)
                    {
                        if (!File.Exists(destinationPath)) throw;
                        File.Replace(temporaryPath, destinationPath, null);
                    }
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static string CreateKey(string identity)
        {
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(identity));
                return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static string GetIconPath(string key)
        {
            return Path.Combine(CacheDirectory, key + ".png");
        }

        private static string GetMetadataPath(string key)
        {
            return Path.Combine(CacheDirectory, key + ".meta");
        }

        private static void RaiseIconUpdated(string executablePath)
        {
            Action<string> handlers = IconUpdated;
            if (handlers == null)
                return;

            foreach (Action<string> handler in handlers.GetInvocationList())
            {
                try { handler(executablePath); }
                catch { }
            }
        }

        private sealed class BitmapCacheEntry
        {
            internal readonly LinkedListNode<string> Node;
            internal Bitmap Image;
            internal long SourceLength;
            internal long SourceWriteTicks;
            internal DateTime LastValidatedUtc;
            internal long EstimatedBytes;

            internal BitmapCacheEntry(Bitmap image, LinkedListNode<string> node, long sourceLength,
                long sourceWriteTicks, long estimatedBytes)
            {
                Image = image;
                Node = node;
                SourceLength = sourceLength;
                SourceWriteTicks = sourceWriteTicks;
                EstimatedBytes = estimatedBytes;
                LastValidatedUtc = DateTime.UtcNow;
            }
        }
    }
}
