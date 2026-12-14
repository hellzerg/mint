using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint
{
    internal sealed partial class DiscoverAppsForm
    {
        private IContainer components;
        private Card mainCard;
        private FluentLabel lblTitle;
        private FluentLabel lblDescription;
        private FluentLabel lblResultCount;
        private FluentTextBox searchBox;
        private InputBox searchInput;
        private MoonCheck chkHideNotReady;
        private ModernButton btnSelectReady;
        private ModernButton btnRescan;
        private Card candidateCard;
        private MoonList candidateList;
        private DropHintLabel lblEmptyState;
        private FluentLabel lblGroup;
        private MoonSelect groupSelector;
        private FluentLabel lblSelectionSummary;
        private ModernButton btnLocateTarget;
        private ModernButton btnCancel;
        private ModernButton btnAddSelected;

        private void InitializeComponent()
        {
            components = new Container();
            mainCard = new Card();
            lblTitle = new FluentLabel();
            lblDescription = new FluentLabel();
            lblResultCount = new FluentLabel();
            searchBox = new FluentTextBox();
            searchInput = new InputBox();
            chkHideNotReady = new MoonCheck();
            btnSelectReady = new ModernButton();
            btnRescan = new ModernButton();
            candidateCard = new Card();
            candidateList = new MoonList();
            lblEmptyState = new DropHintLabel();
            lblGroup = new FluentLabel();
            groupSelector = new MoonSelect();
            lblSelectionSummary = new FluentLabel();
            btnLocateTarget = new ModernButton();
            btnCancel = new ModernButton();
            btnAddSelected = new ModernButton();

            SuspendLayout();
            mainCard.SuspendLayout();
            candidateCard.SuspendLayout();

            Text = "Discover installed applications";
            Name = "DiscoverAppsForm";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            ShowInTaskbar = false;
            ShowIcon = false;
            MaximizeBox = true;
            MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(960, 700);
            MinimumSize = new Size(760, 540);
            Padding = new Padding(12);
            BackColor = Fluent.Background;
            ForeColor = Fluent.Text;
            Font = Fluent.Ui(9.5F);

            mainCard.Name = "mainCard";
            mainCard.Dock = DockStyle.Fill;
            mainCard.Margin = Padding.Empty;
            mainCard.Padding = new Padding(Fluent.Metrics.CardPadding);
            mainCard.Radius = Fluent.Metrics.CardRadius;

            lblTitle.Name = "lblTitle";
            lblTitle.Text = "Installed applications";
            lblTitle.AutoSize = false;
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.Font = Fluent.Display(16F);
            lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblTitle.Tag = Options.ThemeFlag;
            lblTitle.Margin = Padding.Empty;

            lblDescription.Name = "lblDescription";
            lblDescription.Text = "Review applications found in the Start Menu and Windows registrations. Only executable targets can be added.";
            lblDescription.AutoSize = false;
            lblDescription.Dock = DockStyle.Fill;
            lblDescription.Font = Fluent.Ui(9F);
            lblDescription.TextAlign = ContentAlignment.MiddleLeft;
            lblDescription.Tag = "secondary";
            lblDescription.Margin = Padding.Empty;

            lblResultCount.Name = "lblResultCount";
            lblResultCount.Text = "Scanning…";
            lblResultCount.AutoSize = false;
            lblResultCount.Dock = DockStyle.Fill;
            lblResultCount.Font = Fluent.Ui(8.5F);
            lblResultCount.TextAlign = ContentAlignment.MiddleRight;
            lblResultCount.Tag = "secondary";
            lblResultCount.Margin = Padding.Empty;

            searchBox.Name = "searchBox";
            searchBox.AccessibleName = "Search discovered applications";
            searchBox.Font = Fluent.Ui(9.5F);
            searchBox.Margin = Padding.Empty;
            searchBox.TextChanged += searchBox_TextChanged;

            searchInput.Name = "searchInput";
            searchInput.Dock = DockStyle.Fill;
            searchInput.Height = Fluent.Metrics.FieldHeight;
            searchInput.Margin = new Padding(0, 0, 10, 0);
            searchInput.Padding = new Padding(12, 0, 8, 0);
            searchInput.FillColor = Fluent.Control;
            searchInput.SetLeading(new IconLabel
            {
                Glyph = Fluent.Glyphs.Search,
                Fallback = "?",
                IconSize = 12F,
                Size = new Size(24, 24),
                ForeColor = Fluent.TextSecondary
            });
            searchInput.SetEditor(searchBox);

            chkHideNotReady.Name = "chkHideNotReady";
            chkHideNotReady.Text = "Hide not ready";
            chkHideNotReady.Checked = true;
            chkHideNotReady.Font = Fluent.Ui(8.5F);
            Size hideNotReadyTextSize = Fluent.MeasureText(chkHideNotReady.Text, chkHideNotReady.Font);
            int hideNotReadyWidth = Math.Max(126, hideNotReadyTextSize.Width + 38);
            chkHideNotReady.Size = new Size(hideNotReadyWidth, Fluent.Metrics.FieldHeight);
            chkHideNotReady.MinimumSize = new Size(hideNotReadyWidth, Fluent.Metrics.FieldHeight);
            chkHideNotReady.Margin = new Padding(0, 0, 10, 0);
            chkHideNotReady.AccessibleName = "Hide applications that are not ready to add";
            chkHideNotReady.CheckedChanged += chkHideNotReady_CheckedChanged;

            btnSelectReady.Name = "btnSelectReady";
            btnSelectReady.Text = "Select ready";
            btnSelectReady.Glyph = Fluent.Glyphs.Checkmark;
            btnSelectReady.Variant = ButtonVariant.Subtle;
            btnSelectReady.AutoSize = true;
            btnSelectReady.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnSelectReady.Dock = DockStyle.Fill;
            btnSelectReady.Height = Fluent.Metrics.ButtonHeight;
            btnSelectReady.Margin = new Padding(0, 0, 8, 0);
            btnSelectReady.Click += btnSelectReady_Click;

            btnRescan.Name = "btnRescan";
            btnRescan.Text = "Rescan";
            btnRescan.Glyph = Fluent.Glyphs.Refresh;
            btnRescan.Variant = ButtonVariant.Secondary;
            btnRescan.AutoSize = true;
            btnRescan.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnRescan.Dock = DockStyle.Fill;
            btnRescan.Height = Fluent.Metrics.ButtonHeight;
            btnRescan.Margin = Padding.Empty;
            btnRescan.Click += btnRescan_Click;

            candidateCard.Name = "candidateCard";
            candidateCard.Dock = DockStyle.Fill;
            candidateCard.Margin = new Padding(0, 8, 0, 10);
            candidateCard.Padding = new Padding(8);
            candidateCard.Radius = Fluent.Metrics.SubtleCardRadius;

            candidateList.Name = "candidateList";
            candidateList.Dock = DockStyle.Fill;
            candidateList.Margin = Padding.Empty;
            candidateList.BackColor = Fluent.Surface;
            candidateList.SelectionMode = SelectionMode.MultiSimple;
            candidateList.LogicalItemHeight = 60;
            candidateList.AccessibleName = "Discovered installed applications";
            candidateList.SelectedIndexChanged += candidateList_SelectedIndexChanged;

            lblEmptyState.Name = "lblEmptyState";
            lblEmptyState.Dock = DockStyle.Fill;
            lblEmptyState.HintText = "Discovering applications";
            lblEmptyState.Text = "Discovering applications";
            lblEmptyState.Subtitle = "Checking Start Menu shortcuts and Windows application registrations.";
            lblEmptyState.Tag = "secondary";
            lblEmptyState.Visible = true;
            lblEmptyState.Enabled = false;

            candidateCard.Controls.Add(candidateList);
            candidateCard.Controls.Add(lblEmptyState);

            lblGroup.Name = "lblGroup";
            lblGroup.Text = "Group assignment";
            lblGroup.AutoSize = false;
            lblGroup.Dock = DockStyle.Fill;
            lblGroup.TextAlign = ContentAlignment.MiddleLeft;
            lblGroup.Font = Fluent.Ui(9F);
            lblGroup.Tag = "secondary";
            lblGroup.Margin = Padding.Empty;

            groupSelector.Name = "groupSelector";
            groupSelector.Dock = DockStyle.Fill;
            groupSelector.AccessibleName = "Group for selected applications";
            groupSelector.PlaceholderText = "No group";
            groupSelector.NoneText = "No group";
            groupSelector.Glyph = Fluent.Glyphs.Folder;
            groupSelector.Margin = Padding.Empty;

            lblSelectionSummary.Name = "lblSelectionSummary";
            lblSelectionSummary.Text = "Click an application to add it or remove it from the selection.";
            lblSelectionSummary.AutoSize = false;
            lblSelectionSummary.Dock = DockStyle.Fill;
            lblSelectionSummary.TextAlign = ContentAlignment.MiddleLeft;
            lblSelectionSummary.Font = Fluent.Ui(8.5F);
            lblSelectionSummary.Tag = "secondary";
            lblSelectionSummary.Margin = new Padding(0, 0, 12, 0);

            btnLocateTarget.Name = "btnLocateTarget";
            btnLocateTarget.Text = "Locate";
            btnLocateTarget.AccessibleName = "Locate application executable";
            btnLocateTarget.Glyph = Fluent.Glyphs.AppFile;
            btnLocateTarget.Variant = ButtonVariant.Secondary;
            btnLocateTarget.AutoSize = true;
            btnLocateTarget.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnLocateTarget.Margin = new Padding(0, 0, 8, 0);
            btnLocateTarget.Enabled = false;
            btnLocateTarget.Click += btnLocateTarget_Click;

            btnCancel.Name = "btnCancel";
            btnCancel.Text = "Cancel";
            btnCancel.Variant = ButtonVariant.Subtle;
            btnCancel.AutoSize = true;
            btnCancel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnCancel.Margin = new Padding(0, 0, 8, 0);
            btnCancel.DialogResult = DialogResult.Cancel;

            btnAddSelected.Name = "btnAddSelected";
            btnAddSelected.Text = "Add selected";
            btnAddSelected.Glyph = Fluent.Glyphs.Add;
            btnAddSelected.Variant = ButtonVariant.Primary;
            btnAddSelected.AutoSize = true;
            btnAddSelected.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnAddSelected.Margin = Padding.Empty;
            btnAddSelected.Enabled = false;
            btnAddSelected.Click += btnAddSelected_Click;

            BufferedTableLayoutPanel header = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            header.Controls.Add(lblTitle, 0, 0);
            header.Controls.Add(lblResultCount, 1, 0);

            BufferedTableLayoutPanel searchLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,
                hideNotReadyWidth + chkHideNotReady.Margin.Horizontal));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnSelectReady.Margin = new Padding(0, 0, 8, 0);
            searchLayout.Controls.Add(searchInput, 0, 0);
            searchLayout.Controls.Add(chkHideNotReady, 1, 0);
            searchLayout.Controls.Add(btnSelectReady, 2, 0);
            searchLayout.Controls.Add(btnRescan, 3, 0);

            BufferedTableLayoutPanel groupLayout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 8),
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            groupLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            groupLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250F));
            groupLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            groupLayout.Controls.Add(lblGroup, 0, 0);
            groupLayout.Controls.Add(groupSelector, 1, 0);

            BufferedTableLayoutPanel footer = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            btnLocateTarget.Dock = DockStyle.Fill;
            btnCancel.Dock = DockStyle.Fill;
            btnAddSelected.Dock = DockStyle.Fill;
            footer.Controls.Add(lblSelectionSummary, 0, 0);
            footer.Controls.Add(btnLocateTarget, 1, 0);
            footer.Controls.Add(btnCancel, 2, 0);
            footer.Controls.Add(btnAddSelected, 3, 0);

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight + 4F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.ButtonHeight));
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(lblDescription, 0, 1);
            layout.Controls.Add(searchLayout, 0, 2);
            layout.Controls.Add(candidateCard, 0, 3);
            layout.Controls.Add(groupLayout, 0, 4);
            layout.Controls.Add(footer, 0, 5);
            mainCard.Controls.Add(layout);
            Controls.Add(mainCard);

            Fluent.SetPlaceholder(searchBox, "Search by application, publisher or location");
            CancelButton = btnCancel;
            AcceptButton = btnAddSelected;

            candidateCard.ResumeLayout(false);
            mainCard.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
