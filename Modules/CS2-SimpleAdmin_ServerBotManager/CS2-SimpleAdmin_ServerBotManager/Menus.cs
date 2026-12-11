using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CS2_SimpleAdminApi;

namespace CS2_SimpleAdmin_ServerBotManager;

public partial class CS2_SimpleAdmin_ServerBotManager
{
    private void ReopenMenuDelayed(CCSPlayerController admin, Func<CCSPlayerController, object> menuFactory, float delay = 0.15f)
    {
        AddTimer(delay, () =>
        {
            if (_sharedApi == null || !admin.IsValid)
                return;

            var refreshed = menuFactory(admin);
            _sharedApi.OpenMenu(refreshed, admin);
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    // =================================
    // BOT MANAGEMENT MENUS
    // =================================

    private object CreateBotFillMenu(CCSPlayerController admin, MenuContext context)
    {
        var currentQuota = GetConVarInt("bot_quota");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_fill")} [{currentQuota}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        var defaultTarget = Config.BotFillTargetCount;
        var defaultLabel = TranslateForPlayer(admin, "sbm_menu_bot_fill_default", defaultTarget);
        _sharedApi.AddMenuOption(menu, defaultLabel, player =>
        {
            FillBots(player, defaultTarget);
            ReopenMenuDelayed(player, p => CreateBotFillMenu(p, context));
        });

        foreach (var preset in Config.BotFillPresets)
        {
            if (preset == defaultTarget)
                continue;

            var capturedPreset = preset;
            var label = capturedPreset == 0
                ? TranslateForPlayer(admin, "sbm_menu_bot_fill_zero")
                : TranslateForPlayer(admin, "sbm_menu_bot_fill_value", capturedPreset);

            if (capturedPreset == currentQuota)
                label += " *";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                FillBots(player, capturedPreset);
                ReopenMenuDelayed(player, p => CreateBotFillMenu(p, context));
            });
        }

        return menu;
    }

    private object CreateBotDeactivateMenu(CCSPlayerController admin, MenuContext context)
    {
        var currentQuota = GetConVarInt("bot_quota");
        var botCount = GetActiveBots().Count;
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_deactivate")} [{botCount} | Q:{currentQuota}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_deactivate_confirm"), player =>
        {
            DeactivateBots(player);
            ReopenMenuDelayed(player, p => CreateBotDeactivateMenu(p, context));
        });

