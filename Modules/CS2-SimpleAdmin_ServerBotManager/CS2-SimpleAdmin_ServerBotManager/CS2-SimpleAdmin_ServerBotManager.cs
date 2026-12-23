using System.Globalization;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Capabilities;
using CounterStrikeSharp.API.Core.Translations;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Entities;
using CS2_SimpleAdminApi;
using Microsoft.Extensions.Logging;

namespace CS2_SimpleAdmin_ServerBotManager;

[MinimumApiVersion(369)]
public partial class CS2_SimpleAdmin_ServerBotManager : BasePlugin, IPluginConfig<Config>
{
    public const string BotCategoryId = "bots";
    public const string ServerCategoryId = "server_advanced";

    public Config Config { get; set; } = new();

    private ICS2_SimpleAdminApi? _sharedApi;
    private readonly PluginCapability<ICS2_SimpleAdminApi> _pluginCapability = new("simpleadmin:api");
    private readonly List<(string Name, CommandInfo.CommandCallback Callback)> _registeredCommands = [];
    private readonly List<(string CategoryId, string MenuId)> _registeredMenus = [];
    private bool _menusRegistered;
    private string _currentBotWeaponMode = "all";

    public override string ModuleName => "CS2-SimpleAdmin Server & Bot Manager";
    public override string ModuleVersion => "1.2.0";
    public override string ModuleAuthor => "CS2-SimpleAdmin Community";
    public override string ModuleDescription => "Advanced Bot Management and Server CVar Management module for CS2-SimpleAdmin";

    public void OnConfigParsed(Config config)
    {
        Config = config;
    }

    // Optional capability keeps this module compatible with the original SimpleAdmin core.
    private Func<CCSPlayerController, CultureInfo>? _menuLanguage;

    public override void OnAllPluginsLoaded(bool hotReload)
    {
        try
        {
            _menuLanguage = new PluginCapability<Func<CCSPlayerController, CultureInfo>>("advancedadmin:menu-language").Get();
        }
        catch (KeyNotFoundException) { _menuLanguage = null; }
        _sharedApi = _pluginCapability.Get();
        if (_sharedApi == null)
        {
            Logger.LogError("CS2-SimpleAdmin API not found - make sure CS2-SimpleAdmin is loaded!");
            return;
        }

        RegisterAllCommands();

        _sharedApi.OnSimpleAdminReady += RegisterAllMenus;
        RegisterAllMenus();
    }

    public override void Unload(bool hotReload)
    {
        foreach (var (name, callback) in _registeredCommands)
        {
            RemoveCommand(name, callback);
        }
        _registeredCommands.Clear();

        if (_sharedApi != null)
        {
            foreach (var (categoryId, menuId) in _registeredMenus)
            {
                _sharedApi.UnregisterMenu(categoryId, menuId);
            }
            _registeredMenus.Clear();

            _sharedApi.OnSimpleAdminReady -= RegisterAllMenus;
        }

        _menusRegistered = false;
    }

    private void RegisterCommandGroup(List<string> aliases, string description, CommandInfo.CommandCallback callback)
    {
        foreach (var alias in aliases)
        {
            if (string.IsNullOrWhiteSpace(alias))
                continue;

            var trimmed = alias.Trim();
            AddCommand(trimmed, description, callback);
            _registeredCommands.Add((trimmed, callback));
        }
    }

