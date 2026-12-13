"""Package checks are portable and never start a server or access the network."""
import copy
import hashlib
import importlib.util
import json
import pathlib
import tempfile
import unittest
import zipfile

spec = importlib.util.spec_from_file_location('pts_deploy', pathlib.Path(__file__).with_name('pts-deploy.py'))
deploy = importlib.util.module_from_spec(spec)
spec.loader.exec_module(deploy)


class PackageTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = pathlib.Path(self.temp.name)
        self.archive = self.root / 'JondoEmu-pts-test-linux-x64.zip'
        self.data = {'.jondo-root': b'', 'Jondo Server': b'binary',
                     'datos/world.zip': b'world', 'content/quests.json': b'[]'}
        self.version = 'pts-test'
        self.commit = '1' * 40

    def tearDown(self):
        self.temp.cleanup()

    def manifest(self):
        return {'version': self.version, 'platform': 'linux-x64', 'full': self.archive.name,
                'source_commit': self.commit,
                'files': [{'path': name, 'size': len(value), 'sha256': hashlib.sha256(value).hexdigest()}
                          for name, value in self.data.items()]}

    def archive_files(self, extra=None):
        with zipfile.ZipFile(self.archive, 'w') as archive:
            for name, value in self.data.items():
                archive.writestr('JondoEmu/' + name, value)
            if extra:
                archive.writestr(extra, b'unsafe')

    def verify(self, manifest=None, version=None, commit=None):
        return deploy.verify_extract(self.archive, manifest or self.manifest(), self.root / 'out',
                                     version or self.version, commit or self.commit)

    def test_valid(self):
        self.archive_files()
        self.assertEqual((self.verify() / 'Jondo Server').read_bytes(), b'binary')

    def test_modified_hash(self):
        self.archive_files()
        manifest = self.manifest()
        manifest['files'][1]['sha256'] = '0' * 64
        with self.assertRaises(ValueError):
            self.verify(manifest)

    def test_traversal(self):
        self.archive_files('JondoEmu/../outside')
        with self.assertRaises(ValueError):
            self.verify()
        self.assertFalse((self.root / 'outside').exists())

    def test_mutable_database_rejected(self):
        self.data['bases/auth.db'] = b'private'
        self.archive_files()
        with self.assertRaises(ValueError):
            self.verify()

    def test_mutable_mod_preferences_rejected(self):
        self.data['mods/data/heroes/ai-play.json'] = b'[2]'
        self.archive_files()
        with self.assertRaisesRegex(ValueError, 'mutable'):
            self.verify()

    def test_unlisted_file_rejected(self):
        self.archive_files('JondoEmu/extra.txt')
        with self.assertRaises(ValueError):
            self.verify()

    def test_wrong_version_rejected(self):
        self.archive_files()
        with self.assertRaises(ValueError):
            self.verify(version='pts-wrong')

    def test_wrong_commit_rejected(self):
        self.archive_files()
        with self.assertRaises(ValueError):
            self.verify(commit='2' * 40)

    def test_archive_digest_rejected(self):
        self.archive_files()
        manifest = self.manifest()
        manifest['archive_sha256'] = '0' * 64
        with self.assertRaises(ValueError):
            self.verify(manifest)

    def test_reserved_metadata_rejected(self):
        self.data[deploy.RELEASE_RECORD] = b'{}'
        self.archive_files()
        with self.assertRaises(ValueError):
            self.verify()

    def test_local_package_provenance(self):
        self.archive_files()
        manifest = self.root / 'manifest.json'
        manifest.write_text(json.dumps(self.manifest()), encoding='utf-8')
        _, record = deploy.obtain_package(self.version, self.root, self.archive, manifest, self.commit)
        self.assertEqual(record['source_commit'], self.commit)
        self.assertEqual(record['archive_sha256'], deploy.sha(self.archive))
        self.assertEqual(record['source'], 'local-package')


if __name__ == '__main__':
    unittest.main(verbosity=2)
