# Adapted from dAn0id/wcs2 under the MIT license reproduced in setup.py.
"""Run with python3 test_setup.py on Linux."""
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import setup


class CompatibilityTests(unittest.TestCase):
    def test_panorama_polygon_assets(self):
        import re
        import xml.etree.ElementTree as ET
        hud = Path(__file__).resolve().parent / "hud/panorama"
        css = (hud / "styles/custom_game/advanced_admin.css").read_text(encoding="utf-8")
        folder = hud / "images/custom_game/advanced_admin"
        files = {f.stem for f in folder.glob("*.svg")}
        self.assertEqual(files, set(re.findall(r"advanced_admin/(\w+)\.vsvg", css)))
        self.assertTrue({"players", "admin", "server", "server_advanced", "bots", "fun",
                         "home", "back", "module", "terrain"} <= files)
        for name in sorted(files):
            with self.subTest(asset=name):
                root = ET.parse(folder / (name + ".svg")).getroot()
                self.assertGreater(len(root), 0)
                for path in root:
                    self.assertEqual(path.tag, "{http://www.w3.org/2000/svg}path")
                    data = path.attrib["d"]
                    self.assertRegex(data, r"^M[-0-9. MLZ]+$")
                    self.assertIn("L", data)
                    if name != "terrain":
                        self.assertTrue(data.endswith("Z"))
                        self.assertEqual(path.get("fill"), "#ffa45e")

    def test_no_direct_engine_bindings(self):
        import re
        root = Path(__file__).resolve().parent
        files = [p for folder in ("CS2-SimpleAdmin", "CS2-SimpleAdminApi", "Modules")
                 for p in (root / folder).rglob("*.cs") if not {"obj", "bin"}.intersection(p.parts)]
        self.assertTrue(files)
        bindings = re.compile(r"\b(?:unsafe\b|GameData\s*\.\s*Get(?:Signature|Offset)|MemoryFunction\w*|"
                              r"VirtualFunctions\s*\.|NativeAPI\s*\.\s*GetValveInterface|"
                              r"Marshal\s*\.\s*GetDelegateForFunctionPointer|Unsafe\s*\.\s*Write)")
        for file in files:
            with self.subTest(file=file):
                match = bindings.search(file.read_text(encoding="utf-8-sig"))
                self.assertIsNone(match, f"Review native engine dependency in {file}")

    def test_german_menus(self):
        import json
        import re
        root = Path(__file__).resolve().parent
        for module in ["", "_FunCommands", "_ServerBotManager"]:
            name = "CS2-SimpleAdmin" + module
            folder = (root / "Modules" / name if module else root) / name / "lang"
            de, en = [json.loads((folder / f"{lang}.json").read_text(encoding="utf-8-sig"))
                      for lang in ("de", "en")]
            if not module:
                self.assertEqual(de["sa_menu_back"], "Zurück")
                self.assertEqual(en["sa_menu_back"], "Go back")
            self.assertFalse(en.keys() - de.keys())
            for key, label in en.items():
                with self.subTest(key=key):
                    self.assertNotEqual(de[key].strip().casefold(), "hinten")
                    self.assertEqual(sorted(re.findall(r"\{\d+\}", label)),
                                     sorted(re.findall(r"\{\d+\}", de[key])))

    def test_release_payload(self):
        import hashlib
        import zipfile
        package = setup.OPTIONS[5]
        url, digest, _ = setup.PACKAGES[package]
        path = Path(__file__).parent / "dist" / url.split("/")[-1]
        self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), digest)
        with zipfile.ZipFile(path) as archive:
            self.assertIsNone(archive.testzip())
            self.assertTrue(set(setup.MARKERS[package]).issubset(archive.namelist()))
            for name in archive.namelist():
                self.assertTrue(name.startswith(setup.CSS))
                self.assertNotIn("MenuManagerApi.dll", name)
                self.assertFalse(name.endswith((".sqlite", ".pdb")))


class SetupTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name) / "csgo"
        self.root.mkdir()
        self.stage = Path(tmp.name) / "stage"
        self.stage.mkdir()

    def test_profiles(self):
        before = ('mm_extra_addons "3861001356" // WCS2\r\nmm_client_extra_addons "42"\r\n'
                  'mm_addon_debug\t"0"  // local\r\nmm_unknown 4\r\n')
        self.assertEqual(setup.configure(before, "preserve"), setup.workshop(before))
        dev = setup.configure(before, "development")
        self.assertIn('mm_extra_addons "3861001356,3861642963" // WCS2\r\n', dev)
        self.assertIn('mm_client_extra_addons "42"\r\n', dev)
        self.assertIn('mm_addon_debug\t"1"  // local\r\nmm_unknown 4\r\n', dev)
        self.assertNotIn("\n", dev.replace("\r\n", ""))
        self.assertEqual(setup.configure(dev, "development"), dev)
        prod = setup.configure(dev, "production")
        self.assertIn("mm_cache_clients_duration 3600", prod)
        self.assertIn("mm_cache_clients_with_addons 1", prod)
        self.assertIn("mm_addon_mount_download 1", prod)
        self.assertEqual(setup.configure(prod, "development"), dev)
        for bad in ["mm_addon_debug 1", "other 0; mm_addon_debug 1", "mm_extra_addons_timeout yes"]:
            with self.assertRaises(ValueError):
                setup.configure(before + bad, "production")
        path = self.root / setup.CFG
        path.parent.mkdir(parents=True)
        path.write_bytes(b"\xef\xbb\xbf" + before.encode())
        self.assertEqual(setup.plan(self.root, self.stage, [setup.OPTIONS[7]], "development"), [Path(setup.CFG)])
        self.assertEqual((self.stage / setup.CFG).read_bytes(), b"\xef\xbb\xbf" + dev.encode())

    def test_loader(self):
        failed = "[MultiAddonManager] DownloadAddon: Addon download for 123 failed to start\n"
        retry = "[MultiAddonManager] Addon download started for 123\n"
        self.assertFalse(setup.loader_ok(failed))
        self.assertFalse(setup.loader_ok(failed + retry.replace("123", "456")))
        self.assertTrue(setup.loader_ok(failed + retry))
        self.assertFalse(setup.loader_ok(failed + retry + "[MultiAddonManager] Addon 123 download failed"))
        self.assertFalse(setup.loader_ok("Failed to lookup the signature for ReplyConnection"))
        self.assertTrue(setup.navigation_icons(b"\0back\0abc\0home\0"))
        self.assertFalse(setup.navigation_icons(b"\0fallback\0home\0"))

    def test_doctor(self):
        log = ("Finished loading plugin CS2-SimpleAdmin (RELEASE)\nAdmin cache initialized\n"
               "Loaded admins!\nAdvancedAdmin health pid=17 ready=True hud=idle\n")
        good = lambda data: all(ok for ok, _ in setup.runtime_checks(data, "17"))
        self.assertTrue(good(log))
        for key, bad in [("pid=17", "pid=18"), ("ready=True", "ready=False"), ("hud=idle", "hud=invalid")]:
            self.assertFalse(good(log.replace(key, bad)))
        self.assertFalse(good(log + "AdvancedAdmin Panorama failed"))
        self.assertFalse(good(log + "Finished loading plugin CS2-SimpleAdmin (RELEASE)"))
        self.assertTrue(setup.mounted("[MultiAddonManager] Adding search path: /730/3861642963/3861642963.vpk"))
        self.assertFalse(setup.mounted("[MultiAddonManager] Adding search path: /730/38616429630"))

    def test_timers(self):
        before = 'sv_hibernate_when_empty "1" // set by admin\r\n'
        after = 'sv_hibernate_when_empty 0 // set by admin\r\n'
        self.assertEqual(setup.timers(before), after)
        self.assertEqual(setup.timers(after), after)
        with self.assertRaises(ValueError):
            setup.timers(before * 2)

    def test_wcs2(self):
        line = 'mm_extra_addons "3861001356" // WCS2\n'
        out = setup.workshop(line)
        self.assertEqual(out, 'mm_extra_addons "3861001356,3861642963" // WCS2\n')
        self.assertEqual(out, setup.workshop(out))

    def test_preview_conflict(self):
        name = setup.OPTIONS[5]
        for marker in setup.MARKERS[name]:
            dest = self.root / marker
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(b"old")
        def unpack(_, folder):
            for marker in setup.MARKERS[name]:
                dest = folder / marker
                dest.parent.mkdir(parents=True, exist_ok=True)
                dest.write_bytes(b"new")
        with patch("setup.unpack", unpack), self.assertRaisesRegex(ValueError, "migration"):
            setup.prepare(self.root, self.stage, name, setup.inspect(self.root))
        self.assertFalse(list(self.stage.iterdir()))

    def test_registration(self):
        text = "\tGame_LowViolence csgo_lv\r\n\tGame csgo\r\n"
        result = setup.register(text)
        self.assertEqual(result, text.replace("\tGame csgo", "\tGame\tcsgo/addons/metamod\r\n\tGame csgo"))
        self.assertEqual(setup.register(result), result)
        with self.assertRaises(ValueError):
            setup.register("// Game csgo")

    def test_workshop(self):
        text = 'mm_client_extra_addons "123,456" // maps\r\n'
        result = setup.workshop(text)
        self.assertEqual(result, text + 'mm_extra_addons "' + setup.ITEM + '"\r\n')
        self.assertEqual(setup.workshop(result), result)
        with self.assertRaises(ValueError):
            setup.workshop(text * 2)

    def test_workshop_migration(self):
        item = setup.ITEM
        before = (f'mm_client_extra_addons "1,{item},2" // keep\r\n'
                  f'mm_extra_addons "{item},3,{item}"\r\n')
        after = 'mm_client_extra_addons "1,2" // keep\r\nmm_extra_addons "3,' + item + '"\r\n'
        self.assertEqual(setup.workshop(before), after)
        self.assertEqual(setup.workshop(after), after)
        self.assertEqual(setup.workshop(""), f'mm_extra_addons "{item}"\n')
        for bad in ['mm_extra_addons "x"', 'mm_extra_addons ""\nmm_extra_addons ""']:
            with self.assertRaises(ValueError):
                setup.workshop(bad)

    def test_workshop_plan(self):
        path = self.root / setup.CFG
        path.parent.mkdir(parents=True)
        data = f'mm_client_extra_addons "{setup.ITEM}" // HUD\r\n'
        path.write_bytes(data.encode("utf-8-sig"))
        self.assertEqual(setup.plan(self.root, self.stage, []), [])
        self.assertEqual(setup.plan(self.root, self.stage, [setup.OPTIONS[7]]), [Path(setup.CFG)])
        self.assertEqual((self.stage / setup.CFG).read_bytes(), setup.workshop(data).encode("utf-8-sig"))
        self.assertEqual(path.read_bytes(), data.encode("utf-8-sig"))

    def test_conflict(self):
        (self.root / "example.so").write_bytes(b"old")
        (self.stage / "example.so").write_bytes(b"new")
        with self.assertRaises(ValueError):
            setup.plan(self.root, self.stage, [])

    def test_link(self):
        (self.root / "addons").symlink_to(self.stage)
        with self.assertRaises(ValueError):
            setup.safe(self.root, "addons/test")

    def test_rollback(self):
        (self.root / "old").write_bytes(b"original")
        for name in ("old", "new"):
            (self.stage / name).write_bytes(b"test")
        with self.assertRaises(FileNotFoundError):
            setup.install(self.root, self.stage, ["new", "old", "nested/missing"])
        self.assertEqual((self.root / "old").read_bytes(), b"original")
        self.assertFalse((self.root / "new").exists())
        self.assertFalse((self.root / "nested").exists())

    def test_existing_metamod(self):
        for rel in setup.MM:
            for folder in (self.root, self.stage):
                (folder / rel).parent.mkdir(parents=True, exist_ok=True)
                (folder / rel).write_bytes(folder.name.encode())
        with patch("setup.ask", side_effect=["n", "REPLACE"]):
            changes = setup.plan(self.root, self.stage, [setup.OPTIONS[0]])
        self.assertEqual(set(changes), set(setup.MM))
        with patch("setup.ask", return_value="y"):
            self.assertEqual(setup.plan(self.root, self.stage, [setup.OPTIONS[0]]), [])

    @patch("setup.subprocess.run")
    def test_corrupt_download(self, download):
        (self.stage.parent / "download").write_bytes(b"bad")
        with self.assertRaisesRegex(ValueError, "SHA-256"):
            setup.unpack(setup.OPTIONS[0], self.stage)
        self.assertFalse(list(self.stage.iterdir()))


class DiscoveryTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name).resolve()
        self.a = self.root / "host/.ampdata/instances/CS201/counter-strike2/730/game"
        self.b = self.root / "custom/serverfiles/game"
        for game in [self.a, self.b]:
            for rel in ("csgo/gameinfo.gi", setup.CS2_BINARY):
                file = game / rel
                file.parent.mkdir(parents=True)
                file.touch()

    def test_search(self):
        (self.root / "alias").symlink_to(self.a, target_is_directory=True)
        self.assertEqual(setup.find_servers([self.root, self.root, self.b], {self.a: "12"}),
                         sorted([self.a, self.b]))
        self.assertIn("RUNNING", setup.server_label(self.a, {self.a: "12"}))
        (self.a / setup.CS2_BINARY).unlink()
        self.assertEqual(setup.find_servers([self.root], {}), [self.b])
        (self.b / "csgo/gameinfo.gi").unlink()
        self.assertEqual(setup.find_servers([self.root], {}), [])

    def test_server_config(self):
        cfg = self.b / "csgo/cfg/server.cfg"
        cfg.parent.mkdir()
        self.assertEqual(setup.server_details(self.b, None), ("Unknown server", "?"))
        cfg.write_text('// hostname Fake\nhostname "Public #2" // note\nhostport "27019"\nrcon_password hidden\n')
        self.assertEqual(setup.server_details(self.b, None), ("Public #2", "27019"))
        cfg.write_text('port 65536\nhostname "Test\x1bName"\n')
        self.assertEqual(setup.server_details(self.b, None), ("TestName", "?"))
        cfg.rename(cfg.with_suffix(".other"))
        cfg.symlink_to(cfg.with_suffix(".other"))
        self.assertEqual(setup.server_details(self.b, None), ("Unknown server", "?"))

    def test_amp_game_port(self):
        module = self.a.parents[2] / "GenericModule.kvp"
        module.write_text('App.AppSettings={"hostname":"Test Server","password":"hidden"}\n'
                          'App.PrimaryApplicationPortRef=GamePort\n'
                          'App.Ports=[{"Ref":"AdminPort","Port":8085},{"Ref":"GamePort","Port":27016}]\n')
        self.assertEqual(setup.server_details(self.a, None), ("Test Server", "27016"))
        module.write_text('App.AppSettings=broken\nApp.Ports=[]\n')
        self.assertEqual(setup.server_details(self.a, None), ("Unknown server", "?"))

    def test_launch_arguments(self):
        args = "\0".join(["cs2", "-port", "27015", "+hostname", "Live Server", "+rcon_password", "hidden"])
        with patch("os.readlink", return_value=str(self.b / setup.CS2_BINARY)), \
             patch("setup.metadata_text", side_effect=lambda path: args if path.name == "cmdline" else ""):
            self.assertEqual(setup.server_details(self.b, "12"), ("Live Server", "27015"))

    def test_running_then_stopped(self):
        with patch("setup.Path.cwd", return_value=self.root), patch("setup.search_roots", return_value=[self.root]), \
             patch("setup.running_games", return_value=[(self.a, "12")]), \
             patch("setup.menu", side_effect=[2, 1]), patch("setup.ask", side_effect=["", "yes"]):
            self.assertEqual(setup.choose_game(), self.b)
            with self.assertRaises(ValueError):
                setup.check_stopped(self.a)

    def test_manual_and_current_directory(self):
        with patch("setup.Path.cwd", return_value=self.a.parent):
            self.assertEqual(setup.choose_game(), self.a)
        with patch("setup.Path.cwd", return_value=self.root), patch("setup.search_roots", return_value=[]), \
             patch("setup.running_games", return_value=[]), patch("setup.ask", return_value=str(self.b)):
            self.assertEqual(setup.choose_game(), self.b)


if __name__ == "__main__":
    unittest.main()
