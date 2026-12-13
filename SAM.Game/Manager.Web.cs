using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using SAM.Game.Stats;

namespace SAM.Game
{
    internal partial class Manager
    {
        private readonly WebShell _Web = new();
        private bool _DataReady;
        private int _Revision;

        public void RunEmbedded()
        {
            using var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
            using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
            this._Web.ForwardTo(output);
            var json = new JavaScriptSerializer();
            _ = this.Handle;
            this.BeginInvoke(new Action(async () =>
            {
                try
                {
                    this.RefreshStats();
                    while (await Task.Run(input.ReadLine) is string line)
                    {
                        try
                        {
                            var command = json.Deserialize<WebShell.Command>(line);
                            this.OnWebCommand(command.action, command.data);
                        }
                        catch (Exception ex) { this._Web.Post(new { type = "error", message = ex.Message }); }
                    }
                }
                catch (IOException) { }
                finally { Application.ExitThread(); }
            }));
            Application.Run();
        }

        private void ShowGame()
        {
            this._DataReady = true;
            this._Web.Post(new
            {
                type = "game", revision = ++this._Revision,
                achievements = this._AchievementListView.Items.Cast<ListViewItem>().Select(item =>
                {
                    var a = (AchievementInfo)item.Tag;
                    return new
                    {
                        id = a.Id, name = item.Text, description = a.Description, unlocked = a.IsAchieved,
                        time = a.UnlockTime?.ToString("yyyy-MM-dd HH:mm"), locked = (a.Permission & 3) != 0,
                        icon = a.IsAchieved ? a.IconNormal : a.IconLocked,
                    };
                }).ToArray(),
                stats = this._Statistics.Select(s => new
                {
                    id = s.Id, name = s.DisplayName, value = s.Value is float f ? f.ToString("R", CultureInfo.InvariantCulture) : s.Value.ToString(),
                    integer = s is IntStatInfo, locked = (s.Permission & 2) != 0, extra = s.Extra,
                }).ToArray(),
            });
        }

        private sealed class Changes
        {
            public int revision { get; set; }
            public Dictionary<string, bool> achievements { get; set; }
            public Dictionary<string, string> stats { get; set; }
        }

        private void OnWebCommand(string action, string data)
        {
            if (action == "close") { this.Close(); return; }
            if (!this._ReloadButton.Enabled) return;
            if (action == "refresh") { this.RefreshStats(); return; }
            if (!this._DataReady) return;
            if (action == "reset") { this.OnResetAllStats(this, EventArgs.Empty); return; }
            if (action != "save") return;

            var patch = new JavaScriptSerializer().Deserialize<Changes>(data);
            if (patch.revision != this._Revision) throw new InvalidOperationException("数据已更新，请刷新后再试。");
            var items = this._AchievementListView.Items.Cast<ListViewItem>().ToDictionary(i => ((AchievementInfo)i.Tag).Id);
            var stats = this._Statistics.ToDictionary(s => s.Id);
            // Validate the entire batch before touching either editor or Steam.
            foreach (var pair in patch.achievements)
            {
                if (!items.TryGetValue(pair.Key, out var item) || (((AchievementInfo)item.Tag).Permission & 3) != 0)
                    throw new InvalidOperationException("无法修改此成就。");
            }
            foreach (var pair in patch.stats)
            {
                if (!stats.TryGetValue(pair.Key, out var stat) || (stat.Permission & 2) != 0)
                    throw new InvalidOperationException("无法修改此统计项。");
                bool valid = stat is IntStatInfo ? int.TryParse(pair.Value, out _) :
                    float.TryParse(pair.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) && !float.IsNaN(f) && !float.IsInfinity(f);
                if (!valid) throw new ArgumentException($"{stat.DisplayName} 的数值无效。");
            }
            foreach (var pair in patch.achievements) items[pair.Key].Checked = pair.Value;
            foreach (var pair in patch.stats) stats[pair.Key].Value = pair.Value;
            this.OnStore(this, EventArgs.Empty);
        }
    }
}
