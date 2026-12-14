using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {

    [DesignerCategory("Code")]
    internal sealed class BufferedTableLayoutPanel : TableLayoutPanel {
        internal BufferedTableLayoutPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            AutoSize = false;
        }
    }

    [DesignerCategory("Code")]
    internal sealed class BufferedPanel : Panel {
        internal BufferedPanel()
        {
            // This panel is a layout host, not an owner-drawn surface. Avoid ResizeRedraw:
            // invalidating its full client area on every WM_SIZE cascades through child controls.
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
    }

    // Native owner-drawn ListBox controls paint through a child HWND. Buffering the
    // dedicated host composites that HWND with its siblings and prevents background
    // flashes during selection changes, scrolling and asynchronous icon updates.
    [DesignerCategory("Code")]
    internal sealed class BufferedListPanel : Panel {
        private const int WsExComposited = 0x02000000;
        private bool _adjustingListBounds;

        internal BufferedListPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= WsExComposited;
                return parameters;
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_adjustingListBounds || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return;

            // Keep the native owner-drawn ListBox viewport on whole-row boundaries.
            // With a Dock=Fill ListBox, resizing often leaves half of the final row visible;
            // native scrolling then blits that clipped row and can duplicate/stale-paint it.
            // A whole-row viewport avoids partial rows entirely. Any remainder belongs to
            // this buffered host and remains a clean surface strip below the list.
            MoonList list = null;
            foreach (Control child in Controls)
            {
                list = child as MoonList;
                if (list != null)
                    break;
            }

            if (list == null || list.ItemHeight <= 0)
                return;

            int rowCount = ClientSize.Height / list.ItemHeight;
            int listHeight = rowCount * list.ItemHeight;
            Rectangle targetBounds = new Rectangle(0, 0, ClientSize.Width, listHeight);
            if (list.Bounds == targetBounds)
                return;

            _adjustingListBounds = true;
            try
            {
                list.SetBounds(targetBounds.X, targetBounds.Y, targetBounds.Width, targetBounds.Height,
                    BoundsSpecified.All);
            }
            finally
            {
                _adjustingListBounds = false;
            }
        }
    }

}
