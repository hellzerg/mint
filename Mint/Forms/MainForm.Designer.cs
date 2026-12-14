using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint
{
    partial class MainForm
    {
        private IContainer components = null;
        private BufferedPanel topPanel;
        private PictureBox pictureBox1;
        private FluentLabel lblversion;
        private FluentLabel label2;
        private BufferedPanel botPanel;
        private Card panelApps;
        private Card panelAddApp;
        private MoonList listApps;
        private FluentLabel label3;
        private ModernButton btnDelete;
        private ModernButton btnAdd;
        private ModernButton btnDiscover;
        private NotifyIcon launcherIcon;
        private ContextMenuStrip launcherMenu;
        private FluentTextBox txtAppTitle;
        private FluentLabel label5;
        private FluentLabel label4;
        private FluentTextBox txtAppLink;
        private FluentLabel label1;
        private ModernButton btnLocate;
        private ModernButton btnOptions;
        private ModernButton btnUpdate;
        private ModernButton btnEdit;
        private FluentTextBox txtParams;
        private FluentLabel label7;
        private ModernButton btnSort;
        private ModernButton btnFindDuplicates;
        private FluentLabel label8;
        private MoonSelect groupBox;
        private ModernButton btnGroups;
        private ContextMenuStrip helperMenu;
        private ToolStripMenuItem launchToolStripMenuItem;
        private ToolStripMenuItem launchAsAdministratorToolStripMenuItem;
        private ToolStripMenuItem editToolStripMenuItem;
        private ToolStripMenuItem moveToGroupToolStripMenuItem;
        private ToolStripMenuItem favoriteAppToolStripMenuItem;
        private ToolStripMenuItem locateFileToolStripMenuItem;
        private ToolStripSeparator toolStripSeparator1;
        private ToolStripMenuItem deleteToolStripMenuItem;
        private FluentTextBox txtSearch;
        private MoonSelect groupFilter;
        private MoonSelect availabilityFilter;
        private MoonSelect favoriteFilter;
        private ModernButton btnRemoveOrphans;
        private ModernButton btnLaunch;
        private FluentLabel lblAddDescription;
        private DropHintLabel lblNoApps;
        private ToolTip toolTip1;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            topPanel = new BufferedPanel();
            pictureBox1 = new PictureBox();
            lblversion = new FluentLabel();
            label2 = new FluentLabel();
            btnOptions = new ModernButton();
            btnUpdate = new ModernButton();
            botPanel = new BufferedPanel();
            panelAddApp = new Card();
            panelApps = new Card();
            label1 = new FluentLabel();
            lblAddDescription = new FluentLabel();
            label5 = new FluentLabel();
            txtAppLink = new FluentTextBox();
            btnLocate = new ModernButton();
            label4 = new FluentLabel();
            txtAppTitle = new FluentTextBox();
            label7 = new FluentLabel();
            txtParams = new FluentTextBox();
            label8 = new FluentLabel();
            groupBox = new MoonSelect();
            btnGroups = new ModernButton();
            btnAdd = new ModernButton();
            btnDiscover = new ModernButton();
            label3 = new FluentLabel();
            btnSort = new ModernButton();
            btnFindDuplicates = new ModernButton();
            txtSearch = new FluentTextBox();
            groupFilter = new MoonSelect();
            availabilityFilter = new MoonSelect();
            favoriteFilter = new MoonSelect();
            btnRemoveOrphans = new ModernButton();
            listApps = new MoonList();
            lblNoApps = new DropHintLabel();
            btnLaunch = new ModernButton();
            btnEdit = new ModernButton();
            btnDelete = new ModernButton();
            launcherIcon = new NotifyIcon(components);
            launcherMenu = new ContextMenuStrip(components);
            helperMenu = new ContextMenuStrip(components);
            launchToolStripMenuItem = new ToolStripMenuItem();
            launchAsAdministratorToolStripMenuItem = new ToolStripMenuItem();
            editToolStripMenuItem = new ToolStripMenuItem();
            moveToGroupToolStripMenuItem = new ToolStripMenuItem();
            favoriteAppToolStripMenuItem = new ToolStripMenuItem();
            locateFileToolStripMenuItem = new ToolStripMenuItem();
            toolStripSeparator1 = new ToolStripSeparator();
            deleteToolStripMenuItem = new ToolStripMenuItem();
            toolTip1 = new ToolTip(components);

            SuspendLayout();
            topPanel.SuspendLayout();
            botPanel.SuspendLayout();
            panelAddApp.SuspendLayout();
            panelApps.SuspendLayout();
            ((ISupportInitialize)pictureBox1).BeginInit();

            // Header
            topPanel.Dock = DockStyle.Fill;
            topPanel.Padding = new Padding(Fluent.Metrics.WindowPadding, 4, Fluent.Metrics.WindowPadding, 4);
            topPanel.BackColor = Options.SurfaceColor;

            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(42, 42);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Anchor = AnchorStyles.None;
            pictureBox1.Cursor = Cursors.Hand;
            pictureBox1.TabStop = false;
            pictureBox1.AccessibleName = "About Mint";
            pictureBox1.Click += pictureBox1_Click;

            label2.Name = "label2";
            label2.Text = "Mint";
            label2.AutoSize = true;
            label2.Font = Fluent.Display(20F);
            label2.Tag = Options.ThemeFlag;
            label2.Margin = new Padding(0);

            lblversion.Name = "lblversion";
            lblversion.Text = "Version 1.8";
            lblversion.AutoSize = true;
            lblversion.Tag = "secondary";
            lblversion.Font = Fluent.Ui(8.5F);
            lblversion.Margin = new Padding(0);

            btnOptions.Name = "btnOptions";
            btnOptions.Text = "Options";
            btnOptions.Glyph = Fluent.Glyphs.Settings;
            btnOptions.Variant = ButtonVariant.Subtle;
            btnOptions.Size = new Size(100, 34);
            btnOptions.AccessibleName = "Options";
            btnOptions.Anchor = AnchorStyles.None;
            btnOptions.Margin = new Padding(0);
            btnOptions.Click += btnOptions_Click;

            btnUpdate.Name = "btnUpdate";
            btnUpdate.Text = "Check for updates";
            btnUpdate.Glyph = Fluent.Glyphs.Refresh;
            btnUpdate.Variant = ButtonVariant.Secondary;
            btnUpdate.Size = new Size(166, 34);
            btnUpdate.Anchor = AnchorStyles.None;
            btnUpdate.Margin = new Padding(0);
            btnUpdate.Click += btnUpdate_Click;
            topPanel.Controls.Add(CreateHeaderLayout());

            // Main content surface
            botPanel.Dock = DockStyle.Fill;
            botPanel.Padding = new Padding(Fluent.Metrics.CardPadding);
            botPanel.BackColor = Options.BackgroundColor;
            botPanel.Controls.Add(CreateContentLayout());

            // Add application card
            panelAddApp.Name = "panelAddApp";
            panelAddApp.Dock = DockStyle.Fill;
            panelAddApp.Padding = new Padding(Fluent.Metrics.CardPadding);
            // Both cards share the same full-height table row. Never apply an external
            // margin here: it shortens the left card and misaligns its outline.
            panelAddApp.Margin = Padding.Empty;
            panelAddApp.Radius = Fluent.Metrics.CardRadius;
            panelAddApp.AllowDrop = true;
            panelAddApp.DragEnter += MainForm_DragEnter;
            panelAddApp.DragDrop += MainForm_DragDrop;

            label1.Name = "label1";
            label1.Text = "Add application";
            label1.AutoSize = true;
            label1.Font = Fluent.Display(14F);
            label1.Tag = Options.ThemeFlag;
            label1.Margin = new Padding(0);

            lblAddDescription.Name = "lblAddDescription";
            lblAddDescription.Text = "Browse or discover installed applications.";
            lblAddDescription.AutoSize = true;
            lblAddDescription.Tag = "secondary";
            lblAddDescription.Font = Fluent.Ui(9F);
            lblAddDescription.Margin = new Padding(0);

            btnDiscover.Name = "btnDiscover";
            btnDiscover.Text = "Discover";
            btnDiscover.Glyph = Fluent.Glyphs.Search;
            btnDiscover.Variant = ButtonVariant.Secondary;
            btnDiscover.Size = new Size(116, Fluent.Metrics.ButtonHeight);
            btnDiscover.Margin = new Padding(0);
            btnDiscover.AccessibleName = "Discover installed applications";
            btnDiscover.Click += btnDiscover_Click;

            label5.Name = "label5";
            label5.Text = "Application file";
            label5.AutoSize = false;
            label5.Dock = DockStyle.Fill;
            label5.TextAlign = ContentAlignment.MiddleLeft;
            label5.Tag = "secondary";
            label5.Font = Fluent.Ui(9F);
            label5.Margin = new Padding(0);

            txtAppLink.Name = "txtAppLink";
            txtAppLink.AccessibleName = "Application file path";
            txtAppLink.Font = Fluent.Ui(9.5F);
            txtAppLink.Margin = new Padding(0);

            btnLocate.Name = "btnLocate";
            btnLocate.Text = "Browse";
            btnLocate.Variant = ButtonVariant.Subtle;
            btnLocate.Width = 76;
            btnLocate.Height = 32;
            btnLocate.Margin = new Padding(0);
            btnLocate.Click += btnLocate_Click;

            label4.Name = "label4";
            label4.Text = "Display name";
            label4.AutoSize = false;
            label4.Dock = DockStyle.Fill;
            label4.TextAlign = ContentAlignment.MiddleLeft;
            label4.Tag = "secondary";
            label4.Font = Fluent.Ui(9F);
            label4.Margin = new Padding(0);

            txtAppTitle.Name = "txtAppTitle";
            txtAppTitle.AccessibleName = "Application display name";
            txtAppTitle.Font = Fluent.Ui(9.5F);
            txtAppTitle.Margin = new Padding(0);

            label7.Name = "label7";
            label7.Text = "Parameters (optional)";
            label7.AutoSize = false;
            label7.Dock = DockStyle.Fill;
            label7.TextAlign = ContentAlignment.MiddleLeft;
            label7.Tag = "secondary";
            label7.Font = Fluent.Ui(9F);
            label7.Margin = new Padding(0);

            txtParams.Name = "txtParams";
            txtParams.AccessibleName = "Application command-line parameters";
            txtParams.Font = Fluent.Ui(9.5F);
            txtParams.Margin = new Padding(0);

            label8.Name = "label8";
            label8.Text = "Group (optional)";
            label8.AutoSize = false;
            label8.Dock = DockStyle.Fill;
            label8.TextAlign = ContentAlignment.MiddleLeft;
            label8.Tag = "secondary";
            label8.Font = Fluent.Ui(9F);
            label8.Margin = new Padding(0);

            groupBox.Name = "groupBox";
            // The parent table provides a fixed-height input cell. Fill that cell so
            // the selector cannot inherit the height of the surrounding card.
            groupBox.Dock = DockStyle.Fill;
            groupBox.AccessibleName = "Application group";
            groupBox.PlaceholderText = "No group";
            groupBox.Glyph = Fluent.Glyphs.Tag;
            groupBox.Margin = new Padding(0);

            btnGroups.Name = "btnGroups";
            btnGroups.Text = "Manage";
            btnGroups.Variant = ButtonVariant.Subtle;
            btnGroups.Glyph = Fluent.Glyphs.Settings;
            btnGroups.Size = new Size(100, Fluent.Metrics.ButtonHeight);
            btnGroups.Margin = new Padding(0);
            btnGroups.Click += btnGroups_Click;

            btnAdd.Name = "btnAdd";
            btnAdd.Text = "Add application";
            btnAdd.Glyph = Fluent.Glyphs.Add;
            btnAdd.Variant = ButtonVariant.Primary;
            btnAdd.Size = new Size(146, Fluent.Metrics.ButtonHeight);
            btnAdd.Radius = 8;
            btnAdd.Margin = new Padding(0);
            btnAdd.Click += btnAdd_Click;

            panelAddApp.Controls.Add(CreateAddAppLayout());

            // Application list card
            panelApps.Name = "panelApps";
            panelApps.Dock = DockStyle.Fill;
            panelApps.Padding = new Padding(Fluent.Metrics.CardPadding);
            panelApps.Margin = new Padding(0);
            panelApps.Radius = Fluent.Metrics.CardRadius;

            label3.Name = "label3";
            label3.Text = "Apps (0)";
            label3.AutoSize = true;
            label3.Font = Fluent.Display(14F);
            label3.Tag = Options.ThemeFlag;
            label3.Margin = new Padding(0);

            btnFindDuplicates.Name = "btnFindDuplicates";
            btnFindDuplicates.Text = "Duplicates";
            btnFindDuplicates.Glyph = Fluent.Glyphs.Copy;
            btnFindDuplicates.Variant = ButtonVariant.Subtle;
            btnFindDuplicates.Size = new Size(104, Fluent.Metrics.ButtonHeight);
            btnFindDuplicates.Margin = new Padding(0);
            btnFindDuplicates.Click += btnFindDuplicates_Click;

            btnSort.Name = "btnSort";
            btnSort.Text = "Sort A–Z";
            btnSort.Glyph = Fluent.Glyphs.Sort;
            btnSort.Variant = ButtonVariant.Subtle;
            btnSort.Size = new Size(104, Fluent.Metrics.ButtonHeight);
            btnSort.Margin = new Padding(0);
            btnSort.Click += btnSort_Click;

            txtSearch.Name = "txtSearch";
            txtSearch.AccessibleName = "Search applications";
            txtSearch.Font = Fluent.Ui(9.5F);
            txtSearch.Margin = new Padding(0);
            txtSearch.TextChanged += txtSearch_TextChanged;

            groupFilter.Name = "groupFilter";
            groupFilter.AccessibleName = "Filter applications by group";
            groupFilter.PlaceholderText = "All groups";
            groupFilter.Glyph = Fluent.Glyphs.Tag;
            groupFilter.SelectedIndexChanged += appFilters_SelectedIndexChanged;
            groupFilter.Margin = new Padding(0, 0, 8, 0);

            availabilityFilter.Name = "availabilityFilter";
            availabilityFilter.AccessibleName = "Filter applications with missing files or broken shortcuts";
            availabilityFilter.PlaceholderText = "All applications";
            availabilityFilter.Glyph = Fluent.Glyphs.Warning;
            availabilityFilter.Items.Add("All applications");
            availabilityFilter.Items.Add("Broken items");
            availabilityFilter.SelectedIndex = 0;
            availabilityFilter.SelectedIndexChanged += appFilters_SelectedIndexChanged;
            availabilityFilter.Margin = new Padding(0, 0, 8, 0);

            favoriteFilter.Name = "favoriteFilter";
            favoriteFilter.AccessibleName = "Filter applications by favorites";
            favoriteFilter.PlaceholderText = "All apps";
            favoriteFilter.Glyph = Fluent.Glyphs.StarFill;
            favoriteFilter.Items.Add("All apps");
            favoriteFilter.Items.Add("Favorites only");
            favoriteFilter.SelectedIndex = 0;
            favoriteFilter.SelectedIndexChanged += appFilters_SelectedIndexChanged;
            favoriteFilter.Margin = new Padding(0, 0, 8, 0);

            btnRemoveOrphans.Name = "btnRemoveOrphans";
            btnRemoveOrphans.Text = "Remove broken items";
            btnRemoveOrphans.Glyph = Fluent.Glyphs.Delete;
            btnRemoveOrphans.Variant = ButtonVariant.Subtle;
            btnRemoveOrphans.Enabled = false;
            btnRemoveOrphans.AutoSize = true;
            btnRemoveOrphans.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnRemoveOrphans.Height = Fluent.Metrics.ButtonHeight;
            btnRemoveOrphans.MinimumSize = new Size(0, Fluent.Metrics.ButtonHeight);
            btnRemoveOrphans.Margin = new Padding(0);
            btnRemoveOrphans.Click += btnRemoveOrphans_Click;

            listApps.Name = "listApps";
            listApps.Dock = DockStyle.None;
            listApps.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            listApps.Location = Point.Empty;
            listApps.LogicalItemHeight = Fluent.Metrics.AppListItemHeight;
            listApps.ShowRowBorders = true;
            listApps.Margin = new Padding(0);
            listApps.AccessibleName = "Applications";
            listApps.SelectionMode = SelectionMode.MultiExtended;
            listApps.AllowDrop = true;
            listApps.UseHoverHighlight = false;
            listApps.MouseDoubleClick += listApps_MouseDoubleClick;
            listApps.MouseDown += listApps_MouseDown;
            listApps.MouseMove += listApps_MouseMove;
            listApps.DragEnter += listApps_DragEnter;
            listApps.DragOver += listApps_DragOver;
            listApps.DragDrop += listApps_DragDrop;
            listApps.SelectedIndexChanged += listApps_SelectedIndexChanged;
            listApps.KeyDown += listApps_KeyDown;

            lblNoApps.Name = "lblNoApps";
            lblNoApps.Dock = DockStyle.Fill;
            lblNoApps.HintText = "No applications yet";
            lblNoApps.Text = "No applications yet";
            lblNoApps.Subtitle = "Add an application or drop an executable or shortcut here.";
            lblNoApps.Visible = false;
            lblNoApps.Enabled = false;
            lblNoApps.Tag = "secondary";

            btnLaunch.Name = "btnLaunch";
            btnLaunch.Text = "Run";
            btnLaunch.Glyph = Fluent.Glyphs.Play;
            btnLaunch.Variant = ButtonVariant.Primary;
            btnLaunch.Size = new Size(110, Fluent.Metrics.ButtonHeight);
            btnLaunch.Margin = new Padding(0, 0, 8, 0);
            btnLaunch.Click += btnLaunch_Click;

            btnEdit.Name = "btnEdit";
            btnEdit.Text = "Edit";
            btnEdit.Glyph = Fluent.Glyphs.Edit;
            btnEdit.Variant = ButtonVariant.Secondary;
            btnEdit.Size = new Size(96, Fluent.Metrics.ButtonHeight);
            btnEdit.Margin = new Padding(0, 0, 8, 0);
            btnEdit.Click += btnEdit_Click;

            btnDelete.Name = "btnDelete";
            btnDelete.Text = "Remove";
            btnDelete.Glyph = Fluent.Glyphs.Delete;
            btnDelete.Variant = ButtonVariant.Danger;
            btnDelete.Size = new Size(104, Fluent.Metrics.ButtonHeight);
            btnDelete.Margin = new Padding(0);
            btnDelete.Click += btnDelete_Click;
            panelApps.Controls.Add(CreateAppsLayout());

            // Tray menus
            launcherMenu.Name = "launcherMenu";
            launcherMenu.ShowImageMargin = true;
            launcherIcon.Text = "Mint";
            launcherIcon.ContextMenuStrip = launcherMenu;
            launcherIcon.MouseDoubleClick += launcherIcon_MouseDoubleClick;
            launcherIcon.MouseClick += launcherIcon_MouseClick;

            helperMenu.Name = "helperMenu";
            helperMenu.ShowImageMargin = true;
            helperMenu.Items.AddRange(new ToolStripItem[] {
                launchToolStripMenuItem,
                launchAsAdministratorToolStripMenuItem,
                editToolStripMenuItem,
                moveToGroupToolStripMenuItem,
                favoriteAppToolStripMenuItem,
                locateFileToolStripMenuItem,
                toolStripSeparator1,
                deleteToolStripMenuItem
            });
            listApps.ContextMenuStrip = helperMenu;
            helperMenu.Opening += helperMenu_Opening;

            launchToolStripMenuItem.Text = "Run";
            launchToolStripMenuItem.Click += btnLaunch_Click;
            launchAsAdministratorToolStripMenuItem.Text = "Run as admin";
            launchAsAdministratorToolStripMenuItem.Click += launchAsAdministratorToolStripMenuItem_Click;
            editToolStripMenuItem.Text = "Edit";
            editToolStripMenuItem.Click += editToolStripMenuItem_Click;
            moveToGroupToolStripMenuItem.Text = "Group";
            favoriteAppToolStripMenuItem.Text = "Star";
            favoriteAppToolStripMenuItem.Click += favoriteAppToolStripMenuItem_Click;
            locateFileToolStripMenuItem.Text = "Locate file";
            locateFileToolStripMenuItem.Click += locateFileToolStripMenuItem_Click;
            deleteToolStripMenuItem.Text = "Remove";
            deleteToolStripMenuItem.Click += deleteToolStripMenuItem_Click;
            Fluent.SetMenuGlyph(launchToolStripMenuItem, Fluent.Glyphs.Play);
            Fluent.SetMenuGlyph(launchAsAdministratorToolStripMenuItem, Fluent.Glyphs.Shield);
            Fluent.SetMenuGlyph(editToolStripMenuItem, Fluent.Glyphs.Edit);
            Fluent.SetMenuGlyph(moveToGroupToolStripMenuItem, Fluent.Glyphs.Tag);
            Fluent.SetMenuGlyph(favoriteAppToolStripMenuItem, Fluent.Glyphs.Star);
            Fluent.SetMenuGlyph(locateFileToolStripMenuItem, Fluent.Glyphs.Folder);
            Fluent.SetMenuGlyph(deleteToolStripMenuItem, Fluent.Glyphs.Delete);

            // Main form
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Options.BackgroundColor;
            ClientSize = new Size(1280, 820);
            MinimumSize = new Size(1080, 700);
            Font = Fluent.Ui(9.5F);
            ForeColor = Options.TextColor;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Mint";
            AcceptButton = btnAdd;
            ShowInTaskbar = true;
            AllowDrop = true;
            DragEnter += MainForm_DragEnter;
            DragDrop += MainForm_DragDrop;
            FormClosing += MainForm_FormClosing;
            Shown += MainForm_Shown;

            BufferedTableLayoutPanel root = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Options.BackgroundColor
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.Controls.Add(topPanel, 0, 0);
            root.Controls.Add(botPanel, 0, 1);
            Controls.Add(root);

            topPanel.ResumeLayout(false);
            botPanel.ResumeLayout(false);
            panelAddApp.ResumeLayout(false);
            panelApps.ResumeLayout(false);
            ((ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        private Control CreateHeaderLayout()
        {
            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            pictureBox1.Dock = DockStyle.Fill;
            pictureBox1.Margin = new Padding(0, 0, 8, 0);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;

            // Keep the product name and version on one line while allowing the
            // layout engine to size both labels correctly at every DPI.
            TableLayoutPanel identity = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Left,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            identity.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            identity.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            identity.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Use font metrics to align the text baselines rather than the label
            // rectangles. This keeps the smaller version label visually aligned
            // with the Mint title while the identity block centers beside the logo.
            label2.AutoSize = true;
            label2.Dock = DockStyle.None;
            label2.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            label2.TextAlign = ContentAlignment.MiddleLeft;
            label2.Padding = Padding.Empty;
            label2.UseMnemonic = false;
            label2.Font = Fluent.Display(20F);
            label2.Margin = Padding.Empty;

            lblversion.AutoSize = true;
            lblversion.Dock = DockStyle.None;
            lblversion.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            lblversion.TextAlign = ContentAlignment.MiddleLeft;
            lblversion.Padding = Padding.Empty;
            lblversion.UseMnemonic = false;
            lblversion.Font = Fluent.Ui(8.5F);
            int baselineOffset = GetBaselineOffset96(label2.Font) - GetBaselineOffset96(lblversion.Font);
            lblversion.Margin = new Padding(8, Math.Max(0, baselineOffset), 0, 0);

            identity.Controls.Add(label2, 0, 0);
            identity.Controls.Add(lblversion, 1, 0);

            BufferedTableLayoutPanel settingsHost = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            settingsHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            settingsHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnOptions.Anchor = AnchorStyles.None;
            btnOptions.Margin = new Padding(0);
            settingsHost.Controls.Add(btnOptions, 0, 0);

            BufferedTableLayoutPanel updateHost = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            updateHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            updateHost.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnUpdate.Anchor = AnchorStyles.None;
            btnUpdate.Margin = new Padding(0);
            btnUpdate.Size = new Size(166, 34);
            updateHost.Controls.Add(btnUpdate, 0, 0);

            layout.Controls.Add(pictureBox1, 0, 0);
            layout.Controls.Add(identity, 1, 0);
            layout.Controls.Add(new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) }, 2, 0);
            layout.Controls.Add(settingsHost, 3, 0);
            layout.Controls.Add(updateHost, 4, 0);
            return layout;
        }

        private Control CreateContentLayout()
        {
            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Fluent.Metrics.SectionSpacing));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // Use an explicit spacer column rather than control margins. Both cards
            // therefore fill the same row and have identical top/bottom edges.
            panelAddApp.Margin = Padding.Empty;
            panelApps.Margin = Padding.Empty;
            layout.Controls.Add(panelAddApp, 0, 0);
            layout.Controls.Add(new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackColor = Options.BackgroundColor
            }, 1, 0);
            layout.Controls.Add(panelApps, 2, 0);
            return layout;
        }

        private Control CreateAddAppLayout()
        {
            InputBox fileInput = CreateInput(txtAppLink, Fluent.Glyphs.AppFile, "Application file path");
            fileInput.AddTrailing(btnLocate);
            InputBox titleInput = CreateInput(txtAppTitle, Fluent.Glyphs.DisplayName, "Application display name");
            InputBox paramsInput = CreateInput(txtParams, Fluent.Glyphs.Tag, "Command-line parameters");

            BufferedTableLayoutPanel addHeader = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            addHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            addHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            addHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            label1.AutoSize = false;
            label1.Dock = DockStyle.Fill;
            label1.TextAlign = ContentAlignment.MiddleLeft;
            label1.Font = Fluent.Display(15F);
            label1.Margin = new Padding(0);
            btnDiscover.Dock = DockStyle.Right;
            btnDiscover.Anchor = AnchorStyles.Right;
            btnDiscover.Margin = new Padding(0);
            addHeader.Controls.Add(label1, 0, 0);
            addHeader.Controls.Add(btnDiscover, 1, 0);

            BufferedTableLayoutPanel groupHeader = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            groupHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            groupHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108F));
            groupHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnGroups.Dock = DockStyle.Right;
            btnGroups.Anchor = AnchorStyles.Right;
            btnGroups.Size = new Size(100, Fluent.Metrics.ButtonHeight);
            btnGroups.Margin = new Padding(0);
            groupHeader.Controls.Add(label8, 0, 0);
            groupHeader.Controls.Add(btnGroups, 1, 0);

            BufferedTableLayoutPanel addLayout = new BufferedTableLayoutPanel
            {
                Name = "addApplicationLayout",
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 15,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            // Explicit spacer rows keep every field distinct while the controls themselves
            // remain Fill-docked and resize only within their assigned cells.
            float[] rows = {
                40F,
                24F,
                14F,
                Fluent.Metrics.FieldLabelHeight,
                Fluent.Metrics.FieldHeight,
                Fluent.Metrics.FieldSpacing,
                Fluent.Metrics.FieldLabelHeight,
                Fluent.Metrics.FieldHeight,
                Fluent.Metrics.FieldSpacing,
                Fluent.Metrics.FieldLabelHeight,
                Fluent.Metrics.FieldHeight,
                Fluent.Metrics.FieldSpacing,
                Fluent.Metrics.ButtonHeight,
                Fluent.Metrics.ButtonHeight
            };
            foreach (float row in rows)
                addLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, row));
            addLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            BufferedTableLayoutPanel groupActions = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            groupActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            groupActions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152F));
            groupActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            groupBox.Dock = DockStyle.Fill;
            groupBox.Margin = new Padding(0, 0, 10, 0);
            btnAdd.Dock = DockStyle.Fill;
            btnAdd.Margin = new Padding(0);
            groupActions.Controls.Add(groupBox, 0, 0);
            groupActions.Controls.Add(btnAdd, 1, 0);

            lblAddDescription.AutoSize = false;
            lblAddDescription.Dock = DockStyle.Fill;
            lblAddDescription.TextAlign = ContentAlignment.MiddleLeft;
            lblAddDescription.Font = Fluent.Ui(9F);
            lblAddDescription.Margin = new Padding(0);

            label5.AutoSize = label4.AutoSize = label7.AutoSize = label8.AutoSize = false;
            label5.Dock = label4.Dock = label7.Dock = label8.Dock = DockStyle.Fill;
            label5.TextAlign = label4.TextAlign = label7.TextAlign = label8.TextAlign = ContentAlignment.MiddleLeft;
            label5.Font = label4.Font = label7.Font = label8.Font = Fluent.Ui(9.5F);
            label5.Margin = label4.Margin = label7.Margin = label8.Margin = new Padding(0);

            addLayout.Controls.Add(addHeader, 0, 0);
            addLayout.Controls.Add(lblAddDescription, 0, 1);
            addLayout.Controls.Add(label5, 0, 3);
            addLayout.Controls.Add(fileInput, 0, 4);
            addLayout.Controls.Add(label4, 0, 6);
            addLayout.Controls.Add(titleInput, 0, 7);
            addLayout.Controls.Add(label7, 0, 9);
            addLayout.Controls.Add(paramsInput, 0, 10);
            addLayout.Controls.Add(groupHeader, 0, 12);
            addLayout.Controls.Add(groupActions, 0, 13);

            DropHintLabel dropZone = new DropHintLabel
            {
                Name = "dropApplicationHint",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 14, 0, 0),
                HintText = "Drop an application here",
                Text = "Drop an application here",
                Subtitle = "Drag an executable or shortcut into this area to add it quickly.",
                Tag = "secondary",
                AllowDrop = true
            };
            dropZone.DragEnter += MainForm_DragEnter;
            dropZone.DragDrop += MainForm_DragDrop;
            addLayout.Controls.Add(dropZone, 0, 14);
            return addLayout;
        }

        private Control CreateAppsLayout()
        {
            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            BufferedTableLayoutPanel heading = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0)
            };
            heading.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            heading.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108F));
            label3.AutoSize = true;
            label3.Dock = DockStyle.None;
            label3.Anchor = AnchorStyles.Left;
            label3.TextAlign = ContentAlignment.MiddleLeft;
            btnFindDuplicates.Anchor = AnchorStyles.Right;
            btnSort.Anchor = AnchorStyles.Right;

            InputBox searchInput = CreateInput(txtSearch, Fluent.Glyphs.Search, "Search by name, path or group");
            searchInput.Margin = new Padding(10, 3, 10, 3);
            heading.Controls.Add(label3, 0, 0);
            heading.Controls.Add(searchInput, 1, 0);
            heading.Controls.Add(btnFindDuplicates, 2, 0);
            heading.Controls.Add(btnSort, 3, 0);

            BufferedTableLayoutPanel filters = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 8),
                Padding = Padding.Empty
            };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filters.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            groupFilter.Dock = DockStyle.Fill;
            availabilityFilter.Dock = DockStyle.Fill;
            favoriteFilter.Dock = DockStyle.Fill;
            btnRemoveOrphans.Dock = DockStyle.None;
            btnRemoveOrphans.Anchor = AnchorStyles.Right;
            filters.Controls.Add(groupFilter, 0, 0);
            filters.Controls.Add(availabilityFilter, 1, 0);
            filters.Controls.Add(favoriteFilter, 2, 0);
            filters.Controls.Add(btnRemoveOrphans, 3, 0);

            BufferedListPanel listHost = new BufferedListPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 10),
                BackColor = Fluent.Menu
            };
            listHost.Controls.Add(listApps);
            listHost.Controls.Add(lblNoApps);

            BufferedTableLayoutPanel actions = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 8F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104F));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnLaunch.Dock = DockStyle.Fill;
            btnEdit.Dock = DockStyle.Fill;
            btnDelete.Dock = DockStyle.Fill;
            btnLaunch.Margin = btnEdit.Margin = btnDelete.Margin = new Padding(0);
            actions.Controls.Add(btnLaunch, 1, 0);
            actions.Controls.Add(btnEdit, 3, 0);
            actions.Controls.Add(btnDelete, 5, 0);

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            layout.Controls.Add(heading, 0, 0);
            layout.Controls.Add(filters, 0, 1);
            layout.Controls.Add(listHost, 0, 2);
            layout.Controls.Add(actions, 0, 3);
            return layout;
        }

        private static int GetBaselineOffset96(Font font)
        {
            FontFamily family = font.FontFamily;
            int emHeight = family.GetEmHeight(font.Style);
            if (emHeight <= 0) return 0;

            int ascent = family.GetCellAscent(font.Style);
            return (int)Math.Round(font.SizeInPoints * (96d / 72d) * ascent / emHeight,
                MidpointRounding.AwayFromZero);
        }

        private static InputBox CreateInput(FluentTextBox editor, string glyph, string accessibleName)
        {
            InputBox input = new InputBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Height = Fluent.Metrics.FieldHeight,
                AccessibleName = accessibleName
            };
            editor.Dock = DockStyle.None;
            editor.Margin = new Padding(0);
            editor.AccessibleName = accessibleName;
            editor.Font = Fluent.Ui(9.5F);
            input.SetLeading(new IconLabel
            {
                Glyph = glyph,
                Fallback = "•",
                IconSize = 12F,
                Size = new Size(24, 24),
                ForeColor = Fluent.TextSecondary
            });
            input.SetEditor(editor);
            return input;
        }
    }
}
