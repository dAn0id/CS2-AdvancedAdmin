using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;

namespace CS2_SimpleAdmin_ServerBotManager;

public partial class CS2_SimpleAdmin_ServerBotManager
{
    /// <summary>
    /// Executes mp_restartgame with the specified delay in seconds.
    /// </summary>
    private void RestartGame(CCSPlayerController? caller, int seconds)
    {
        seconds = Math.Clamp(seconds, 1, 60);
        Server.ExecuteCommand($"mp_restartgame {seconds}");
        ShowActivityAndLog(caller, "sbm_admin_restartgame", $"css_advrestart {seconds}", seconds);
    }

    /// <summary>
    /// Sets mp_freezetime (seconds).
    /// </summary>
    private void SetFreezetime(CCSPlayerController? caller, int seconds)
    {
        seconds = Math.Max(0, seconds);
        Server.ExecuteCommand($"mp_freezetime {seconds}");
        ShowActivityAndLog(caller, "sbm_admin_freezetime", $"css_freezetime {seconds}", seconds);
    }

    /// <summary>
    /// Sets mp_buytime (seconds).
    /// </summary>
    private void SetBuytime(CCSPlayerController? caller, int seconds)
    {
        seconds = Math.Max(0, seconds);
        Server.ExecuteCommand($"mp_buytime {seconds}");
        ShowActivityAndLog(caller, "sbm_admin_buytime", $"css_buytime {seconds}", seconds);
    }

    /// <summary>
    /// Sets mp_limitteams (0 = unlimited).
    /// </summary>
    private void SetLimitteams(CCSPlayerController? caller, int value)
    {
        value = Math.Max(0, value);
        Server.ExecuteCommand($"mp_limitteams {value}");
        ShowActivityAndLog(caller, "sbm_admin_limitteams", $"css_limitteams {value}", value);
    }

    /// <summary>
    /// Sets mp_autoteambalance (0 = off, 1 = on).
    /// </summary>
    private void SetAutoteambalance(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"mp_autoteambalance {intVal}");

