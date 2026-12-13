using System;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace SAM
{
    internal sealed class WebShell : WebView2
    {
        private const string Origin = "https://ui.sam.local/index.html";
        private readonly JavaScriptSerializer _Json = new() { MaxJsonLength = 32 * 1024 * 1024 };
        public bool Ready { get; private set; }
        public bool Dirty { get; set; }

        private TextWriter _Output;

        public void ForwardTo(TextWriter output)
        {
            this._Output = output;
            this.Ready = true;
        }

        public void Post(object message)
        {
            if (this.Ready && !this.IsDisposed)
            {
                var json = this._Json.Serialize(message);
                if (this._Output != null) this._Output.WriteLine(json);
                else this.CoreWebView2.PostWebMessageAsJson(json);
            }
        }

        public void Attach(Form form, Action start, Action<string, string> receive)
        {
            var background = form.BackColor;
            foreach (Control control in form.Controls) control.Hide();
            this.DefaultBackgroundColor = form.BackColor = Color.FromArgb(244, 246, 251);
            this.Dock = DockStyle.Fill;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MinimumSize = new Size(800, 560);
            var area = Screen.FromControl(form).WorkingArea;
            form.Size = new Size(Math.Min(1240, area.Width), Math.Min(840, area.Height));
            form.Controls.Add(this);
            this.BringToFront();
            form.FormClosing += (_, e) =>
            {
                if (this.Dirty && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = MessageBox.Show(form, "仍有未保存的更改，确定放弃并关闭吗？", "放弃更改",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes;
                }
            };

            var timeout = new Timer { Interval = 12000 };
            void Fallback()
            {
                if (this.Ready || this.IsDisposed || form.IsDisposed) return;
                timeout.Dispose();
                this.Dispose();
                form.BackColor = background;
                foreach (Control control in form.Controls) control.Show();
                start();
            }
            timeout.Tick += (_, _) => Fallback();
            form.FormClosed += (_, _) => timeout.Dispose();
            form.Shown += async (_, _) =>
            {
                try
                {
                    timeout.Start();
                    string folder = Path.Combine(Application.StartupPath, "ui");
                    if (!File.Exists(Path.Combine(folder, "index.html"))) { Fallback(); return; }
                    var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "SteamAchievementManager", "WebView2");
                    var environment = await CoreWebView2Environment.CreateAsync(null, profile);
                    if (this.IsDisposed) return;
                    await this.EnsureCoreWebView2Async(environment);
                    if (this.IsDisposed) return;
                    var core = this.CoreWebView2;
                    core.Settings.AreDefaultContextMenusEnabled = false;
                    core.Settings.AreBrowserAcceleratorKeysEnabled = false;
                    core.Settings.AreDevToolsEnabled = false;
                    core.Settings.IsStatusBarEnabled = false;
                    core.Settings.AreHostObjectsAllowed = false;
                    core.SetVirtualHostNameToFolderMapping("ui.sam.local", folder, CoreWebView2HostResourceAccessKind.Deny);
                    core.NavigationStarting += (_, e) => e.Cancel = e.Uri != Origin || this.Ready;
                    core.NewWindowRequested += (_, e) => e.Handled = true;
                    core.WebMessageReceived += async (_, e) =>
                    {
                        if (e.Source != Origin) return;
                        try
                        {
                            var message = this._Json.Deserialize<Command>(e.WebMessageAsJson);
                            // Return from the WebView event before opening native confirmation dialogs.
                            await System.Threading.Tasks.Task.Yield();
                            if (this.IsDisposed || form.IsDisposed) return;
                            if (!this.Ready && message.action == "ready")
                            {
                                timeout.Dispose();
                                this.Ready = true;
                                start();
                            }
                            else if (this.Ready && message.action == "dirty") this.Dirty = message.data == "true";
                            else if (this.Ready) receive(message.action, message.data);
                        }
                        catch (Exception ex)
                        {
                            this.Post(new { type = "error", message = ex.Message });
                        }
                    };
                    core.Navigate(Origin);
                }
                catch (Exception) { Fallback(); }
            };
        }

        internal sealed class Command
        {
            public string action { get; set; }
            public string data { get; set; }
        }
    }
}
