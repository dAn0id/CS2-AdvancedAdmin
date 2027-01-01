using CounterStrikeSharp.API.Modules.Extensions;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Menu;
using CounterStrikeSharp.API.Modules.Timers;
using Microsoft.Extensions.Logging;

namespace CS2_SimpleAdmin;

internal sealed class PanoramaMenu(string title, Action<CCSPlayerController>? back) : BaseMenu(title)
{
    internal Action<CCSPlayerController>? Back => back;
    internal Func<CCSPlayerController, bool> Allowed = _ => true;
    internal bool IsVote, Dashboard, Category;
    internal string Section = "";
    internal readonly Dictionary<ChatMenuOption, string> Icons = [];
    internal readonly HashSet<ChatMenuOption> Active = [];
    internal readonly HashSet<ChatMenuOption> Confirm = [];
    public override void Open(CCSPlayerController player) => Panorama.Open(player, this);
}

internal static class Panorama
{
    private const int Rows = PanoramaPage.Size;
    private static CCSCustomHudLayout? layout;
    private static readonly Dictionary<int, View> views = [];
    private static readonly Dictionary<(int Slot, string Section), int> pages = [];
    private static readonly string[] Icons = ["players", "admin", "server", "server_advanced", "bots", "fun", "module"];

    private sealed class View(CCSPlayerController player, PanoramaMenu menu)
    {
        public readonly ulong Owner = player.SteamID;
        public readonly PanoramaMenu Menu = menu;
        public readonly bool German = Menus.MenuText.Language(player).TwoLetterISOLanguageName == "de";
        public int Page;
        public int Pages => PanoramaPage.Count(Menu.MenuOptions.Count);
        public float Next = Server.CurrentTime + .18f;
        public float Deadline = Server.CurrentTime + 45;
        public ChatMenuOption? Pending;
        public readonly Dictionary<string, string> Sent = [];
        public string T(string en, string de) => German ? de : en;
        public bool Current(CCSPlayerController p) => Owner == p.SteamID && Server.CurrentTime < Deadline && Menu.Allowed(p);
    }

    internal static void Install(BasePlugin plugin)
    {
        plugin.RegisterListener<Listeners.OnCustomHudClicked>(Click);
        plugin.RegisterListener<Listeners.OnClientDisconnect>(Forget);
        plugin.RegisterListener<Listeners.OnMapEnd>(Reset);
        plugin.AddTimer(1f, Tick, TimerFlags.REPEAT);
        // Report transitions only. The installer doctor can read the server log without RCON.
        string? lastHealth = null;
        plugin.AddTimer(5f, () =>
        {
            var health = $"ready={CS2_SimpleAdmin.ServerLoaded} hud={(layout == null ? "idle" : layout.IsValid ? "spawned" : "invalid")}";
            if (health == lastHealth) return;
            plugin.Logger.LogInformation("AdvancedAdmin health pid={Pid} {Health}", Environment.ProcessId, health);
            lastHealth = health;
        }, TimerFlags.REPEAT);
        plugin.AddCommand("css_aa_status", "Panorama diagnostics (server console)", (p, cmd) =>
        {
            if (p != null) return;
            cmd.ReplyToCommand($"[CS2-AdvancedAdmin] {plugin.ModuleVersion} | CSS {typeof(BasePlugin).Assembly.GetName().Version} | " +
                $"Server ready: {CS2_SimpleAdmin.ServerLoaded} | HUD: {(layout is { IsValid: true } ? "spawned" : "idle")} | " +
                $"Open views: {views.Count} | Workshop: 3861642963");
        });
        plugin.AddCommand("css_adminclose", "Release the Panorama cursor", (p, _) => { if (p != null) Close(p); });
    }

    private static void Forget(int slot)
    {
        views.Remove(slot);
        foreach (var key in pages.Keys.Where(key => key.Slot == slot).ToArray()) pages.Remove(key);
    }

