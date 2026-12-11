using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace CS2_SimpleAdmin_ServerBotManager;

public enum BotAddTeam
{
    Random,
    CounterTerrorist,
    Terrorist
}

public partial class CS2_SimpleAdmin_ServerBotManager
{
    private static List<CCSPlayerController> GetActiveBots()
    {
        return Utilities.GetPlayers()
            .Where(p => p is { IsValid: true, IsBot: true, IsHLTV: false } &&
                        p.Connected == PlayerConnectedState.Connected)
            .ToList();
    }

    private static List<CCSPlayerController> GetAliveBots()
    {
        return GetActiveBots()
            .Where(p => p.PlayerPawn?.Value?.LifeState == (int)LifeState_t.LIFE_ALIVE)
            .ToList();
    }

    private static string GetTeamShortLabel(CCSPlayerController player)
    {
        return player.Team switch
        {
            CsTeam.CounterTerrorist => "CT",
            CsTeam.Terrorist => "T",
            CsTeam.Spectator => "SPEC",
            _ => "-"
        };
    }

    /// <summary>
    /// Fills the server with bots up to the specified total player count using bot_quota_mode fill.
    /// </summary>
    private void FillBots(CCSPlayerController? caller, int targetPlayers)
    {
        targetPlayers = Math.Clamp(targetPlayers, 0, 64);

        if (targetPlayers == 0)
        {
            DeactivateBots(caller);
            return;
        }

        Server.ExecuteCommand("bot_quota_mode fill");
        Server.ExecuteCommand($"bot_quota {targetPlayers}");
        ShowActivityAndLog(caller, "sbm_admin_bot_fill", $"css_botfill {targetPlayers}", targetPlayers);
    }

    /// <summary>
    /// Reverses FillBots: resets bot_quota_mode to normal, sets bot_quota to 0, and kicks all bots.
    /// </summary>
    private void DeactivateBots(CCSPlayerController? caller)
    {
        Server.ExecuteCommand("bot_quota_mode normal");
        Server.ExecuteCommand("bot_quota 0");
        Server.ExecuteCommand("bot_kick");
        ShowActivityAndLog(caller, "sbm_admin_bot_deactivate", "css_botdeactivate");
    }

    /// <summary>
    /// Adds one or more bots to a random team, CT, or T.
    /// </summary>
    private void AddBot(CCSPlayerController? caller, BotAddTeam team, int count = 1)
    {
        count = Math.Clamp(count, 1, 20);

        var (serverCommand, teamArg, messageKey) = team switch
        {
            BotAddTeam.CounterTerrorist => ("bot_add_ct", "ct", count == 1 ? "sbm_admin_bot_add_ct" : "sbm_admin_bot_add_ct_multi"),
            BotAddTeam.Terrorist => ("bot_add_t", "t", count == 1 ? "sbm_admin_bot_add_t" : "sbm_admin_bot_add_t_multi"),
            _ => ("bot_add", "random", count == 1 ? "sbm_admin_bot_add_random" : "sbm_admin_bot_add_random_multi")
        };

        for (var i = 0; i < count; i++)
        {
            Server.ExecuteCommand(serverCommand);
        }

        var logCmd = count == 1 ? $"css_botadd {teamArg}" : $"css_botadd {teamArg} {count}";
        if (count == 1)
        {
            ShowActivityAndLog(caller, messageKey, logCmd);
        }
        else
        {
            ShowActivityAndLog(caller, messageKey, logCmd, count);
        }
    }

    /// <summary>
    /// Kicks a random active bot (optionally filtered by team).
    /// </summary>
    private void KickRandomBot(CCSPlayerController? caller, CommandInfo? command = null, CsTeam? teamFilter = null)
    {
        var bots = GetActiveBots();
        if (teamFilter.HasValue)
        {
            bots = bots.Where(b => b.Team == teamFilter.Value).ToList();
        }

        if (bots.Count == 0)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_found");
            return;
        }

