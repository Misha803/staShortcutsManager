using staShortcutsManager.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Threading;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace staShortcutsManager
{
    public partial class ProgressForm : Form
    {
        private readonly CancellationTokenSource _cts;
        private bool _allowClose;

        public ProgressForm(string progressMode, CancellationTokenSource cts = null)
        {
            InitializeComponent();
            _cts = cts;

            if (progressMode == "Default")
            {
                Cancel.Visible = false;
                Cancel.Enabled = false;
                progressBar.Size = new Size(GetProperSize(330), GetProperSize(16));
            }

            this.Size = new Size(GetProperSize(366), GetProperSize(110));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (Cancel.Visible && Cancel.Enabled)
                    Cancel_Click(this, EventArgs.Empty);
            }
            base.OnFormClosing(e);
        }

        public void ForceClose()
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ForceClose));
                return;
            }
            _allowClose = true;
            Close();
        }

        public void UpdateProgress(int perc, string task)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateProgress(perc, task)));
                return;
            }
            TaskLabel.Text = task;
            progressBar.Value = Math.Max(0, Math.Min(100, perc));
        }

        private void Cancel_Click(object sender, EventArgs e)
        {
            using (MessageForm mf = new MessageForm("Do you really want to cancel recovery downloading?", "sta Shortcuts Manager", "YesNo"))
            {
                if (mf.ShowDialog(this) == DialogResult.Yes)
                {
                    Cancel.Enabled = false;
                    _cts?.Cancel();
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
