using CS2_SimpleAdmin.Database;
using CS2_SimpleAdmin.Models;
using Dapper;
using System.Data.SQLite;

using var db = new SQLiteConnection("Data Source=:memory:");
db.Open();
db.Execute("""
    CREATE TABLE sa_players_ips (
        steamid INTEGER NOT NULL, name VARCHAR(64), address INTEGER NOT NULL,
        used_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
        PRIMARY KEY (steamid, address));
    """);
uint[] values = [0, 0x7fffffff, 0x80000000, 0xc0000201, uint.MaxValue];
foreach (uint value in values)
{
    db.Execute("INSERT INTO sa_players_ips (steamid, address) VALUES (1, @signed)",
        new { signed = unchecked((int)value) });
    foreach (var id in new[] { 1L, 2L })
    {
        foreach (var name in new[] { "first", "latest" })
            await db.ExecuteAsync(SqliteIpHistory.Upsert, new { SteamID = id, playerName = name, IPAddress = (long)value });
    }
}
foreach (var suffix in new[] { "ORDER BY steamid, used_at DESC", "WHERE used_at >= @lastUpdate ORDER BY used_at DESC LIMIT 300" })
{
    var rows = (await db.QueryAsync<IpHistoryRow>("SELECT steamid, name, address, used_at FROM sa_players_ips " + suffix,
        new { lastUpdate = DateTime.UtcNow.AddDays(-1) })).ToArray();
    if (rows.Length != values.Length * 2 || rows.Any(r => r.Name != "latest"))
        throw new Exception("Duplicate or stale history.");
    foreach (var id in new[] { 1L, 2L })
        if (!rows.Where(r => r.Steamid == id).Select(r => r.Ipv4).Order().SequenceEqual(values))
            throw new Exception("Incorrect IPv4 value.");
    if (rows.Any(r => r.Steamid == 2 && r.Address < 0))
        throw new Exception("New SQLite rows must preserve unsigned values.");
}
Console.WriteLine("Signed legacy rows, positive writes, repeat visits and both cache queries passed.");
