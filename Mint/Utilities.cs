using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace Mint {
    internal static class Utilities {
        internal static string FormatDisplayName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            string trimmed = value.Trim();
            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(trimmed);
        }

        internal static IEnumerable<Control> GetSelfAndChildrenRecursive(Control parent)
        {
            if (parent == null)
                yield break;

            Stack<Control> pending = new Stack<Control>();
            pending.Push(parent);

            while (pending.Count > 0)
            {
                Control current = pending.Pop();
                yield return current;

                for (int i = current.Controls.Count - 1; i >= 0; i--)
                    pending.Push(current.Controls[i]);
            }
        }

    }
}
