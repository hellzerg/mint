using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Mint {
    /// <summary>
    /// Reads and updates the .NET Framework WinForms DPI-awareness setting in the
    /// active executable configuration file. Writes use a same-directory atomic replacement.
    /// </summary>
    internal static class DpiAwarenessConfiguration {
        private const string SectionName = "System.Windows.Forms.ApplicationConfigurationSection";
        private const string SettingName = "DpiAwareness";
        private const string EnabledValue = "PerMonitorV2";

        private const string DefaultConfiguration = @"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  <startup useLegacyV2RuntimeActivationPolicy=""true"">
    <supportedRuntime version=""v4.0"" sku="".NETFramework,Version=v4.8"" />
  </startup>
</configuration>";

        private static string ConfigurationPath
        {
            get { return Application.ExecutablePath + ".config"; }
        }

        internal static bool TryGetEnabled(out bool enabled, out string error)
        {
            enabled = false;
            error = null;

            string path = ConfigurationPath;
            if (!File.Exists(path))
                return true;

            try
            {
                XmlDocument document = LoadDocument(path);
                XmlElement setting = FindDpiSetting(document);
                enabled = setting != null &&
                    string.Equals(setting.GetAttribute("value"), EnabledValue, StringComparison.OrdinalIgnoreCase);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        internal static bool TrySetEnabled(bool enabled, out bool changed, out string error)
        {
            changed = false;
            error = null;

            string path = ConfigurationPath;
            string temporaryPath = null;

            try
            {
                XmlDocument document = File.Exists(path)
                    ? LoadDocument(path)
                    : CreateDefaultDocument();

                XmlElement root = document.DocumentElement;
                if (root == null || !string.Equals(root.Name, "configuration", StringComparison.Ordinal))
                    throw new InvalidDataException("The executable configuration file has an invalid root element.");

                XmlElement section = FindSection(document);
                XmlElement setting = FindDpiSetting(document);
                bool currentlyEnabled = setting != null &&
                    string.Equals(setting.GetAttribute("value"), EnabledValue, StringComparison.OrdinalIgnoreCase);

                if (currentlyEnabled == enabled)
                    return true;

                if (section == null)
                {
                    section = document.CreateElement(SectionName);
                    root.AppendChild(section);
                }

                if (setting == null)
                {
                    setting = document.CreateElement("add");
                    setting.SetAttribute("key", SettingName);
                    section.AppendChild(setting);
                }

                // WinForms recognizes PerMonitorV2 as enabled and false as the opt-out value.
                setting.SetAttribute("value", enabled ? EnabledValue : "false");

                string directory = Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                    throw new DirectoryNotFoundException("The Mint executable directory could not be found.");

                temporaryPath = Path.Combine(directory,
                    Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
                SaveDocument(document, temporaryPath);

                // Validate before the active config file is replaced.
                LoadDocument(temporaryPath);

                if (File.Exists(path))
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);

                temporaryPath = null;
                changed = true;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temporaryPath) && File.Exists(temporaryPath))
                {
                    try { File.Delete(temporaryPath); }
                    catch { }
                }
            }
        }

        private static XmlDocument CreateDefaultDocument()
        {
            XmlDocument document = new XmlDocument { XmlResolver = null };
            document.LoadXml(DefaultConfiguration);
            return document;
        }

        private static XmlDocument LoadDocument(string path)
        {
            XmlDocument document = new XmlDocument { XmlResolver = null };
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = false,
                IgnoreWhitespace = true,
                CloseInput = true
            };

            using (XmlReader reader = XmlReader.Create(path, settings))
                document.Load(reader);

            return document;
        }

        private static XmlElement FindSection(XmlDocument document)
        {
            XmlElement root = document.DocumentElement;
            if (root == null)
                return null;

            foreach (XmlNode child in root.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element != null && string.Equals(element.Name, SectionName, StringComparison.Ordinal))
                    return element;
            }

            return null;
        }

        private static XmlElement FindDpiSetting(XmlDocument document)
        {
            XmlElement section = FindSection(document);
            if (section == null)
                return null;

            foreach (XmlNode child in section.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element != null &&
                    string.Equals(element.Name, "add", StringComparison.Ordinal) &&
                    string.Equals(element.GetAttribute("key"), SettingName, StringComparison.OrdinalIgnoreCase))
                    return element;
            }

            return null;
        }

        private static void SaveDocument(XmlDocument document, string path)
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true,
                IndentChars = "  ",
                NewLineChars = Environment.NewLine,
                NewLineHandling = NewLineHandling.Replace,
                OmitXmlDeclaration = false,
                CloseOutput = false
            };

            using (FileStream stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (XmlWriter writer = XmlWriter.Create(stream, settings))
                    document.Save(writer);

                stream.Flush(true);
            }
        }
    }
}
