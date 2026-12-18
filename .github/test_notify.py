"""BrandjuhNL offline announcement checks."""
import hashlib
import json
from pathlib import Path
from unittest.mock import patch
import tempfile
import unittest
import notify


class AnnouncementTests(unittest.TestCase):
    def test_manager(self):
        data = notify.manager("v1.3.1", "Release notes @everyone")
        self.assertEqual(data["allowed_mentions"]["parse"], [])
        self.assertIn("v1.3.1", data["embeds"][0]["url"])
        self.assertIn("Release notes", data["embeds"][0]["description"])
        with self.assertRaises(ValueError):
            notify.manager("v1.3.1-beta", "Preview")

    def test_mod_updates(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            sha = hashlib.sha256(b"example").hexdigest().upper()
            for name in "AB":
                (path / ("BrandjuhNL." + name + ".dll")).write_bytes(b"example")
            catalog = "A\t1.1.0\tAlpha\tinfo\t"+sha+"\nB\t1.0.0\tBeta\tinfo\t"+sha
            changes = "A\t1.1.0\t2026-01-01\tNew feature\nB\t1.0.0\t2026-01-01\tFirst release"
            self.assertEqual(notify.mods(catalog, catalog, changes, path), [])
            messages = notify.mods("A\t1.0.0", catalog, changes, path)
            self.assertEqual(len(messages), 2)
            self.assertIn("Update all", messages[0]["embeds"][0]["description"])
            self.assertIn("Install", messages[1]["embeds"][0]["description"])
            with self.assertRaises(ValueError):
                notify.mods("", catalog.replace(sha, "invalid"), changes, path)

    @patch("notify.http.client.HTTPSConnection")
    def test_delivery(self, client):
        conn = client.return_value
        conn.getresponse.return_value.status = 200
        conn.getresponse.return_value.read.return_value = b'{"id":"123"}'
        data = notify.manager("v1.0.0", "Test")
        notify.post("https://discord.com/api/webhooks/123/example", data)
        conn.request.assert_called_once()
        self.assertTrue(conn.request.call_args.args[1].endswith("?wait=true"))
        self.assertEqual(json.loads(conn.request.call_args.args[2]), data)
        with self.assertRaises(SystemExit):
            notify.post("https://example.com/", data)


if __name__ == "__main__":
    unittest.main()