    private void RegisterAllCommands()
    {
        // Bot Management Commands
        RegisterCommandGroup(Config.BotFillCommands, "Fill the server with bots up to target total players", OnBotFillCommand);
        RegisterCommandGroup(Config.BotDeactivateCommands, "Deactivate bots (disable fill mode, set quota 0, kick all bots)", OnBotDeactivateCommand);
        RegisterCommandGroup(Config.BotAddCommands, "Add a bot (random or team-based)", OnBotAddCommand);
        RegisterCommandGroup(Config.BotKickCommands, "Kick a bot (random, all, or name-based)", OnBotKickCommand);
        RegisterCommandGroup(Config.BotKillCommands, "Kill all bots or a specific bot", OnBotKillCommand);
        RegisterCommandGroup(Config.BotJoinAfterPlayerCommands, "Toggle or set bot_join_after_player", OnBotJoinAfterPlayerCommand);
        RegisterCommandGroup(Config.BotDifficultyCommands, "Get or set bot_difficulty", OnBotDifficultyCommand);
        RegisterCommandGroup(Config.BotStopCommands, "Toggle or set bot_stop", OnBotStopCommand);
        RegisterCommandGroup(Config.BotChatterCommands, "Get or set bot_chatter", OnBotChatterCommand);
        RegisterCommandGroup(Config.BotWeaponsCommands, "Set bot weapon restriction mode", OnBotWeaponsCommand);

        // Server Management Commands
        RegisterCommandGroup(Config.RestartGameCommands, "Restart the game with optional delay", OnRestartGameCommand);
        RegisterCommandGroup(Config.FreezetimeCommands, "Get or set mp_freezetime", OnFreezetimeCommand);
        RegisterCommandGroup(Config.BuytimeCommands, "Get or set mp_buytime", OnBuytimeCommand);
        RegisterCommandGroup(Config.LimitteamsCommands, "Get or set mp_limitteams", OnLimitteamsCommand);
        RegisterCommandGroup(Config.AutoteambalanceCommands, "Toggle or set mp_autoteambalance", OnAutoteambalanceCommand);
        RegisterCommandGroup(Config.RoundtimeCommands, "Get or set mp_roundtime", OnRoundtimeCommand);
        RegisterCommandGroup(Config.MaxroundsCommands, "Get or set mp_maxrounds", OnMaxroundsCommand);
        RegisterCommandGroup(Config.StartmoneyCommands, "Get or set mp_startmoney", OnStartmoneyCommand);
        RegisterCommandGroup(Config.AiraccelerateCommands, "Get or set sv_airaccelerate", OnAiraccelerateCommand);
        RegisterCommandGroup(Config.FriendlyFireCommands, "Toggle or set mp_friendlyfire", OnFriendlyFireCommand);
        RegisterCommandGroup(Config.AlltalkCommands, "Toggle or set alltalk voice chat", OnAlltalkCommand);
        RegisterCommandGroup(Config.WarmupCommands, "Control warmup (start, end, pause, unpause, or duration)", OnWarmupCommand);
        RegisterCommandGroup(Config.MatchPauseCommands, "Pause or unpause the match", OnMatchPauseCommand);
        RegisterCommandGroup(Config.GravityCommands, "Get or set sv_gravity", OnGravityCommand);
        RegisterCommandGroup(Config.BunnyhopCommands, "Toggle or set auto-bunnyhopping", OnBunnyhopCommand);
        RegisterCommandGroup(Config.BuyAnywhereCommands, "Get or set mp_buy_anywhere", OnBuyAnywhereCommand);
        RegisterCommandGroup(Config.TimelimitCommands, "Get or set mp_timelimit", OnTimelimitCommand);
        RegisterCommandGroup(Config.InfiniteAmmoCommands, "Get or set sv_infinite_ammo", OnInfiniteAmmoCommand);
        RegisterCommandGroup(Config.RespawnOnDeathCommands, "Toggle or set respawn on death for both teams", OnRespawnOnDeathCommand);
        RegisterCommandGroup(Config.CheatsCommands, "Toggle or set sv_cheats", OnCheatsCommand);
    }

    private void RegisterMenuIfEnabled(
        string categoryId,
        string menuId,
        string translationKey,
        Func<CCSPlayerController, MenuContext, object> factory,
        string permission,
        List<string> commandAliases)
    {
        if (_sharedApi == null || commandAliases.Count == 0)
            return;

        var primaryCommand = commandAliases[0];
        _sharedApi.RegisterMenu(categoryId, menuId, translationKey, factory, permission, primaryCommand, Localizer!);
        _registeredMenus.Add((categoryId, menuId));
    }

