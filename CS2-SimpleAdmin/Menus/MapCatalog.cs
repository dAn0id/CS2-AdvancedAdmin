using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace CS2_SimpleAdmin.Menus;

internal enum MapGroup { Defusal, Hostage, ArmsRace, Other, Workshop }

internal sealed record MapChoice(string Name, MapGroup Group, string Target, string? InternalName)
{
    internal bool IsCurrent(string current)
    {
        var path = current.Replace('\\', '/').Split('/');
        if (path.Length >= 3 && path[^3].Equals("workshop", StringComparison.OrdinalIgnoreCase)
            && long.TryParse(path[^2], out _) && Group == MapGroup.Workshop && long.TryParse(Target, out _))
            return Target == path[^2];
        var map = Path.GetFileNameWithoutExtension(path[^1]);
        return map.Equals(InternalName, StringComparison.OrdinalIgnoreCase)
            || map.Equals(Target, StringComparison.OrdinalIgnoreCase)
            || map.Equals(Name, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class MapCatalog
{
    private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;

    private static bool Playable(string? name)
    {
        if (name == null || !Regex.IsMatch(name, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z")) return false;
        return !Regex.IsMatch(name.ToLowerInvariant(),
            @"(^|_)(vanity|background|skybox|preview|lobby|benchmark|test|testmap\d*|untitled|credits|prefab)(_|$)|^graphics_settings$|^workshop_preview");
    }

    private static MapGroup Group(string map) => map.ToLowerInvariant() switch
    {
        var n when n.StartsWith("de_") => MapGroup.Defusal,
        var n when n.StartsWith("cs_") => MapGroup.Hostage,
        var n when n.StartsWith("ar_") => MapGroup.ArmsRace,
        _ => MapGroup.Other
    };

    internal static MapChoice[] Scan(string game, string mode, List<string> defaults,
        Dictionary<string, long?> workshop, Action<string> warn)
    {
        var result = new List<MapChoice>();
        var seen = new HashSet<string>(IgnoreCase);
        bool Discover(int count) => mode is "merge" || (mode is "auto" && count == 0);
        void Local(string name)
        {
            if (Playable(name) && seen.Add(name))
                result.Add(new(name, Group(name), name, name));
        }
        foreach (var name in defaults) Local(name);
        if (Discover(defaults.Count))
        {
            var maps = Path.Combine(game, "csgo", "maps");
            foreach (var file in Entries(maps, false, warn).OrderBy(f => f, IgnoreCase))
            {
                if (!file.EndsWith(".vpk", StringComparison.OrdinalIgnoreCase)) continue;
                var name = Path.GetFileNameWithoutExtension(file);
                if (name.EndsWith("_dir", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
                if (!Regex.IsMatch(name, @"_\d{3}$") || !File.Exists(Path.Combine(maps, name[..^4] + "_dir.vpk")))
                    Local(name);
            }
        }

        var installed = new Dictionary<long, string>();
        if (Discover(workshop.Count) || workshop.Count > 0)
        {
            foreach (var bin in new[] { "linuxsteamrt64", "win64", "" })
            {
                var root = Path.Combine(game, "bin", bin, "steamapps", "workshop", "content", "730");
                if (bin == "") root = Path.Combine(game, "steamapps", "workshop", "content", "730");
                foreach (var dir in Entries(root, true, warn))
                {
                    if (!long.TryParse(Path.GetFileName(dir), out var id) || id <= 0 || installed.ContainsKey(id)) continue;
                    if (!Discover(workshop.Count) && !workshop.ContainsValue(id)) continue;
                    var file = Path.Combine(dir, $"{id}_dir.vpk");
                    if (!File.Exists(file)) file = Path.Combine(dir, $"{id}.vpk");
                    if (!File.Exists(file)) continue;
                    try
                    {
                        if (ReadMap(file) is { } name) installed[id] = name;
                    }
                    catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
                    {
                        warn($"Skipping Workshop item {id}: {e.Message}");
                    }
                }
            }
        }
        var ids = new HashSet<long>();
        var named = new HashSet<string>(IgnoreCase);
        foreach (var (label, id) in workshop)
        {
            if (string.IsNullOrWhiteSpace(label) || label.Any(char.IsControl)) continue;
            if (id is > 0 && ids.Add(id.Value))
                result.Add(new(label, MapGroup.Workshop, id.Value.ToString(), installed.GetValueOrDefault(id.Value)));
            else if (id == null && Playable(label) && named.Add(label))
                result.Add(new(label, MapGroup.Workshop, label, label));
        }
        if (Discover(workshop.Count))
        {
            foreach (var (id, name) in installed.OrderBy(x => x.Value, IgnoreCase).ThenBy(x => x.Key))
                if (!ids.Contains(id) && !named.Contains(name))
                    result.Add(new(name, MapGroup.Workshop, id.ToString(), name));
        }
        return result.ToArray();
    }

    private static string[] Entries(string folder, bool directories, Action<string> warn)
    {
        try
        {
            if (!Directory.Exists(folder)) return [];
            return directories ? Directory.GetDirectories(folder) : Directory.GetFiles(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            warn(e.Message);
            return [];
        }
    }

    // Only read the bounded VPK directory tree. A Workshop ID launches one item,
    // so prefer its largest playable map over bundled test levels and skyboxes.
    private static string? ReadMap(string path)
    {
        using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new BinaryReader(file);
        if (reader.ReadUInt32() != 0x55AA1234) return null;
        var version = reader.ReadUInt32();
        var size = reader.ReadUInt32();
        if (version is not (1 or 2) || size is 0 or > 16 * 1024 * 1024) return null;
        if (version == 2) file.Position = 28;
        if (size > file.Length - file.Position) return null;
        var tree = reader.ReadBytes((int)size);
        int pos = 0;
        string Word()
        {
            if (pos >= tree.Length) throw new InvalidDataException("Incomplete VPK");
            int end = Array.IndexOf(tree, (byte)0, pos);
            if (end < 0 || end - pos > 4096) throw new InvalidDataException("Invalid VPK key");
            var value = Encoding.UTF8.GetString(tree, pos, end - pos);
            pos = end + 1;
            return value;
        }
        string? best = null;
        uint largest = 0;
        while (Word() is { Length: > 0 } ext)
        while (Word() is { Length: > 0 } folder)
        while (Word() is { Length: > 0 } name)
        {
            if (tree.Length - pos < 18 || tree[pos+16] != 255 || tree[pos+17] != 255)
                throw new InvalidDataException("Invalid VPK entry");
            var preload = BinaryPrimitives.ReadUInt16LittleEndian(tree.AsSpan(pos+4));
            var length = BinaryPrimitives.ReadUInt32LittleEndian(tree.AsSpan(pos+12));
            pos += 18 + preload;
            if (IgnoreCase.Equals(folder, "maps") && (IgnoreCase.Equals(ext, "vpk") || IgnoreCase.Equals(ext, "vmap_c"))
                && length > largest && Playable(name))
                (best, largest) = (name, length);
        }
        return best;
    }
}
