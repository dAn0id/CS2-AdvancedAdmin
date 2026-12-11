using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace CS2_SimpleAdmin_ServerBotManager;

public partial class CS2_SimpleAdmin_ServerBotManager
{
    private static string PrimaryOrDefault(List<string> aliases, string fallback) =>
        aliases.Count > 0 ? aliases[0] : fallback;

    // =================================
    // BOT MANAGEMENT COMMANDS
    // =================================

    private void OnBotFillCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotFillCommands, "css_botfill"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            FillBots(caller, Config.BotFillTargetCount);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var targetCount) || targetCount < 0 || targetCount > 64)
        {
            ReplyLocalized(caller, command, "sbm_usage_bot_fill", command.GetArg(0));
            return;
        }

        FillBots(caller, targetCount);
    }

    private void OnBotDeactivateCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotDeactivateCommands, "css_botdeactivate"), Config.BotPermission))
            return;

        DeactivateBots(caller);
    }

    private void OnBotAddCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotAddCommands, "css_botadd"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            AddBot(caller, BotAddTeam.Random, 1);
            return;
        }

        var arg1 = command.GetArg(1).Trim().ToLowerInvariant();
        var team = BotAddTeam.Random;
        var count = 1;

        if (int.TryParse(arg1, out var directCount))
        {
            if (directCount < 1 || directCount > 20)
            {
                ReplyLocalized(caller, command, "sbm_usage_bot_add", command.GetArg(0));
                return;
            }

            count = directCount;
        }
        else
        {
            switch (arg1)
            {
                case "ct":
                case "counterterrorist":
                case "counter-terrorist":
                    team = BotAddTeam.CounterTerrorist;
                    break;
                case "t":
                case "terrorist":
                    team = BotAddTeam.Terrorist;
                    break;
                case "random":
                case "r":
                case "any":
                    team = BotAddTeam.Random;
                    break;
                default:
                    ReplyLocalized(caller, command, "sbm_usage_bot_add", command.GetArg(0));
                    return;
            }

            if (command.ArgCount >= 3)
            {
                if (!int.TryParse(command.GetArg(2), out count) || count < 1 || count > 20)
                {
                    ReplyLocalized(caller, command, "sbm_usage_bot_add", command.GetArg(0));
                    return;
                }
            }
        }

        AddBot(caller, team, count);
    }

    private void OnBotKickCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotKickCommands, "css_botkick"), Config.BotPermission))
            return;

        var argString = command.ArgString.Trim();
        if (string.IsNullOrEmpty(argString) || argString.Equals("random", StringComparison.OrdinalIgnoreCase))
        {
            KickRandomBot(caller, command);
            return;
        }

        if (argString.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            KickAllBots(caller, command);
            return;
        }

        // Check exact bot name first before treating "ct"/"t" as team shorthand
        var exactBot = GetActiveBots().FirstOrDefault(b => b.PlayerName.Equals(argString, StringComparison.OrdinalIgnoreCase));
        if (exactBot != null)
        {
            KickSpecificBot(caller, exactBot, command);
            return;
        }

        if (argString.Equals("ct", StringComparison.OrdinalIgnoreCase))
        {
            KickRandomBot(caller, command, CsTeam.CounterTerrorist);
            return;
        }

        if (argString.Equals("t", StringComparison.OrdinalIgnoreCase))
        {
            KickRandomBot(caller, command, CsTeam.Terrorist);
            return;
        }

        var bot = FindBotByName(argString, caller, command);
        if (bot != null)
        {
            KickSpecificBot(caller, bot, command);
        }
    }

    private void OnBotKillCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotKillCommands, "css_botkill"), Config.BotPermission))
            return;

        var argString = command.ArgString.Trim();
        if (string.IsNullOrEmpty(argString) || argString.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            KillAllBots(caller, command);
            return;
        }

        var exactBot = GetActiveBots().FirstOrDefault(b => b.PlayerName.Equals(argString, StringComparison.OrdinalIgnoreCase));
        if (exactBot != null)
        {
            KillSpecificBot(caller, exactBot, command);
            return;
        }

        if (argString.Equals("ct", StringComparison.OrdinalIgnoreCase))
        {
            KillAllBots(caller, command, CsTeam.CounterTerrorist);
            return;
        }

        if (argString.Equals("t", StringComparison.OrdinalIgnoreCase))
        {
            KillAllBots(caller, command, CsTeam.Terrorist);
            return;
        }

        var bot = FindBotByName(argString, caller, command);
        if (bot != null)
        {
            KillSpecificBot(caller, bot, command);
        }
    }

    private void OnBotJoinAfterPlayerCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotJoinAfterPlayerCommands, "css_botjoinafterplayer"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleBotJoinAfterPlayer(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetBotJoinAfterPlayer(caller, enabled);
    }

    private void OnBotDifficultyCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotDifficultyCommands, "css_botdifficulty"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("bot_difficulty");
            var label = $"{current} ({GetBotDifficultyLabel(caller, current)})";
            ReplyLocalized(caller, command, "sbm_current_cvar", "bot_difficulty", label);
            return;
        }

        if (!TryParseBotDifficulty(command.GetArg(1), out var difficulty))
        {
            ReplyLocalized(caller, command, "sbm_usage_bot_difficulty", command.GetArg(0));
            return;
        }

        SetBotDifficulty(caller, difficulty);
    }

    private void OnBotStopCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotStopCommands, "css_botstop"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleBotStop(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetBotStop(caller, enabled);
    }

    private void OnBotChatterCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotChatterCommands, "css_botchatter"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarString("bot_chatter", "normal");
            ReplyLocalized(caller, command, "sbm_current_cvar", "bot_chatter", current);
            return;
        }

        if (!TryNormalizeBotChatter(command.GetArg(1), out var mode))
        {
            ReplyLocalized(caller, command, "sbm_usage_bot_chatter", command.GetArg(0));
            return;
        }

        SetBotChatter(caller, mode);
    }

    private void OnBotWeaponsCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BotWeaponsCommands, "css_botweapons"), Config.BotPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ReplyLocalized(caller, command, "sbm_usage_bot_weapons", command.GetArg(0));
            return;
        }

        if (!TryNormalizeBotWeapons(command.GetArg(1), out var mode))
        {
            ReplyLocalized(caller, command, "sbm_usage_bot_weapons", command.GetArg(0));
            return;
        }

        SetBotWeapons(caller, mode);
    }

    // =================================
    // SERVER MANAGEMENT COMMANDS
    // =================================

    private void OnRestartGameCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.RestartGameCommands, "css_advrestart"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            RestartGame(caller, Config.DefaultRestartDelay);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var seconds) || seconds < 1 || seconds > 60)
        {
            ReplyLocalized(caller, command, "sbm_usage_restartgame", command.GetArg(0));
            return;
        }

        RestartGame(caller, seconds);
    }

    private void OnFreezetimeCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.FreezetimeCommands, "css_freezetime"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_freezetime");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_freezetime", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var seconds) || seconds < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetFreezetime(caller, seconds);
    }

    private void OnBuytimeCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BuytimeCommands, "css_buytime"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_buytime");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_buytime", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var seconds) || seconds < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetBuytime(caller, seconds);
    }

    private void OnLimitteamsCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.LimitteamsCommands, "css_limitteams"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_limitteams");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_limitteams", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var value) || value < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetLimitteams(caller, value);
    }

    private void OnAutoteambalanceCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.AutoteambalanceCommands, "css_autoteambalance"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleAutoteambalance(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetAutoteambalance(caller, enabled);
    }

    private void OnRoundtimeCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.RoundtimeCommands, "css_roundtime"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = FormatFloat(GetConVarFloat("mp_roundtime"));
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_roundtime", current);
            return;
        }

        if (!TryParseFloatArg(command.GetArg(1), out var minutes) || minutes <= 0f)
        {
            ReplyLocalized(caller, command, "sbm_usage_float_cvar", command.GetArg(0));
            return;
        }

        SetRoundtime(caller, minutes);
    }

    private void OnMaxroundsCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.MaxroundsCommands, "css_maxrounds"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_maxrounds");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_maxrounds", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var rounds) || rounds < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetMaxrounds(caller, rounds);
    }

    private void OnStartmoneyCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.StartmoneyCommands, "css_startmoney"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_startmoney");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_startmoney", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var money) || money < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetStartmoney(caller, money);
    }

    private void OnAiraccelerateCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.AiraccelerateCommands, "css_airaccelerate"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = FormatFloat(GetConVarFloat("sv_airaccelerate"));
            ReplyLocalized(caller, command, "sbm_current_cvar", "sv_airaccelerate", current);
            return;
        }

        if (!TryParseFloatArg(command.GetArg(1), out var value) || value < 0f)
        {
            ReplyLocalized(caller, command, "sbm_usage_float_cvar", command.GetArg(0));
            return;
        }

        SetAiraccelerate(caller, value);
    }

    private void OnFriendlyFireCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.FriendlyFireCommands, "css_friendlyfire"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleFriendlyFire(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetFriendlyFire(caller, enabled);
    }

    private void OnAlltalkCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.AlltalkCommands, "css_alltalk"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleAlltalk(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetAlltalk(caller, enabled);
    }

    private void OnWarmupCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.WarmupCommands, "css_warmup"), Config.ServerPermission))
            return;

        var invoked = command.GetArg(0).Trim().ToLowerInvariant();
        if (command.ArgCount <= 1)
        {
            if (invoked.Contains("end"))
            {
                EndWarmup(caller);
            }
            else
            {
                StartWarmup(caller);
            }
            return;
        }

        var arg = command.GetArg(1).Trim().ToLowerInvariant();
        if (int.TryParse(arg, out var seconds))
        {
            if (seconds <= 0)
            {
                EndWarmup(caller);
            }
            else
            {
                StartWarmup(caller, seconds);
            }
            return;
        }

        switch (arg)
        {
            case "end":
            case "stop":
            case "off":
            case "aus":
                EndWarmup(caller);
                break;
            case "start":
            case "on":
            case "an":
                StartWarmup(caller);
                break;
            case "pause":
                SetWarmupPause(caller, true);
                break;
            case "unpause":
            case "resume":
                SetWarmupPause(caller, false);
                break;
            default:
                ReplyLocalized(caller, command, "sbm_usage_warmup", command.GetArg(0));
                break;
        }
    }

    private void OnMatchPauseCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.MatchPauseCommands, "css_matchpause"), Config.ServerPermission))
            return;

        var invoked = command.GetArg(0).Trim().ToLowerInvariant();
        if (command.ArgCount <= 1)
        {
            if (invoked.Contains("unpause"))
            {
                UnpauseMatch(caller);
            }
            else
            {
                PauseMatch(caller);
            }
            return;
        }

        var arg = command.GetArg(1).Trim().ToLowerInvariant();
        if (arg is "pause" or "1" or "on" or "true" or "an")
        {
            PauseMatch(caller);
        }
        else if (arg is "unpause" or "resume" or "0" or "off" or "false" or "aus")
        {
            UnpauseMatch(caller);
        }
        else
        {
            ReplyLocalized(caller, command, "sbm_usage_matchpause", command.GetArg(0));
        }
    }

    private void OnGravityCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.GravityCommands, "css_svgravity"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("sv_gravity", 800);
            ReplyLocalized(caller, command, "sbm_current_cvar", "sv_gravity", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var gravity) || gravity < 1 || gravity > 10000)
        {
            ReplyLocalized(caller, command, "sbm_usage_gravity", command.GetArg(0));
            return;
        }

        SetGravity(caller, gravity);
    }

    private void OnBunnyhopCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BunnyhopCommands, "css_bhop"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleBunnyhop(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetBunnyhop(caller, enabled);
    }

    private void OnBuyAnywhereCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.BuyAnywhereCommands, "css_buyanywhere"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_buy_anywhere");
            var label = $"{current} ({GetBuyAnywhereLabel(caller, current)})";
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_buy_anywhere", label);
            return;
        }

        if (!TryParseBuyAnywhere(command.GetArg(1), out var mode))
        {
            ReplyLocalized(caller, command, "sbm_usage_buyanywhere", command.GetArg(0));
            return;
        }

        SetBuyAnywhere(caller, mode);
    }

    private void OnTimelimitCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.TimelimitCommands, "css_timelimit"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("mp_timelimit");
            ReplyLocalized(caller, command, "sbm_current_cvar", "mp_timelimit", current);
            return;
        }

        if (!int.TryParse(command.GetArg(1), out var minutes) || minutes < 0)
        {
            ReplyLocalized(caller, command, "sbm_usage_int_cvar", command.GetArg(0));
            return;
        }

        SetTimelimit(caller, minutes);
    }

    private void OnInfiniteAmmoCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.InfiniteAmmoCommands, "css_infiniteammo"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            var current = GetConVarInt("sv_infinite_ammo");
            var label = $"{current} ({GetInfiniteAmmoLabel(caller, current)})";
            ReplyLocalized(caller, command, "sbm_current_cvar", "sv_infinite_ammo", label);
            return;
        }

        if (!TryParseInfiniteAmmo(command.GetArg(1), out var mode))
        {
            ReplyLocalized(caller, command, "sbm_usage_infiniteammo", command.GetArg(0));
            return;
        }

        SetInfiniteAmmo(caller, mode);
    }

    private void OnRespawnOnDeathCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.RespawnOnDeathCommands, "css_respawnondeath"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleRespawnOnDeath(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetRespawnOnDeath(caller, enabled);
    }

    private void OnCheatsCommand(CCSPlayerController? caller, CommandInfo command)
    {
        if (!HasPermission(caller, command, PrimaryOrDefault(Config.CheatsCommands, "css_cheats"), Config.ServerPermission))
            return;

        if (command.ArgCount <= 1)
        {
            ToggleCheats(caller);
            return;
        }

        if (!TryParseBoolArg(command.GetArg(1), out var enabled))
        {
            ReplyLocalized(caller, command, "sbm_usage_toggle", command.GetArg(0));
            return;
        }

        SetCheats(caller, enabled);
    }
}
