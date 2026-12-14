using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Mint {
    internal static class EmbeddedAssembly {
        private static readonly Dictionary<string, Assembly> Assemblies =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        internal static void Load(string embeddedResource)
        {
            Assembly currentAssembly = Assembly.GetExecutingAssembly();
            using (Stream stream = currentAssembly.GetManifestResourceStream(embeddedResource))
            {
                if (stream == null)
                    throw new InvalidOperationException(embeddedResource + " was not found in the embedded resources.");

                if (stream.Length > int.MaxValue)
                    throw new InvalidOperationException(embeddedResource + " is too large to load.");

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
                Assemblies[assembly.FullName] = assembly;
            }
        }

        internal static Assembly Get(string assemblyFullName)
        {
            Assembly assembly;
            return Assemblies.TryGetValue(assemblyFullName, out assembly) ? assembly : null;
        }
    }
}
