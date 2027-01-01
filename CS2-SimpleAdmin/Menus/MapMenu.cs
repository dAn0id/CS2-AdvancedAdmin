using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using Microsoft.Extensions.Logging;

namespace CS2_SimpleAdmin.Menus;

internal static class MapMenu
{
    private static MapChoice[] _maps = [];
    private static Task<MapChoice[]>? _scan;

    internal static void Install(CS2_SimpleAdmin plugin)
    {
        var game = Server.GameDirectory;
        var cfg = plugin.Config;
        string mode = (cfg.MapDiscovery ?? "auto").Trim().ToLowerInvariant();
        if (mode is not ("auto" or "merge" or "manual"))
        {
            plugin.Logger.LogWarning("Unknown MapDiscovery setting, using manual lists only");
            mode = "manual";
        }

        // Filesystem work stays off the tick thread. Never call engine APIs on the worker.
        void Start()
        {
            if (_scan != null) return;
            List<string> defaults = [.. cfg.DefaultMaps ?? []];
            Dictionary<string, long?> workshop = new(cfg.WorkshopMaps ?? []);
            _scan = Task.Run(() => MapCatalog.Scan(game, mode, defaults, workshop,
                message => plugin.Logger.LogWarning("Map discovery: {Message}", message)));
        }

        string? lastGroups = null;
        plugin.AddTimer(5f, () =>
        {
            var categories = MenuManager.Instance.GetMenuCategories();
            var groups = string.Join(", ", categories.Values.Where(c => c.MenuFactories.Count > 0)
                .Select(c => c.Id).Order());
            if (groups == lastGroups) return;
            plugin.Logger.LogInformation("AdvancedAdmin menu categories: {Groups}", groups);
            lastGroups = groups;
        }, TimerFlags.REPEAT);
        Start();
        plugin.AddTimer(60f, Start, TimerFlags.REPEAT);
        bool initialized = false;
        plugin.AddTimer(1f, () =>
        {
            if (_scan is not { IsCompleted: true } scan) return;
            _scan = null;
            try
            {
                var maps = scan.GetAwaiter().GetResult();
                if (initialized && _maps.SequenceEqual(maps)) return;
                initialized = true;
                _maps = maps;
                plugin.Logger.LogInformation("AdvancedAdmin {Version} map catalog ({Mode}): {Groups}",
                    plugin.ModuleVersion, mode, string.Join(", ", maps.Where(Valid).GroupBy(x => x.Group).Select(x => $"{x.Key}={x.Count()}")));
            }
            catch (Exception ex) { plugin.Logger.LogError(ex, "Map discovery failed, keeping previous list"); }
        }, TimerFlags.REPEAT);
    }

    private static bool Valid(MapChoice map) => map.Group == MapGroup.Workshop || Server.IsMapValid(map.Target);

    internal static MenuBuilder Create(CCSPlayerController admin)
    {
        bool de = MenuText.Language(admin).TwoLetterISOLanguageName == "de";
        var menu = new MenuBuilder("sa_changemap", admin);
        var current = Server.MapName;
        foreach (var group in _maps.Where(Valid).GroupBy(m => m.Group).OrderBy(g => g.Key))
        {
            string title = group.Key switch
            {
                MapGroup.Defusal => de ? "Bombenentschärfung" : "Bomb Defusal",
                MapGroup.Hostage => de ? "Geiselrettung" : "Hostage Rescue",
                MapGroup.ArmsRace => de ? "Wettrüsten" : "Arms Race",
                MapGroup.Workshop => "Workshop",
                _ => de ? "Weitere Karten" : "Other Maps"
            };
            var maps = group.ToArray();
            menu.AddSubMenu($"{title} ({maps.Length})", () =>
            {
                var list = new MenuBuilder(title);
                var duplicates = maps.GroupBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var map in maps.OrderByDescending(m => m.IsCurrent(current)))
                {
                    bool active = map.IsCurrent(current);
                    var name = duplicates.Contains(map.Name) ? $"{map.Name} ({map.Target})" : map.Name;
                    if (active) name += de ? "  ·  Aktuell" : "  ·  Current";
                    list.AddOption(name, p =>
                    {
                        if (map.IsCurrent(Server.MapName) || !_maps.Contains(map) || !Valid(map)) return;
                        if (map.Group == MapGroup.Workshop) CS2_SimpleAdmin.Instance.ChangeWorkshopMap(p, map.Target);
                        else CS2_SimpleAdmin.Instance.ChangeMap(p, map.Target);
                    }, disabled: active);
                    if (active) list.LastActive();
                }
                return list;
            });
        }
        return menu;
    }
}
