using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {
    internal interface IMoonListItem {
        bool IsAvailable { get; }
    }

    internal interface IMoonListRow {
        string Title { get; }
        string Subtitle { get; }
        string Glyph { get; }
        string IconCacheKey { get; }
    }

    // Optional metadata for rows that need a compact secondary classification.
    // Keeping this separate avoids changing the existing row contract used by GroupsForm.
    internal interface IMoonListGroupedRow : IMoonListRow {
        // Precomputed display text. Rendering must not normalize or measure group paths.
        string GroupBadgeLabel { get; }
    }

    internal interface IMoonListFavoriteRow {
        bool IsFavorite { get; }
    }

    [System.ComponentModel.DesignerCategory("Code")]
    public class MoonList : ListBox {
        private int _hoverIndex = -1;
        private int _logicalItemHeight = Fluent.Metrics.ListItemHeight;
        private bool _useHoverHighlight = true;
        private bool _useFocusHighlight = true;
        private int _lastClientWidth = -1;
        private int _dropIndicatorIndex = -1;
        private const int WmEraseBkgnd = 0x0014;
        private bool _showRowBorders;
        private readonly Dictionary<string, int> _groupBadgeWidthCache =
            new Dictionary<string, int>(StringComparer.Ordinal);
        internal bool CaptureEnterKey { get; set; }
        internal bool CaptureEscapeKey { get; set; }

        // Optional insertion marker used by lists with in-place reordering. -1 hides it.
        internal int DropIndicatorIndex
        {
            get { return _dropIndicatorIndex; }
            set
            {
                int next = value < 0 ? -1 : Math.Min(value, Items.Count);
                if (_dropIndicatorIndex == next) return;

                int previous = _dropIndicatorIndex;
                _dropIndicatorIndex = next;
                InvalidateDropBoundary(previous);
                InvalidateDropBoundary(next);
            }
        }

        [System.ComponentModel.DefaultValue(false)]
        public bool ShowRowBorders
        {
            get { return _showRowBorders; }
            set
            {
                if (_showRowBorders == value) return;
                _showRowBorders = value;
                Invalidate();
            }
        }

        [System.ComponentModel.DefaultValue(true)]
        public bool UseFocusHighlight
        {
            get { return _useFocusHighlight; }
            set
            {
                if (_useFocusHighlight == value) return;
                _useFocusHighlight = value;
                Invalidate();
            }
        }

        [System.ComponentModel.DefaultValue(true)]
        public bool UseHoverHighlight
        {
            get { return _useHoverHighlight; }
            set
            {
                if (_useHoverHighlight == value) return;
                _useHoverHighlight = value;
                _hoverIndex = -1;
                Invalidate();
            }
        }

        [System.ComponentModel.DefaultValue(60)]
        public int LogicalItemHeight
        {
            get { return _logicalItemHeight; }
            set
            {
                int next = Math.Max(28, Math.Min(96, value));
                if (_logicalItemHeight == next) return;
                _logicalItemHeight = next;
                UpdateItemHeight();
                Invalidate();
            }
        }

        public MoonList()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            UseTabStops = false;
            BackColor = Fluent.Menu;
            ForeColor = Fluent.Text;
            Font = Fluent.Ui(9.5f);
            UpdateItemHeight();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if ((CaptureEnterKey && key == Keys.Enter) || (CaptureEscapeKey && key == Keys.Escape))
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmEraseBkgnd && DrawMode == DrawMode.OwnerDrawFixed &&
                ClientSize.Width > 0 && ClientSize.Height > 0 && m.WParam != IntPtr.Zero)
            {
                // The native ListBox scrolls by blitting existing pixels and then asks the
                // parent window to erase newly exposed areas. The total item count cannot be
                // used to decide whether the viewport is populated: at the bottom of a long
                // list, that calculation incorrectly skips the exposed strip and leaves stale
                // pixels from the previous last row. Always clear the invalid HDC region;
                // the HDC update clip limits this to dirty pixels and WM_DRAWITEM repaints rows.
                using (Graphics graphics = Graphics.FromHdc(m.WParam))
                using (SolidBrush brush = new SolidBrush(BackColor))
                {
                    graphics.FillRectangle(brush, ClientRectangle);
                }

                m.Result = (IntPtr)1;
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateItemHeight();
            _lastClientWidth = ClientSize.Width;
            _groupBadgeWidthCache.Clear();
            PrepareGroupBadgeMetrics();
            Invalidate(ClientRectangle, false);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);

            // The native ListBox may invalidate only newly exposed pixels after WM_SIZE.
            // Our right-aligned badges and ellipsized paths depend on the complete row width,
            // so repaint every visible row when that width changes. Invalidate (do not Refresh)
            // lets Windows coalesce repeated size messages during an interactive resize.
            int clientWidth = ClientSize.Width;
            if (clientWidth == _lastClientWidth) return;

            _lastClientWidth = clientWidth;
            _hoverIndex = -1;
            if (IsHandleCreated && clientWidth > 0 && ClientSize.Height > 0)
                Invalidate(ClientRectangle, false);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateItemHeight();
            _groupBadgeWidthCache.Clear();
            PrepareGroupBadgeMetrics();
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateItemHeight();
            _groupBadgeWidthCache.Clear();
            PrepareGroupBadgeMetrics();
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            base.OnParentBackColorChanged(e);
            Invalidate();
        }

        private int ScaleLogical(int value)
        {
            int dpi = DeviceDpi > 0 ? DeviceDpi : 96;
            return Math.Max(1, (int)Math.Round(value * dpi / 96d, MidpointRounding.AwayFromZero));
        }

        private void UpdateItemHeight()
        {
            int minimum = ScaleLogical(_logicalItemHeight);
            ItemHeight = Math.Max(minimum, Font.Height + ScaleLogical(10));
        }

        // Measures each distinct group label once and retains the result across list refreshes.
        // Widths are rebuilt only when the font, DPI or native handle changes; interactive
        // resizing never measures text or changes badge geometry.
        internal void PrepareGroupBadgeMetrics()
        {
            if (!IsHandleCreated || Items.Count == 0) return;

            // Bound cache growth if users create and remove many unique group names.
            if (_groupBadgeWidthCache.Count > 2048)
                _groupBadgeWidthCache.Clear();

            Font badgeFont = Fluent.Ui(7.0F);
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            // Tight content fit: four logical pixels on each side, without a decorative
            // marker consuming additional horizontal space.
            int horizontalPadding = ScaleLogical(8);
            int minimumWidth = ScaleLogical(32);
            int maximumWidth = ScaleLogical(96);

            using (Graphics graphics = CreateGraphics())
            {
                foreach (object item in Items)
                {
                    IMoonListGroupedRow groupedRow = item as IMoonListGroupedRow;
                    string label = groupedRow == null ? null : groupedRow.GroupBadgeLabel;
                    if (string.IsNullOrWhiteSpace(label) || _groupBadgeWidthCache.ContainsKey(label))
                        continue;

                    int measuredWidth = TextRenderer.MeasureText(
                        graphics, label, badgeFont, Size.Empty, flags).Width;
                    int badgeWidth = measuredWidth + horizontalPadding;
                    _groupBadgeWidthCache.Add(label, Math.Max(minimumWidth, Math.Min(maximumWidth, badgeWidth)));
                }
            }
        }

        private int GetGroupBadgeWidth(string label)
        {
            int width;
            return !string.IsNullOrEmpty(label) && _groupBadgeWidthCache.TryGetValue(label, out width)
                ? width
                : ScaleLogical(48);
        }

        private bool IsItemPoint(Point point)
        {
            if (!ClientRectangle.Contains(point) || Items.Count == 0)
                return false;

            int index = IndexFromPoint(point);
            if (index < 0 || index >= Items.Count)
                return false;

            Rectangle itemBounds = GetItemRectangle(index);
            return !itemBounds.IsEmpty && itemBounds.Contains(point);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            // Some native ListBox hit tests map the unused strip below a partially visible
            // final row back to the last item. Clear that false selection before raising the
            // managed event, so the app cannot act on a row that is not actually on screen.
            if (ClientRectangle.Contains(e.Location) && !IsItemPoint(e.Location))
                ClearSelected();

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!UseHoverHighlight) return;
            int index = IndexFromPoint(e.Location);
            if (index == _hoverIndex) return;

            int previous = _hoverIndex;
            _hoverIndex = index;
            InvalidateItem(previous);
            InvalidateItem(_hoverIndex);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (!UseHoverHighlight)
            {
                base.OnMouseLeave(e);
                return;
            }

            int previous = _hoverIndex;
            _hoverIndex = -1;
            InvalidateItem(previous);
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!UseHoverHighlight) return;
            int current = ClientRectangle.Contains(PointToClient(Cursor.Position))
                ? IndexFromPoint(PointToClient(Cursor.Position))
                : -1;
            if (current == _hoverIndex) return;

            int previous = _hoverIndex;
            _hoverIndex = current;
            InvalidateItem(previous);
            InvalidateItem(_hoverIndex);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _hoverIndex = -1;
            base.OnHandleDestroyed(e);
        }

        private void InvalidateItem(int index)
        {
            if (index < 0 || index >= Items.Count || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            // Hover changes during scrolling can refer to an item that has just left the
            // viewport. Keep dirty regions bounded to visible pixels to avoid redundant work.
            Rectangle bounds = Rectangle.Intersect(GetItemRectangle(index), ClientRectangle);
            if (!bounds.IsEmpty)
                Invalidate(bounds, false);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count || e.Bounds.Width <= 0 || e.Bounds.Height <= 0)
                return;

            GraphicsState state = e.Graphics.Save();
            try
            {
                // Owner-drawn ListBox controls can receive partial invalidations while the
                // pointer moves. Clip every operation to the row and restore all GDI state.
                // Keep the OS-provided update region. Replacing it with the row bounds lets
                // a partial WM_PAINT draw into pixels that Windows did not invalidate.
                e.Graphics.SetClip(e.Bounds, CombineMode.Intersect);
                e.Graphics.PixelOffsetMode = PixelOffsetMode.Default;

                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                bool hovered = UseHoverHighlight && e.Index == _hoverIndex && !selected && Enabled;
                Color background = selected ? Fluent.SelectionColor : hovered ? Fluent.ControlHover : BackColor;
                Color foreground = Enabled ? Fluent.Text : Fluent.TextDisabled;

                IMoonListItem availability = Items[e.Index] as IMoonListItem;
                if (availability != null && !availability.IsAvailable)
                    foreground = Fluent.TextDisabled;

                IMoonListRow row = Items[e.Index] as IMoonListRow;
                using (SolidBrush clear = new SolidBrush(BackColor))
                    e.Graphics.FillRectangle(clear, e.Bounds);

                Rectangle rowBounds = Rectangle.Inflate(e.Bounds, -ScaleLogical(6), -ScaleLogical(2));
                if (rowBounds.Width > 0 && rowBounds.Height > 0 && (selected || hovered))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath path = Fluent.RoundedRect(rowBounds, 6))
                    using (SolidBrush brush = new SolidBrush(background))
                        e.Graphics.FillPath(brush, path);

                    if (selected)
                    {
                        int indicatorWidth = ScaleLogical(2);
                        int indicatorHeight = Math.Max(ScaleLogical(1), rowBounds.Height - ScaleLogical(12));
                        using (SolidBrush accent = new SolidBrush(Fluent.Accent))
                        using (GraphicsPath indicator = Fluent.RoundedRect(
                            new Rectangle(rowBounds.Left, rowBounds.Top + (rowBounds.Height - indicatorHeight) / 2,
                                indicatorWidth, indicatorHeight), indicatorWidth))
                            e.Graphics.FillPath(accent, indicator);
                    }

                    if (UseFocusHighlight && (e.State & DrawItemState.Focus) == DrawItemState.Focus && Focused && ShowFocusCues)
                    {
                        using (GraphicsPath path = Fluent.RoundedRect(RectangleF.Inflate(rowBounds, -1, -1), 5))
                        using (Pen pen = new Pen(Fluent.Blend(Fluent.Border, Fluent.Accent, 0.55f)))
                            e.Graphics.DrawPath(pen, path);
                    }
                }

                if (row != null)
                {
                    DrawDetailRow(e, row, foreground, background, selected);
                }
                else
                {
                    string text = Items[e.Index] == null ? string.Empty : Items[e.Index].ToString();
                    Rectangle textBounds = Rectangle.Inflate(e.Bounds, -ScaleLogical(16), 0);
                    TextRenderer.DrawText(e.Graphics, text, Font, textBounds, foreground,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }

                if (ShowRowBorders && e.Bounds.Width > ScaleLogical(24))
                {
                    int inset = ScaleLogical(12);
                    int left = e.Bounds.Left + inset;
                    int right = e.Bounds.Right - inset;
                    if (right > left)
                    {
                        using (Pen border = new Pen(Fluent.Blend(BackColor, Fluent.Border, 0.72f)))
                            e.Graphics.DrawLine(border, left, e.Bounds.Bottom - 1, right, e.Bounds.Bottom - 1);
                    }
                }

                DrawDropIndicator(e);
            }
            finally
            {
                e.Graphics.Restore(state);
            }
        }

        private void InvalidateDropBoundary(int index)
        {
            if (index < 0 || Items.Count == 0) return;
            if (index >= Items.Count)
                InvalidateItem(Items.Count - 1);
            else
                InvalidateItem(index);
            InvalidateItem(index - 1);
        }

        private void DrawDropIndicator(DrawItemEventArgs e)
        {
            if (_dropIndicatorIndex < 0) return;

            int y;
            if (_dropIndicatorIndex == e.Index)
                y = e.Bounds.Top + ScaleLogical(1);
            else if (_dropIndicatorIndex == Items.Count && e.Index == Items.Count - 1)
                y = e.Bounds.Bottom - ScaleLogical(2);
            else
                return;

            int inset = ScaleLogical(16);
            int left = e.Bounds.Left + inset;
            int right = e.Bounds.Right - inset;
            if (right <= left) return;

            GraphicsState state = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Fluent.Accent, ScaleLogical(2)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    e.Graphics.DrawLine(pen, left, y, right, y);
                }
            }
            finally
            {
                e.Graphics.Restore(state);
            }
        }

        private const int GroupBadgeLogicalHeight = 18;
        private const int GroupBadgeLogicalGap = 8;

        private void DrawDetailRow(DrawItemEventArgs e, IMoonListRow row, Color foreground, Color background, bool selected)
        {
            int iconSize = Math.Min(ScaleLogical(26), Math.Max(1, e.Bounds.Height - ScaleLogical(12)));
            int iconLeft = e.Bounds.Left + ScaleLogical(14);
            Rectangle iconBounds = new Rectangle(iconLeft,
                e.Bounds.Top + (e.Bounds.Height - iconSize) / 2, iconSize, iconSize);

            bool hasApplicationIcon = !string.IsNullOrEmpty(row.IconCacheKey) &&
                AppIconCache.DrawCachedIconByKey(e.Graphics, row.IconCacheKey, iconBounds);

            if (!hasApplicationIcon)
            {
                GraphicsState iconState = e.Graphics.Save();
                try
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath path = Fluent.RoundedRect(iconBounds, ScaleLogical(6)))
                    using (SolidBrush brush = new SolidBrush(Fluent.Blend(background, Fluent.Accent,
                        selected ? 0.22f : 0.12f)))
                        e.Graphics.FillPath(brush, path);

                    string glyph = row.Glyph ?? string.Empty;
                    if (glyph.Length > 0 && Fluent.HasIcons)
                    {
                        TextRenderer.DrawText(e.Graphics, glyph, Fluent.IconFont(12F), iconBounds,
                            Fluent.AccentTextOn(Fluent.Blend(background, Fluent.Accent,
                                selected ? 0.22f : 0.12f)),
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    }
                }
                finally
                {
                    e.Graphics.Restore(iconState);
                }
            }

            int textLeft = iconBounds.Right + ScaleLogical(12);
            int textRight = e.Bounds.Right - ScaleLogical(14);
            int textWidth = Math.Max(0, textRight - textLeft);
            Rectangle titleBounds = new Rectangle(textLeft, e.Bounds.Top + ScaleLogical(5),
                textWidth, ScaleLogical(22));
            Rectangle subtitleBounds = new Rectangle(textLeft, e.Bounds.Top + ScaleLogical(30),
                textWidth, ScaleLogical(GroupBadgeLogicalHeight));
            IMoonListFavoriteRow favoriteRow = row as IMoonListFavoriteRow;
            bool isFavorite = favoriteRow != null && favoriteRow.IsFavorite;
            int favoriteGlyphSize = ScaleLogical(14);
            if (isFavorite && Fluent.HasIcons)
                titleBounds.Width = Math.Max(0, titleBounds.Width - favoriteGlyphSize - ScaleLogical(5));

            // Badge widths are measured once when the list is populated and cached by
            // label. This keeps short tags compact while keeping their geometry stable
            // throughout interactive resizing.
            IMoonListGroupedRow groupedRow = row as IMoonListGroupedRow;
            string groupBadgeLabel = groupedRow == null ? string.Empty : groupedRow.GroupBadgeLabel;
            int badgeWidth = GetGroupBadgeWidth(groupBadgeLabel);
            int badgeGap = ScaleLogical(GroupBadgeLogicalGap);
            // Keep a useful path area beside the badge. Below the threshold the badge is
            // omitted instead of overlapping the path when the list is temporarily narrow.
            int minimumPathWidth = ScaleLogical(72);
            bool showGroupBadge = !string.IsNullOrWhiteSpace(groupBadgeLabel) &&
                textWidth >= badgeWidth + badgeGap + minimumPathWidth;

            Rectangle pathBounds = subtitleBounds;
            Rectangle badgeBounds = Rectangle.Empty;
            if (showGroupBadge)
            {
                badgeBounds = new Rectangle(textRight - badgeWidth, subtitleBounds.Top,
                    badgeWidth, subtitleBounds.Height);
                pathBounds.Width = Math.Max(0, badgeBounds.Left - badgeGap - pathBounds.Left);
            }

            TextRenderer.DrawText(e.Graphics, row.Title ?? string.Empty, Fluent.UiSemibold(9.8F), titleBounds,
                foreground, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            if (isFavorite && Fluent.HasIcons)
            {
                Rectangle favoriteBounds = new Rectangle(
                    textRight - favoriteGlyphSize,
                    e.Bounds.Top + ScaleLogical(7),
                    favoriteGlyphSize,
                    favoriteGlyphSize);
                TextRenderer.DrawText(e.Graphics, Fluent.Glyphs.StarFill, Fluent.IconFont(10F), favoriteBounds,
                    Fluent.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            TextRenderer.DrawText(e.Graphics, row.Subtitle ?? string.Empty, Fluent.Ui(8.5F), pathBounds,
                Fluent.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                TextFormatFlags.NoPadding);

            if (showGroupBadge && badgeBounds.Width > 0 && badgeBounds.Height > 0)
            {
                Color badgeColor = Fluent.Blend(BackColor, Fluent.Accent, selected ? 0.24f : 0.14f);
                using (GraphicsPath badgePath = Fluent.RoundedRect(badgeBounds, 4))
                using (SolidBrush badgeBrush = new SolidBrush(badgeColor))
                {
                    GraphicsState badgeState = e.Graphics.Save();
                    try
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        e.Graphics.FillPath(badgeBrush, badgePath);
                    }
                    finally
                    {
                        e.Graphics.Restore(badgeState);
                    }
                }

                // Match the measured width: four logical pixels at both ends.
                int badgeTextPadding = ScaleLogical(4);
                Rectangle badgeTextBounds = Rectangle.FromLTRB(
                    badgeBounds.Left + badgeTextPadding, badgeBounds.Top,
                    badgeBounds.Right - badgeTextPadding, badgeBounds.Bottom);
                if (badgeTextBounds.Width > 0)
                {
                    TextRenderer.DrawText(e.Graphics, groupBadgeLabel, Fluent.Ui(7.0F), badgeTextBounds,
                        Fluent.AccentTextOn(badgeColor), TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                        TextFormatFlags.NoPadding);
                }
            }
        }

    }
}
