using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mint {
    public enum CheckStyle {
        Checkbox,
        Switch
    }

    // Owner-drawn checkbox / toggle switch.
    [DesignerCategory("Code")]
    public sealed class MoonCheck : CheckBox {
        readonly Timer _animation = new Timer { Interval = 15 };
        float _progress;
        bool _over;
        CheckStyle _style = CheckStyle.Checkbox;

        public MoonCheck()
        {
            ParentChanged += (s, e) => Invalidate();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            Cursor = Cursors.Hand;
            ForeColor = Fluent.Text;
            Font = Fluent.Ui(10f);
            AutoSize = false;

            _animation.Tick += (s, e) =>
            {
                if (Fluent.IsInteractiveResize || !Enabled || !Visible || !IsHandleCreated)
                {
                    SyncAnimation();
                    return;
                }

                float target = Checked ? 1f : 0f;
                _progress += Math.Sign(target - _progress) * 0.2f;
                if (Math.Abs(target - _progress) < 0.2f)
                {
                    _progress = target;
                    _animation.Stop();
                }
                Invalidate();
            };
        }

        [DefaultValue(CheckStyle.Checkbox)]
        public CheckStyle Style
        {
            get { return _style; }
            set
            {
                if (_style == value) return;
                _style = value;
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animation.Stop();
                _animation.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _progress = Checked ? 1f : 0f;
            Invalidate();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            _animation.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncAnimation();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            SyncAnimation();
        }

        private void SyncAnimation()
        {
            float target = Checked ? 1f : 0f;
            if (Fluent.IsInteractiveResize || !Enabled || !Visible || !IsHandleCreated)
            {
                _animation.Stop();
                _progress = target;
                Invalidate();
                return;
            }

            if (Math.Abs(_progress - target) < 0.001f)
            {
                _progress = target;
                _animation.Stop();
                Invalidate();
            }
            else
            {
                _animation.Start();
            }
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Invalidate();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            SyncAnimation();
        }

        protected override void OnMouseEnter(EventArgs eventargs) { _over = Enabled; Invalidate(); base.OnMouseEnter(eventargs); }
        protected override void OnMouseLeave(EventArgs eventargs) { _over = false; Invalidate(); base.OnMouseLeave(eventargs); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width <= 1 || Height <= 1) return;

            Graphics g = e.Graphics;
            using (SolidBrush background = new SolidBrush(Fluent.EffectiveBackColor(Parent)))
                g.FillRectangle(background, e.ClipRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color accent = Fluent.Accent;
            Color text = Enabled ? Fluent.Text : Fluent.TextDisabled;
            int textLeft;

            if (Style == CheckStyle.Switch)
            {
                int h = 20;
                int w = 40;
                RectangleF track = new RectangleF(0.5f, (Height - h) / 2f, w, h);
                Color offFill = _over && Enabled ? Fluent.ControlHover : Fluent.Control;
                Color fill = Fluent.Blend(offFill, Enabled ? accent : Fluent.BorderStrong, _progress);

                using (GraphicsPath path = Fluent.RoundedRect(track, h / 2f))
                using (SolidBrush b = new SolidBrush(fill))
                    g.FillPath(b, path);

                if (_progress < 1f)
                {
                    float outlineWidth = Math.Max(1f, 1f);
                    float outlineInset = outlineWidth / 2f;
                    RectangleF outlineBounds = new RectangleF(track.X + outlineInset, track.Y + outlineInset,
                        track.Width - outlineInset * 2f, track.Height - outlineInset * 2f);
                    if (outlineBounds.Width > 1f && outlineBounds.Height > 1f)
                    {
                        using (GraphicsPath outlinePath = Fluent.RoundedRect(outlineBounds, Math.Max(1f, h / 2f - outlineWidth / 2f)))
                        using (Pen p = new Pen(Color.FromArgb((int)(255 * (1 - _progress)), Fluent.TextSecondary), outlineWidth))
                        {
                            p.LineJoin = LineJoin.Round;
                            g.DrawPath(p, outlinePath);
                        }
                    }
                }

                float knob = h - 8 + (_over && Enabled ? 2 : 0);
                float minX = track.X + (h - knob) / 2f;
                float maxX = track.Right - (h + knob) / 2f;
                float x = minX + (maxX - minX) * _progress;
                Color knobColor = Fluent.Blend(Fluent.TextSecondary, Fluent.OnAccent, _progress);
                if (!Enabled) knobColor = Fluent.TextDisabled;
                using (SolidBrush b = new SolidBrush(knobColor))
                {
                    g.FillEllipse(b, x, track.Y + (h - knob) / 2f, knob, knob);
                }
                textLeft = w + 12;
            }
            else
            {
                int size = 18;
                RectangleF box = new RectangleF(0.5f, (Height - size) / 2f, size, size);
                Color off = _over && Enabled ? Fluent.ControlHover : Fluent.Control;
                using (GraphicsPath path = Fluent.RoundedRect(box, 4))
                using (SolidBrush b = new SolidBrush(Fluent.Blend(off, Enabled ? accent : Fluent.BorderStrong, _progress)))
                    g.FillPath(b, path);

                if (_progress < 1f)
                {
                    float outlineWidth = Math.Max(1f, 1f);
                    float outlineInset = outlineWidth / 2f;
                    RectangleF outlineBounds = new RectangleF(box.X + outlineInset, box.Y + outlineInset,
                        box.Width - outlineInset * 2f, box.Height - outlineInset * 2f);
                    if (outlineBounds.Width > 1f && outlineBounds.Height > 1f)
                    {
                        using (GraphicsPath outlinePath = Fluent.RoundedRect(outlineBounds, Math.Max(1f, 4 - outlineWidth / 2f)))
                        using (Pen p = new Pen(Color.FromArgb((int)(255 * (1 - _progress)), Fluent.TextSecondary), outlineWidth))
                        {
                            p.LineJoin = LineJoin.Round;
                            g.DrawPath(p, outlinePath);
                        }
                    }
                }

                if (_progress > 0f)
                {
                    using (Pen p = new Pen(Color.FromArgb((int)(255 * _progress), Fluent.OnAccent), Math.Max(1.5f, size / 10f)))
                    {
                        p.StartCap = p.EndCap = LineCap.Round;
                        p.LineJoin = LineJoin.Round;
                        g.DrawLine(p,
                            box.X + size * 0.25f, box.Y + size * 0.52f,
                            box.X + size * 0.43f, box.Y + size * 0.70f);
                        g.DrawLine(p,
                            box.X + size * 0.43f, box.Y + size * 0.70f,
                            box.X + size * 0.76f, box.Y + size * 0.33f);
                    }
                }
                textLeft = size + 10;
            }

            Fluent.DrawText(g, Text, Font, new Rectangle(textLeft, 0, Math.Max(0, Width - textLeft), Height), text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                int focusWidth = Math.Min(Math.Max(0, Width - textLeft), Fluent.MeasureText(Text, Font).Width + 2);
                if (focusWidth > 0 && Height > 5)
                {
                    float focusStroke = Math.Max(1f, 1f);
                    int focusInset = 2;
                    int focusX = Math.Max(focusInset, textLeft - focusInset);
                    int focusHeight = Height - focusInset * 2 - 1;
                    if (focusHeight > 0)
                    {
                        using (Pen p = new Pen(Fluent.TextSecondary, focusStroke) { DashStyle = DashStyle.Dot })
                            g.DrawRectangle(p, focusX, focusInset, Math.Max(1, focusWidth), focusHeight);
                    }
                }
            }
        }
    }
}