    private void RegisterAllMenus()
    {
        if (_sharedApi == null || _menusRegistered)
            return;

        try
        {
            // Bot Management Category
            _sharedApi.RegisterMenuCategory(BotCategoryId, "sbm_category_bots", Config.BotPermission, Localizer!);
            RegisterMenuIfEnabled(BotCategoryId, "bot_fill", "sbm_menu_bot_fill", CreateBotFillMenu, Config.BotPermission, Config.BotFillCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_deactivate", "sbm_menu_bot_deactivate", CreateBotDeactivateMenu, Config.BotPermission, Config.BotDeactivateCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_add", "sbm_menu_bot_add", CreateBotAddMenu, Config.BotPermission, Config.BotAddCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_kick", "sbm_menu_bot_kick", CreateBotKickMenu, Config.BotPermission, Config.BotKickCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_kill", "sbm_menu_bot_kill", CreateBotKillMenu, Config.BotPermission, Config.BotKillCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_join_after_player", "sbm_menu_bot_join_after_player", CreateBotJoinAfterPlayerMenu, Config.BotPermission, Config.BotJoinAfterPlayerCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_difficulty", "sbm_menu_bot_difficulty", CreateBotDifficultyMenu, Config.BotPermission, Config.BotDifficultyCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_stop", "sbm_menu_bot_stop", CreateBotStopMenu, Config.BotPermission, Config.BotStopCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_chatter", "sbm_menu_bot_chatter", CreateBotChatterMenu, Config.BotPermission, Config.BotChatterCommands);
            RegisterMenuIfEnabled(BotCategoryId, "bot_weapons", "sbm_menu_bot_weapons", CreateBotWeaponsMenu, Config.BotPermission, Config.BotWeaponsCommands);

            // Advanced Server Management Category
            _sharedApi.RegisterMenuCategory(ServerCategoryId, "sbm_category_server", Config.ServerPermission, Localizer!);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_restart", "sbm_menu_restartgame", CreateRestartGameMenu, Config.ServerPermission, Config.RestartGameCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_warmup", "sbm_menu_warmup", CreateWarmupMenu, Config.ServerPermission, Config.WarmupCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_matchpause", "sbm_menu_matchpause", CreateMatchPauseMenu, Config.ServerPermission, Config.MatchPauseCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_friendlyfire", "sbm_menu_friendlyfire", CreateFriendlyFireMenu, Config.ServerPermission, Config.FriendlyFireCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_alltalk", "sbm_menu_alltalk", CreateAlltalkMenu, Config.ServerPermission, Config.AlltalkCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_freezetime", "sbm_menu_freezetime", CreateFreezetimeMenu, Config.ServerPermission, Config.FreezetimeCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_buytime", "sbm_menu_buytime", CreateBuytimeMenu, Config.ServerPermission, Config.BuytimeCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_buyanywhere", "sbm_menu_buyanywhere", CreateBuyAnywhereMenu, Config.ServerPermission, Config.BuyAnywhereCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_limitteams", "sbm_menu_limitteams", CreateLimitteamsMenu, Config.ServerPermission, Config.LimitteamsCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_autoteambalance", "sbm_menu_autoteambalance", CreateAutoteambalanceMenu, Config.ServerPermission, Config.AutoteambalanceCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_roundtime", "sbm_menu_roundtime", CreateRoundtimeMenu, Config.ServerPermission, Config.RoundtimeCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_maxrounds", "sbm_menu_maxrounds", CreateMaxroundsMenu, Config.ServerPermission, Config.MaxroundsCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_timelimit", "sbm_menu_timelimit", CreateTimelimitMenu, Config.ServerPermission, Config.TimelimitCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_startmoney", "sbm_menu_startmoney", CreateStartmoneyMenu, Config.ServerPermission, Config.StartmoneyCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_infiniteammo", "sbm_menu_infiniteammo", CreateInfiniteAmmoMenu, Config.ServerPermission, Config.InfiniteAmmoCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_respawnondeath", "sbm_menu_respawnondeath", CreateRespawnOnDeathMenu, Config.ServerPermission, Config.RespawnOnDeathCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_gravity", "sbm_menu_gravity", CreateGravityMenu, Config.ServerPermission, Config.GravityCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_airaccelerate", "sbm_menu_airaccelerate", CreateAiraccelerateMenu, Config.ServerPermission, Config.AiraccelerateCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_bunnyhop", "sbm_menu_bunnyhop", CreateBunnyhopMenu, Config.ServerPermission, Config.BunnyhopCommands);
            RegisterMenuIfEnabled(ServerCategoryId, "srv_cheats", "sbm_menu_cheats", CreateCheatsMenu, Config.ServerPermission, Config.CheatsCommands);

            _menusRegistered = true;
            Logger.LogInformation("Server & Bot Manager menus registered successfully!");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to register Server & Bot Manager menus");
        }
    }

