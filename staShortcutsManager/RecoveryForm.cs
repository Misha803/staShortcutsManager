using staShortcutsManager.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace staShortcutsManager
{
    public partial class RecoveryForm : Form
    {
        private readonly string[] RecoveryURLS;
        private string targetPath;
        private string iconPath;
        private string recoveryName;
        private int recovery;

        public RecoveryForm(string[] RecoveryNames, string[] RecoveryDescs, string[] recoveryURLS)
        {
            RecoveryURLS = recoveryURLS;
            InitializeComponent();

            select_an_recovery.Text = $"Select recovery for {Settings.Default.deviceName}:";

            if (RecoveryNames.Length == 4)
            {
                this.Size = new Size(GetProperSize(400), GetProperSize(466) - 20);
                flMain.Size = new Size(GetProperSize(358), GetProperSize(329));
                butCancel.Location = new Point(GetProperSize(109), GetProperSize(380) - 20);
            }

            for (int i = 0; i < RecoveryNames.Length; i++)
            {
                string name = RecoveryNames[i];
                int recoveryIcon;

                switch (name[0])
                {
                    case 'T': recoveryIcon = 0; break;
                    case 'O': recoveryIcon = 1; break;
                    case 'P': recoveryIcon = 2; break;
                    default: recoveryIcon = 3; break;
                }

                RecoveryButton rb = new RecoveryButton
                {
                    RecoveryIcon = recoveryIcon,
                    RecoveryDesc = RecoveryDescs[i],
                    Tag = Tuple.Create(i, name)
                };
                rb.MouseClick += custom_Click;
                flMain.Controls.Add(rb);
            }
        }

        private async void custom_Click(object sender, EventArgs e)
        {
            var button = (RecoveryButton)sender;
            var tagData = (Tuple<int, string>)button.Tag;
            int index = tagData.Item1;
            string rawName = tagData.Item2;
            string suffix = new string(rawName.SkipWhile(c => !char.IsDigit(c)).ToArray());
            string labelSuffix = (string.IsNullOrEmpty(suffix) || suffix == "1") ? "" : $" - {suffix}";

            switch (rawName[0])
            {
                case 'T':
                    targetPath = Path.Combine(Settings.Default.appFolder, $"twrp{suffix}.img");
                    iconPath = Path.Combine(Settings.Default.appFolder, "twrp.ico");
                    recoveryName = "TWRP" + labelSuffix;
                    recovery = 0;
                    break;
                case 'O':
                    targetPath = Path.Combine(Settings.Default.appFolder, $"ofox{suffix}.img");
                    iconPath = Path.Combine(Settings.Default.appFolder, "ofox.ico");
                    recoveryName = "oFox recovery" + labelSuffix;
                    recovery = 1;
                    break;
                case 'P':
                    targetPath = Path.Combine(Settings.Default.appFolder, $"pbrp{suffix}.img");
                    iconPath = Path.Combine(Settings.Default.appFolder, "pbrp.ico");
                    recoveryName = "PBRP" + labelSuffix;
                    recovery = 2;
                    break;
                default:
                    return;
            }

            await CreateRecoveryShortcut(RecoveryURLS[index]);
        }

        private void butCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private async Task CreateRecoveryShortcut(string recoveryURL)
        {
            if (!Functions.InternetAvailability())
            {
                using (MessageForm mf = new MessageForm("No Internet connection. Please connect and try again.", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                return;
            }

            string recoveryBaseName = recovery == 0 ? "twrp" : recovery == 1 ? "ofox" : "pbrp";
            string icoPath = Path.Combine(Settings.Default.appFolder, $"{recoveryBaseName}.ico");

            if (File.Exists(targetPath) && File.Exists(icoPath))
            {
                DialogResult action;
                using (MessageForm mf = new MessageForm("This recovery is downloaded. Do you want to override it?", "sta Shortcuts Manager", "YesNo"))
                {
                    action = mf.ShowDialog(this);
                }
                if (action == DialogResult.No)
                {
                    if (Functions.CreateShortcut(targetPath, recoveryName, true, iconPath))
                        this.Close();
                    return;
                }
                if (action == DialogResult.Cancel)
                {
                    return;
                }
            }

            this.Enabled = false;
            CancellationTokenSource cts = new CancellationTokenSource();
            ProgressForm pf = new ProgressForm("Cancel", cts);
            pf.Location = new Point(
                this.Left + (this.Width - pf.Width) / 2,
                this.Top + (this.Height - pf.Height) / 2
            );

            bool downloadingIcon = false;

            try
            {
                if (!Directory.Exists(Settings.Default.appFolder))
                    Directory.CreateDirectory(Settings.Default.appFolder);

                pf.Show(this);
                pf.UpdateProgress(0, "(1/2): Downloading recovery image...");
                await Task.Delay(500, cts.Token);

                await DownloadFileAsync(new Uri(recoveryURL), targetPath, "(1/2): Downloading recovery image...", pf, cts.Token);

                downloadingIcon = true;
                pf.UpdateProgress(0, "(2/2): Downloading recovery icon...");
                Uri icoURI = new Uri($"https://github.com/Alexey-Proger/files/releases/download/SSM/{recoveryBaseName}.ico");

                await DownloadFileAsync(icoURI, icoPath, "(2/2): Downloading recovery icon...", pf, cts.Token);

                pf.UpdateProgress(100, "Completed!");
                await Task.Delay(400, cts.Token);

                pf.ForceClose();
                this.Enabled = true;
                if (Functions.CreateShortcut(targetPath, recoveryName, true, iconPath))
                    this.Close();
            }
            catch (OperationCanceledException)
            {
                if (File.Exists(targetPath)) File.Delete(targetPath);
                if (downloadingIcon && File.Exists(icoPath)) File.Delete(icoPath);
                pf.ForceClose();
                this.Enabled = true;
            }
            catch (Exception ex)
            {
                if (File.Exists(targetPath)) File.Delete(targetPath);
                if (downloadingIcon && File.Exists(icoPath)) File.Delete(icoPath);
                pf.ForceClose();
                using (MessageForm mf = new MessageForm($"Failed to download {recoveryBaseName}.\nError: {ex.Message}", "sta Shortcuts Manager - Error", "Default"))
                {
                    mf.ShowDialog(this);
                }
                this.Enabled = true;
            }
            finally
            {
                cts.Dispose();
                this.Activate();
            }
        }

        private async Task DownloadFileAsync(Uri uri, string destinationPath, string statusText, ProgressForm pf, CancellationToken token)
        {
            using (WebClient client = new WebClient())
            using (token.Register(() => client.CancelAsync()))
            {
                client.DownloadProgressChanged += (s, e) =>
                {
                    pf.UpdateProgress(e.ProgressPercentage, statusText);
                };

                try
                {
                    await client.DownloadFileTaskAsync(uri, destinationPath);
                }
                catch (WebException ex) when (ex.Status == WebExceptionStatus.RequestCanceled || token.IsCancellationRequested)
                {
                    throw new OperationCanceledException(token);
                }
            }
        }

        private int GetProperSize(int size)
        {
            int properIconSize;
            using (Graphics graphics = this.CreateGraphics())
                properIconSize = (int)((double)size * ((double)graphics.DpiX / 96.0));
            return properIconSize;
        }
    }
}
