using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Mint {
    public partial class ModifyForm : Form {
        private readonly App _app;
        private readonly MainForm _main;

        public ModifyForm(App app, MainForm main)
        {
            InitializeComponent();
            Options.ApplyTheme(this);

            _app = app ?? throw new ArgumentNullException("app");
            _main = main ?? throw new ArgumentNullException("main");

            txtAppTitle.Text = _app.AppTitle ?? string.Empty;
            txtParams.Text = _app.AppParams ?? string.Empty;
            txtLink.Text = _app.AppLink ?? string.Empty;
            chkRunAsAdmin.Checked = _app.RunAsAdministrator;
            chkRunOnStartup.Checked = _app.RunOnMintStartup;

            groupBox.Items.Clear();
            Dictionary<string, int> groupIndexes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (_main._AppsStructure.Groups != null)
            {
                foreach (string group in _main._AppsStructure.Groups)
                {
                    string groupName = GroupPath.Normalize(group);
                    if (groupName.Length == 0 || groupIndexes.ContainsKey(groupName))
                        continue;

                    int index = groupBox.Items.Add(groupName);
                    groupIndexes.Add(groupName, index);
                }
            }

            string currentGroup = GroupPath.Normalize(_app.AppGroup);
            if (currentGroup.Length > 0 && !groupIndexes.ContainsKey(currentGroup))
            {
                int index = groupBox.Items.Add(currentGroup);
                groupIndexes.Add(currentGroup, index);
            }

            int selectedGroupIndex;
            if (currentGroup.Length > 0 && groupIndexes.TryGetValue(currentGroup, out selectedGroupIndex))
                groupBox.SelectedIndex = selectedGroupIndex;
        }

        private void ModifyAppEntry()
        {
            string title = Utilities.FormatDisplayName(txtAppTitle.Text);
            txtAppTitle.Text = title;
            string selectedPath = txtLink.Text.Trim();
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(selectedPath))
            {
                FluentMessageBox.Show(this, "Enter an application file and a display name.", "Missing information",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_main.IsDuplicateAppTitle(title, _app))
            {
                FluentMessageBox.Show(this, "An application with this display name already exists.", "Duplicate application",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string applicationPath = selectedPath;
            string parameters = txtParams.Text;
            if (!string.Equals(selectedPath, _app.AppLink, StringComparison.OrdinalIgnoreCase) || File.Exists(selectedPath))
            {
                if (!File.Exists(selectedPath))
                {
                    FluentMessageBox.Show(this, "The selected application file does not exist.", "Invalid application",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!_main.TryResolveApplication(selectedPath, out applicationPath, ref parameters))
                    return;
            }

            if (_main.IsDuplicateAppPath(applicationPath, _app))
            {
                FluentMessageBox.Show(this, "This application is already in the list.", "Duplicate application",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _app.AppTitle = title;
            _app.AppLink = applicationPath;
            _app.AppParams = parameters;
            _app.AppGroup = groupBox.SelectedItem == null ? string.Empty : GroupPath.Normalize(groupBox.SelectedItem.ToString());
            _app.RunAsAdministrator = chkRunAsAdmin.Checked;
            _app.RunOnMintStartup = chkRunOnStartup.Checked;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            ModifyAppEntry();
        }


        private void btnOpenLocation_Click(object sender, EventArgs e)
        {
            string selectedPath = txtLink.Text.Trim();
            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                FluentMessageBox.Show(this, "Select an application file first.", "Locate application",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                string fullPath = Path.GetFullPath(selectedPath);
                if (File.Exists(fullPath))
                {
                    Process process = Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + fullPath + "\"")
                    {
                        UseShellExecute = true
                    });
                    if (process != null)
                        process.Dispose();
                    return;
                }

                if (Directory.Exists(fullPath))
                {
                    Process process = Process.Start(new ProcessStartInfo("explorer.exe", "\"" + fullPath + "\"")
                    {
                        UseShellExecute = true
                    });
                    if (process != null)
                        process.Dispose();
                    return;
                }

                FluentMessageBox.Show(this, "The application file could not be found. Browse to its current location first.",
                    "Locate application", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "Mint could not open the application's location.\n\n" + ex.Message,
                    "Locate application", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnLocate_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Select an application";
                dialog.Filter = "Applications and shortcuts|*.exe;*.lnk|All files|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                if (File.Exists(txtLink.Text))
                    dialog.FileName = txtLink.Text;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                string applicationPath = dialog.FileName;
                string parameters = txtParams.Text;
                if (!_main.TryResolveApplication(dialog.FileName, out applicationPath, ref parameters))
                    return;

                txtLink.Text = applicationPath;
                txtParams.Text = parameters;
                if (string.IsNullOrWhiteSpace(txtAppTitle.Text))
                    txtAppTitle.Text = Utilities.FormatDisplayName(Path.GetFileNameWithoutExtension(applicationPath));
            }
        }
    }
}
