"""Exercise the real installer with synthetic game files in a temporary directory."""
from contextlib import redirect_stdout
import importlib.util
import io
from pathlib import Path
import plistlib
import tempfile
import unittest

INSTALLER = Path(__file__).resolve().parents[1] / "installer/manage.py"


class InstallerTest(unittest.TestCase):
    def setUp(self):
        sandbox = tempfile.TemporaryDirectory()
        self.addCleanup(sandbox.cleanup)
        root = Path(sandbox.name)
        spec = importlib.util.spec_from_file_location("manage", INSTALLER)
        m = self.m = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(m)
        m.here = root / "bundle"
        m.here.mkdir()
        self.app = root / "Contents"
        self.backup = root / "backup"
        self.data = self.app / "Resources/Data"
        self.dll = self.data / "Managed/Lantern.dll"
        self.dll.parent.mkdir(parents=True)
        (self.app / "Info.plist").write_bytes(plistlib.dumps({"CFBundleShortVersionString": "1.5.12620"}))
        game = b"synthetic game"
        self.dll.with_name("Assembly-CSharp.dll").write_bytes(game)
        m.game_hash = m.digest(game)
        self.originals = {"ScriptingAssemblies.json": b'{"names":[],"types":[]}',
                          "RuntimeInitializeOnLoads.json": b'{"root":[]}'}
        m.manifests = {name: m.digest(data) for name, data in self.originals.items()}
        for name, data in self.originals.items():
            (self.data / name).write_bytes(data)
        for version, key in [("", "dll_hash"), ("-1.4.1-aim.1", "aim_hash"),
                             ("-1.4.0", "atlas_hash"), ("-1.3.2", "geo_hash"), ("-1.3.1", "bench_hash"), ("-1.3", "prior_hash"),
                             ("-1.2", "map_hash"), ("-1.1", "legacy_hash")]:
            data = ("Lantern" + version).encode()
            (m.here / ("Lantern" + version + ".dll")).write_bytes(data)
            setattr(m, key, m.digest(data))

    def apply(self, action):
        with redirect_stdout(io.StringIO()):
            self.m.manage(self.app, self.backup, action)

    def test_install_switch_and_restore(self):
        for action, version in [("install",""), ("install",""), ("aim","-1.4.1-aim.1"),
                                ("install",""), ("stable","-1.4.0"),
                                ("install",""), ("classic","-1.3.2"),
                                ("install",""), ("benches","-1.3.1"), ("previous","-1.3"),
                                ("lastmap","-1.2"), ("rollback","-1.1"), ("install","")]:
            self.apply(action)
            self.assertEqual(self.dll.read_bytes(), ("Lantern" + version).encode())
            for name, data in self.originals.items():
                self.assertEqual((self.backup / name).read_bytes(), data)
                self.assertEqual((self.data / name).read_bytes(), self.m.patch(name, data))
        self.apply("restore")
        self.apply("restore")
        self.assertFalse(self.dll.exists())
        for name, data in self.originals.items():
            self.assertEqual((self.data / name).read_bytes(), data)

    def test_direct_upgrade_from_preview(self):
        self.apply("install")
        preview = b"Lantern-1.4.1-preview.2"
        self.m.preview_hash = self.m.digest(preview)
        self.dll.write_bytes(preview)
        manifests = {name: (self.data / name).read_bytes() for name in self.originals}
        self.apply("install")
        self.assertEqual(self.dll.read_bytes(), b"Lantern")
        for name, original in self.originals.items():
            self.assertEqual((self.data / name).read_bytes(), manifests[name])
            self.assertEqual((self.backup / name).read_bytes(), original)
        self.apply("stable")
        self.assertEqual(self.dll.read_bytes(), b"Lantern-1.4.0")
        self.apply("restore")
        self.assertFalse(self.dll.exists())

    def test_external_edit_survives(self):
        self.apply("install")
        manifest = self.data / "RuntimeInitializeOnLoads.json"
        manifest.write_bytes(b"external")
        with self.assertRaises(RuntimeError):
            self.apply("restore")
        self.assertEqual(manifest.read_bytes(), b"external")
        self.assertEqual(self.dll.read_bytes(), b"Lantern")

    def test_corrupt_package_blocked(self):
        (self.m.here / "Lantern.dll").write_bytes(b"invalid")
        with self.assertRaises(RuntimeError):
            self.apply("install")
        self.assertFalse(self.dll.exists())

    def test_bad_aim_retains_current(self):
        self.apply("install")
        (self.m.here / "Lantern-1.4.1-aim.1.dll").write_bytes(b"corrupt")
        with self.assertRaises(RuntimeError):
            self.apply("aim")
        self.assertEqual(self.dll.read_bytes(), b"Lantern")

    def test_bad_stable_retains_current(self):
        self.apply("install")
        (self.m.here / "Lantern-1.4.0.dll").write_bytes(b"corrupt")
        with self.assertRaises(RuntimeError):
            self.apply("stable")
        self.assertEqual(self.dll.read_bytes(), b"Lantern")
