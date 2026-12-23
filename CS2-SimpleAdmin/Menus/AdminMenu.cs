using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Entities;
using CounterStrikeSharp.API.Modules.Menu;

namespace CS2_SimpleAdmin.Menus;

public static class AdminMenu
{
    public static void OpenMenu(CCSPlayerController admin)
    {
        MenuManager.Instance.OpenMainMenu(admin);
    }

    public static IMenu? CreateMenu(string title, Action<CCSPlayerController>? backAction = null)
    {
        return Helper.CreateMenu(title, backAction);
    }

    public static void OpenMenu(CCSPlayerController player, IMenu menu) => menu.Open(player);
}
