using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace Mint {
    [Serializable]
    public class AppsStructure {
        public List<App> Apps { get; set; }
        public List<string> Groups { get; set; }
        public List<string> RecentApps { get; set; }

        // Preserve fields written by newer Mint versions when this version loads and saves the file.
        [JsonExtensionData]
        public IDictionary<string, JToken> ExtensionData { get; set; } = new Dictionary<string, JToken>();

        public AppsStructure()
        {
            Apps = new List<App>();
            Groups = new List<string>();
            RecentApps = new List<string>();
        }

        public AppsStructure(List<App> apps)
        {
            Apps = apps ?? new List<App>();
            Groups = new List<string>();
            RecentApps = new List<string>();
        }
    }

    [Serializable]
    public class App {
        public string AppTitle { get; set; }
        public string AppLink { get; set; }
        public string AppGroup { get; set; }
        public string AppParams { get; set; }
        public bool RunAsAdministrator { get; set; }
        public bool RunOnMintStartup { get; set; }
        public bool IsFavorite { get; set; }

        // Preserve per-application fields that this build does not understand yet.
        [JsonExtensionData]
        public IDictionary<string, JToken> ExtensionData { get; set; } = new Dictionary<string, JToken>();
    }

    internal static class GroupPath {
        internal static bool TryNormalize(string value, out string normalized, out string error)
        {
            normalized = string.Empty;
            error = null;

            if (string.IsNullOrWhiteSpace(value))
            {
                error = "Enter a group name.";
                return false;
            }

            if (value.IndexOfAny(new[] { '\\', '\r', '\n', '\t' }) >= 0)
            {
                error = "Use forward slashes (/) to create submenus. Backslashes, tabs and line breaks are not allowed.";
                return false;
            }

            string[] segments = value.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i] = segments[i].Trim();
                if (segments[i].Length == 0)
                {
                    error = "Each submenu level needs a name. For example: Work/Design.";
                    return false;
                }

                if (segments[i].Length > 64)
                {
                    error = "Each group name must be 64 characters or fewer.";
                    return false;
                }

                foreach (char character in segments[i])
                {
                    if (char.IsControl(character))
                    {
                        error = "Group names cannot contain control characters.";
                        return false;
                    }
                }
            }

            normalized = string.Join("/", segments);
            if (normalized.Length > 192)
            {
                normalized = string.Empty;
                error = "A group path must be 192 characters or fewer.";
                return false;
            }

            return true;
        }

        internal static string Normalize(string value)
        {
            string normalized;
            string error;
            return TryNormalize(value, out normalized, out error) ? normalized : string.Empty;
        }

        internal static bool IsSameOrDescendant(string candidate, string parent)
        {
            string normalizedCandidate = Normalize(candidate);
            string normalizedParent = Normalize(parent);
            if (normalizedCandidate.Length == 0 || normalizedParent.Length == 0)
                return false;

            return string.Equals(normalizedCandidate, normalizedParent, StringComparison.OrdinalIgnoreCase) ||
                normalizedCandidate.StartsWith(normalizedParent + "/", StringComparison.OrdinalIgnoreCase);
        }
    }
}
