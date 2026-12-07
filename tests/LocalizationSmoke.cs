using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using SAM.API;
using SAM.API.Interfaces;
using SAM.API.Wrappers;

internal static class LocalizationSmoke
{
    private static readonly Assembly Game = Assembly.Load("SAM.Game");
    private static readonly Type KeyValue = Game.GetType("SAM.Game.KeyValue", true);
    private static readonly MethodInfo Localize = Game.GetType("SAM.Game.Manager", true)
        .GetMethod("GetLocalizedString", BindingFlags.Static | BindingFlags.NonPublic);
    private static int _Checks;

    private static void Equal(string expected, string actual)
    {
        if (expected != actual) throw new Exception($"Expected '{expected}', got '{actual}'");
        _Checks++;
    }

    private static object Node(string name, string value = null, params object[] children)
    {
        var node = Activator.CreateInstance(KeyValue);
        KeyValue.GetField("Name").SetValue(node, name);
        KeyValue.GetField("Value").SetValue(node, value);
        KeyValue.GetField("Valid").SetValue(node, true);
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(KeyValue));
        foreach (var child in children) list.Add(child);
        KeyValue.GetField("Children").SetValue(node, list);
        return node;
    }

    private static string Resolve(object node, string fallback = "ACH_ID") =>
        (string)Localize.Invoke(null, new[] { node, fallback });

    private static void CheckAchievements()
    {
        Equal("初次胜利", Resolve(Node("name", null,
            Node("english", "First win"), Node("tchinese", "初次勝利"), Node("schinese", "初次胜利"))));
        Equal("初次勝利", Resolve(Node("name", null,
            Node("schinese", ""), Node("tchinese", "初次勝利"), Node("english", "First win"))));
        Equal("First win", Resolve(Node("name", null,
            Node("schinese", "  "), Node("tchinese", "#unresolved"), Node("english", "First win"))));
        Equal("First win", Resolve(Node("name", "First win")));
        Equal("ACH_ID", Resolve(Node("name", "#unresolved")));
        Equal("ACH_ID", Resolve(Node("name")));
        Equal("", Resolve(Node("desc"), ""));
        Equal("完成第一局游戏。", Resolve(Node("desc", null, Node("schinese", "完成第一局游戏。")), ""));
        Equal("ACH_ID", Resolve(Activator.CreateInstance(KeyValue)));
    }

    private static void CheckGameNames()
    {
        var values = new Dictionary<string, string>();
        var requested = new List<string>();
        Func<IntPtr, uint, IntPtr, IntPtr, int, int> getAppData = (self, appId, key, output, capacity) =>
        {
            var path = Marshal.PtrToStringAnsi(key);
            requested.Add(path);
            if (!values.TryGetValue(path, out var value)) return 0;
            var bytes = Encoding.UTF8.GetBytes(value + "\0");
            Marshal.Copy(bytes, 0, output, bytes.Length);
            return bytes.Length;
        };

        // Seed the native dispatch cache so the real UTF-8 wrapper runs without loading Steam.
        var apps = new SteamApps001();
        var pointer = new IntPtr(1);
        var wrapper = typeof(NativeWrapper<ISteamApps001>);
        wrapper.GetField("Functions", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(apps, new ISteamApps001 { GetAppData = pointer });
        var cache = (Dictionary<IntPtr, Delegate>)wrapper
            .GetField("_FunctionCache", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(apps);
        cache.Add(pointer, getAppData);

        values["name"] = "Portal 2";
        values["name_localized/tchinese"] = "傳送門 2";
        values["name_localized/schinese"] = "传送门 2";
        Equal("传送门 2", apps.GetLocalizedAppName(620));
        Equal("name_localized/schinese", string.Join(",", requested));
        values["name_localized/schinese"] = " ";
        Equal("傳送門 2", apps.GetLocalizedAppName(620));
        values.Remove("name_localized/tchinese");
        Equal("Portal 2", apps.GetLocalizedAppName(620));
        values.Clear();
        Equal(null, apps.GetLocalizedAppName(620));
    }

    private static void CheckDisplayFallbacks()
    {
        var infoType = Assembly.Load("SAM.Picker").GetType("SAM.Picker.GameInfo", true);
        var game = Activator.CreateInstance(infoType, new object[] { 620u, "normal" });
        var name = infoType.GetProperty("Name");
        Equal("应用 620", (string)name.GetValue(game));
        name.SetValue(game, " ");
        Equal("应用 620", (string)name.GetValue(game));
        name.SetValue(game, "传送门 2");
        Equal("传送门 2", (string)name.GetValue(game));

        var statType = Game.GetType("SAM.Game.Stats.IntStatInfo", true);
        var stat = Activator.CreateInstance(statType);
        Equal("无", (string)statType.GetProperty("Extra").GetValue(stat));
        statType.GetProperty("IsIncrementOnly").SetValue(stat, true);
        statType.GetProperty("Permission").SetValue(stat, 3);
        Equal("只能增加, 受保护, 未知权限", (string)statType.GetProperty("Extra").GetValue(stat));
    }

    [STAThread]
    private static void Main()
    {
        CheckAchievements();
        CheckGameNames();
        CheckDisplayFallbacks();
        Console.WriteLine($"Passed {_Checks} localization checks (no Steam connection).");
    }
}
