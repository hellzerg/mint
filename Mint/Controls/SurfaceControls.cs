using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    public sealed class Card : Panel {
        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            BackColor = Fluent.Surface;
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            base.OnParentBackColorChanged(e);
            Invalidate();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Invalidate();
        }

        public int Radius { get; set; } = Fluent.Metrics.CardRadius;

        public Color BorderColor { get; set; } = Fluent.Border;

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 1 || Height <= 1) return;

            Graphics g = e.Graphics;
            using (SolidBrush background = new SolidBrush(Fluent.EffectiveBackColor(Parent)))
                g.FillRectangle(background, e.ClipRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float radius = Radius;
            float borderWidth = Math.Max(1f, 1f);
            float borderInset = borderWidth / 2f + 0.5f;
            RectangleF fillBounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            RectangleF borderBounds = new RectangleF(borderInset, borderInset,
                Width - borderInset * 2f, Height - borderInset * 2f);

            using (GraphicsPath fillPath = Fluent.RoundedRect(fillBounds, radius))
            using (SolidBrush b = new SolidBrush(BackColor))
                g.FillPath(b, fillPath);

            if (borderBounds.Width > 1f && borderBounds.Height > 1f)
            {
                using (GraphicsPath borderPath = Fluent.RoundedRect(borderBounds, Math.Max(1f, radius - borderWidth / 2f)))
                using (Pen p = new Pen(BorderColor, borderWidth))
                {
                    p.LineJoin = LineJoin.Round;
                    g.DrawPath(p, borderPath);
                }
            }
        }
    }

    [DesignerCategory("Code")]
    public sealed class FooterPanel : Panel {
        public FooterPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            BackColor = Fluent.Surface;
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (SolidBrush background = new SolidBrush(BackColor))
                e.Graphics.FillRectangle(background, e.ClipRectangle);

            float lineWidth = Math.Max(1f, 1f);
            float halfWidth = lineWidth / 2f;
            using (Pen p = new Pen(Fluent.Border, lineWidth))
            {
                p.StartCap = LineCap.Flat;
                p.EndCap = LineCap.Flat;
                e.Graphics.DrawLine(p, halfWidth + 0.5f, halfWidth + 0.5f,
                    Math.Max(halfWidth + 0.5f, Width - halfWidth - 0.5f), halfWidth + 0.5f);
            }
        }
    }

    [DesignerCategory("Code")]
    public sealed class FluentGrid : DataGridView {
        int _hoverRow = -1;

        public FluentGrid()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public void ApplyColors(Font cellFont, Font headerFont)
        {
            BackgroundColor = Fluent.Surface;
            GridColor = Fluent.Border;
            DefaultCellStyle = new DataGridViewCellStyle(DefaultCellStyle)
            {
                BackColor = Fluent.Surface,
                ForeColor = Fluent.Text,
                SelectionBackColor = Fluent.SelectionColor,
                SelectionForeColor = Fluent.Text,
                Font = cellFont ?? DefaultCellStyle.Font
            };
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle(ColumnHeadersDefaultCellStyle)
            {
                BackColor = Fluent.Surface,
                ForeColor = Fluent.TextSecondary,
                SelectionBackColor = Fluent.Surface,
                SelectionForeColor = Fluent.TextSecondary,
                Font = headerFont ?? ColumnHeadersDefaultCellStyle.Font
            };
            RowsDefaultCellStyle = new DataGridViewCellStyle();
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle();
            Invalidate();
        }

        void SetHoverRow(int index)
        {
            if (index == _hoverRow) return;
            int old = _hoverRow;
            _hoverRow = index;
            if (old >= 0 && old < Rows.Count) InvalidateRow(old);
            if (index >= 0 && index < Rows.Count) InvalidateRow(index);
        }

        protected override void OnCellMouseEnter(DataGridViewCellEventArgs e)
        {
            base.OnCellMouseEnter(e);
            SetHoverRow(e.RowIndex);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHoverRow(-1);
        }

        protected override void OnRowsRemoved(DataGridViewRowsRemovedEventArgs e)
        {
            _hoverRow = -1;
            base.OnRowsRemoved(e);
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            base.OnParentBackColorChanged(e);
            Invalidate();
        }

        protected override void OnRowPrePaint(DataGridViewRowPrePaintEventArgs e)
        {
            base.OnRowPrePaint(e);
            if (e.Handled) return;

            Rectangle row = new Rectangle(0, e.RowBounds.Y, ClientSize.Width, e.RowBounds.Height);
            using (SolidBrush brush = new SolidBrush(Fluent.Surface))
                e.Graphics.FillRectangle(brush, row);

            bool selected = (e.State & DataGridViewElementStates.Selected) != 0;
            bool hovered = e.RowIndex == _hoverRow;
            if (selected || hovered)
            {
                int inset = 4;
                RectangleF bounds = new RectangleF(row.X + inset, row.Y + 2, row.Width - inset * 2 - 1, row.Height - 5);
                Color fill = selected
                    ? Fluent.SelectionColor
                    : Fluent.ControlHover;
                SmoothingMode old = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Fluent.RoundedRect(bounds, 5))
                using (SolidBrush brush = new SolidBrush(fill))
                    e.Graphics.FillPath(brush, path);
                e.Graphics.SmoothingMode = old;
            }

            e.PaintParts &= ~(DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground |
                              DataGridViewPaintParts.Focus);
        }

        protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
        {
            base.OnCellPainting(e);
            if (e.Handled || (e.PaintParts & DataGridViewPaintParts.ContentForeground) == 0) return;

            string text = Convert.ToString(e.FormattedValue);
            e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
            e.Handled = true;
            if (string.IsNullOrEmpty(text)) return;

            DataGridViewCellStyle style = e.CellStyle;
            bool selected = e.RowIndex >= 0 && (e.State & DataGridViewElementStates.Selected) != 0;
            Color color = selected ? style.SelectionForeColor : style.ForeColor;
            Rectangle bounds = e.CellBounds;
            bounds = new Rectangle(bounds.X + style.Padding.Left, bounds.Y + style.Padding.Top,
                bounds.Width - style.Padding.Horizontal - 1, bounds.Height - style.Padding.Vertical - 1);

            TextFormatFlags flags = Fluent.AlignmentFlags(style.Alignment) | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            flags |= style.WrapMode == DataGridViewTriState.True ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine;
            Fluent.DrawText(e.Graphics, text, style.Font, bounds, color, flags);
        }
    }
}
