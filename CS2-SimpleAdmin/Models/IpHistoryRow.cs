namespace CS2_SimpleAdmin.Models;

public record IpHistoryRow
{
    public long Steamid { get; init; }
    public string? Name { get; init; }
    // Dapper reads SQLite INTEGER as Int64. Older SQLite writes used signed
    // Int32 for the same bits that MySQL stores as INT UNSIGNED.
    public long Address { get; init; }
    public uint Ipv4 => Address is >= int.MinValue and <= uint.MaxValue
        ? unchecked((uint)Address)
        : throw new InvalidDataException("IP history value is outside the IPv4 range.");
    public DateTime Used_at { get; init; }
}
