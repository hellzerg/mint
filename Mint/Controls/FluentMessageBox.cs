using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {
    internal static class FluentMessageBox {
        internal static DialogResult Show(string message)
        {
            return Show(null, message, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.None, false);
        }

        internal static DialogResult Show(IWin32Window owner, string message)
        {
            return Show(owner, message, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.None, false);
        }

        internal static DialogResult Show(IWin32Window owner, string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(owner, message, caption, buttons, icon, false);
        }

        internal static DialogResult Show(string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, message, caption, buttons, icon, false);
        }

        internal static DialogResult ShowTopMost(string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, message, caption, buttons, icon, true);
        }

        internal static DialogResult ShowTopMost(IWin32Window owner, string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(owner, message, caption, buttons, icon, true);
        }

        static DialogResult Show(IWin32Window owner, string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, bool forceTopMost)
        {
            using (FluentMessageDialog dialog = new FluentMessageDialog(message, caption, buttons, icon, forceTopMost || (owner as Form)?.TopMost == true))
            {
                return owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            }
        }
    }

    internal sealed class FluentMessageDialog : Form {
        sealed class ButtonDefinition {
            internal readonly string Text;
            internal readonly DialogResult Result;
            internal readonly bool Primary;

            internal ButtonDefinition(string text, DialogResult result, bool primary)
            {
                Text = text;
                Result = result;
                Primary = primary;
            }
        }

        readonly string _message;
        readonly string _caption;
        readonly MessageBoxButtons _buttons;
        readonly bool _hasIcon;
        readonly Card _card;
        readonly FluentLabel _heading;
        readonly FluentLabel _messageLabel;
        readonly Panel _messageViewport;
        readonly MessageIconControl _iconControl;
        readonly List<ModernButton> _actionButtons = new List<ModernButton>(3);
        DialogResult _closeResult = DialogResult.Cancel;

        internal FluentMessageDialog(string message, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, bool topMost)
        {
            _message = message ?? string.Empty;
            _caption = caption ?? string.Empty;
            _buttons = buttons;
            _hasIcon = icon != MessageBoxIcon.None;

            Text = _caption.Length == 0 ? "Mint" : _caption;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            ShowIcon = false;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;
            TopMost = topMost;
            Font = Fluent.Ui(10f);
            BackColor = Fluent.Background;
            ForeColor = Fluent.Text;

            _card = new Card { Name = "messageCard", Radius = Fluent.Metrics.CardRadius };
            _heading = new FluentLabel
            {
                Name = "messageHeading",
                AutoSize = false,
                Text = _caption,
                Font = Fluent.UiSemibold(11.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = Options.ThemeFlag,
                Visible = _caption.Length > 0
            };
            _messageViewport = new Panel
            {
                Name = "messageViewport",
                AutoScroll = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.Transparent
            };
            _messageLabel = new FluentLabel
            {
                Name = "messageText",
                AutoSize = false,
                Text = _message,
                Font = Fluent.Ui(10f),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.TopLeft,
                UseMnemonic = false
            };
            _messageViewport.Controls.Add(_messageLabel);
            _iconControl = new MessageIconControl(icon) { Visible = _hasIcon };

            _card.Controls.Add(_heading);
            _card.Controls.Add(_messageViewport);
            if (_hasIcon) _card.Controls.Add(_iconControl);
            Controls.Add(_card);

            BuildButtons();
            Options.ApplyTheme(this);
        }

        void BuildButtons()
        {
            List<ButtonDefinition> definitions = GetButtonDefinitions(_buttons);
            foreach (ButtonDefinition definition in definitions)
            {
                ModernButton button = new ModernButton
                {
                    Text = definition.Text,
                    Variant = definition.Primary ? ButtonVariant.Primary : ButtonVariant.Secondary,
                    Radius = 8,
                    TabStop = true
                };
                button.Click += (sender, args) =>
                {
                    DialogResult = definition.Result;
                    Close();
                };
                _actionButtons.Add(button);
                _card.Controls.Add(button);
                if (definition.Primary) AcceptButton = button;
                if (definition.Result == DialogResult.Cancel) CancelButton = button;
            }

            if (AcceptButton == null && _actionButtons.Count > 0)
                AcceptButton = _actionButtons[0];

            if (_buttons == MessageBoxButtons.YesNo)
                _closeResult = DialogResult.No;
            else if (_buttons == MessageBoxButtons.AbortRetryIgnore)
                _closeResult = DialogResult.Abort;
            else if (_buttons == MessageBoxButtons.RetryCancel || _buttons == MessageBoxButtons.OKCancel || _buttons == MessageBoxButtons.YesNoCancel)
                _closeResult = DialogResult.Cancel;
            else
                _closeResult = DialogResult.OK;
        }

        List<ButtonDefinition> GetButtonDefinitions(MessageBoxButtons buttons)
        {
            string ok = ButtonText(DialogResult.OK);
            string cancel = ButtonText(DialogResult.Cancel);
            string yes = ButtonText(DialogResult.Yes);
            string no = ButtonText(DialogResult.No);
            string retry = ButtonText(DialogResult.Retry);
            string abort = ButtonText(DialogResult.Abort);
            string ignore = ButtonText(DialogResult.Ignore);

            switch (buttons)
            {
                case MessageBoxButtons.OK:
                    return new List<ButtonDefinition> { new ButtonDefinition(ok, DialogResult.OK, true) };
                case MessageBoxButtons.OKCancel:
                    return new List<ButtonDefinition> { new ButtonDefinition(ok, DialogResult.OK, true), new ButtonDefinition(cancel, DialogResult.Cancel, false) };
                case MessageBoxButtons.YesNo:
                    return new List<ButtonDefinition> { new ButtonDefinition(yes, DialogResult.Yes, true), new ButtonDefinition(no, DialogResult.No, false) };
                case MessageBoxButtons.YesNoCancel:
                    return new List<ButtonDefinition> { new ButtonDefinition(yes, DialogResult.Yes, true), new ButtonDefinition(no, DialogResult.No, false), new ButtonDefinition(cancel, DialogResult.Cancel, false) };
                case MessageBoxButtons.RetryCancel:
                    return new List<ButtonDefinition> { new ButtonDefinition(retry, DialogResult.Retry, true), new ButtonDefinition(cancel, DialogResult.Cancel, false) };
                case MessageBoxButtons.AbortRetryIgnore:
                    return new List<ButtonDefinition> { new ButtonDefinition(abort, DialogResult.Abort, true), new ButtonDefinition(retry, DialogResult.Retry, false), new ButtonDefinition(ignore, DialogResult.Ignore, false) };
                default:
                    throw new ArgumentOutOfRangeException("buttons");
            }
        }

        static string ButtonText(DialogResult result)
        {
            switch (result)
            {
                case DialogResult.OK: return "OK";
                case DialogResult.Cancel: return "Cancel";
                case DialogResult.Yes: return "Yes";
                case DialogResult.No: return "No";
                case DialogResult.Retry: return "Retry";
                case DialogResult.Abort: return "Abort";
                case DialogResult.Ignore: return "Ignore";
                default: return result.ToString();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            LayoutDialog();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            LayoutDialog();
        }

        void LayoutDialog()
        {
            Func<int, int> s = LogicalToDeviceUnits;
            Rectangle workArea = Screen.FromControl(this).WorkingArea;

            int margin = s(20);
            int contentLeft = s(_hasIcon ? 76 : 22);
            int contentRight = s(22);
            int top = s(_caption.Length > 0 ? Fluent.Metrics.DialogHeaderHeight : 24);
            int buttonHeight = s(38);
            int buttonTopGap = s(16);
            int cardBottomPadding = s(18);
            int buttonGap = s(10);
            int iconSize = s(44);
            int iconRowHeight = s(54);

            // Size the dialog to the message and its buttons, while keeping it inside
            // the usable area of the monitor. Long messages wrap instead of forcing
            // an excessively wide window.
            int maxFormWidth = Math.Max(s(300), Math.Min(s(920), workArea.Width - s(48)));
            int minFormWidth = Math.Min(s(460), maxFormWidth);
            int maxContentWidth = Math.Max(s(1), maxFormWidth - (margin * 2) - contentLeft - contentRight);
            int desiredMessageWidth = Math.Min(maxContentWidth, Math.Max(s(320), GetLongestMessageLineWidth() + s(8)));

            int buttonRowWidth = s(40);
            foreach (ModernButton button in _actionButtons)
            {
                Size buttonText = Fluent.MeasureText(button.Text, button.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                buttonRowWidth += Math.Max(s(80), buttonText.Width + s(20));
                buttonRowWidth += buttonGap;
            }
            if (_actionButtons.Count > 0)
                buttonRowWidth -= buttonGap;

            int desiredWidth = Math.Max(minFormWidth,
                Math.Max(desiredMessageWidth + contentLeft + contentRight + (margin * 2),
                    buttonRowWidth + (margin * 2)));

            if (_heading.Visible)
            {
                Size headingSize = Fluent.MeasureText(_caption, _heading.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                desiredWidth = Math.Max(desiredWidth, headingSize.Width + s(40) + (margin * 2));
            }

            int width = Math.Min(desiredWidth, maxFormWidth);
            int cardWidth = width - margin * 2;
            int contentWidth = Math.Max(s(1), cardWidth - contentLeft - contentRight);

            // Use as much vertical space as the monitor reasonably allows. The
            // viewport only scrolls for messages that cannot fit on the screen.
            int availableMessageHeight = workArea.Height - s(48) - (margin * 2) - top -
                                         buttonTopGap - buttonHeight - cardBottomPadding;
            int maxMessageHeight = Math.Max(s(80), Math.Min(s(720), availableMessageHeight));

            TextFormatFlags measureFlags = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            Size measured = Fluent.MeasureText(_message, _messageLabel.Font,
                new Size(contentWidth, int.MaxValue), measureFlags);
            int textHeight = Math.Max(s(24), measured.Height + s(4));
            int contentHeight = Math.Max(textHeight, _hasIcon ? iconRowHeight : s(24));

            bool needsVerticalScroll = contentHeight > maxMessageHeight;
            int scrollWidth = Math.Max(s(17), SystemInformation.VerticalScrollBarWidth);
            int messageWidth = needsVerticalScroll ? Math.Max(s(1), contentWidth - scrollWidth) : contentWidth;
            if (needsVerticalScroll)
            {
                measured = Fluent.MeasureText(_message, _messageLabel.Font,
                    new Size(messageWidth, int.MaxValue), measureFlags);
                textHeight = Math.Max(s(24), measured.Height + s(4));
                contentHeight = Math.Max(textHeight, _hasIcon ? iconRowHeight : s(24));
            }

            int viewportHeight = Math.Min(contentHeight, maxMessageHeight);
            int cardHeight = top + viewportHeight + buttonTopGap + buttonHeight + cardBottomPadding;

            ClientSize = new Size(width, margin + cardHeight + margin);

            _card.SetBounds(margin, margin, cardWidth, cardHeight);
            if (_heading.Visible)
                _heading.SetBounds(s(20), s(12), cardWidth - s(40), s(28));

            int bodyTop = top;
            _messageViewport.SetBounds(contentLeft, bodyTop, contentWidth, viewportHeight);
            _messageViewport.AutoScrollMinSize = new Size(messageWidth, contentHeight);
            int messageTop = Math.Max(0, (contentHeight - textHeight) / 2);
            _messageLabel.SetBounds(0, messageTop, messageWidth, textHeight);

            if (_hasIcon)
                _iconControl.SetBounds(s(20), bodyTop + Math.Max(0, (viewportHeight - iconSize) / 2), iconSize, iconSize);

            int x = cardWidth - s(20);
            int y = cardHeight - cardBottomPadding - buttonHeight;
            for (int i = 0; i < _actionButtons.Count; i++)
            {
                ModernButton button = _actionButtons[i];
                button.Padding = new Padding(s(12), 0, s(12), 0);
                Size textSize = Fluent.MeasureText(button.Text, button.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                int buttonWidth = Math.Max(s(88), textSize.Width + s(24));
                x -= buttonWidth;
                button.SetBounds(x, y, buttonWidth, buttonHeight);
                button.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                x -= buttonGap;
            }
        }

        int GetLongestMessageLineWidth()
        {
            if (string.IsNullOrEmpty(_message))
                return 0;

            int longest = 0;
            string normalized = _message.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = normalized.Split('\n');
            foreach (string line in lines)
            {
                if (line.Length == 0)
                    continue;

                Size measured = Fluent.MeasureText(line, _messageLabel.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                longest = Math.Max(longest, measured.Width);
            }

            return longest;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = _closeResult;
                Close();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.None)
                DialogResult = _closeResult;
            base.OnFormClosing(e);
        }
    }

    internal sealed class MessageIconControl : Control {
        readonly MessageBoxIcon _icon;
        readonly string _symbol;

        internal MessageIconControl(MessageBoxIcon icon)
        {
            _icon = icon;
            _symbol = GetSymbol(icon);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        static string GetSymbol(MessageBoxIcon icon)
        {
            if (icon == MessageBoxIcon.Error) return "×";
            if (icon == MessageBoxIcon.Warning) return "!";
            if (icon == MessageBoxIcon.Question) return "?";
            if (icon == MessageBoxIcon.Information) return "i";
            return string.Empty;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Width <= 0 || Height <= 0 || string.IsNullOrEmpty(_symbol))
                return;

            Color color = Fluent.Accent;
            if (_icon == MessageBoxIcon.Error || _icon == MessageBoxIcon.Hand || _icon == MessageBoxIcon.Stop)
                color = Fluent.Danger;
            else if (_icon == MessageBoxIcon.Warning || _icon == MessageBoxIcon.Exclamation)
                color = Fluent.Warning;

            int size = Math.Min(Width, Height) - 4;
            if (size <= 0) return;

            Rectangle bounds = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
            RectangleF glyphBounds = new RectangleF(bounds.X, bounds.Y - 1, bounds.Width, bounds.Height);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            Color pale = Fluent.Blend(color, Color.White, 0.38f);
            Color deep = Fluent.Blend(color, Color.Black, 0.22f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(bounds);
                using (PathGradientBrush halo = new PathGradientBrush(path))
                {
                    halo.CenterColor = Color.FromArgb(48, pale);
                    halo.SurroundColors = new[] { Color.FromArgb(10, deep) };
                    g.FillPath(halo, path);
                }
            }

            using (LinearGradientBrush outlineBrush = new LinearGradientBrush(bounds, pale, deep, LinearGradientMode.ForwardDiagonal))
            using (Pen border = new Pen(outlineBrush, Math.Max(1F, 1.15F)))
                g.DrawEllipse(border, bounds);

            Font font = Fluent.UiSemibold(20f); // Shared cached font; do not dispose it here.
            using (LinearGradientBrush glyphBrush = new LinearGradientBrush(glyphBounds, pale, deep, LinearGradientMode.Vertical))
            using (StringFormat format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces
            })
            {
                g.DrawString(_symbol, font, glyphBrush, glyphBounds, format);
            }
        }
    }
}
