using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Modules.Cvars;
using Dapper;
using Microsoft.Extensions.Logging;

namespace CS2_SimpleAdmin.Managers;

public class ServerManager
{

    /// <summary>
    /// Checks whether the server setting <c>sv_hibernate_when_empty</c> is enabled.
    /// Logs an error if this setting is true, since it prevents the plugin from working properly.
    /// </summary>
    public static void CheckHibernationStatus()
    {
        var convar = ConVar.Find("sv_hibernate_when_empty");
        if (convar == null || !convar.GetPrimitiveValue<bool>())
            return;
        
        CS2_SimpleAdmin._logger?.LogError("Detected setting \"sv_hibernate_when_empty true\", set false to make plugin work properly");
    }
    
    /// <summary>
    /// Initiates the asynchronous process to load server data such as IP address, port, and hostname.
    /// Updates or inserts the server record in the database accordingly.
    /// After loading, triggers admin reload and cache initialization.
    /// Also optionally sends plugin usage metrics if enabled in configuration.
    /// </summary>
    public void LoadServerData()
    {
        CS2_SimpleAdmin.Instance.AddTimer(1.0f, () =>
        {
            if (CS2_SimpleAdmin.ServerLoaded || CS2_SimpleAdmin.DatabaseProvider == null) return;

            // Never call engine vtable slots. Explicit identity wins for NAT and shared databases.
            var config = CS2_SimpleAdmin.Instance.Config;
            var ipAddress = config.ServerIp?.Trim();
            if (string.IsNullOrEmpty(ipAddress))
            {
                ipAddress = ConVar.Find("ip")?.StringValue;
                if (string.IsNullOrWhiteSpace(ipAddress) || ipAddress is "0.0.0.0" or "::" or "localhost")
                {
                    if (config.DatabaseConfig.DatabaseType.Contains("sqlite", StringComparison.OrdinalIgnoreCase))
                        ipAddress = "127.0.0.1";
                    else
                        ipAddress = null;
                }
            }
            if (!System.Net.IPAddress.TryParse(ipAddress, out var addressIp) ||
                addressIp.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
                addressIp.Equals(System.Net.IPAddress.Any))
            {
                CS2_SimpleAdmin._logger?.LogError("Set ServerIp to the IPv4 address used by sa_servers. Only global admins will be loaded.");
                CS2_SimpleAdmin.Instance.ReloadAdmins(null);
                _ = CS2_SimpleAdmin.PlayerManager.LoadRenamedPlayers();
                return;
            }
            ipAddress = addressIp.ToString();

            // Cache remaining ConVar lookups
            var hostportConVar = ConVar.Find("hostport");
            var hostnameConVar = ConVar.Find("hostname");

            var address = $"{ipAddress}:{hostportConVar?.GetPrimitiveValue<int>()}";
            var hostname = hostnameConVar?.StringValue ?? CS2_SimpleAdmin._localizer?["sa_unknown"] ?? "Unknown";
            CS2_SimpleAdmin.IpAddress = address;
            
            Task.Run(async () =>
            {
                try
                {
                    await using var connection = await CS2_SimpleAdmin.DatabaseProvider.CreateConnectionAsync();
                    int? serverId = await connection.ExecuteScalarAsync<int?>(
                        "SELECT id FROM sa_servers WHERE address = @address",
                        new { address });

                    if (serverId == null)
                    {
                        await connection.ExecuteAsync(
                            "INSERT INTO sa_servers (address, hostname) VALUES (@address, @hostname)",
                            new { address, hostname });

                        serverId = await connection.ExecuteScalarAsync<int>(
                            "SELECT id FROM sa_servers WHERE address = @address",
                            new { address });
                    }
                    else
                    {
                        await connection.ExecuteAsync(
                            "UPDATE sa_servers SET hostname = @hostname WHERE address = @address",
                            new { address, hostname });
                    }

                    CS2_SimpleAdmin.ServerId = serverId;
                    CS2_SimpleAdmin._logger?.LogInformation("Loaded server with ip {ip}", ipAddress);

                    CS2_SimpleAdmin.ServerLoaded = true;

                    if (CS2_SimpleAdmin.Instance.CacheManager != null)
                    {
                        await CS2_SimpleAdmin.Instance.CacheManager.InitializeCacheAsync();
                    }

                    // Admins are loaded only now, once ServerId is known, so server-specific admins are included
                    CS2_SimpleAdmin.Instance.ReloadAdmins(null);
                }
                catch (Exception ex)
                {
                    CS2_SimpleAdmin._logger?.LogCritical("Unable to create or get server_id: " + ex.Message);
                    CS2_SimpleAdmin.Instance.ReloadAdmins(null); // still load global admins
                }

                // Renames are server-independent, so load them even when the server row could not be resolved
                await CS2_SimpleAdmin.PlayerManager.LoadRenamedPlayers();

                if (CS2_SimpleAdmin.Instance.Config.EnableMetrics)
                {
                    var queryString = $"?address={address}&hostname={hostname}";
                    var client = CS2_SimpleAdmin.HttpClient;

                    try
                    {
                        await client.GetAsync($"https://api.daffyy.dev/index.php{queryString}");
                    }
                    catch (HttpRequestException ex)
                    {
                        CS2_SimpleAdmin._logger?.LogWarning($"Unable to make metrics call: {ex.Message}");
                    }
                }
            });
            
            CS2_SimpleAdmin.SimpleAdminApi?.OnSimpleAdminReadyEvent();
        });
    }
}