using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace CS2_SimpleAdmin_ServerBotManager;

public class Config : IBasePluginConfig
{
    [JsonPropertyName("ConfigVersion")]
    public int Version { get; set; } = 1;

    // Permissions (default: @css/root)
    public string BotPermission { get; set; } = "@css/root";
    public string ServerPermission { get; set; } = "@css/root";

    // Behavior settings
    public int BotFillTargetCount { get; set; } = 10;
    public int DefaultRestartDelay { get; set; } = 2;
    public bool SyncRoundtimeModeCvars { get; set; } = true;
    public bool AutoRaiseMaxMoney { get; set; } = true;

    // Menu value presets
    public List<int> BotFillPresets { get; set; } = [0, 6, 8, 10, 12, 16, 20];
    public List<int> BotDifficultyPresets { get; set; } = [0, 1, 2, 3];
    public List<int> RestartGamePresets { get; set; } = [1, 2, 3, 5, 10];
    public List<int> FreezetimePresets { get; set; } = [0, 1, 3, 5, 10, 15];
    public List<int> BuytimePresets { get; set; } = [0, 15, 20, 30, 45, 60, 90, 180];
    public List<int> LimitteamsPresets { get; set; } = [0, 1, 2, 3, 5];
    public List<float> RoundtimePresets { get; set; } = [1.5f, 1.92f, 2f, 3f, 5f, 10f, 15f];
    public List<int> MaxroundsPresets { get; set; } = [0, 12, 16, 24, 30, 50];
    public List<int> StartmoneyPresets { get; set; } = [0, 800, 1600, 5000, 10000, 16000];
    public List<float> AiracceleratePresets { get; set; } = [12f, 50f, 100f, 150f, 500f, 1000f];
    public List<int> GravityPresets { get; set; } = [100, 200, 400, 600, 800, 1000];
    public List<int> TimelimitPresets { get; set; } = [0, 15, 20, 30, 45, 60];

    // Bot management commands (empty list disables command & menu entry)
    public List<string> BotFillCommands { get; set; } = ["css_botfill", "css_fillbots"];
    public List<string> BotDeactivateCommands { get; set; } = ["css_botdeactivate", "css_deactivatebots", "css_nobots"];
    public List<string> BotAddCommands { get; set; } = ["css_botadd", "css_addbot"];
    public List<string> BotKickCommands { get; set; } = ["css_botkick", "css_kickbot"];
    public List<string> BotKillCommands { get; set; } = ["css_botkill", "css_killbot", "css_killbots"];
    public List<string> BotJoinAfterPlayerCommands { get; set; } = ["css_botjoinafterplayer", "css_bjap"];
    public List<string> BotDifficultyCommands { get; set; } = ["css_botdifficulty", "css_botdiff"];
    public List<string> BotStopCommands { get; set; } = ["css_botstop", "css_botfreeze"];
    public List<string> BotChatterCommands { get; set; } = ["css_botchatter", "css_botradio"];
    public List<string> BotWeaponsCommands { get; set; } = ["css_botweapons", "css_botweapon"];

    // Server management commands (empty list disables command & menu entry)
    public List<string> RestartGameCommands { get; set; } = ["css_advrestart", "css_restartround"];
    public List<string> FreezetimeCommands { get; set; } = ["css_freezetime", "css_ft"];
    public List<string> BuytimeCommands { get; set; } = ["css_buytime", "css_bt"];
    public List<string> LimitteamsCommands { get; set; } = ["css_limitteams", "css_lt"];
    public List<string> AutoteambalanceCommands { get; set; } = ["css_autoteambalance", "css_atb"];
    public List<string> RoundtimeCommands { get; set; } = ["css_roundtime", "css_rt"];
    public List<string> MaxroundsCommands { get; set; } = ["css_maxrounds", "css_mr"];
    public List<string> StartmoneyCommands { get; set; } = ["css_startmoney", "css_sm"];
    public List<string> AiraccelerateCommands { get; set; } = ["css_airaccelerate", "css_aa"];
    public List<string> FriendlyFireCommands { get; set; } = ["css_friendlyfire", "css_ff"];
    public List<string> AlltalkCommands { get; set; } = ["css_alltalk", "css_at"];
    public List<string> WarmupCommands { get; set; } = ["css_warmup", "css_endwarmup"];
    public List<string> MatchPauseCommands { get; set; } = ["css_matchpause", "css_pause", "css_unpause"];
    public List<string> GravityCommands { get; set; } = ["css_svgravity", "css_servergravity", "css_grav"];
    public List<string> BunnyhopCommands { get; set; } = ["css_bhop", "css_autobhop", "css_bunnyhop"];
    public List<string> BuyAnywhereCommands { get; set; } = ["css_buyanywhere", "css_ba"];
    public List<string> TimelimitCommands { get; set; } = ["css_timelimit", "css_tl"];
    public List<string> InfiniteAmmoCommands { get; set; } = ["css_infiniteammo", "css_ammo"];
    public List<string> RespawnOnDeathCommands { get; set; } = ["css_respawnondeath", "css_autorespawn", "css_rod"];
    public List<string> CheatsCommands { get; set; } = ["css_cheats", "css_svcheats"];
}
