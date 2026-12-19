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
            combined = notify.grouped(messages)["embeds"][0]["description"]
            self.assertIn("Alpha v1.1.0", combined)
            self.assertIn("Beta v1.0.0", combined)
            self.assertIsNone(notify.grouped([]))
            with self.assertRaises(ValueError):
                notify.mods("", catalog.replace(sha, "invalid"), changes, path)

    @patch("notify.http.client.HTTPSConnection")
    def test_delivery(self, client):
        conn = client.return_value
        conn.getresponse.return_value.status = 200
        conn.getresponse.return_value.read.return_value = b'{"id":"123456789012345678"}'
        data = notify.manager("v1.0.0", "Test")
        notify.discord("https://discord.com/api/webhooks/123/example", "POST", data)
        conn.request.assert_called_once()
        self.assertTrue(conn.request.call_args.args[1].endswith("?wait=true"))
        self.assertEqual(json.loads(conn.request.call_args.args[2]), data)
        with self.assertRaises(SystemExit):
            notify.discord("https://example.com/", data)


    def test_overview(self):
        index = notify.overview(Path("catalog.tsv").read_text("utf-8-sig"), "v1.3.1")
        body = index["embeds"][0]["description"]
        for item in ("Back up your saves", "DeepShaftManager.exe", "Install BepInEx",
                     "Disable", "Remove", "Update all", "Update & restart", "Changelog"):
            self.assertIn(item, body)
        for row in Path("catalog.tsv").read_text("utf-8-sig").splitlines():
            if row:
                _, version, title, _, _ = row.split("\t")
                self.assertIn(f"**{title}** `v{version}`", body)
        self.assertLessEqual(len(body), 4000)
        mid = "123456789012345678"
        hook = {"channel_id": mid, "guild_id": mid}
        saved = dict(index, channel_id=mid, edited_timestamp="now")
        with patch("notify.discord", side_effect=[hook, {"id": mid}, {}, saved]) as send:
            notify.publish("mock", index, None, "", True)
            self.assertEqual(send.call_args_list[2].args, ("mock", "PATCH", index, mid))
        with patch("notify.discord", side_effect=[hook, {}, saved]) as send:
            notify.publish("mock", index, None, mid)
            self.assertEqual(send.call_count, 3)
        with patch("notify.discord", side_effect=[hook, SystemExit()]) as send:
            with self.assertRaises(SystemExit):
                notify.publish("mock", index, index, mid)
            self.assertEqual(send.call_count, 2)
        for update in (notify.manager("v1.3.2", "New manager notes"),
                       notify.grouped([notify.message("Mod v2", "New mod notes", notify.BASE)]),
                       notify.manager("v1.3.2", "New notes" * 400)):
            link = f"https://discord.com/channels/{mid}/{mid}/{mid}"
            reply = dict(notify.announcement_embed(update, link), channel_id=mid, id="456")
            with patch("notify.discord", side_effect=[hook, {}, saved, reply]) as send:
                notify.publish("mock", index, update, mid)
                payload = send.call_args.args[2]
                self.assertNotIn("content", payload)
                card = payload["embeds"][0]
                self.assertEqual(card["color"], 0xFFAC4E)
                self.assertIn("logo.png", card["thumbnail"]["url"])
                self.assertIn("New", card["description"])
                self.assertIn(link, card["description"])
                self.assertLessEqual(len(card["description"]), 4096)
                self.assertEqual(payload["allowed_mentions"]["parse"], [])
                self.assertNotIn("New manager notes", body)
        with patch.dict("notify.os.environ", {"OVERVIEW_ID": ""}), patch("notify.sys.argv", ["x", "mods"]), patch("notify.discord") as send:
            notify.main()
            send.assert_not_called()


if __name__ == "__main__":
    unittest.main()
