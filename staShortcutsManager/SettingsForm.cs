using staShortcutsManager.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace staShortcutsManager
{
    public partial class SettingsForm : Form
    {
        public SettingsForm()
        {
            InitializeComponent();

            Change.Image = (Image)new Bitmap((Image)Resources.ssm, new Size(GetProperSize(32), GetProperSize(32)));
            Clean.Image = (Image)new Bitmap((Image)Resources.twrp, new Size(GetProperSize(32), GetProperSize(32)));
            updateAll.Image = (Image)new Bitmap((Image)Resources.update, new Size(GetProperSize(32), GetProperSize(32)));
            sddUse.Image = (Image)new Bitmap((Image)Resources.off, new Size(GetProperSize(32), GetProperSize(32)));

            sddUse.Checked = Settings.Default.useSdd;
            updateAll.Enabled = Functions.InternetAvailability();
            if (Settings.Default.useSdd)
                updateAll.Text = "Update sdd";
            else
                updateAll.Text = "Update sta";

            if (!Directory.Exists(Settings.Default.appFolder))
            {
                Directory.CreateDirectory(Settings.Default.appFolder);
            }
        }

        #region Buttons logic

        private void Change_Click(object sender, EventArgs e)
        {
            DialogResult folderAction;
            using (MessageForm mf = new MessageForm($"Current app folder: {Settings.Default.appFolder}", "sta Shortcuts Manager", "AppFolder"))
            {
                folderAction = mf.ShowDialog(this);
            }

            if (folderAction == DialogResult.Yes)
            {
                if (FolderSelect.ShowDialog(this) != DialogResult.OK)
                {
                    using (MessageForm mf = new MessageForm("Please select folder to change it!", "sta Shortcuts Manager", "Default"))
                    {
                        mf.ShowDialog(this);
                    }
                    return;
                }

                string selectedPath = Path.Combine(FolderSelect.SelectedPath, "bootfiles");
                if (string.Equals(Path.GetFullPath(selectedPath).TrimEnd('\\'), Path.GetFullPath(Settings.Default.appFolder).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    using (MessageForm mf = new MessageForm("This folder is already set as the app folder.", "sta Shortcuts Manager", "Default"))
                    {
                        mf.ShowDialog(this);
                    }
                    return;
                }

                bool moveSuccess = true;
                using (MessageForm mf = new MessageForm($"Do you want to copy files into {selectedPath}?", "sta Shortcuts Manager", "YesNo"))
                {
                    if (mf.ShowDialog(this) == DialogResult.Yes)
                        moveSuccess = MoveAppFiles(Settings.Default.appFolder, selectedPath);
                }

                if (!moveSuccess)
                    return;

                if (!Directory.Exists(selectedPath))
                    Directory.CreateDirectory(selectedPath);

                Settings.Default.appFolder = selectedPath;
                Settings.Default.Save();

                using (MessageForm mf = new MessageForm($"App folder changed to {selectedPath}\nPlease re-create shortcuts.", "sta Shortcuts Manager - completed", "Default"))
                {
                    mf.ShowDialog(this);
                }
            }
            else if (folderAction == DialogResult.No)
            {
                string defaultPath = @"C:\sta\bootfiles";
                bool moveSuccess = true;

                using (MessageForm mf = new MessageForm(@"Do you want to copy files into C:\sta\bootfiles?", "sta Shortcuts Manager", "YesNo"))
                {
                    if (mf.ShowDialog(this) == DialogResult.Yes)
                        moveSuccess = MoveAppFiles(Settings.Default.appFolder, defaultPath);
                }

                if (!moveSuccess)
                    return;

                if (!Directory.Exists(defaultPath))
                    Directory.CreateDirectory(defaultPath);

                Settings.Default.appFolder = defaultPath;
                Settings.Default.Save();

                using (MessageForm mf = new MessageForm($"App folder restored to: {Settings.Default.appFolder}\nPlease re-create shortcuts.", "sta Shortcuts Manager - completed", "Default"))
                {
                    mf.ShowDialog(this);
                }
            }
        }

        private bool MoveAppFiles(string sourceFolder, string targetFolder)
        {
            try
            {
                if (!Directory.Exists(targetFolder))
                    Directory.CreateDirectory(targetFolder);

                if (!Directory.Exists(sourceFolder))
                    return true;

                foreach (string file in Directory.GetFiles(sourceFolder))
                {
                    string newFile = Path.Combine(targetFolder, Path.GetFileName(file));
                    if (System.IO.File.Exists(newFile))
                    {
                        using (MessageForm mf = new MessageForm($"File exist: {newFile}\nDo you want to override it?", "sta Shortcuts Manager", "YesNo"))
                        {
                            if (mf.ShowDialog(this) != DialogResult.Yes)
                                continue;
                        }
                    }

                    System.IO.File.Copy(file, newFile, true);
                    System.IO.File.Delete(file);
                }
                return true;
            }
            catch (System.IO.IOException)
            {
                using (MessageForm mf = new MessageForm("Failed to move files!\nApp can't access to files.\nIt's recommended to restart this app.", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return false;
            }
            catch (Exception ex)
            {
                using (MessageForm mf = new MessageForm($"Failed to move files!\nError:{ex}\nRecommended to change app folder.", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return false;
            }
        }

        private void Clean_Click(object sender, EventArgs e)
        {
            DialogResult confirm;
            using (MessageForm mf = new MessageForm($"This action will delete ALL FILES in {Settings.Default.appFolder}.\nDo you REALLY want to contitue?", "sta Shortcuts Manager", "YesNo"))
            {
                confirm = mf.ShowDialog(this);
            }

            if (confirm == DialogResult.Yes)
            {
                try
                {
                    string folderPath = Settings.Default.appFolder;
                    if (Directory.Exists(folderPath))
                        Directory.Delete(folderPath, true);
                    Directory.CreateDirectory(folderPath);

                    using (MessageForm mf = new MessageForm("Files deleted. Have a nice day :)", "sta Shortcuts Manager - completed", "Default"))
                    {
                        mf.ShowDialog(this);
                    }
                }
                catch (Exception ex)
                {
                    using (MessageForm mf = new MessageForm($"Failed to clean folder:\n{ex.Message}", "sta Shortcuts Manager - Error", "Default"))
                    {
                        mf.ShowDialog(this);
                    }
                }
            }
        }

        private async void updateAll_Click(object sender, EventArgs e)
        {
            this.Enabled = false;
            try
            {
                await updateTask(Settings.Default.useSdd);
            }
            finally
            {
                this.Enabled = true;
                this.Focus();
            }
        }

        private void sddUse_CheckedChanged(object sender, EventArgs e)
        {
            sddUse.Image = (Image)new Bitmap((Image)(sddUse.Checked ? Resources.on : Resources.off), new Size(GetProperSize(32), GetProperSize(32)));
        }

        private async void butSave_Click(object sender, EventArgs e)
        {
            if (sddUse.Checked)
            {
                if (!Functions.sddCheck())
                {
                    if (!Functions.InternetAvailability())
                    {
                        using (MessageForm mf = new MessageForm("Failed to download sdd: no internet connection. Please connect to it or download sdd manually.", "sta Shortcuts Manager - Error", "Default"))
                        {
                            mf.ShowDialog(this);
                        }
                        return;
                    }

                    this.Enabled = false;
                    bool downloaded;
                    try
                    {
                        downloaded = await updateTask(true);
                    }
                    finally
                    {
                        this.Enabled = true;
                    }

                    if (!downloaded || !Functions.sddCheck())
                    {
                        using (MessageForm mf = new MessageForm("Failed to download sdd. Please try again or download sdd manually.", "sta Shortcuts Manager - Error", "Default"))
                        {
                            mf.ShowDialog(this);
                        }
                        return;
                    }
                }

                Settings.Default.useSdd = true;
            }
            else
            {
                Settings.Default.useSdd = false;
            }

            Settings.Default.Save();
            this.Close();
        }

        private void butCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        #endregion

        #region Tasks

        private async Task<bool> updateTask(bool downloadSdd)
        {
            if (!Functions.InternetAvailability())
            {
                using (MessageForm mf = new MessageForm("No Internet connection. Please connect and try again.", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return false;
            }

            string toolName = downloadSdd ? "sdd" : "sta";
            ProgressForm pf = new ProgressForm("Default");
            pf.Location = new Point(
                this.Left + (this.Width - pf.Width) / 2,
                this.Top + (this.Height - pf.Height) / 2
            );

            try
            {
                pf.Show(this);
                pf.UpdateProgress(0, $"Updating {toolName}...");
                await Task.Delay(500);

                string folderPath = @"C:\sta\";
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                Uri uri = new Uri($"https://github.com/Alexey-Proger/files/releases/download/SSM/{toolName}.exe");
                string targetPath = Path.Combine(folderPath, $"{toolName}.exe");

                using (WebClient client = new WebClient())
                {
                    client.DownloadProgressChanged += (s, e) =>
                    {
                        pf.UpdateProgress(e.ProgressPercentage, $"Updating {toolName}...");
                    };

                    await client.DownloadFileTaskAsync(uri, targetPath);
                }

                pf.UpdateProgress(100, "Completed!");
                await Task.Delay(400);
                pf.ForceClose();

                using (MessageForm mf = new MessageForm($"{toolName} updated successfully.", "sta Shortcuts Manager", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return true;
            }
            catch (Exception ex)
            {
                pf.ForceClose();
                using (MessageForm mf = new MessageForm($"Failed to download {toolName}.\nError: {ex.Message}", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return false;
            }
        }

        private int GetProperSize(int size)
        {
            int properIconSize;
            using (Graphics graphics = this.CreateGraphics())
                properIconSize = (int)((double)size * ((double)graphics.DpiX / 96.0));
            return properIconSize;
        }

        #endregion
    }
}