        var messageKey = enabled ? "sbm_admin_autoteambalance_on" : "sbm_admin_autoteambalance_off";
        ShowActivityAndLog(caller, messageKey, $"css_autoteambalance {intVal}");
    }

    /// <summary>
    /// Toggles mp_autoteambalance between 0 and 1.
    /// </summary>
    private void ToggleAutoteambalance(CCSPlayerController? caller)
    {
        var current = GetConVarBool("mp_autoteambalance", true);
        SetAutoteambalance(caller, !current);
    }

    /// <summary>
    /// Sets mp_roundtime (and optionally mp_roundtime_defuse + mp_roundtime_hostage) in minutes.
    /// </summary>
    private void SetRoundtime(CCSPlayerController? caller, float minutes)
    {
        if (minutes <= 0f)
            return;

        var formatted = FormatFloat(minutes);
        Server.ExecuteCommand($"mp_roundtime {formatted}");

        if (Config.SyncRoundtimeModeCvars)
        {
            Server.ExecuteCommand($"mp_roundtime_defuse {formatted}");
            Server.ExecuteCommand($"mp_roundtime_hostage {formatted}");
        }

        ShowActivityAndLog(caller, "sbm_admin_roundtime", $"css_roundtime {formatted}", formatted);
    }

    /// <summary>
    /// Sets mp_maxrounds (0 = unlimited).
    /// </summary>
    private void SetMaxrounds(CCSPlayerController? caller, int rounds)
    {
        rounds = Math.Max(0, rounds);
        Server.ExecuteCommand($"mp_maxrounds {rounds}");
        ShowActivityAndLog(caller, "sbm_admin_maxrounds", $"css_maxrounds {rounds}", rounds);
    }

    /// <summary>
    /// Sets mp_startmoney (and optionally raises mp_maxmoney if needed).
    /// </summary>
    private void SetStartmoney(CCSPlayerController? caller, int amount)
    {
        amount = Math.Max(0, amount);

        if (Config.AutoRaiseMaxMoney)
        {
            var currentMax = GetConVarInt("mp_maxmoney", 16000);
            if (amount > currentMax)
            {
                Server.ExecuteCommand($"mp_maxmoney {amount}");
            }
        }

        Server.ExecuteCommand($"mp_startmoney {amount}");
        ShowActivityAndLog(caller, "sbm_admin_startmoney", $"css_startmoney {amount}", amount);
    }

    /// <summary>
    /// Sets sv_airaccelerate.
    /// </summary>
    private void SetAiraccelerate(CCSPlayerController? caller, float value)
    {
        if (value < 0f)
            return;

        var formatted = FormatFloat(value);
        Server.ExecuteCommand($"sv_airaccelerate {formatted}");
        ShowActivityAndLog(caller, "sbm_admin_airaccelerate", $"css_airaccelerate {formatted}", formatted);
    }

    /// <summary>
    /// Sets mp_friendlyfire (0 = off, 1 = on).
    /// </summary>
    private void SetFriendlyFire(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"mp_friendlyfire {intVal}");

        var messageKey = enabled ? "sbm_admin_friendlyfire_on" : "sbm_admin_friendlyfire_off";
        ShowActivityAndLog(caller, messageKey, $"css_friendlyfire {intVal}");
    }

    /// <summary>
    /// Toggles mp_friendlyfire between 0 and 1.
    /// </summary>
    private void ToggleFriendlyFire(CCSPlayerController? caller)
    {
        var current = GetConVarBool("mp_friendlyfire", false);
        SetFriendlyFire(caller, !current);
    }

    private static bool IsAlltalkEnabled()
    {
        return GetConVarBool("sv_full_alltalk", false) || GetConVarBool("sv_alltalk", false);
    }

    /// <summary>
    /// Enables or disables full alltalk (sv_alltalk, sv_full_alltalk, sv_talk_enemy_living, sv_talk_enemy_dead).
    /// </summary>
    private void SetAlltalk(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"sv_alltalk {intVal}");
        Server.ExecuteCommand($"sv_full_alltalk {intVal}");
        Server.ExecuteCommand($"sv_talk_enemy_living {intVal}");
        Server.ExecuteCommand($"sv_talk_enemy_dead {intVal}");

        var messageKey = enabled ? "sbm_admin_alltalk_on" : "sbm_admin_alltalk_off";
        ShowActivityAndLog(caller, messageKey, $"css_alltalk {intVal}");
    }

    /// <summary>
    /// Toggles alltalk between off and on.
    /// </summary>
    private void ToggleAlltalk(CCSPlayerController? caller)
    {
        SetAlltalk(caller, !IsAlltalkEnabled());
    }

    /// <summary>
    /// Starts warmup (optionally setting mp_warmuptime first).
    /// </summary>
    private void StartWarmup(CCSPlayerController? caller, int? durationSeconds = null)
    {
        if (durationSeconds.HasValue && durationSeconds.Value > 0)
        {
            var seconds = Math.Clamp(durationSeconds.Value, 1, 3600);
            Server.ExecuteCommand($"mp_warmuptime {seconds}");
            Server.ExecuteCommand("mp_warmup_start");
            ShowActivityAndLog(caller, "sbm_admin_warmup_start_timed", $"css_warmup {seconds}", seconds);
            return;
        }

        Server.ExecuteCommand("mp_warmup_start");
        ShowActivityAndLog(caller, "sbm_admin_warmup_start", "css_warmup start");
    }

    /// <summary>
    /// Immediately ends warmup via mp_warmup_end.
    /// </summary>
    private void EndWarmup(CCSPlayerController? caller)
    {
        Server.ExecuteCommand("mp_warmup_end");
        ShowActivityAndLog(caller, "sbm_admin_warmup_end", "css_warmup end");
    }

    /// <summary>
    /// Sets mp_warmup_pausetimer (1 = paused, 0 = running).
    /// </summary>
    private void SetWarmupPause(CCSPlayerController? caller, bool paused)
    {
        var intVal = paused ? 1 : 0;
        Server.ExecuteCommand($"mp_warmup_pausetimer {intVal}");

        var messageKey = paused ? "sbm_admin_warmup_pause_on" : "sbm_admin_warmup_pause_off";
        ShowActivityAndLog(caller, messageKey, $"css_warmup {(paused ? "pause" : "unpause")}");
    }

    /// <summary>
    /// Toggles mp_warmup_pausetimer.
    /// </summary>
    private void ToggleWarmupPause(CCSPlayerController? caller)
    {
        var current = GetConVarBool("mp_warmup_pausetimer", false);
        SetWarmupPause(caller, !current);
    }

    /// <summary>
    /// Pauses the match at next freezetime via mp_pause_match.
    /// </summary>
    private void PauseMatch(CCSPlayerController? caller)
    {
        Server.ExecuteCommand("mp_pause_match");
        ShowActivityAndLog(caller, "sbm_admin_match_pause", "css_pause");
    }

    /// <summary>
    /// Unpauses the match via mp_unpause_match.
    /// </summary>
    private void UnpauseMatch(CCSPlayerController? caller)
    {
        Server.ExecuteCommand("mp_unpause_match");
        ShowActivityAndLog(caller, "sbm_admin_match_unpause", "css_unpause");
    }

    /// <summary>
    /// Sets sv_gravity.
    /// </summary>
    private void SetGravity(CCSPlayerController? caller, int gravity)
    {
        gravity = Math.Clamp(gravity, 1, 10000);
        Server.ExecuteCommand($"sv_gravity {gravity}");
        ShowActivityAndLog(caller, "sbm_admin_gravity", $"css_svgravity {gravity}", gravity);
    }

    private static bool IsBunnyhopEnabled()
    {
        return GetConVarBool("sv_autobunnyhopping", false);
    }

    /// <summary>
    /// Enables or disables auto-bunnyhopping (sv_enablebunnyhopping + sv_autobunnyhopping).
    /// </summary>
    private void SetBunnyhop(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"sv_enablebunnyhopping {intVal}");
        Server.ExecuteCommand($"sv_autobunnyhopping {intVal}");

        var messageKey = enabled ? "sbm_admin_bunnyhop_on" : "sbm_admin_bunnyhop_off";
        ShowActivityAndLog(caller, messageKey, $"css_bhop {intVal}");
    }

    /// <summary>
    /// Toggles auto-bunnyhopping.
    /// </summary>
    private void ToggleBunnyhop(CCSPlayerController? caller)
    {
        SetBunnyhop(caller, !IsBunnyhopEnabled());
    }

    /// <summary>
    /// Sets mp_buy_anywhere (0 = off, 1 = both teams, 2 = T only, 3 = CT only).
    /// </summary>
    private void SetBuyAnywhere(CCSPlayerController? caller, int mode)
    {
        mode = Math.Clamp(mode, 0, 3);
        Server.ExecuteCommand($"mp_buy_anywhere {mode}");

        var messageKey = mode switch
        {
            1 => "sbm_admin_buyanywhere_all",
            2 => "sbm_admin_buyanywhere_t",
            3 => "sbm_admin_buyanywhere_ct",
            _ => "sbm_admin_buyanywhere_off"
        };
        ShowActivityAndLog(caller, messageKey, $"css_buyanywhere {mode}");
    }

    private static bool TryParseBuyAnywhere(string input, out int mode)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "0":
            case "off":
            case "aus":
            case "none":
                mode = 0;
                return true;
            case "1":
            case "on":
            case "all":
            case "both":
            case "alle":
                mode = 1;
                return true;
            case "2":
            case "t":
            case "terrorist":
                mode = 2;
                return true;
            case "3":
            case "ct":
            case "counterterrorist":
                mode = 3;
                return true;
            default:
                mode = 0;
                return false;
        }
    }

    private string GetBuyAnywhereLabel(CCSPlayerController? player, int mode)
    {
        return mode switch
        {
            1 => TranslateForPlayer(player, "sbm_buyanywhere_all"),
            2 => TranslateForPlayer(player, "sbm_buyanywhere_t"),
            3 => TranslateForPlayer(player, "sbm_buyanywhere_ct"),
            _ => TranslateForPlayer(player, "sbm_state_off")
        };
    }

    /// <summary>
    /// Sets mp_timelimit in minutes (0 = unlimited).
    /// </summary>
    private void SetTimelimit(CCSPlayerController? caller, int minutes)
    {
        minutes = Math.Max(0, minutes);
        Server.ExecuteCommand($"mp_timelimit {minutes}");
        ShowActivityAndLog(caller, "sbm_admin_timelimit", $"css_timelimit {minutes}", minutes);
    }

    /// <summary>
    /// Sets sv_infinite_ammo (0 = off, 1 = infinite clip, 2 = infinite reserve).
    /// </summary>
    private void SetInfiniteAmmo(CCSPlayerController? caller, int mode)
    {
        mode = Math.Clamp(mode, 0, 2);
        Server.ExecuteCommand($"sv_infinite_ammo {mode}");

        var messageKey = mode switch
        {
            1 => "sbm_admin_infiniteammo_clip",
            2 => "sbm_admin_infiniteammo_reserve",
            _ => "sbm_admin_infiniteammo_off"
        };
        ShowActivityAndLog(caller, messageKey, $"css_infiniteammo {mode}");
    }

    private static bool TryParseInfiniteAmmo(string input, out int mode)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "0":
            case "off":
            case "aus":
                mode = 0;
                return true;
            case "1":
            case "on":
            case "clip":
            case "noreload":
                mode = 1;
                return true;
            case "2":
            case "reserve":
            case "reload":
                mode = 2;
                return true;
            default:
                mode = 0;
                return false;
        }
    }

    private string GetInfiniteAmmoLabel(CCSPlayerController? player, int mode)
    {
        return mode switch
        {
            1 => TranslateForPlayer(player, "sbm_infiniteammo_clip"),
            2 => TranslateForPlayer(player, "sbm_infiniteammo_reserve"),
            _ => TranslateForPlayer(player, "sbm_state_off")
        };
    }

    private static bool IsRespawnOnDeathEnabled()
    {
        return GetConVarBool("mp_respawn_on_death_ct", false) || GetConVarBool("mp_respawn_on_death_t", false);
    }

    /// <summary>
    /// Enables or disables mp_respawn_on_death_ct and mp_respawn_on_death_t.
    /// </summary>
    private void SetRespawnOnDeath(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"mp_respawn_on_death_ct {intVal}");
        Server.ExecuteCommand($"mp_respawn_on_death_t {intVal}");

        var messageKey = enabled ? "sbm_admin_respawnondeath_on" : "sbm_admin_respawnondeath_off";
        ShowActivityAndLog(caller, messageKey, $"css_respawnondeath {intVal}");
    }

    /// <summary>
    /// Toggles respawn on death for both teams.
    /// </summary>
    private void ToggleRespawnOnDeath(CCSPlayerController? caller)
    {
        SetRespawnOnDeath(caller, !IsRespawnOnDeathEnabled());
    }

    /// <summary>
    /// Sets sv_cheats (0 = off, 1 = on).
    /// </summary>
    private void SetCheats(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"sv_cheats {intVal}");

        var messageKey = enabled ? "sbm_admin_cheats_on" : "sbm_admin_cheats_off";
        ShowActivityAndLog(caller, messageKey, $"css_cheats {intVal}");
    }

    /// <summary>
    /// Toggles sv_cheats between 0 and 1.
    /// </summary>
    private void ToggleCheats(CCSPlayerController? caller)
    {
        var current = GetConVarBool("sv_cheats", false);
        SetCheats(caller, !current);
    }
}