    // =================================
    // SHARED HELPERS
    // =================================

    private bool HasPermission(CCSPlayerController? caller, CommandInfo command, string primaryCommandName, string defaultPermission)
    {
        if (caller == null)
            return true;

        if (!caller.IsValid)
            return false;

        var steamId = new SteamID(caller.SteamID);
        bool allowed;

        if (AdminManager.CommandIsOverriden(primaryCommandName))
        {
            var overridden = AdminManager.GetPermissionOverrides(primaryCommandName);
            allowed = AdminManager.PlayerHasPermissions(steamId, overridden);
        }
        else
        {
            allowed = AdminManager.PlayerHasPermissions(steamId, defaultPermission);
        }

        if (!allowed)
        {
            ReplyLocalized(caller, command, "sbm_no_permission");
        }

        return allowed;
    }

    private string TranslateForPlayer(CCSPlayerController? player, string key, params object[] args)
    {
        if (Localizer == null)
            return key;

        if (player != null && player.IsValid)
        {
            using (new WithTemporaryCulture(_menuLanguage?.Invoke(player) ?? player.GetLanguage()))
            {
                return args.Length > 0 ? Localizer[key, args] : Localizer[key];
            }
        }

        return args.Length > 0 ? Localizer[key, args] : Localizer[key];
    }

    private void ReplyLocalized(CCSPlayerController? caller, CommandInfo? command, string key, params object[] args)
    {
        var prefix = TranslateForPlayer(caller, "sbm_prefix");
        var message = $"{prefix}{TranslateForPlayer(caller, key, args)}";

        if (command != null)
        {
            command.ReplyToCommand(message);
        }
        else if (caller != null && caller.IsValid)
        {
            caller.PrintToChat(message);
        }
        else
        {
            Server.PrintToConsole(message);
        }
    }

    private void ShowActivityAndLog(CCSPlayerController? caller, string messageKey, string logCommand, params object[] extraArgs)
    {
        var callerName = caller?.PlayerName ?? "Console";

        var args = new object[extraArgs.Length + 1];
        args[0] = "CALLER";
        Array.Copy(extraArgs, 0, args, 1, extraArgs.Length);

        if (caller == null)
        {
            Logger.LogInformation("Executed: {Command}", logCommand);
        }

        if (_sharedApi != null)
        {
            if (caller == null || !_sharedApi.IsAdminSilent(caller))
            {
                if (Localizer != null)
                {
                    _sharedApi.ShowAdminActivityLocalized(Localizer, messageKey, callerName, false, args);
                }
                else
                {
                    _sharedApi.ShowAdminActivity(messageKey, callerName, false, args);
                }
            }

            _sharedApi.LogCommand(caller, logCommand);
        }
    }

