using System;
using System.IO;
using System.Text;

namespace Mint.Services {
    /// <summary>
    /// Assigns a conservative default Mint group using application identity metadata.
    /// Unknown applications fall back to Tools so discovered applications are grouped by default.
    /// </summary>
    internal static class InstalledAppGroupClassifier {
        private static readonly GroupRule[] Rules =
        {
            new GroupRule("Development",
                "visual studio", "visual studio code", "vs code", "vscode", "jetbrains", "rider", "intellij",
                "pycharm", "webstorm", "goland", "clion", "resharper", "eclipse", "android studio",
                "notepad++", "sublime text", "github desktop", "gitkraken", "sourcetree", "tortoisegit",
                "git", "docker", "podman", "postman", "insomnia", "dbeaver", "pgadmin",
                "sql server management studio", "azure data studio", "mysql workbench", "mongodb compass",
                "redis insight", "python", "anaconda", "node.js", ".net sdk", "fiddler"),
            new GroupRule("Browsers",
                "google chrome", "chrome", "mozilla firefox", "firefox", "microsoft edge", "brave",
                "opera", "vivaldi", "chromium", "waterfox", "floorp"),
            new GroupRule("Communication",
                "microsoft teams", "teams", "slack", "zoom", "discord", "telegram", "whatsapp",
                "signal", "skype", "webex", "thunderbird", "element", "mattermost", "mumble"),
            new GroupRule("Multimedia",
                "vlc", "foobar2000", "spotify", "musicbee", "aimp", "itunes", "obs studio",
                "open broadcaster software", "handbrake", "audacity", "kodi", "plex", "jellyfin",
                "mpv", "media player classic", "potplayer", "mpc hc", "mpc be"),
            new GroupRule("Creative",
                "adobe photoshop", "photoshop", "illustrator", "premiere pro", "after effects",
                "lightroom", "indesign", "adobe creative cloud", "blender", "gimp", "krita",
                "inkscape", "affinity", "figma", "canva", "paint.net", "paint net", "corel",
                "davinci resolve", "sketchup", "autocad"),
            new GroupRule("Office",
                "microsoft 365", "microsoft office", "libreoffice", "openoffice", "onlyoffice",
                "wps office", "onenote", "word", "excel", "powerpoint",
                "outlook", "adobe acrobat", "acrobat reader", "foxit reader", "sumatrapdf", "notion", "evernote"),
            new GroupRule("Security",
                "windows security", "microsoft defender", "windows defender", "malwarebytes", "bitdefender", "kaspersky", "norton", "mcafee",
                "avast", "avg antivirus", "eset", "trend micro", "sophos", "webroot", "nordvpn",
                "expressvpn", "proton vpn", "1password", "bitwarden", "keepass", "lastpass",
                "proton pass", "dashlane"),
            new GroupRule("Networking",
                "wireshark", "putty", "winscp", "filezilla", "teamviewer", "anydesk", "rustdesk",
                "remote desktop", "openvpn", "wireguard", "tailscale", "zerotier", "forticlient",
                "globalprotect", "cisco anyconnect", "advanced ip scanner", "angry ip scanner", "nmap"),
            new GroupRule("Games",
                "steam", "epic games launcher", "gog galaxy", "ubisoft connect", "ea app", "origin",
                "battle.net", "riot client", "rockstar games launcher", "xbox", "playnite", "itch.io",
                "minecraft launcher", "curseforge", "modrinth"),
            new GroupRule("Tools",
                "7 zip", "7zip", "winrar", "nanazip", "peazip", "everything", "powertoys", "sharex",
                "greenshot", "cpu z", "gpu z", "hwinfo", "crystaldiskinfo", "rufus", "ventoy",
                "revo uninstaller", "autoruns", "process explorer", "process monitor", "treesiz",
                "wiztree", "wizfile", "notepad", "calculator", "snipping tool", "balena etcher")
        };

        internal static string Suggest(InstalledAppCandidate candidate)
        {
            if (candidate == null)
                return "Tools";

            string executableName = string.Empty;
            try
            {
                executableName = Path.GetFileNameWithoutExtension(candidate.ExecutablePath);
            }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (IOException) { }

            string searchText = Normalize(string.Join(" ",
                candidate.DisplayName ?? string.Empty,
                executableName,
                candidate.InstallLocation ?? string.Empty));

            if (searchText.Length == 0)
                return "Tools";

            foreach (GroupRule rule in Rules)
            {
                if (rule.Matches(searchText))
                    return rule.Name;
            }

            return "Tools";
        }

        private static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            StringBuilder result = new StringBuilder(value.Length);
            bool pendingSpace = false;
            foreach (char character in value)
            {
                if (char.IsLetterOrDigit(character))
                {
                    if (pendingSpace && result.Length > 0)
                        result.Append(' ');
                    result.Append(char.ToLowerInvariant(character));
                    pendingSpace = false;
                }
                else
                {
                    pendingSpace = true;
                }
            }

            return result.ToString();
        }

        private static bool ContainsPhrase(string text, string phrase)
        {
            string normalizedPhrase = Normalize(phrase);
            if (normalizedPhrase.Length == 0)
                return false;

            return (" " + text + " ").IndexOf(" " + normalizedPhrase + " ", StringComparison.Ordinal) >= 0;
        }

        private sealed class GroupRule {
            internal readonly string Name;
            private readonly string[] _keywords;

            internal GroupRule(string name, params string[] keywords)
            {
                Name = name;
                _keywords = keywords ?? new string[0];
            }

            internal bool Matches(string searchText)
            {
                foreach (string keyword in _keywords)
                {
                    if (ContainsPhrase(searchText, keyword))
                        return true;
                }

                return false;
            }
        }
    }
}
