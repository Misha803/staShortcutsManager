using staShortcutsManager.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace staShortcutsManager
{
    public partial class CustomShortcutForm : Form
    {
        private string bootPath;
        private string bootName;
        private string iconPath = Settings.Default.appFolder;
        private string iconName = "disc.ico";

        private string iconPathSSM = Path.Combine(Settings.Default.appFolder, "disc.ico");

        public CustomShortcutForm()
        {
            if (!Directory.Exists(Settings.Default.appFolder))
            {
                Directory.CreateDirectory(Settings.Default.appFolder);
            }

            InitializeComponent();
        }

        #region Buttons logic
        private void butBoot_Click(object sender, EventArgs e)
        {
            if (openIMG.ShowDialog() == DialogResult.OK)
            {
                bootPath = openIMG.FileName;
                bootName = openIMG.SafeFileName;
                tBboot.Text = bootPath;
                if (!string.IsNullOrWhiteSpace(tBname.Text))
                    butCreate.Enabled = true;
            }
        }

        private void butIcon_Click(object sender, EventArgs e)
        {
            if (openICON.ShowDialog() == DialogResult.OK)
            {
                iconPath = openICON.FileName;
                iconName = openICON.SafeFileName;
                tBicon.Text = iconPath;
            }
        }

        private void tBname_TextChanged(object sender, EventArgs e)
        {
            butCreate.Enabled = (bootPath != null && !string.IsNullOrWhiteSpace(tBname.Text));
        }

        private void butCreate_Click(object sender, EventArgs e)
        {
            string folderPath = Settings.Default.appFolder;
            string bootPathNew = Path.Combine(folderPath, bootName);
            string iconPathNew = Path.Combine(folderPath, iconName);

            try
            {
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                bool sameBootFile = string.Equals(Path.GetFullPath(bootPath), Path.GetFullPath(bootPathNew), StringComparison.OrdinalIgnoreCase);
                bool copyBoot = !sameBootFile;
                bool overwriteBoot = false;

                if (!sameBootFile && File.Exists(bootPathNew))
                {
                    DialogResult action;
                    using (MessageForm mf = new MessageForm($"File {bootPathNew} already exists.\nDo you want to replace it?", "sta Shortcuts Manager", "YesNoCancel"))
                    {
                        action = mf.ShowDialog(this);
                    }
                    if (action == DialogResult.Yes)
                        overwriteBoot = true;
                    else if (action == DialogResult.No)
                        copyBoot = false;
                    else
                        return;
                }

                bool usingDefaultIcon = string.Equals(iconPath, Settings.Default.appFolder, StringComparison.OrdinalIgnoreCase);
                bool copyIcon = false;
                bool overwriteIcon = false;

                if (!usingDefaultIcon)
                {
                    bool sameIconFile = string.Equals(Path.GetFullPath(iconPath), Path.GetFullPath(iconPathNew), StringComparison.OrdinalIgnoreCase);
                    copyIcon = !sameIconFile;

                    if (!sameIconFile && File.Exists(iconPathNew))
                    {
                        DialogResult action;
                        using (MessageForm mf = new MessageForm($"File {iconPathNew} already exists.\nDo you want to replace it?", "sta Shortcuts Manager", "YesNoCancel"))
                        {
                            action = mf.ShowDialog(this);
                        }
                        if (action == DialogResult.Yes)
                            overwriteIcon = true;
                        else if (action == DialogResult.No)
                            copyIcon = false;
                        else
                            return;
                    }
                }

                if (copyBoot)
                    File.Copy(bootPath, bootPathNew, overwriteBoot);

                if (usingDefaultIcon)
                {
                    if (!File.Exists(iconPathSSM))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            Resources.disc.Save(ms);
                            File.WriteAllBytes(iconPathSSM, ms.ToArray());
                        }
                    }
                    iconPathNew = iconPathSSM;
                }
                else if (copyIcon)
                {
                    File.Copy(iconPath, iconPathNew, overwriteIcon);
                }

                if (Functions.CreateShortcut(bootPathNew, tBname.Text.Trim(), true, iconPathNew))
                    this.Close();
            }
            catch (Exception ex)
            {
                using (MessageForm mf = new MessageForm($"An error has occurred while creating shortcut:\n{ex.Message}", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
            }
        }

        private void butCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        #endregion
    }
}
