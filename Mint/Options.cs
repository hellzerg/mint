using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    public class SettingsJson {
        public SettingsJson()
        {
            Theme = Mint.Theme.Amethyst;
            AppearanceMode = Mint.AppearanceMode.Dark;
            OpenMenuOnSingleClick = true;
            RememberWindowBounds = true;
            CloseToTray = true;
            ConfirmBeforeRemovingApps = true;
            CheckForUpdatesAutomatically = true;
            UpdateNotificationMode = Mint.UpdateNotificationMode.Smart;
            ShowRecentAppsInTray = true;
            ShowFavoriteAppsInTray = true;
            RecentAppsLimit = 10;
            WindowPlacement = new WindowPlacementSettings();
            AppsSearchText = string.Empty;
            AppsGroupFilterPath = null;
            AppsSelectedPath = null;
        }

        public Theme Theme { get; set; }
        public AppearanceMode AppearanceMode { get; set; }
        public bool AutoStart { get; set; }
        public bool StartMinimized { get; set; }
        public bool OpenMenuOnSingleClick { get; set; } = true;
        public bool RememberWindowBounds { get; set; }
        public bool CloseToTray { get; set; }
        public bool ConfirmBeforeRemovingApps { get; set; }
        public bool CheckForUpdatesAutomatically { get; set; }
        public UpdateNotificationMode UpdateNotificationMode { get; set; }
        public bool ShowRecentAppsInTray { get; set; }
        public bool ShowFavoriteAppsInTray { get; set; }
        public int RecentAppsLimit { get; set; }
        public WindowPlacementSettings WindowPlacement { get; set; }
        public string AppsSearchText { get; set; }
        // null = all groups; empty = ungrouped; otherwise the selected group path.
        public string AppsGroupFilterPath { get; set; }
        public bool AppsShowUnavailableOnly { get; set; }
        public bool AppsShowFavoritesOnly { get; set; }
        public string AppsSelectedPath { get; set; }

        // Keep unknown settings intact when an older build reads and writes this file.
        [JsonExtensionData]
        public IDictionary<string, JToken> ExtensionData { get; set; } = new Dictionary<string, JToken>();
    }

    public sealed class WindowPlacementSettings {
        public int Left { get; set; }
        public int Top { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool IsMaximized { get; set; }

        [JsonExtensionData]
        public IDictionary<string, JToken> ExtensionData { get; set; } = new Dictionary<string, JToken>();
    }

    internal static class Options {
        internal const string ThemeFlag = "themeable";

        internal static readonly Color BackgroundColor = Color.FromArgb(30, 31, 34);
        internal static readonly Color SurfaceColor = Color.FromArgb(39, 41, 45);
        internal static readonly Color InputColor = Color.FromArgb(47, 50, 55);
        internal static readonly Color BackAccentColor = Color.FromArgb(57, 61, 67);
        internal static readonly Color BorderColor = Color.FromArgb(59, 63, 70);
        internal static readonly Color ForegroundAccentColor = Color.FromArgb(215, 220, 228);
        internal static readonly Color TextColor = Color.FromArgb(243, 244, 246);
        internal static readonly Color MutedTextColor = Color.FromArgb(177, 183, 192);
        internal static readonly Color DangerColor = Color.FromArgb(255, 112, 112);

        internal static SettingsJson CurrentOptions = new SettingsJson
        {
            Theme = Theme.Amethyst,
            AutoStart = false,
            StartMinimized = false,
            OpenMenuOnSingleClick = true
        };

        internal static void ApplyTheme(Form form)
        {
            Fluent.Apply(form);
        }

        internal static void LoadSettings(out string warning)
        {
            CurrentOptions = AppDataStore.LoadSettings(out warning);
            if (CurrentOptions == null)
                CurrentOptions = new SettingsJson();
            if (!System.Enum.IsDefined(typeof(AppearanceMode), CurrentOptions.AppearanceMode))
                CurrentOptions.AppearanceMode = AppearanceMode.Dark;
            if (!System.Enum.IsDefined(typeof(UpdateNotificationMode), CurrentOptions.UpdateNotificationMode))
                CurrentOptions.UpdateNotificationMode = UpdateNotificationMode.Smart;
            if (CurrentOptions.RecentAppsLimit != 5 && CurrentOptions.RecentAppsLimit != 10 &&
                CurrentOptions.RecentAppsLimit != 15)
                CurrentOptions.RecentAppsLimit = 10;
            if (CurrentOptions.WindowPlacement == null)
                CurrentOptions.WindowPlacement = new WindowPlacementSettings();
        }

        internal static void SaveSettings()
        {
            AppDataStore.SaveSettings(CurrentOptions);
        }
    }
}
