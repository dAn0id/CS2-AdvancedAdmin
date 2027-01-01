using CS2_SimpleAdmin.Menus;
using System.Text;

internal static class MapTests
{
    internal static void Run()
    {
        var root = Directory.CreateTempSubdirectory("aa-maps-");
        try
        {
            var local = root.CreateSubdirectory("csgo/maps");
            foreach (var name in new[] { "de_dust2", "ar_baggage", "cs_office", "rush_001", "de_dust2_vanity",
                "graphics_settings", "lobby_mapveto", "workshop_preview_dust2", "background", "de_nuke_skybox",
                "de_mirage_dir", "de_mirage_000", "de_testmap01" })
                File.WriteAllText(Path.Combine(local.FullName, name + ".vpk"), "test");

            void Archive(int id, int version, string folder, params (string Name, int Size)[] entries)
            {
                var dir = root.CreateSubdirectory("bin/linuxsteamrt64/steamapps/workshop/content/730/" + id);
                using var buffer = new MemoryStream();
                using var writer = new BinaryWriter(buffer);
                writer.Write(Encoding.UTF8.GetBytes("vpk\0" + folder + "\0"));
                foreach (var (name, size) in entries)
                {
                    writer.Write(Encoding.UTF8.GetBytes(name + "\0"));
                    writer.Write(0);
                    writer.Write((ushort)2);
                    writer.Write((ushort)0);
                    writer.Write(0);
                    writer.Write(size);
                    writer.Write(ushort.MaxValue);
                    writer.Write((ushort)0);
                }
                writer.Write(new byte[3]);
                using var file = new BinaryWriter(File.Create(Path.Combine(dir.FullName, id + (version == 2 ? "_dir.vpk" : ".vpk"))));
                file.Write(0x55AA1234);
                file.Write(version);
                file.Write((int)buffer.Length);
                if (version == 2) file.Write(new byte[16]);
                file.Write(buffer.ToArray());
            }
            Archive(123, 1, "maps", ("de_lake_skybox", 900), ("untitled_1", 700), ("de_lake", 400), ("x", 100));
            Archive(124, 2, "maps", ("cs_docks", 500));
            Archive(125, 2, "panorama", ("de_notamap", 300));
            var broken = root.CreateSubdirectory("bin/linuxsteamrt64/steamapps/workshop/content/730/126");
            File.WriteAllBytes(Path.Combine(broken.FullName, "126.vpk"), [1,2]);
            List<string> errors = [];
            MapChoice[] Scan(string mode, List<string> maps, Dictionary<string,long?> ws) =>
                MapCatalog.Scan(root.FullName, mode, maps, ws, errors.Add);
            void Check(bool ok, string description)
            {
                if (!ok) throw new Exception(description);
            }
            var auto = Scan("auto", [], []);
            Check(auto.Length == 7 && errors.Count == 1, "VPK filtering and malformed archive isolation");
            Check(auto.Select(m => m.Group).Distinct().Count() == 5, "categories");
            Check(auto.Single(x => x.Name == "de_lake").Target == "123", "primary Workshop map");
            Check(auto.Single(x => x.Name == "de_dust2").IsCurrent("DE_DUST2"), "case insensitive current");
            Check(Scan("manual", [], []).Length == 0, "intentional empty lists");
            Check(Scan("auto", ["cs_office"], []).Length == 3, "independent discovery");
            var merged = Scan("merge", ["cs_office","cs_office","bad;quit"], new() { ["Docks"] = 124, ["de_lake"] = null });
            Check(merged.Length == 7, "manual precedence and deduplication");
            var docks = merged.Single(m => m.Name == "Docks");
            Check(docks.IsCurrent("workshop/124/cs_docks") && docks.IsCurrent("cs_docks") &&
                !docks.IsCurrent("workshop/123/cs_docks"), "current Workshop ID and alias");
            Check(Scan("manual", ["de_dust2"], new() { ["Bad;quit"] = null, ["New"] = 999 }).Length == 2, "manual targets");
            File.Delete(Path.Combine(local.FullName, "cs_office.vpk"));
            Archive(127, 2, "maps", ("aim_duel", 200));
            var updated = Scan("auto", [], []);
            Check(updated.Any(m => m.Name == "aim_duel") && updated.All(m => m.Name != "cs_office"), "refresh");
            Console.WriteLine("Map discovery, Workshop, configuration and current map checks passed.");
        }
        finally { root.Delete(true); }
    }
}
