# AdvancedAdmin Panorama Edition

This branch uses Panorama for the full admin UI and votes. MenuManagerCore and MenuManagerApi are no longer required by this core. The old MenuType setting is ignored. Keep dependencies used by unrelated plugins.

## Test build

1. Build the core and modules with .NET 10 using the projects in the release workflow. Run `dotnet run --project tests/Panorama -c Release` to check layout IDs, button routing and pagination.
2. On Windows with CS2 Workshop Tools installed, run `.\hud\build.ps1 -Cs2 'E:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive'` from the repository root, adjusting the path. This stages sources under content/csgo_addons/advanced_admin_preview and compiles them to game/csgo_addons/advanced_admin_preview.
3. Package the compiled panorama/ directory at the root of a separate Workshop addon. The server ZIP contains plugins only. Do not include the server plugin binaries in the Workshop item. The existing unlisted Workshop item is [CS2-AdvancedAdmin](https://steamcommunity.com/sharedfiles/filedetails/?id=3861642963). Use it directly when installing the preview.
4. On a staging server, install Metamod, CounterStrikeSharp 1.0.381 or newer, PlayerSettings, AnyBaseLib and MultiAddonManager. Append 3861642963 to mm_extra_addons, keeping any existing IDs. Both server and clients need the resources. The WCS2 Workshop item alone does not provide these assets.
5. Stop the test server, back up configs and plugins, then install the matching addons/ tree under game/csgo. Check the database and permissions as described in [MANUAL.md](../MANUAL.md). Restart the server and reconnect with the updated assets. Keep the previous core and matching API together for rollback.

## In-game acceptance checks

- With @css/generic, open !admin. Check map, human count, bot count, own name and permitted categories. Compare with a second admin using @css/root and a different css_lang. Check that the windows are independent.
- Browse multiple pages of server presets, change a value on the test server, verify the highlighted selection and go back. Verify the configured command overrides after refresh.
- Check team and ping on player cards. Cancel a kick and a map change. Disconnect a target before confirming and verify no action is taken against another player.
- Open a vote with a non-admin connected. Verify one answer per player and automatic closure when the vote ends.
- Check close, 45 seconds of inactivity, disconnect, plugin reload and map transition. If the panel is invisible, use !adminclose or css_adminclose in the game console. Missing client assets may be undetectable by the server.
- With WCS2 installed, test both opening orders and cursor release. Check long translated labels at 4:3 and 16:9. The compiler cannot validate client rendering or input focus.
