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
}