        return menu;
    }

    private object CreateBotAddMenu(CCSPlayerController admin, MenuContext context)
    {
        var botCount = GetActiveBots().Count;
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_add")} [{botCount}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_add_random"), player =>
        {
            AddBot(player, BotAddTeam.Random, 1);
            ReopenMenuDelayed(player, p => CreateBotAddMenu(p, context));
        });

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_add_ct"), player =>
        {
            AddBot(player, BotAddTeam.CounterTerrorist, 1);
            ReopenMenuDelayed(player, p => CreateBotAddMenu(p, context));
        });

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_add_t"), player =>
        {
            AddBot(player, BotAddTeam.Terrorist, 1);
            ReopenMenuDelayed(player, p => CreateBotAddMenu(p, context));
        });

        return menu;
    }

    private object CreateBotKickMenu(CCSPlayerController admin, MenuContext context)
    {
        var bots = GetActiveBots();
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_kick")} [{bots.Count}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_kick_random"), player =>
        {
            KickRandomBot(player);
            ReopenMenuDelayed(player, p => CreateBotKickMenu(p, context));
        }, disabled: bots.Count == 0);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_kick_all"), player =>
        {
            KickAllBots(player);
            ReopenMenuDelayed(player, p => CreateBotKickMenu(p, context));
        }, disabled: bots.Count == 0);

        if (bots.Count == 0)
        {
            _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_no_bots"), _ => { }, disabled: true);
            return menu;
        }

        foreach (var bot in bots)
        {
            var capturedBot = bot;
            var name = capturedBot.PlayerName.Length > 22 ? capturedBot.PlayerName[..22] : capturedBot.PlayerName;
            var label = $"{name} [{GetTeamShortLabel(capturedBot)}]";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                if (capturedBot.IsValid)
                {
                    KickSpecificBot(player, capturedBot);
                    ReopenMenuDelayed(player, p => CreateBotKickMenu(p, context));
                }
            });
        }

        return menu;
    }

    private object CreateBotKillMenu(CCSPlayerController admin, MenuContext context)
    {
        var aliveBots = GetAliveBots();
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_kill")} [{aliveBots.Count}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_bot_kill_all", aliveBots.Count), player =>
        {
            KillAllBots(player);
            ReopenMenuDelayed(player, p => CreateBotKillMenu(p, context));
        }, disabled: aliveBots.Count == 0);

        if (aliveBots.Count == 0)
        {
            _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_no_alive_bots"), _ => { }, disabled: true);
            return menu;
        }

        foreach (var bot in aliveBots)
        {
            var capturedBot = bot;
            var name = capturedBot.PlayerName.Length > 22 ? capturedBot.PlayerName[..22] : capturedBot.PlayerName;
            var label = $"{name} [{GetTeamShortLabel(capturedBot)}]";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                if (capturedBot.IsValid)
                {
                    KillSpecificBot(player, capturedBot);
                    ReopenMenuDelayed(player, p => CreateBotKillMenu(p, context));
                }
            });
        }

        return menu;
    }

    private object CreateBotJoinAfterPlayerMenu(CCSPlayerController admin, MenuContext context)
    {
        var enabled = GetConVarBool("bot_join_after_player", true);
        var stateLabel = TranslateForPlayer(admin, enabled ? "sbm_state_on" : "sbm_state_off");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_join_after_player")} [{stateLabel}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_toggle"), player =>
        {
            ToggleBotJoinAfterPlayer(player);
            ReopenMenuDelayed(player, p => CreateBotJoinAfterPlayerMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_on")} (1){(enabled ? " *" : "")}", player =>
        {
            SetBotJoinAfterPlayer(player, true);
            ReopenMenuDelayed(player, p => CreateBotJoinAfterPlayerMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_off")} (0){(!enabled ? " *" : "")}", player =>
        {
            SetBotJoinAfterPlayer(player, false);
            ReopenMenuDelayed(player, p => CreateBotJoinAfterPlayerMenu(p, context), 0.1f);
        });

        return menu;
    }

    private object CreateBotDifficultyMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("bot_difficulty");
        var currentLabel = GetBotDifficultyLabel(admin, current);
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_difficulty")} [{currentLabel}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        foreach (var level in Config.BotDifficultyPresets)
        {
            var capturedLevel = level;
            var label = $"{capturedLevel} - {GetBotDifficultyLabel(admin, capturedLevel)}{(capturedLevel == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetBotDifficulty(player, capturedLevel);
                ReopenMenuDelayed(player, p => CreateBotDifficultyMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateToggleMenu(
        CCSPlayerController admin,
        string categoryId,
        string titleKey,
        bool currentlyEnabled,
        Action<CCSPlayerController> toggleAction,
        Action<CCSPlayerController, bool> setAction,
        Func<CCSPlayerController, object> refreshFactory)
    {
        var stateLabel = TranslateForPlayer(admin, currentlyEnabled ? "sbm_state_on" : "sbm_state_off");
        var title = $"{TranslateForPlayer(admin, titleKey)} [{stateLabel}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, categoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_toggle"), player =>
        {
            toggleAction(player);
            ReopenMenuDelayed(player, refreshFactory, 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_on")} (1){(currentlyEnabled ? " *" : "")}", player =>
        {
            setAction(player, true);
            ReopenMenuDelayed(player, refreshFactory, 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_off")} (0){(!currentlyEnabled ? " *" : "")}", player =>
        {
            setAction(player, false);
            ReopenMenuDelayed(player, refreshFactory, 0.1f);
        });

        return menu;
    }

    private object CreateBotStopMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            BotCategoryId,
            "sbm_menu_bot_stop",
            GetConVarBool("bot_stop", false),
            ToggleBotStop,
            SetBotStop,
            p => CreateBotStopMenu(p, context));
    }

    private object CreateBotChatterMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarString("bot_chatter", "normal").ToLowerInvariant();
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_chatter")} [{GetBotChatterLabel(admin, current)}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        string[] modes = ["off", "minimal", "radio", "normal"];
        foreach (var mode in modes)
        {
            var capturedMode = mode;
            var label = $"{GetBotChatterLabel(admin, capturedMode)}{(capturedMode == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetBotChatter(player, capturedMode);
                ReopenMenuDelayed(player, p => CreateBotChatterMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateBotWeaponsMenu(CCSPlayerController admin, MenuContext context)
    {
        var title = $"{TranslateForPlayer(admin, "sbm_menu_bot_weapons")} [{GetBotWeaponsLabel(admin, _currentBotWeaponMode)}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, BotCategoryId, admin);

        string[] modes = ["all", "knives", "pistols", "snipers"];
        foreach (var mode in modes)
        {
            var capturedMode = mode;
            var label = $"{GetBotWeaponsLabel(admin, capturedMode)}{(capturedMode == _currentBotWeaponMode ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetBotWeapons(player, capturedMode);
                ReopenMenuDelayed(player, p => CreateBotWeaponsMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    // =================================
    // SERVER MANAGEMENT MENUS
    // =================================

    private object CreateRestartGameMenu(CCSPlayerController admin, MenuContext context)
    {
        var menu = _sharedApi!.CreateMenuWithBack(context, admin);

        foreach (var seconds in Config.RestartGamePresets)
        {
            var capturedSeconds = seconds;
            var label = TranslateForPlayer(admin, "sbm_menu_restartgame_seconds", capturedSeconds);
            _sharedApi.AddMenuOption(menu, label, player => RestartGame(player, capturedSeconds));
        }

        return menu;
    }

    private object CreateFreezetimeMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_freezetime");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_freezetime")} [{current}s]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var seconds in Config.FreezetimePresets)
        {
            var capturedSeconds = seconds;
            var label = $"{capturedSeconds}s{(capturedSeconds == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetFreezetime(player, capturedSeconds);
                ReopenMenuDelayed(player, p => CreateFreezetimeMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateBuytimeMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_buytime");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_buytime")} [{current}s]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var seconds in Config.BuytimePresets)
        {
            var capturedSeconds = seconds;
            var label = $"{capturedSeconds}s{(capturedSeconds == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetBuytime(player, capturedSeconds);
                ReopenMenuDelayed(player, p => CreateBuytimeMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateLimitteamsMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_limitteams");
        var currentText = current == 0 ? TranslateForPlayer(admin, "sbm_unlimited") : current.ToString();
        var title = $"{TranslateForPlayer(admin, "sbm_menu_limitteams")} [{currentText}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var limit in Config.LimitteamsPresets)
        {
            var capturedLimit = limit;
            var baseLabel = capturedLimit == 0
                ? $"0 ({TranslateForPlayer(admin, "sbm_unlimited")})"
                : capturedLimit.ToString();
            var label = $"{baseLabel}{(capturedLimit == current ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetLimitteams(player, capturedLimit);
                ReopenMenuDelayed(player, p => CreateLimitteamsMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateAutoteambalanceMenu(CCSPlayerController admin, MenuContext context)
    {
        var enabled = GetConVarBool("mp_autoteambalance", true);
        var stateLabel = TranslateForPlayer(admin, enabled ? "sbm_state_on" : "sbm_state_off");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_autoteambalance")} [{stateLabel}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_toggle"), player =>
        {
            ToggleAutoteambalance(player);
            ReopenMenuDelayed(player, p => CreateAutoteambalanceMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_on")} (1){(enabled ? " *" : "")}", player =>
        {
            SetAutoteambalance(player, true);
            ReopenMenuDelayed(player, p => CreateAutoteambalanceMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_state_off")} (0){(!enabled ? " *" : "")}", player =>
        {
            SetAutoteambalance(player, false);
            ReopenMenuDelayed(player, p => CreateAutoteambalanceMenu(p, context), 0.1f);
        });

        return menu;
    }

    private object CreateRoundtimeMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarFloat("mp_roundtime");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_roundtime")} [{FormatFloat(current)}m]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var minutes in Config.RoundtimePresets)
        {
            var capturedMinutes = minutes;
            var isCurrent = MathF.Abs(capturedMinutes - current) < 0.02f;
            var label = $"{FormatFloat(capturedMinutes)} min{(isCurrent ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetRoundtime(player, capturedMinutes);
                ReopenMenuDelayed(player, p => CreateRoundtimeMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateMaxroundsMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_maxrounds");
        var currentText = current == 0 ? TranslateForPlayer(admin, "sbm_unlimited") : current.ToString();
        var title = $"{TranslateForPlayer(admin, "sbm_menu_maxrounds")} [{currentText}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var rounds in Config.MaxroundsPresets)
        {
            var capturedRounds = rounds;
            var baseLabel = capturedRounds == 0
                ? $"0 ({TranslateForPlayer(admin, "sbm_unlimited")})"
                : capturedRounds.ToString();
            var label = $"{baseLabel}{(capturedRounds == current ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetMaxrounds(player, capturedRounds);
                ReopenMenuDelayed(player, p => CreateMaxroundsMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateStartmoneyMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_startmoney");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_startmoney")} [${current}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var amount in Config.StartmoneyPresets)
        {
            var capturedAmount = amount;
            var label = $"${capturedAmount}{(capturedAmount == current ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetStartmoney(player, capturedAmount);
                ReopenMenuDelayed(player, p => CreateStartmoneyMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateAiraccelerateMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarFloat("sv_airaccelerate");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_airaccelerate")} [{FormatFloat(current)}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var accel in Config.AiracceleratePresets)
        {
            var capturedAccel = accel;
            var isCurrent = MathF.Abs(capturedAccel - current) < 0.02f;
            var label = $"{FormatFloat(capturedAccel)}{(isCurrent ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetAiraccelerate(player, capturedAccel);
                ReopenMenuDelayed(player, p => CreateAiraccelerateMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateFriendlyFireMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            ServerCategoryId,
            "sbm_menu_friendlyfire",
            GetConVarBool("mp_friendlyfire", false),
            ToggleFriendlyFire,
            SetFriendlyFire,
            p => CreateFriendlyFireMenu(p, context));
    }

    private object CreateAlltalkMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            ServerCategoryId,
            "sbm_menu_alltalk",
            IsAlltalkEnabled(),
            ToggleAlltalk,
            SetAlltalk,
            p => CreateAlltalkMenu(p, context));
    }

    private object CreateWarmupMenu(CCSPlayerController admin, MenuContext context)
    {
        var paused = GetConVarBool("mp_warmup_pausetimer", false);
        var pauseState = TranslateForPlayer(admin, paused ? "sbm_state_on" : "sbm_state_off");
        var title = TranslateForPlayer(admin, "sbm_menu_warmup");
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_warmup_end"), player =>
        {
            EndWarmup(player);
            ReopenMenuDelayed(player, p => CreateWarmupMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_warmup_start"), player =>
        {
            StartWarmup(player);
            ReopenMenuDelayed(player, p => CreateWarmupMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, $"{TranslateForPlayer(admin, "sbm_menu_warmup_pause")} [{pauseState}]", player =>
        {
            ToggleWarmupPause(player);
            ReopenMenuDelayed(player, p => CreateWarmupMenu(p, context), 0.1f);
        });

        return menu;
    }

    private object CreateMatchPauseMenu(CCSPlayerController admin, MenuContext context)
    {
        var title = TranslateForPlayer(admin, "sbm_menu_matchpause");
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_match_pause"), player =>
        {
            PauseMatch(player);
            ReopenMenuDelayed(player, p => CreateMatchPauseMenu(p, context), 0.1f);
        });

        _sharedApi.AddMenuOption(menu, TranslateForPlayer(admin, "sbm_menu_match_unpause"), player =>
        {
            UnpauseMatch(player);
            ReopenMenuDelayed(player, p => CreateMatchPauseMenu(p, context), 0.1f);
        });

        return menu;
    }

    private object CreateGravityMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("sv_gravity", 800);
        var title = $"{TranslateForPlayer(admin, "sbm_menu_gravity")} [{current}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var gravity in Config.GravityPresets)
        {
            var capturedGravity = gravity;
            var label = $"{capturedGravity}{(capturedGravity == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetGravity(player, capturedGravity);
                ReopenMenuDelayed(player, p => CreateGravityMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateBunnyhopMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            ServerCategoryId,
            "sbm_menu_bunnyhop",
            IsBunnyhopEnabled(),
            ToggleBunnyhop,
            SetBunnyhop,
            p => CreateBunnyhopMenu(p, context));
    }

    private object CreateBuyAnywhereMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_buy_anywhere");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_buyanywhere")} [{GetBuyAnywhereLabel(admin, current)}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        for (var mode = 0; mode <= 3; mode++)
        {
            var capturedMode = mode;
            var label = $"{capturedMode} - {GetBuyAnywhereLabel(admin, capturedMode)}{(capturedMode == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetBuyAnywhere(player, capturedMode);
                ReopenMenuDelayed(player, p => CreateBuyAnywhereMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateTimelimitMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("mp_timelimit");
        var currentText = current == 0 ? TranslateForPlayer(admin, "sbm_unlimited") : $"{current}m";
        var title = $"{TranslateForPlayer(admin, "sbm_menu_timelimit")} [{currentText}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        foreach (var minutes in Config.TimelimitPresets)
        {
            var capturedMinutes = minutes;
            var baseLabel = capturedMinutes == 0
                ? $"0 ({TranslateForPlayer(admin, "sbm_unlimited")})"
                : $"{capturedMinutes} min";
            var label = $"{baseLabel}{(capturedMinutes == current ? " *" : "")}";

            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetTimelimit(player, capturedMinutes);
                ReopenMenuDelayed(player, p => CreateTimelimitMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateInfiniteAmmoMenu(CCSPlayerController admin, MenuContext context)
    {
        var current = GetConVarInt("sv_infinite_ammo");
        var title = $"{TranslateForPlayer(admin, "sbm_menu_infiniteammo")} [{GetInfiniteAmmoLabel(admin, current)}]";
        var menu = _sharedApi!.CreateMenuWithBack(title, ServerCategoryId, admin);

        for (var mode = 0; mode <= 2; mode++)
        {
            var capturedMode = mode;
            var label = $"{capturedMode} - {GetInfiniteAmmoLabel(admin, capturedMode)}{(capturedMode == current ? " *" : "")}";
            _sharedApi.AddMenuOption(menu, label, player =>
            {
                SetInfiniteAmmo(player, capturedMode);
                ReopenMenuDelayed(player, p => CreateInfiniteAmmoMenu(p, context), 0.1f);
            });
        }

        return menu;
    }

    private object CreateRespawnOnDeathMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            ServerCategoryId,
            "sbm_menu_respawnondeath",
            IsRespawnOnDeathEnabled(),
            ToggleRespawnOnDeath,
            SetRespawnOnDeath,
            p => CreateRespawnOnDeathMenu(p, context));
    }

    private object CreateCheatsMenu(CCSPlayerController admin, MenuContext context)
    {
        return CreateToggleMenu(
            admin,
            ServerCategoryId,
            "sbm_menu_cheats",
            GetConVarBool("sv_cheats", false),
            ToggleCheats,
            SetCheats,
            p => CreateCheatsMenu(p, context));
    }
}
