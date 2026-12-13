using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SAM.Picker
{
    internal partial class GamePicker
    {
        private readonly WebShell _Web = new();
        private StreamWriter _GameInput;

        private object GameCard(GameInfo game) => new
        {
            id = game.Id, name = game.Name, original = game.OriginalName, kind = game.Type,
            cover = game.ImageUrl,
        };

        private void StopGame()
        {
            var input = this._GameInput;
            this._GameInput = null;
            this._Web.Dirty = false;
            try { input?.Dispose(); }
            catch (IOException) { }
        }

        private async void OpenGame(GameInfo game)
        {
            // Steam binds the App ID to a process. Only the picker owns a visible window.
            var start = new ProcessStartInfo(Path.Combine(Application.StartupPath, "SAM.Game.exe"),
                game.Id.ToString(CultureInfo.InvariantCulture) + " --embedded")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8,
            };
            StreamWriter input = null;
            try
            {
                using var process = Process.Start(start);
                input = new StreamWriter(process.StandardInput.BaseStream, new UTF8Encoding(false)) { AutoFlush = true };
                this._GameInput = input;
                this._Web.Post(new { type = "opened", id = game.Id });
                this._Web.Post(new { type = "loading", page = "game", id = game.Id, name = game.Name });
                while (await process.StandardOutput.ReadLineAsync() is string line)
                {
                    if (this._GameInput != input || this.IsDisposed) return;
                    this._Web.CoreWebView2.PostWebMessageAsJson(line);
                }
            }
            catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException) { }
            if (this.IsDisposed || this._GameInput != input) return;
            this.StopGame();
            this._Web.Post(new { type = "back", message = "游戏会话已断开，请确认 Steam 正在运行并重新打开游戏。" });
        }

        private void OnWebCommand(string action, string data)
        {
            if (this._GameInput != null)
            {
                if (action == "close")
                {
                    this.StopGame();
                    this._Web.Post(new { type = "back" });
                }
                else if (action is "save" or "refresh" or "reset")
                {
                    this._GameInput.WriteLine(new JavaScriptSerializer().Serialize(new { action, data }));
                }
                return;
            }
            if (action == "refresh")
            {
                this.AddGames();
                return;
            }
            if (action != "open" && action != "add") return;
            if (!uint.TryParse(data, out var id) || id == 0) throw new ArgumentException("请输入有效的 App ID。");
            if (action == "add" && !this._ListWorker.IsBusy)
            {
                this.AddGame(id, "normal");
                if (!this._Games.TryGetValue(id, out var card)) throw new InvalidOperationException("当前账号未拥有此游戏。");
                this._Web.Post(new { type = "added", game = this.GameCard(card) });
            }
            else if (action == "open" && this._Games.TryGetValue(id, out var game)) this.OpenGame(game);
        }
    }
}
