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
}
