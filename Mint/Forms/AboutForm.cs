using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Mint {
    public partial class AboutForm : Form {
        public AboutForm()
        {
            InitializeComponent();
            Options.ApplyTheme(this);
            lblVersion.Text = "Version " + Program.GetCurrentVersionToString();

            pictureBox1.Image = MintBranding.CreateLogoBitmap();
            Disposed += delegate
            {
                Image logo = pictureBox1.Image;
                pictureBox1.Image = null;
                if (logo != null)
                    logo.Dispose();
            };
        }

        private void button7_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void l2_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/hellzerg/mint") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, "The project page could not be opened.\n\n" + ex.Message,
                    "Unable to open link", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
