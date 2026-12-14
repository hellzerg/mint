using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint
{
    partial class ModifyForm
    {
        private IContainer components = null;
        private FluentLabel label1;
        private FluentLabel lblDescription;
        private FluentLabel label2;
        private FluentLabel label4;
        private FluentLabel label7;
        private FluentLabel label8;
        private FluentLabel lblLaunchBehavior;
        private FluentTextBox txtAppTitle;
        private FluentTextBox txtParams;
        private FluentTextBox txtLink;
        private MoonSelect groupBox;
        private ModernButton btnSave;
        private ModernButton btnCancel;
        private ModernButton btnLocate;
        private ModernButton btnOpenLocation;
        private MoonCheck chkRunAsAdmin;
        private MoonCheck chkRunOnStartup;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            label1 = new FluentLabel();
            lblDescription = new FluentLabel();
            label2 = new FluentLabel();
            label4 = new FluentLabel();
            label7 = new FluentLabel();
            label8 = new FluentLabel();
            lblLaunchBehavior = new FluentLabel();
            txtAppTitle = new FluentTextBox();
            txtParams = new FluentTextBox();
            txtLink = new FluentTextBox();
            groupBox = new MoonSelect();
            btnSave = new ModernButton();
            btnCancel = new ModernButton();
            btnLocate = new ModernButton();
            btnOpenLocation = new ModernButton();
            chkRunAsAdmin = new MoonCheck();
            chkRunOnStartup = new MoonCheck();

            SuspendLayout();

            label1.Name = "label1";
            label1.Text = "Edit application";
            label1.AutoSize = true;
            label1.Font = Fluent.Display(20F);
            label1.Tag = Options.ThemeFlag;
            label1.Margin = Padding.Empty;
            label1.Padding = Padding.Empty;

            lblDescription.Name = "lblDescription";
            lblDescription.Text = "Manage the application details and launch behavior.";
            lblDescription.AutoSize = true;
            lblDescription.Font = Fluent.Ui(9F);
            lblDescription.Tag = "secondary";
            lblDescription.Margin = new Padding(0, 3, 0, 0);
            lblDescription.Padding = Padding.Empty;

            ConfigureFieldLabel(label2, "Application file");
            ConfigureFieldLabel(label4, "Display name");
            ConfigureFieldLabel(label7, "Parameters (optional)");
            ConfigureFieldLabel(label8, "Group");

            txtLink.Name = "txtLink";
            txtLink.AccessibleName = "Application file path";
            txtLink.Font = Fluent.Ui(9.5F);
            txtLink.Margin = Padding.Empty;

            txtAppTitle.Name = "txtAppTitle";
            txtAppTitle.AccessibleName = "Application display name";
            txtAppTitle.Font = Fluent.Ui(9.5F);
            txtAppTitle.Margin = Padding.Empty;

            txtParams.Name = "txtParams";
            txtParams.AccessibleName = "Application command-line parameters";
            txtParams.Font = Fluent.Ui(9.5F);
            txtParams.Margin = Padding.Empty;

            btnLocate.Name = "btnLocate";
            btnLocate.Text = "Browse";
            btnLocate.Variant = ButtonVariant.Subtle;
            btnLocate.Size = new Size(78, 32);
            btnLocate.Margin = Padding.Empty;
            btnLocate.Click += btnLocate_Click;

            btnOpenLocation.Name = "btnOpenLocation";
            btnOpenLocation.Text = string.Empty;
            btnOpenLocation.Glyph = Fluent.Glyphs.Folder;
            btnOpenLocation.Variant = ButtonVariant.Subtle;
            btnOpenLocation.Size = new Size(34, 32);
            btnOpenLocation.Margin = Padding.Empty;
            btnOpenLocation.AccessibleName = "Show application in File Explorer";
            btnOpenLocation.Click += btnOpenLocation_Click;

            InputBox fileInput = CreateInput(txtLink, Fluent.Glyphs.AppFile, "Application file path");
            fileInput.AddTrailing(btnOpenLocation);
            fileInput.AddTrailing(btnLocate);

            InputBox titleInput = CreateInput(txtAppTitle, Fluent.Glyphs.DisplayName, "Application display name");
            InputBox paramsInput = CreateInput(txtParams, Fluent.Glyphs.Tag, "Command-line parameters");

            groupBox.Name = "groupBox";
            groupBox.Dock = DockStyle.Fill;
            groupBox.AccessibleName = "Application group";
            groupBox.PlaceholderText = "No group";
            groupBox.Margin = Padding.Empty;

            Card detailsCard = new Card
            {
                Name = "detailsCard",
                Dock = DockStyle.Fill,
                Padding = new Padding(Fluent.Metrics.CardPadding),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.CardRadius
            };
            TableLayoutPanel fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 12,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldLabelHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldSpacing));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldLabelHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldSpacing));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldLabelHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldSpacing));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldLabelHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            fields.Controls.Add(label2, 0, 0);
            fields.Controls.Add(fileInput, 0, 1);
            fields.Controls.Add(label4, 0, 3);
            fields.Controls.Add(titleInput, 0, 4);
            fields.Controls.Add(label7, 0, 6);
            fields.Controls.Add(paramsInput, 0, 7);
            fields.Controls.Add(label8, 0, 9);
            fields.Controls.Add(groupBox, 0, 10);
            detailsCard.Controls.Add(fields);

            lblLaunchBehavior.Name = "lblLaunchBehavior";
            lblLaunchBehavior.Text = "Launch behavior";
            lblLaunchBehavior.AutoSize = true;
            lblLaunchBehavior.Font = Fluent.UiSemibold(10.5F);
            lblLaunchBehavior.Tag = "text";
            lblLaunchBehavior.Margin = Padding.Empty;

            chkRunAsAdmin.Name = "chkRunAsAdmin";
            chkRunAsAdmin.Text = "Run as administrator";
            chkRunAsAdmin.Style = CheckStyle.Checkbox;
            chkRunAsAdmin.Dock = DockStyle.Fill;
            chkRunAsAdmin.AccessibleName = "Run as administrator";
            chkRunAsAdmin.Margin = Padding.Empty;
            chkRunAsAdmin.Font = Fluent.Ui(9.5F);

            chkRunOnStartup.Name = "chkRunOnStartup";
            chkRunOnStartup.Text = "Launch when Mint starts";
            chkRunOnStartup.Style = CheckStyle.Checkbox;
            chkRunOnStartup.Dock = DockStyle.Fill;
            chkRunOnStartup.AccessibleName = "Launch when Mint starts";
            chkRunOnStartup.Margin = Padding.Empty;
            chkRunOnStartup.Font = Fluent.Ui(9.5F);

            Card behaviorCard = new Card
            {
                Name = "behaviorCard",
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 12, 18, 12),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.CardRadius
            };
            TableLayoutPanel behaviorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            behaviorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            behaviorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            behaviorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            TableLayoutPanel checks = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            checks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            checks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            checks.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            checks.Controls.Add(chkRunAsAdmin, 0, 0);
            checks.Controls.Add(chkRunOnStartup, 1, 0);
            behaviorLayout.Controls.Add(lblLaunchBehavior, 0, 0);
            behaviorLayout.Controls.Add(checks, 0, 1);
            behaviorCard.Controls.Add(behaviorLayout);

            btnCancel.Name = "btnCancel";
            btnCancel.Text = "Cancel";
            btnCancel.Variant = ButtonVariant.Secondary;
            btnCancel.Size = new Size(100, Fluent.Metrics.ButtonHeight);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Margin = new Padding(0, 0, 10, 0);
            btnCancel.Click += btnCancel_Click;

            btnSave.Name = "btnSave";
            btnSave.Text = "Save changes";
            btnSave.Glyph = Fluent.Glyphs.Checkmark;
            btnSave.Variant = ButtonVariant.Primary;
            btnSave.Size = new Size(136, Fluent.Metrics.ButtonHeight);
            btnSave.Margin = Padding.Empty;
            btnSave.Click += btnSave_Click;

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnCancel);

            FlowLayoutPanel titleBlock = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            titleBlock.Controls.Add(label1);
            titleBlock.Controls.Add(lblDescription);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Fluent.Metrics.WindowPadding),
                ColumnCount = 1,
                RowCount = 5,
                Margin = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 350F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.Controls.Add(titleBlock, 0, 0);
            layout.Controls.Add(detailsCard, 0, 1);
            layout.Controls.Add(behaviorCard, 0, 2);
            layout.Controls.Add(actions, 0, 4);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Options.BackgroundColor;
            ClientSize = new Size(700, 700);
            MinimumSize = new Size(620, 620);
            Font = Fluent.Ui(9.5F);
            ForeColor = Options.TextColor;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "ModifyForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Edit application";
            Controls.Add(layout);
            AcceptButton = btnSave;
            CancelButton = btnCancel;
            ResumeLayout(false);
        }

        private static void ConfigureFieldLabel(FluentLabel label, string text)
        {
            label.Text = text;
            label.AutoSize = false;
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Font = Fluent.Ui(9F);
            label.Tag = "secondary";
            label.Margin = Padding.Empty;
            label.Padding = Padding.Empty;
        }

        private static InputBox CreateInput(FluentTextBox editor, string glyph, string accessibleName)
        {
            InputBox input = new InputBox
            {
                Dock = DockStyle.Fill,
                Height = Fluent.Metrics.FieldHeight,
                Margin = Padding.Empty
            };
            input.AccessibleName = accessibleName;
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
