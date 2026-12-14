using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Mint
{
    internal static class EmbeddedAssembly
    {
        private static readonly object SyncRoot = new object();
        private static readonly Dictionary<string, Assembly> Assemblies =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        internal static void Load(string embeddedResource)
        {
            if (string.IsNullOrWhiteSpace(embeddedResource))
                throw new ArgumentException("An embedded resource name is required.", nameof(embeddedResource));

            lock (SyncRoot)
            {
                Assembly currentAssembly = Assembly.GetExecutingAssembly();
                using (Stream stream = currentAssembly.GetManifestResourceStream(embeddedResource))
                {
                    if (stream == null)
                    {
                        string[] available = currentAssembly.GetManifestResourceNames();
                        throw new FileNotFoundException(
                            "Embedded assembly resource '" + embeddedResource + "' was not found. Available resources: " +
                            string.Join(", ", available), embeddedResource);
                    }

                    if (stream.Length <= 0 || stream.Length > int.MaxValue)
                        throw new InvalidDataException(embeddedResource + " has an invalid embedded size.");

                    byte[] bytes = new byte[(int)stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int read = stream.Read(bytes, offset, bytes.Length - offset);
                        if (read == 0)
                            throw new EndOfStreamException("The embedded assembly could not be read completely.");
                        offset += read;
                    }

                    Assembly assembly = Assembly.Load(bytes);
                    AssemblyName identity = assembly.GetName();
                    if (!string.Equals(identity.Name, "Newtonsoft.Json", StringComparison.OrdinalIgnoreCase))
                        throw new BadImageFormatException("The embedded resource did not contain Newtonsoft.Json.");

                    Assemblies[assembly.FullName] = assembly;
                    Assemblies[identity.Name] = assembly;
                }
            }
        }

        internal static Assembly Get(string assemblyFullName)
        {
            if (string.IsNullOrWhiteSpace(assemblyFullName))
                return null;

            AssemblyName requested;
            try { requested = new AssemblyName(assemblyFullName); }
            catch (ArgumentException) { return null; }

            lock (SyncRoot)
            {
                Assembly assembly;
                if (Assemblies.TryGetValue(assemblyFullName, out assembly))
                    return assembly;

                // Embedded dependencies are private to this executable. Resolve by simple
                // name when the CLR requests the same library with a different version.
                return Assemblies.TryGetValue(requested.Name, out assembly) ? assembly : null;
            }
        }
    }
}
