namespace CS2_SimpleAdmin.Database;

internal static class SqliteIpHistory
{
    // Match an existing signed key before inserting a new unsigned value.
    // The pair (steamid, address) is the primary key. No history rewrite is needed.
    internal const string Upsert = """
        INSERT INTO sa_players_ips (steamid, name, address, used_at)
        VALUES (@SteamID, @playerName, COALESCE((
            SELECT address FROM sa_players_ips
            WHERE steamid = @SteamID AND @IPAddress >= 2147483648
              AND address = @IPAddress - 4294967296
        ), @IPAddress), CURRENT_TIMESTAMP)
        ON CONFLICT(steamid, address) DO UPDATE SET
            used_at = CURRENT_TIMESTAMP,
            name = excluded.name;
        """;
}
