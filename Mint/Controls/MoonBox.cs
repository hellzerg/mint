using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    public class MoonBox : ComboBox {
        private Color _borderColor = Options.BorderColor;

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);

            if (message.Msg != 0x000F || DropDownStyle == ComboBoxStyle.Simple || Width <= 1 || Height <= 1)
                return;

            using (Graphics graphics = Graphics.FromHwnd(Handle))
            using (Pen pen = new Pen(BorderColor))
            {
                pen.Alignment = System.Drawing.Drawing2D.PenAlignment.Inset;
                graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }
}
