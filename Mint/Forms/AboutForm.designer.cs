using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint
{
    partial class AboutForm
    {
        private IContainer components = null;
        private ModernButton button7;
        private PictureBox pictureBox1;
        private ModernButton l2;
        private FluentLabel l1;
        private FluentLabel lblDescription;
        private FluentLabel lblVersion;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new Container();
            button7 = new ModernButton();
            pictureBox1 = new PictureBox();
            l2 = new ModernButton();
            l1 = new FluentLabel();
            lblDescription = new FluentLabel();
            lblVersion = new FluentLabel();

            SuspendLayout();
            ((ISupportInitialize)pictureBox1).BeginInit();

            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(42, 42);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Anchor = AnchorStyles.None;
            pictureBox1.BackColor = Color.Transparent;
            pictureBox1.Margin = Padding.Empty;
            pictureBox1.TabStop = false;
            pictureBox1.AccessibleName = "Mint logo";

            l1.Name = "l1";
            l1.Text = "Mint";
            l1.AutoSize = true;
            l1.Dock = DockStyle.None;
            l1.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            l1.Font = Fluent.Display(20F);
            l1.ForeColor = Fluent.AccentText;
            l1.Tag = Options.ThemeFlag;
            l1.TextAlign = ContentAlignment.MiddleLeft;
            l1.UseMnemonic = false;
            l1.Padding = Padding.Empty;
            l1.Margin = Padding.Empty;

            lblVersion.Name = "lblVersion";
            lblVersion.Text = "Version 1.8";
            lblVersion.AutoSize = true;
            lblVersion.Dock = DockStyle.None;
            lblVersion.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            lblVersion.Tag = "secondary";
            lblVersion.Font = Fluent.Ui(8.5F);
            lblVersion.TextAlign = ContentAlignment.MiddleLeft;
            lblVersion.UseMnemonic = false;
            lblVersion.Padding = Padding.Empty;
            lblVersion.Margin = new Padding(8, Math.Max(0, GetBaselineOffset96(l1.Font) - GetBaselineOffset96(lblVersion.Font)), 0, 0);

            lblDescription.Name = "lblDescription";
            lblDescription.Text = "A lightweight launcher for your desktop applications.";
            lblDescription.AutoSize = false;
            lblDescription.Dock = DockStyle.Fill;
            lblDescription.Tag = "secondary";
            lblDescription.Font = Fluent.Ui(10F);
            lblDescription.TextAlign = ContentAlignment.MiddleLeft;
            lblDescription.UseMnemonic = false;
            lblDescription.Padding = Padding.Empty;
            lblDescription.Margin = new Padding(0, 4, 0, 0);

            l2.Name = "l2";
            l2.Text = "View project on GitHub";
            l2.Glyph = Fluent.Glyphs.Link;
            l2.Variant = ButtonVariant.Secondary;
            l2.Margin = Padding.Empty;
            l2.Click += l2_Click;
            l2.AccessibleName = "View Mint on GitHub";
            l2.TabIndex = 0;

            button7.Name = "button7";
            button7.Text = "Close";
            button7.Variant = ButtonVariant.Primary;
            button7.Margin = Padding.Empty;
            button7.DialogResult = DialogResult.Cancel;
            button7.Click += button7_Click;
            button7.AccessibleName = "Close About Mint";
            button7.TabIndex = 1;

            BufferedTableLayoutPanel identity = new BufferedTableLayoutPanel
            {
                Name = "identity",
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
            identity.Controls.Add(l1, 0, 0);
            identity.Controls.Add(lblVersion, 1, 0);

            BufferedTableLayoutPanel details = new BufferedTableLayoutPanel
            {
                Name = "details",
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            details.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            details.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            details.Controls.Add(identity, 0, 1);
            details.Controls.Add(lblDescription, 0, 2);

            BufferedTableLayoutPanel content = new BufferedTableLayoutPanel
            {
                Name = "content",
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 74F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            content.Controls.Add(pictureBox1, 0, 0);
            content.Controls.Add(details, 1, 0);

            BufferedTableLayoutPanel actions = new BufferedTableLayoutPanel
            {
                Name = "actions",
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Fluent.Surface
            };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            l2.Dock = DockStyle.Fill;
            l2.Margin = new Padding(0, 0, 6, 0);
            button7.Dock = DockStyle.Fill;
            button7.Margin = new Padding(6, 0, 0, 0);
            actions.Controls.Add(l2, 0, 0);
            actions.Controls.Add(button7, 1, 0);

            BufferedTableLayoutPanel cardLayout = new BufferedTableLayoutPanel
            {
                Name = "cardLayout",
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            cardLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cardLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, Fluent.Metrics.ButtonHeight + 10F));
            cardLayout.Controls.Add(content, 0, 0);
            cardLayout.Controls.Add(actions, 0, 1);

            Card contentCard = new Card
            {
                Name = "contentCard",
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                Margin = Padding.Empty,
                Radius = Fluent.Metrics.CardRadius,
                BackColor = Fluent.Surface
            };
            contentCard.Controls.Add(cardLayout);

            BufferedTableLayoutPanel layout = new BufferedTableLayoutPanel
            {
                Name = "layout",
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                ColumnCount = 1,
                RowCount = 1,
                Margin = Padding.Empty,
                BackColor = Fluent.Background
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.Controls.Add(contentCard, 0, 0);

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Fluent.Background;
            ClientSize = new Size(520, 248);
            Font = Fluent.Ui(9.5F);
            ForeColor = Fluent.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AboutForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "About Mint";
            Controls.Add(layout);
            AcceptButton = button7;
            CancelButton = button7;

            ((ISupportInitialize)pictureBox1).EndInit();
            ResumeLayout(false);
        }

        private static int GetBaselineOffset96(Font font)
        {
            FontFamily family = font.FontFamily;
            int emHeight = family.GetEmHeight(font.Style);
            if (emHeight <= 0) return 0;

            int ascent = family.GetCellAscent(font.Style);
            return (int)System.Math.Round(font.SizeInPoints * (96d / 72d) * ascent / emHeight,
                System.MidpointRounding.AwayFromZero);
        }
    }
}