        var bot = bots[Random.Shared.Next(bots.Count)];
        KickSpecificBot(caller, bot, command);
    }

    /// <summary>
    /// Kicks a specific bot by controller.
    /// </summary>
    private void KickSpecificBot(CCSPlayerController? caller, CCSPlayerController bot, CommandInfo? command = null)
    {
        if (!bot.IsValid || !bot.IsBot)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_found");
            return;
        }

        var botName = bot.PlayerName;
        var safeName = botName.Replace("\"", "").Replace(";", "");

        Server.ExecuteCommand($"bot_kick \"{safeName}\"");
        ShowActivityAndLog(caller, "sbm_admin_bot_kick", $"css_botkick \"{safeName}\"", botName);
    }

    /// <summary>
    /// Kicks all bots and sets bot_quota to 0.
    /// </summary>
    private void KickAllBots(CCSPlayerController? caller, CommandInfo? command = null)
    {
        var bots = GetActiveBots();
        if (bots.Count == 0 && GetConVarInt("bot_quota") == 0)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_found");
            return;
        }

        Server.ExecuteCommand("bot_quota 0");
        Server.ExecuteCommand("bot_kick");
        ShowActivityAndLog(caller, "sbm_admin_bot_kick_all", "css_botkick all");
    }

    /// <summary>
    /// Kills all alive bots (optionally filtered by team).
    /// </summary>
    private void KillAllBots(CCSPlayerController? caller, CommandInfo? command = null, CsTeam? teamFilter = null)
    {
        var aliveBots = GetAliveBots();
        if (teamFilter.HasValue)
        {
            aliveBots = aliveBots.Where(b => b.Team == teamFilter.Value).ToList();
        }

        if (aliveBots.Count == 0)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_alive");
            return;
        }

        foreach (var bot in aliveBots)
        {
            if (bot.IsValid)
            {
                bot.CommitSuicide(false, true);
            }
        }

        var teamLabel = teamFilter switch
        {
            CsTeam.CounterTerrorist => "ct",
            CsTeam.Terrorist => "t",
            _ => "all"
        };

        var messageKey = teamFilter switch
        {
            CsTeam.CounterTerrorist => "sbm_admin_bot_kill_ct",
            CsTeam.Terrorist => "sbm_admin_bot_kill_t",
            _ => "sbm_admin_bot_kill_all"
        };

        ShowActivityAndLog(caller, messageKey, $"css_botkill {teamLabel}", aliveBots.Count);
    }

    /// <summary>
    /// Kills a specific bot by controller.
    /// </summary>
    private void KillSpecificBot(CCSPlayerController? caller, CCSPlayerController bot, CommandInfo? command = null)
    {
        if (!bot.IsValid || !bot.IsBot)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_found");
            return;
        }

        if (bot.PlayerPawn?.Value?.LifeState != (int)LifeState_t.LIFE_ALIVE)
        {
            ReplyLocalized(caller, command, "sbm_bot_not_alive", bot.PlayerName);
            return;
        }

        var botName = bot.PlayerName;
        bot.CommitSuicide(false, true);
        ShowActivityAndLog(caller, "sbm_admin_bot_kill_single", $"css_botkill \"{botName}\"", botName);
    }

    /// <summary>
    /// Sets bot_join_after_player to 1 (on) or 0 (off).
    /// </summary>
    private void SetBotJoinAfterPlayer(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"bot_join_after_player {intVal}");

        var messageKey = enabled ? "sbm_admin_bot_join_after_player_on" : "sbm_admin_bot_join_after_player_off";
        ShowActivityAndLog(caller, messageKey, $"css_botjoinafterplayer {intVal}");
    }

    /// <summary>
    /// Toggles bot_join_after_player between 0 and 1.
    /// </summary>
    private void ToggleBotJoinAfterPlayer(CCSPlayerController? caller)
    {
        var current = GetConVarBool("bot_join_after_player", true);
        SetBotJoinAfterPlayer(caller, !current);
    }

    /// <summary>
    /// Sets bot_difficulty (0 = Easy, 1 = Normal, 2 = Hard, 3 = Expert, up to 5).
    /// </summary>
    private void SetBotDifficulty(CCSPlayerController? caller, int difficulty)
    {
        difficulty = Math.Clamp(difficulty, 0, 5);
        Server.ExecuteCommand($"bot_difficulty {difficulty}");
        ShowActivityAndLog(caller, "sbm_admin_bot_difficulty", $"css_botdifficulty {difficulty}", difficulty);
    }

    private string GetBotDifficultyLabel(CCSPlayerController? player, int difficulty)
    {
        return difficulty switch
        {
            0 => TranslateForPlayer(player, "sbm_bot_diff_easy"),
            1 => TranslateForPlayer(player, "sbm_bot_diff_normal"),
            2 => TranslateForPlayer(player, "sbm_bot_diff_hard"),
            3 => TranslateForPlayer(player, "sbm_bot_diff_expert"),
            _ => difficulty.ToString()
        };
    }

    private static bool TryParseBotDifficulty(string input, out int difficulty)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "easy":
            case "einfach":
                difficulty = 0;
                return true;
            case "normal":
                difficulty = 1;
                return true;
            case "hard":
            case "schwer":
                difficulty = 2;
                return true;
            case "expert":
            case "experte":
                difficulty = 3;
                return true;
            default:
                return int.TryParse(input.Trim(), out difficulty) && difficulty is >= 0 and <= 5;
        }
    }

    /// <summary>
    /// Finds a bot by exact or partial case-insensitive name.
    /// Returns the matched bot, or null if none or ambiguous (notifies caller).
    /// </summary>
    private CCSPlayerController? FindBotByName(string query, CCSPlayerController? caller, CommandInfo? command)
    {
        var bots = GetActiveBots();
        if (bots.Count == 0)
        {
            ReplyLocalized(caller, command, "sbm_bot_none_found");
            return null;
        }

        var exact = bots.FirstOrDefault(b => b.PlayerName.Equals(query, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
            return exact;

        var partial = bots.Where(b => b.PlayerName.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        if (partial.Count == 1)
            return partial[0];

        if (partial.Count > 1)
        {
            var names = string.Join(", ", partial.Select(b => b.PlayerName));
            ReplyLocalized(caller, command, "sbm_bot_multiple_matches", query, names);
            return null;
        }

        ReplyLocalized(caller, command, "sbm_bot_name_not_found", query);
        return null;
    }

    /// <summary>
    /// Sets bot_stop to 1 (frozen) or 0 (normal).
    /// </summary>
    private void SetBotStop(CCSPlayerController? caller, bool enabled)
    {
        var intVal = enabled ? 1 : 0;
        Server.ExecuteCommand($"bot_stop {intVal}");

        var messageKey = enabled ? "sbm_admin_bot_stop_on" : "sbm_admin_bot_stop_off";
        ShowActivityAndLog(caller, messageKey, $"css_botstop {intVal}");
    }

    /// <summary>
    /// Toggles bot_stop between 0 and 1.
    /// </summary>
    private void ToggleBotStop(CCSPlayerController? caller)
    {
        var current = GetConVarBool("bot_stop", false);
        SetBotStop(caller, !current);
    }

    /// <summary>
    /// Sets bot_chatter (off, minimal, radio, normal).
    /// </summary>
    private void SetBotChatter(CCSPlayerController? caller, string mode)
    {
        Server.ExecuteCommand($"bot_chatter {mode}");
        ShowActivityAndLog(caller, "sbm_admin_bot_chatter", $"css_botchatter {mode}", mode);
    }

    private static bool TryNormalizeBotChatter(string input, out string mode)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "off":
            case "0":
            case "aus":
                mode = "off";
                return true;
            case "minimal":
            case "min":
                mode = "minimal";
                return true;
            case "radio":
                mode = "radio";
                return true;
            case "normal":
            case "on":
            case "1":
                mode = "normal";
                return true;
            default:
                mode = "";
                return false;
        }
    }

    private string GetBotChatterLabel(CCSPlayerController? player, string mode)
    {
        return mode.ToLowerInvariant() switch
        {
            "off" => TranslateForPlayer(player, "sbm_bot_chatter_off"),
            "minimal" => TranslateForPlayer(player, "sbm_bot_chatter_minimal"),
            "radio" => TranslateForPlayer(player, "sbm_bot_chatter_radio"),
            "normal" => TranslateForPlayer(player, "sbm_bot_chatter_normal"),
            _ => mode
        };
    }

    /// <summary>
    /// Sets bot weapon restriction (all, knives, pistols, snipers).
    /// </summary>
    private void SetBotWeapons(CCSPlayerController? caller, string mode)
    {
        var (serverCommand, messageKey) = mode switch
        {
            "knives" => ("bot_knives_only", "sbm_admin_bot_weapons_knives"),
            "pistols" => ("bot_pistols_only", "sbm_admin_bot_weapons_pistols"),
            "snipers" => ("bot_snipers_only", "sbm_admin_bot_weapons_snipers"),
            _ => ("bot_all_weapons", "sbm_admin_bot_weapons_all")
        };

        _currentBotWeaponMode = mode;
        Server.ExecuteCommand(serverCommand);
        ShowActivityAndLog(caller, messageKey, $"css_botweapons {mode}");
    }

    private static bool TryNormalizeBotWeapons(string input, out string mode)
    {
        switch (input.Trim().ToLowerInvariant())
        {
            case "all":
            case "any":
            case "alle":
                mode = "all";
                return true;
            case "knives":
            case "knife":
            case "messer":
                mode = "knives";
                return true;
            case "pistols":
            case "pistol":
            case "pistolen":
                mode = "pistols";
                return true;
            case "snipers":
            case "sniper":
                mode = "snipers";
                return true;
            default:
                mode = "";
                return false;
        }
    }

    private string GetBotWeaponsLabel(CCSPlayerController? player, string mode)
    {
        return mode.ToLowerInvariant() switch
        {
            "knives" => TranslateForPlayer(player, "sbm_bot_weapons_knives"),
            "pistols" => TranslateForPlayer(player, "sbm_bot_weapons_pistols"),
            "snipers" => TranslateForPlayer(player, "sbm_bot_weapons_snipers"),
            _ => TranslateForPlayer(player, "sbm_bot_weapons_all")
        };
    }
}
