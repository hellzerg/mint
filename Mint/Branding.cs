using System.Drawing;
using System.IO;
using System.Reflection;

namespace Mint {
    internal static class MintBranding {
        private const string LogoResourceName = "Mint.mint.png";

        internal static Bitmap CreateLogoBitmap()
        {
            Assembly assembly = typeof(MintBranding).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(LogoResourceName))
            {
                if (stream == null)
                {
                    using (Icon icon = Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath))
                        return icon == null ? SystemIcons.Application.ToBitmap() : icon.ToBitmap();
                }

                using (Bitmap source = new Bitmap(stream))
                    return new Bitmap(source);
            }
        }
    }
}