    internal static void Open(CCSPlayerController p, PanoramaMenu menu)
    {
        if (!p.IsValid || p.IsBot || p.IsHLTV || !menu.Allowed(p)) return;
        try
        {
            Close(p);
            if (layout is not { IsValid: true })
            {
                layout = Utilities.CreateEntityByName<CCSCustomHudLayout>("custom_hud_layout")
                    ?? throw new InvalidOperationException("Cannot create custom_hud_layout");
                layout.StrLayout = "panorama/layout/custom_game/advanced_admin.xml";
                layout.DispatchSpawn();
            }
            var v = views[p.Slot] = new(p, menu);
            if (menu.Category) v.Page = Math.Clamp(pages.GetValueOrDefault((p.Slot, menu.Section)), 0, v.Pages - 1);
            Render(p, v);
            layout.SetHasClassForPlayer(p, "aaWindow", "shown", true);
            layout.SetInputCaptureEnabled(p, true);
            if (!layout.IsInputCaptureEnabled(p)) throw new InvalidOperationException("Input capture unavailable");
        }
        catch (Exception ex) { Fail(p, ex); }
    }

    private static void Fail(CCSPlayerController p, Exception ex)
    {
        CS2_SimpleAdmin.Instance.Logger.LogError(ex, "AdvancedAdmin Panorama failed");
        Close(p);
        if (p.IsValid) p.PrintToChat("[AdvancedAdmin] Panorama unavailable. Check the server log and Workshop addon.");
    }

    internal static void Close(CCSPlayerController p)
    {
        if (!p.IsValid || !views.Remove(p.Slot, out var v) || v.Owner != p.SteamID || layout is not { IsValid: true }) return;
        try
        {
            layout.SetInputCaptureEnabled(p, false);
            layout.SetHasClassForPlayer(p, "aaWindow", "shown", false);
        }
        catch (Exception ex) { CS2_SimpleAdmin.Instance.Logger.LogWarning(ex, "Failed to close AdvancedAdmin"); }
    }

    internal static void EndVotes()
    {
        foreach (var (slot, v) in views.ToArray())
            if (v.Menu.IsVote && Utilities.GetPlayerFromSlot(slot) is { IsValid: true } p) Close(p);
    }

    internal static void Reset()
    {
        foreach (var slot in views.Keys.ToArray())
            if (Utilities.GetPlayerFromSlot(slot) is { IsValid: true } p) Close(p);
        views.Clear();
        pages.Clear();
        CS2_SimpleAdmin.VoteInProgress = false;
        CS2_SimpleAdmin.VoteAnswers.Clear();
        if (layout is { IsValid: true }) layout.Remove();
        layout = null;
    }

    private static void Tick()
    {
        foreach (var (slot, v) in views.ToArray())
        {
            var p = Utilities.GetPlayerFromSlot(slot);
            if (p is not { IsValid: true }) { views.Remove(slot); continue; }
            try
            {
                if (!v.Current(p) || layout is not { IsValid: true } || !layout.IsInputCaptureEnabled(p)) Close(p);
                else Stats(p, v);
            }
            catch (Exception ex) { Fail(p, ex); }
        }
    }

    private static void Click(CCSPlayerController p, CCSCustomHudLayout source, string id)
    {
        if (!p.IsValid || !source.IsValid || layout is not { IsValid: true } || source.Index != layout.Index ||
            !views.TryGetValue(p.Slot, out var v)) return;
        try
        {
            if (id == "aaClose" || !v.Current(p) || !layout.IsInputCaptureEnabled(p)) { Close(p); return; }
            if (Server.CurrentTime < v.Next) return;
            v.Next = Server.CurrentTime + .18f;
            v.Deadline = Server.CurrentTime + 45;
            var m = v.Menu;
            if (v.Pending is { } pending)
            {
                if (id == "aaCancel") { v.Pending = null; Render(p, v); }
                else if (id == "aaAccept" && !pending.Disabled && m.MenuOptions.Contains(pending))
                {
                    Close(p);
                    pending.OnSelect(p, pending);
                }
                return;
            }
            switch (id)
            {
                case "aaHome" when !m.IsVote && AdminManager.PlayerHasPermissions(p, "@css/generic"):
                    Menus.MenuManager.Instance.OpenMainMenu(p); return;
                case "aaBack" when m.Back != null: Close(p); m.Back(p); return;
                case "aaPrev" when v.Page > 0: v.Page--; Render(p, v); return;
                case "aaNext" when v.Page + 1 < v.Pages: v.Page++; Render(p, v); return;
            }
            int index = PanoramaPage.Index(id, v.Page, m.MenuOptions.Count);
            if (index < 0 || m.MenuOptions[index].Disabled) return;
            var item = m.MenuOptions[index];
            if (m.Confirm.Contains(item)) { v.Pending = item; Render(p, v); return; }
            Close(p);
            item.OnSelect(p, item);
        }
        catch (Exception ex) { Fail(p, ex); }
    }

