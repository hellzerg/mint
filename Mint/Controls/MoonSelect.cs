using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {
    // Owner-drawn selector with a lightweight popup. It deliberately avoids the
    // native ComboBox frame and arrow so its appearance is consistent at every DPI.
    [System.ComponentModel.DesignerCategory("Code")]
    public sealed class MoonSelect : Control {
        private readonly List<object> _items = new List<object>();
        private readonly ItemCollection _itemCollection;
        private int _selectedIndex = -1;
        private int _updateCount;
        private bool _selectionChangedDuringUpdate;
        private bool _itemsChangedDuringUpdate;
        private bool _hover;
        private bool _pressed;
        private PopupWindow _popup;
        private Bitmap _glyphBitmap;
        private string _glyphBitmapValue;
        private Color _glyphBitmapColor;
        private int _glyphBitmapSize;
        private Font _glyphBitmapFont;
        private bool _glyphBitmapUsesIcons;
        private string _placeholderText = "Select a group";
        private string _noneText = "No group";
        private string _glyph = Fluent.Glyphs.Tag;
        private string _fallbackGlyph = "#";

        public MoonSelect()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.Opaque, true);

            _itemCollection = new ItemCollection(this);
            AccessibleRole = AccessibleRole.ComboBox;
            TabStop = true;
            Cursor = Cursors.Hand;
            Font = Fluent.Ui(9.5f);
            BackColor = Fluent.Control;
            ForeColor = Fluent.Text;
            Size = new Size(180, 30);
            MinimumSize = new Size(0, 30);
        }

        public event EventHandler SelectedIndexChanged;

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public ItemCollection Items { get { return _itemCollection; } }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < -1 || value >= _items.Count)
                    throw new ArgumentOutOfRangeException(nameof(value));
                if (_selectedIndex == value) return;

                _selectedIndex = value;
                if (_updateCount > 0)
                {
                    _selectionChangedDuringUpdate = true;
                }
                else
                {
                    Invalidate();
                    RaiseSelectedIndexChanged();
                }
            }
        }

        public object SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : null; }
            set { SelectedIndex = _items.IndexOf(value); }
        }

        public string PlaceholderText
        {
            get { return _placeholderText; }
            set
            {
                value = value ?? string.Empty;
                if (string.Equals(_placeholderText, value, StringComparison.Ordinal)) return;
                _placeholderText = value;
                Invalidate();
            }
        }

        [System.ComponentModel.DefaultValue("\uE8EC")]
        public string Glyph
        {
            get { return _glyph; }
            set
            {
                value = value ?? string.Empty;
                if (string.Equals(_glyph, value, StringComparison.Ordinal)) return;
                _glyph = value;
                InvalidateGlyphBitmap();
                Invalidate();
            }
        }

        [System.ComponentModel.DefaultValue("#")]
        public string FallbackGlyph
        {
            get { return _fallbackGlyph; }
            set
            {
                value = value ?? string.Empty;
                if (string.Equals(_fallbackGlyph, value, StringComparison.Ordinal)) return;
                _fallbackGlyph = value;
                InvalidateGlyphBitmap();
                Invalidate();
            }
        }

        public string NoneText
        {
            get { return _noneText; }
            set
            {
                value = value ?? string.Empty;
                if (string.Equals(_noneText, value, StringComparison.Ordinal)) return;
                _noneText = value;
                if (_popup != null) _popup.RefreshItems();
                Invalidate();
            }
        }

        public void BeginUpdate()
        {
            _updateCount++;
        }

        public void EndUpdate()
        {
            if (_updateCount == 0) return;
            _updateCount--;
            if (_updateCount != 0) return;

            bool itemsChanged = _itemsChangedDuringUpdate;
            bool selectionChanged = _selectionChangedDuringUpdate;
            _itemsChangedDuringUpdate = false;
            _selectionChangedDuringUpdate = false;

            if (itemsChanged || selectionChanged)
                Invalidate();
            if (itemsChanged && _popup != null)
                _popup.RefreshItems();
            if (selectionChanged)
                RaiseSelectedIndexChanged();
        }

        private void ItemsChanged()
        {
            if (_updateCount > 0)
            {
                _itemsChangedDuringUpdate = true;
                return;
            }

            Invalidate();
            if (_popup != null)
                _popup.RefreshItems();
        }

        private void RaiseSelectedIndexChanged()
        {
            EventHandler handler = SelectedIndexChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                _pressed = true;
                Invalidate();
                ShowPopup();
                _pressed = false;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Up || key == Keys.Down || key == Keys.F4 || key == Keys.Enter || key == Keys.Space)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!Enabled)
            {
                base.OnKeyDown(e);
                return;
            }

            if (e.KeyCode == Keys.F4 || (e.Alt && e.KeyCode == Keys.Down) ||
                e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ShowPopup();
                return;
            }

            if (e.KeyCode == Keys.Down && _items.Count > 0)
            {
                SelectedIndex = Math.Min(_items.Count - 1, _selectedIndex + 1);
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Up && _items.Count > 0)
            {
                SelectedIndex = Math.Max(0, _selectedIndex - 1);
                e.Handled = true;
                return;
            }

            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (!Enabled) ClosePopup(false);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            InvalidateGlyphBitmap();
            if (_popup != null && !_popup.IsDisposed)
                _popup.List.Font = Font;
            Invalidate();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            InvalidateGlyphBitmap();
            Invalidate();
            ClosePopup(false);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            ClosePopup(false);
            base.OnHandleDestroyed(e);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            ClosePopup(false);
            Invalidate();
        }

        protected override void OnParentBackColorChanged(EventArgs e)
        {
            base.OnParentBackColorChanged(e);
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) ClosePopup(false);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 1 || Height <= 1) return;

            Graphics g = e.Graphics;
            Color surface = Fluent.EffectiveBackColor(Parent);
            using (SolidBrush background = new SolidBrush(surface))
                g.FillRectangle(background, e.ClipRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float radius = 8;
            float borderWidth = Math.Max(1f, 1f);
            float borderInset = borderWidth / 2f + 0.5f;
            RectangleF fillBounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            RectangleF borderBounds = new RectangleF(borderInset, borderInset,
                Width - borderInset * 2f, Height - borderInset * 2f);
            bool focused = Focused || _popup != null;
            Color fill = !Enabled
                ? Fluent.Blend(Fluent.Control, surface, 0.45f)
                : (_pressed ? Fluent.ControlPressed : (_hover ? Fluent.ControlHover : Fluent.Control));
            Color border = !Enabled ? Fluent.Border : focused
                ? Fluent.Blend(Fluent.Border, Fluent.Accent, 0.68f)
                : (_hover ? Fluent.BorderStrong : Fluent.Border);

            using (GraphicsPath fillPath = Fluent.RoundedRect(fillBounds, radius))
            using (SolidBrush brush = new SolidBrush(fill))
                g.FillPath(brush, fillPath);

            if (borderBounds.Width > 1f && borderBounds.Height > 1f)
            {
                using (GraphicsPath borderPath = Fluent.RoundedRect(borderBounds, Math.Max(1f, radius - borderWidth / 2f)))
                using (Pen pen = new Pen(border, borderWidth))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, borderPath);
                }
            }

            int iconLeft = ScaleLogical(12);
            int iconSize = ScaleLogical(16);
            Rectangle iconBounds = new Rectangle(iconLeft, (Height - iconSize) / 2, iconSize, iconSize);
            if (!string.IsNullOrEmpty(Glyph))
            {
                bool useIcons = Fluent.HasIcons;
                string glyph = useIcons ? Glyph : FallbackGlyph;
                Color glyphColor = Enabled ? Fluent.TextSecondary : Fluent.TextDisabled;
                EnsureGlyphBitmap(glyph, glyphColor, iconSize, useIcons);
                if (_glyphBitmap != null)
                    g.DrawImageUnscaled(_glyphBitmap, iconBounds.Location);
            }

            int arrowAreaWidth = ScaleLogical(34);
            int dividerX = Width - arrowAreaWidth;
            using (Pen divider = new Pen(Fluent.Blend(Fluent.Border, fill, 0.12f), Math.Max(1f, ScaleLogical(1))))
                g.DrawLine(divider, dividerX, ScaleLogical(9), dividerX, Height - ScaleLogical(9));

            int textLeft = iconBounds.Right + ScaleLogical(10);
            Rectangle textBounds = new Rectangle(textLeft, ScaleLogical(1),
                Math.Max(0, dividerX - textLeft - ScaleLogical(8)), Math.Max(0, Height - ScaleLogical(2)));
            object selected = SelectedItem;
            string text = selected == null ? PlaceholderText : selected.ToString();
            Color textColor = !Enabled ? Fluent.TextDisabled : selected == null ? Fluent.TextSecondary : Fluent.Text;
            TextRenderer.DrawText(g, text, Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            int centerX = Width - arrowAreaWidth / 2;
            int centerY = Height / 2;
            int arrow = ScaleLogical(4);
            using (Pen arrowPen = new Pen(Enabled ? Fluent.TextSecondary : Fluent.TextDisabled,
                Math.Max(1.2f, ScaleLogical(1))))
            {
                arrowPen.StartCap = LineCap.Round;
                arrowPen.EndCap = LineCap.Round;
                if (_popup == null)
                {
                    g.DrawLine(arrowPen, centerX - arrow, centerY - arrow / 2, centerX, centerY + arrow / 2);
                    g.DrawLine(arrowPen, centerX, centerY + arrow / 2, centerX + arrow, centerY - arrow / 2);
                }
                else
                {
                    g.DrawLine(arrowPen, centerX - arrow, centerY + arrow / 2, centerX, centerY - arrow / 2);
                    g.DrawLine(arrowPen, centerX, centerY - arrow / 2, centerX + arrow, centerY + arrow / 2);
                }
            }
        }

        private int ScaleLogical(int value)
        {
            int dpi = DeviceDpi > 0 ? DeviceDpi : 96;
            return Math.Max(1, (int)Math.Round(value * dpi / 96f));
        }

        private void EnsureGlyphBitmap(string glyph, Color color, int size, bool useIcons)
        {
            if (_glyphBitmap != null &&
                string.Equals(_glyphBitmapValue, glyph, StringComparison.Ordinal) &&
                _glyphBitmapColor.ToArgb() == color.ToArgb() &&
                _glyphBitmapSize == size &&
                _glyphBitmapUsesIcons == useIcons &&
                (useIcons || ReferenceEquals(_glyphBitmapFont, Font)))
                return;

            InvalidateGlyphBitmap();
            if (string.IsNullOrEmpty(glyph) || size <= 0)
                return;

            try
            {
                if (useIcons)
                {
                    // Use the same outline-based renderer as Mint's menu glyphs. The
                    // bitmap is cached so the icon is not rerasterized on every repaint.
                    _glyphBitmap = Fluent.GlyphImage(glyph, color, size);
                }
                else
                {
                    _glyphBitmap = new Bitmap(size, size);
                    using (Graphics graphics = Graphics.FromImage(_glyphBitmap))
                    {
                        TextRenderer.DrawText(graphics, glyph, Font,
                            new Rectangle(0, 0, size, size), color,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    }
                }

                _glyphBitmapValue = glyph;
                _glyphBitmapColor = color;
                _glyphBitmapSize = size;
                _glyphBitmapUsesIcons = useIcons;
                _glyphBitmapFont = useIcons ? null : Font;
            }
            catch
            {
                InvalidateGlyphBitmap();
            }
        }

        private void InvalidateGlyphBitmap()
        {
            if (_glyphBitmap != null)
            {
                _glyphBitmap.Dispose();
                _glyphBitmap = null;
            }

            _glyphBitmapValue = null;
            _glyphBitmapSize = 0;
            _glyphBitmapFont = null;
        }

        private void ShowPopup()
        {
            if (_popup != null || !Enabled || !IsHandleCreated || IsDisposed) return;

            Form owner = FindForm();
            if (owner == null || owner.IsDisposed) return;

            PopupWindow popup = new PopupWindow(this);
            _popup = popup;
            popup.FormClosed += Popup_FormClosed;
            popup.List.MouseClick += PopupList_MouseClick;
            popup.List.KeyDown += PopupList_KeyDown;

            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            Point below = PointToScreen(new Point(0, Height));
            int rowCount = Math.Min(8, _items.Count + 1);
            int popupHeight = Math.Max(38, rowCount * popup.List.ItemHeight) + 2;
            int popupWidth = Math.Min(Math.Max(Width, 180), workArea.Width);
            popupHeight = Math.Min(popupHeight, workArea.Height);
            if (popupWidth <= 0 || popupHeight <= 0)
            {
                ClosePopup(false);
                return;
            }

            int x = Math.Max(workArea.Left, Math.Min(below.X, workArea.Right - popupWidth));
            int y = below.Y;
            if (y + popupHeight > workArea.Bottom && below.Y - Height - popupHeight >= workArea.Top)
                y = below.Y - Height - popupHeight;
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - popupHeight));
            popup.Bounds = new Rectangle(x, y, popupWidth, popupHeight);

            try
            {
                popup.Show(owner);
                popup.BringToFront();
                popup.List.Focus();
            }
            catch (InvalidOperationException)
            {
                ClosePopup(false);
                return;
            }

            Invalidate();
        }

        private void PopupList_MouseClick(object sender, MouseEventArgs e)
        {
            MoonList list = sender as MoonList;
            if (e.Button == MouseButtons.Left && list != null && list.IndexFromPoint(e.Location) >= 0)
                CommitPopupSelection();
        }

        private void PopupList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                CommitPopupSelection();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                ClosePopup(true);
            }
        }

        private void CommitPopupSelection()
        {
            if (_popup == null) return;
            int index = _popup.List.SelectedIndex;
            SelectedIndex = index <= 0 ? -1 : index - 1;
            ClosePopup(true);
        }

        private void Popup_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (ReferenceEquals(_popup, sender)) _popup = null;
            if (!IsDisposed) Invalidate();
        }

        private void ClosePopup(bool restoreFocus)
        {
            PopupWindow popup = _popup;
            if (popup == null) return;
            _popup = null;

            if (!popup.IsDisposed) popup.Close();
            if (restoreFocus && !IsDisposed && Enabled && IsHandleCreated && CanFocus)
                Focus();
            if (!IsDisposed) Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ClosePopup(false);
                InvalidateGlyphBitmap();
            }
            base.Dispose(disposing);
        }

        public sealed class ItemCollection : IEnumerable<object> {
            private readonly MoonSelect _owner;

            internal ItemCollection(MoonSelect owner)
            {
                _owner = owner;
            }

            public int Count { get { return _owner._items.Count; } }

            public object this[int index]
            {
                get { return _owner._items[index]; }
                set
                {
                    if (value == null) throw new ArgumentNullException(nameof(value));
                    _owner._items[index] = value;
                    _owner.ItemsChanged();
                }
            }

            public int Add(object value)
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                _owner._items.Add(value);
                _owner.ItemsChanged();
                return _owner._items.Count - 1;
            }

            public void Clear()
            {
                if (_owner._items.Count == 0 && _owner._selectedIndex == -1) return;
                _owner._items.Clear();
                _owner.SelectedIndex = -1;
                _owner.ItemsChanged();
            }

            public IEnumerator<object> GetEnumerator()
            {
                return _owner._items.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }
        }

        private sealed class PopupWindow : Form {
            private readonly MoonSelect _owner;
            private readonly Panel _surface;
            internal readonly MoonList List;

            internal PopupWindow(MoonSelect owner)
            {
                _owner = owner;
                FormBorderStyle = FormBorderStyle.None;
                DoubleBuffered = true;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = Fluent.Border;
                Padding = new Padding(Math.Max(1, 1));
                MinimizeBox = false;
                MaximizeBox = false;
                ShowIcon = false;

                _surface = new BufferedPanel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Fluent.Menu,
                    Padding = new Padding(0),
                    Margin = new Padding(0)
                };
                List = new MoonList
                {
                    Dock = DockStyle.Fill,
                    BorderStyle = BorderStyle.None,
                    BackColor = Fluent.Menu,
                    ForeColor = Fluent.Text,
                    Font = owner.Font,
                    LogicalItemHeight = 36,
                    IntegralHeight = false,
                    HorizontalScrollbar = false,
                    ScrollAlwaysVisible = false,
                    SelectionMode = SelectionMode.One,
                    UseHoverHighlight = false,
                    UseFocusHighlight = false,
                    Margin = new Padding(0),
                    CaptureEnterKey = true,
                    CaptureEscapeKey = true
                };
                _surface.Controls.Add(List);
                Controls.Add(_surface);
                RefreshItems();
                Deactivate += delegate { _owner.ClosePopup(false); };
                Fluent.ThemeScrollBars(List);
            }

            internal void RefreshItems()
            {
                if (IsDisposed) return;
                List.BeginUpdate();
                try
                {
                    List.Items.Clear();
                    List.Items.Add(_owner.NoneText);
                    foreach (object item in _owner._items)
                        List.Items.Add(item);
                    List.SelectedIndex = Math.Min(_owner._selectedIndex + 1, List.Items.Count - 1);
                }
                finally
                {
                    List.EndUpdate();
                }
            }
        }
    }
}
