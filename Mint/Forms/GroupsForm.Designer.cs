using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint
{
    partial class GroupsForm
    {
        private IContainer components = null;
        private MoonList groupBox;
        private ModernButton btnSave;
        private FluentTextBox txtGroup;
        private ModernButton btnAddItem;
        private Card panel1;
        private Card panelCreate;
        private ModernButton btnSort;
        private ModernButton btnRemove;
        private FluentLabel lblGroupDescription;
        private FluentLabel lblGroupCount;
        private FluentLabel lblCreateTitle;
        private FluentLabel lblCreateHint;
        private DropHintLabel lblNoGroups;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            groupBox = new MoonList();
            btnSave = new ModernButton();
            txtGroup = new FluentTextBox();
            btnAddItem = new ModernButton();
            panel1 = new Card();
            panelCreate = new Card();
            btnSort = new ModernButton();
            btnRemove = new ModernButton();
            lblGroupDescription = new FluentLabel();
            lblGroupCount = new FluentLabel();
            lblCreateTitle = new FluentLabel();
            lblCreateHint = new FluentLabel();
            lblNoGroups = new DropHintLabel();

            SuspendLayout();
            panel1.SuspendLayout();
            panelCreate.SuspendLayout();

            panel1.Name = "panel1";
            panel1.Dock = DockStyle.Fill;
            panel1.Margin = new Padding(0, 0, 0, Fluent.Metrics.SectionSpacing);
            panel1.Padding = new Padding(10);
            panel1.Radius = Fluent.Metrics.CardRadius;
            // Match the Applications list host: buffer the surface and keep the list's
            // background/empty state inside the same dedicated paint surface.
            BufferedPanel listHost = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Fluent.Surface
            };
            listHost.Controls.Add(groupBox);
            listHost.Controls.Add(lblNoGroups);
            panel1.Controls.Add(listHost);

            groupBox.Name = "groupBox";
            groupBox.Dock = DockStyle.Fill;
            groupBox.Margin = new Padding(0);
            groupBox.LogicalItemHeight = Fluent.Metrics.ListItemHeight;
            groupBox.AccessibleName = "Application groups";
            // The Applications list disables per-row hover invalidation to avoid
            // repaint churn while moving the pointer across owner-drawn rows.
            groupBox.UseHoverHighlight = false;
            groupBox.SelectedIndexChanged += groupBox_SelectedIndexChanged;

            lblNoGroups.Name = "lblNoGroups";
            lblNoGroups.Dock = DockStyle.Fill;
            lblNoGroups.HintText = "No groups yet";
            lblNoGroups.Text = "No groups yet";
            lblNoGroups.Subtitle = "Create a group below to organize your applications.";
            lblNoGroups.Visible = false;
            lblNoGroups.Enabled = false;
            lblNoGroups.Tag = "secondary";

            lblGroupDescription.Name = "lblGroupDescription";
            lblGroupDescription.Text = "Organize applications into groups.";
            lblGroupDescription.AutoSize = true;
            lblGroupDescription.Dock = DockStyle.None;
            lblGroupDescription.Anchor = AnchorStyles.Left;
            lblGroupDescription.TextAlign = ContentAlignment.MiddleLeft;
            lblGroupDescription.Tag = "secondary";
            lblGroupDescription.Font = Fluent.Ui(9F);
            lblGroupDescription.Margin = Padding.Empty;

            lblGroupCount.Name = "lblGroupCount";
            lblGroupCount.Text = "0 groups";
            lblGroupCount.Dock = DockStyle.None;
            lblGroupCount.AutoSize = true;
            lblGroupCount.Anchor = AnchorStyles.Right;
            lblGroupCount.TextAlign = ContentAlignment.MiddleRight;
            lblGroupCount.Tag = "secondary";
            lblGroupCount.Font = Fluent.Ui(9F);
            lblGroupCount.Margin = new Padding(0);

            panelCreate.Name = "panelCreate";
            panelCreate.Dock = DockStyle.Fill;
            panelCreate.Margin = new Padding(0, 0, 0, Fluent.Metrics.SectionSpacing);
            panelCreate.Padding = new Padding(20, 14, 20, 14);
            panelCreate.Radius = Fluent.Metrics.CardRadius;

            txtGroup.Name = "txtGroup";
            txtGroup.AccessibleName = "New group name";
            txtGroup.Font = Fluent.Ui(9.5F);
            txtGroup.MaxLength = 64;
            txtGroup.Margin = new Padding(0);

            lblCreateTitle.Name = "lblCreateTitle";
            lblCreateTitle.Text = "Create a group";
            lblCreateTitle.AutoSize = true;
            lblCreateTitle.Font = Fluent.UiSemibold(9.5F);
            lblCreateTitle.Margin = new Padding(0);

            lblCreateHint.Name = "lblCreateHint";
            lblCreateHint.Text = "Up to 64 characters";
            lblCreateHint.AutoSize = true;
            lblCreateHint.TextAlign = ContentAlignment.MiddleRight;
            lblCreateHint.Dock = DockStyle.None;
            lblCreateHint.Anchor = AnchorStyles.Right;
            lblCreateHint.Tag = "secondary";
            lblCreateHint.Font = Fluent.Ui(8.5F);
            lblCreateHint.Margin = new Padding(0);

            btnAddItem.Name = "btnAddItem";
            btnAddItem.Text = "Create group";
            btnAddItem.Glyph = Fluent.Glyphs.Add;
            btnAddItem.Variant = ButtonVariant.Primary;
            btnAddItem.Radius = 8;
            btnAddItem.Size = new Size(152, Fluent.Metrics.ButtonHeight);
            btnAddItem.Anchor = AnchorStyles.None;
            btnAddItem.Margin = new Padding(0);
            btnAddItem.Click += btnAddItem_Click;

            InputBox groupInput = new InputBox
            {
                Dock = DockStyle.Fill,
                Height = Fluent.Metrics.FieldHeight,
                Margin = new Padding(0, 0, 12, 0),
                AccessibleName = "New group name"
            };
            groupInput.SetLeading(new IconLabel
            {
                Glyph = Fluent.Glyphs.Tag,
                Fallback = "#",
                IconSize = 12F,
                Size = new Size(24, 24),
                ForeColor = Fluent.TextSecondary
            });
            groupInput.SetEditor(txtGroup);

            TableLayoutPanel createLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            createLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
            createLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            createLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            createLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.FieldHeight));
            createLayout.Controls.Add(lblCreateTitle, 0, 0);
            createLayout.Controls.Add(lblCreateHint, 1, 0);
            createLayout.Controls.Add(groupInput, 0, 2);
            createLayout.Controls.Add(btnAddItem, 1, 2);
            panelCreate.Controls.Add(createLayout);

            btnSort.Name = "btnSort";
            btnSort.Text = "Sort A–Z";
            btnSort.Glyph = Fluent.Glyphs.Sort;
            btnSort.Variant = ButtonVariant.Subtle;
            btnSort.Size = new Size(128, Fluent.Metrics.ButtonHeight);
            btnSort.Margin = new Padding(0, 0, 8, 0);
            btnSort.Click += btnSort_Click;

            btnRemove.Name = "btnRemove";
            btnRemove.Text = "Remove";
            btnRemove.Glyph = Fluent.Glyphs.Delete;
            btnRemove.Variant = ButtonVariant.Danger;
            btnRemove.Size = new Size(120, Fluent.Metrics.ButtonHeight);
            btnRemove.Margin = new Padding(0);
            btnRemove.Enabled = false;
            btnRemove.Click += btnRemove_Click;

            btnSave.Name = "btnSave";
            btnSave.Text = "Done";
            btnSave.Variant = ButtonVariant.Secondary;
            btnSave.Size = new Size(100, Fluent.Metrics.ButtonHeight);
            btnSave.Anchor = AnchorStyles.None;
            btnSave.Margin = new Padding(0);
            btnSave.DialogResult = DialogResult.OK;
            btnSave.Click += btnSave_Click;

            FlowLayoutPanel listActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            listActions.Controls.Add(btnSort);
            listActions.Controls.Add(btnRemove);

            TableLayoutPanel footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
            footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            footer.Controls.Add(listActions, 0, 0);
            footer.Controls.Add(btnSave, 1, 0);

            TableLayoutPanel header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            TableLayoutPanel titleBlock = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            titleBlock.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            titleBlock.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            FluentLabel title = new FluentLabel
            {
                Text = "Manage groups",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Fluent.Display(17F),
                Margin = Padding.Empty
            };
            titleBlock.Controls.Add(title, 0, 0);
            titleBlock.Controls.Add(lblGroupDescription, 0, 1);
            header.Controls.Add(titleBlock, 0, 0);
            header.Controls.Add(lblGroupCount, 1, 0);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(Fluent.Metrics.WindowPadding),
                ColumnCount = 1,
                RowCount = 4,
                Margin = new Padding(0)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 124F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(panel1, 0, 1);
            layout.Controls.Add(panelCreate, 0, 2);
            layout.Controls.Add(footer, 0, 3);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Options.BackgroundColor;
            ClientSize = new Size(680, 700);
            MinimumSize = new Size(580, 560);
            Font = Fluent.Ui(9.5F);
            ForeColor = Fluent.Text;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = false;
            SizeGripStyle = SizeGripStyle.Show;
            Name = "GroupsForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Manage groups";
            Controls.Add(layout);
            AcceptButton = btnAddItem;
            CancelButton = btnSave;
            Shown += GroupsForm_Shown;

            panelCreate.ResumeLayout(false);
            panel1.ResumeLayout(false);
            ResumeLayout(false);
        }
    }
}