    private static void Text(CCSPlayerController p, View v, string id, string value)
    {
        if (v.Sent.GetValueOrDefault(id) == value) return;
        layout!.SetDialogVariableStringForPlayer(p, id, "text", value);
        v.Sent[id] = value;
    }

    private static void Stats(CCSPlayerController p, View v)
    {
        var online = Utilities.GetPlayers().Where(x => x.IsValid && !x.IsHLTV).ToArray();
        int bots = online.Count(x => x.IsBot);
        Text(p, v, "aaPlayers", $"{online.Length - bots} / {Server.MaxPlayers}");
        Text(p, v, "aaBots", bots.ToString("D2"));
    }

    private static void Render(CCSPlayerController p, View v)
    {
        var m = v.Menu;
        if (m.Category) pages[(p.Slot, m.Section)] = v.Page;
        void Set(string id, string value) => Text(p, v, id, value);
        void Flag(string id, string name, bool on) => layout!.SetHasClassForPlayer(p, id, name, on);
        Stats(p, v);
        Set("aaMap", Server.MapName);
        Set("aaUser", p.PlayerName);
        Set("aaHumans", v.T("PLAYERS", "SPIELER"));
        Set("aaTitle", m.Dashboard ? v.T("Overview", "Übersicht") : m.Title);
        Set("aaSection", m.IsVote ? v.T("VOTE", "ABSTIMMUNG") : m.Section switch
        {
            "bots" => v.T("BOT CONTROL", "BOT-VERWALTUNG"),
            "server_advanced" => v.T("SERVER CONTROL", "SERVEREINSTELLUNGEN"),
            "players" => v.T("PLAYERS", "SPIELER"),
            "admin" => "ADMINS",
            "server" => "SERVER",
            _ => "ADVANCED ADMIN"
        });
        Set("aaBackText", Menus.MenuText.For(p, "sa_menu_back", v.T("Go back", "Zurück")));
        Set("aaHomeText", v.T("Overview", "Übersicht"));
        Set("aaPage", $"{v.Page + 1}   /   {v.Pages}");
        Set("aaEmpty", v.T("No entries available", "Keine Einträge verfügbar"));
        Flag("aaEmpty", "hidden", m.MenuOptions.Count != 0);
        Flag("aaBack", "hidden", m.Back == null);
        Flag("aaHome", "hidden", m.Dashboard || m.IsVote || !AdminManager.PlayerHasPermissions(p, "@css/generic"));
        Flag("aaPaging", "hidden", v.Pages == 1);
        Flag("aaPrev", "blocked", v.Page == 0);
        Flag("aaNext", "blocked", v.Page + 1 >= v.Pages);
        Flag("aaBody", "hidden", v.Pending != null);
        Flag("aaPrompt", "hidden", v.Pending == null);
        if (v.Pending != null)
        {
            Set("aaQuestion", v.T("Confirm action", "Aktion bestätigen"));
            Set("aaDetail", v.Pending.Text);
            Set("aaYes", v.T("Confirm", "Bestätigen"));
            Set("aaNo", v.T("Cancel", "Abbrechen"));
            return;
        }
        for (int i = 0; i < Rows; i++)
        {
            int index = v.Page * Rows + i;
            string row = $"aaPick{i}";
            Flag(row, "hidden", index >= m.MenuOptions.Count);
            if (index >= m.MenuOptions.Count) continue;
            var item = m.MenuOptions[index];
            bool active = m.Section is "bots" or "server_advanced" && item.Text.EndsWith(" *", StringComparison.Ordinal);
            Flag(row, "active", active || m.Active.Contains(item));
            Flag(row, "blocked", item.Disabled && !m.Active.Contains(item));
            Set($"aaName{i}", active ? item.Text[..^2] : item.Text);
            Set($"aaMark{i}", active || m.Active.Contains(item) ? "✓" : "›");
            Set($"aaNumber{i}", m.Dashboard ? "" : (index + 1).ToString("D2"));
            string icon = m.Icons.GetValueOrDefault(item) ?? "module";
            if (!Icons.Contains(icon)) icon = "module";
            foreach (var key in Icons) Flag($"aaIcon{i}", key, m.Dashboard && key == icon);
        }
    }
}
