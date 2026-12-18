"""Offline fixture check for dev/package-beta.py: no network, game, build or install.

The OpenXR Simulator recorder (wuwa-simulator-recorder.exe) has no source in this repository and is never
shipped, even when the source package still carries it; the SteamVR recorder ships as before.
"""
from pathlib import Path
import contextlib
import hashlib
import importlib.util
import io
import json
import sys
import tempfile
import unittest
import zipfile
from unittest.mock import patch

HERE = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('package_beta', HERE / 'package-beta.py')
package_beta = importlib.util.module_from_spec(spec)
spec.loader.exec_module(package_beta)


def write(path, content):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(content)


class SimulatorRecorderNotShipped(unittest.TestCase):
    def test_package_leaves_out_the_simulator_recorder(self):
        with tempfile.TemporaryDirectory(prefix='package-beta-fixture-') as d:
            root = Path(d)
            src = root / 'source'
            backend = b'inert backend fixture; never loaded'
            runtime = 'runtime/Wuthering Waves UEVR - fixture-build'
            write(src / 'app' / runtime / 'UEVRBackend.dll', backend)
            write(src / 'app/builds/fixture-build/profile/config.txt', b'fixture')
            write(src / 'app/dev-tools/wuwa-recorder.exe', b'inert SteamVR recorder fixture')
            write(src / 'app/dev-tools/wuwa-simulator-recorder.exe', b'inert simulator recorder fixture')
            write(src / 'app/dev-tools/openvr_api.dll', b'inert openvr fixture')
            build = {'id': 'fixture-build', 'name': 'Fixture build', 'runtime': runtime,
                     'seed': 'builds/fixture-build/profile', 'sha256': hashlib.sha256(backend).hexdigest(),
                     'savedAt': '2026-12-18T00:00:00+00:00'}
            write(src / 'app/dev/wuwa-builds.json', json.dumps({'schema': 1, 'builds': [build]}).encode())
            write(src / 'app/portable.json', b'{}')
            write(src / 'manifest.json', b'{}')
            notes = root / 'notes.txt'
            write(notes, b'Fixture notes')
            out = root / 'out'
            argv = ['package-beta.py', '--source', str(src), '--build', 'fixture-build', '--out', str(out),
                    '--tag', 'beta-2026-12-18', '--notes', str(notes), '--folder-name', 'WuWa VR fixture']
            with patch.object(sys, 'argv', argv), contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(package_beta.main(), 0)
            pkg = out / 'WuWa VR fixture'
            self.assertFalse((pkg / 'app/dev-tools/wuwa-simulator-recorder.exe').exists())
            self.assertTrue((pkg / 'app/dev-tools/wuwa-recorder.exe').is_file())
            manifest = json.loads((pkg / 'manifest.json').read_text(encoding='utf-8'))
            self.assertNotIn('app/dev-tools/wuwa-simulator-recorder.exe', manifest['files'])
            self.assertIn('app/dev-tools/wuwa-recorder.exe', manifest['files'])
            with zipfile.ZipFile(out / 'WuWa-VR-Launcher.zip') as z:
                names = z.namelist()
            self.assertFalse(any(n.endswith('wuwa-simulator-recorder.exe') for n in names))
            self.assertIn('WuWa VR fixture/app/dev-tools/wuwa-recorder.exe', names)
            # The source package is read-only to the packager.
            self.assertTrue((src / 'app/dev-tools/wuwa-simulator-recorder.exe').is_file())


if __name__ == '__main__':
    unittest.main()