    private static bool TryParseBoolArg(string input, out bool value)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "1":
            case "on":
            case "true":
            case "yes":
            case "an":
            case "ein":
                value = true;
                return true;
            case "0":
            case "off":
            case "false":
            case "no":
            case "aus":
                value = false;
                return true;
            default:
                value = false;
                return false;
        }
    }

    private static bool TryParseFloatArg(string input, out float value)
    {
        var normalized = input.Trim().Replace(',', '.');
        return float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static string FormatFloat(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static bool GetConVarBool(string cvarName, bool fallback = false)
    {
        var cvar = ConVar.Find(cvarName);
        if (cvar == null)
            return fallback;

        return cvar.Type switch
        {
            ConVarType.Bool => cvar.GetPrimitiveValue<bool>(),
            ConVarType.Int16 => cvar.GetPrimitiveValue<short>() != 0,
            ConVarType.UInt16 => cvar.GetPrimitiveValue<ushort>() != 0,
            ConVarType.Int32 => cvar.GetPrimitiveValue<int>() != 0,
            ConVarType.UInt32 => cvar.GetPrimitiveValue<uint>() != 0,
            ConVarType.Int64 => cvar.GetPrimitiveValue<long>() != 0,
            ConVarType.UInt64 => cvar.GetPrimitiveValue<ulong>() != 0,
            ConVarType.Float32 => MathF.Abs(cvar.GetPrimitiveValue<float>()) > 0.0001f,
            ConVarType.Float64 => Math.Abs(cvar.GetPrimitiveValue<double>()) > 0.0001d,
            ConVarType.String => TryParseBoolArg(cvar.StringValue, out var parsed) ? parsed : fallback,
            _ => fallback
        };
    }

    private static int GetConVarInt(string cvarName, int fallback = 0)
    {
        var cvar = ConVar.Find(cvarName);
        if (cvar == null)
            return fallback;

        return cvar.Type switch
        {
            ConVarType.Bool => cvar.GetPrimitiveValue<bool>() ? 1 : 0,
            ConVarType.Int16 => cvar.GetPrimitiveValue<short>(),
            ConVarType.UInt16 => cvar.GetPrimitiveValue<ushort>(),
            ConVarType.Int32 => cvar.GetPrimitiveValue<int>(),
            ConVarType.UInt32 => (int)cvar.GetPrimitiveValue<uint>(),
            ConVarType.Int64 => (int)cvar.GetPrimitiveValue<long>(),
            ConVarType.UInt64 => (int)cvar.GetPrimitiveValue<ulong>(),
            ConVarType.Float32 => (int)MathF.Round(cvar.GetPrimitiveValue<float>()),
            ConVarType.Float64 => (int)Math.Round(cvar.GetPrimitiveValue<double>()),
            ConVarType.String => int.TryParse(cvar.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback,
            _ => fallback
        };
    }

    private static float GetConVarFloat(string cvarName, float fallback = 0f)
    {
        var cvar = ConVar.Find(cvarName);
        if (cvar == null)
            return fallback;

        return cvar.Type switch
        {
            ConVarType.Bool => cvar.GetPrimitiveValue<bool>() ? 1f : 0f,
            ConVarType.Int16 => cvar.GetPrimitiveValue<short>(),
            ConVarType.UInt16 => cvar.GetPrimitiveValue<ushort>(),
            ConVarType.Int32 => cvar.GetPrimitiveValue<int>(),
            ConVarType.UInt32 => cvar.GetPrimitiveValue<uint>(),
            ConVarType.Int64 => cvar.GetPrimitiveValue<long>(),
            ConVarType.UInt64 => cvar.GetPrimitiveValue<ulong>(),
            ConVarType.Float32 => cvar.GetPrimitiveValue<float>(),
            ConVarType.Float64 => (float)cvar.GetPrimitiveValue<double>(),
            ConVarType.String => float.TryParse(cvar.StringValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback,
            _ => fallback
        };
    }

    private static string GetConVarString(string cvarName, string fallback = "")
    {
        var cvar = ConVar.Find(cvarName);
        if (cvar == null)
            return fallback;

        var value = cvar.StringValue;
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
