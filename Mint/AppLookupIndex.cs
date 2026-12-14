using System;
using System.Collections.Generic;

namespace Mint {
    /// <summary>
    /// Provides average O(1) lookups for application identity without changing
    /// the ordered application list used by the UI and JSON persistence.
    /// Rebuild this index only after the application collection or its title/path changes.
    /// </summary>
    internal sealed class AppLookupIndex {
        private readonly Func<App, string> _getTitleKey;
        private readonly Func<string, string> _getPathKey;
        private readonly Dictionary<string, int> _titleCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _pathCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, App> _appsByPath =
            new Dictionary<string, App>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<App, KeyOccurrences> _titleKeysByApp = new Dictionary<App, KeyOccurrences>();
        private readonly Dictionary<App, KeyOccurrences> _pathKeysByApp = new Dictionary<App, KeyOccurrences>();
        private readonly HashSet<App> _apps = new HashSet<App>();

        internal AppLookupIndex(Func<App, string> getTitleKey, Func<string, string> getPathKey)
        {
            _getTitleKey = getTitleKey ?? throw new ArgumentNullException(nameof(getTitleKey));
            _getPathKey = getPathKey ?? throw new ArgumentNullException(nameof(getPathKey));
        }

        internal void Rebuild(IEnumerable<App> apps)
        {
            _titleCounts.Clear();
            _pathCounts.Clear();
            _appsByPath.Clear();
            _titleKeysByApp.Clear();
            _pathKeysByApp.Clear();
            _apps.Clear();

            if (apps == null)
                return;

            foreach (App app in apps)
            {
                if (app == null)
                    continue;

                _apps.Add(app);

                string titleKey = NormalizeTitle(_getTitleKey(app));
                if (titleKey.Length > 0)
                {
                    AddOccurrence(_titleKeysByApp, app, titleKey);
                    Increment(_titleCounts, titleKey);
                }

                string pathKey = _getPathKey(app.AppLink) ?? string.Empty;
                if (pathKey.Length > 0)
                {
                    AddOccurrence(_pathKeysByApp, app, pathKey);
                    Increment(_pathCounts, pathKey);
                    if (!_appsByPath.ContainsKey(pathKey))
                        _appsByPath.Add(pathKey, app);
                }
            }
        }

        internal bool Contains(App app)
        {
            return app != null && _apps.Contains(app);
        }

        internal App FindByPath(string path)
        {
            string key = _getPathKey(path) ?? string.Empty;
            App app;
            return key.Length > 0 && _appsByPath.TryGetValue(key, out app) ? app : null;
        }

        internal bool HasDuplicateTitle(string title, App excludedApp)
        {
            return HasDuplicate(NormalizeTitle(title), _titleCounts, _titleKeysByApp, excludedApp);
        }

        internal bool HasDuplicatePath(string path, App excludedApp)
        {
            string key = _getPathKey(path) ?? string.Empty;
            return HasDuplicate(key, _pathCounts, _pathKeysByApp, excludedApp);
        }

        private static bool HasDuplicate(string key, Dictionary<string, int> counts,
            Dictionary<App, KeyOccurrences> keysByApp, App excludedApp)
        {
            if (key.Length == 0)
                return false;

            int count;
            if (!counts.TryGetValue(key, out count))
                return false;

            KeyOccurrences excluded;
            if (excludedApp != null && keysByApp.TryGetValue(excludedApp, out excluded) &&
                string.Equals(excluded.Key, key, StringComparison.OrdinalIgnoreCase))
                count -= excluded.Count;

            return count > 0;
        }

        private static string NormalizeTitle(string title)
        {
            return (title ?? string.Empty).Trim();
        }

        private static void AddOccurrence(Dictionary<App, KeyOccurrences> entries, App app, string key)
        {
            KeyOccurrences value;
            if (entries.TryGetValue(app, out value))
            {
                value.Count++;
                entries[app] = value;
            }
            else
            {
                entries.Add(app, new KeyOccurrences(key));
            }
        }

        private static void Increment(Dictionary<string, int> counts, string key)
        {
            int count;
            counts.TryGetValue(key, out count);
            counts[key] = count + 1;
        }

        private struct KeyOccurrences {
            internal readonly string Key;
            internal int Count;

            internal KeyOccurrences(string key)
            {
                Key = key;
                Count = 1;
            }
        }
    }
}
