"""BrandjuhNL test-only replay of published changelogs."""
import os
from pathlib import Path
import subprocess
from notify import discord, grouped, manager, mods, snowflake

TEST_OVERVIEW = "1583492916331159654"


def previews():
    def read(rev, name):
        return subprocess.check_output(["git", "show", rev + ":" + name]).decode("utf-8-sig")

    tag = "v1.3.1"
    items = mods(read("v1.0.0", "catalog.tsv"), read(tag, "catalog.tsv"),
                 read(tag, "changes.tsv"), Path("packages"))
    return grouped(items), manager(tag, read(tag, "Release.md"))


def send(url, messages):
    hook = discord(url)
    saved = discord(url, mid=TEST_OVERVIEW)
    channel = snowflake(hook["channel_id"])
    guild = snowflake(hook["guild_id"])
    if (saved["channel_id"] != channel or saved["webhook_id"] != hook["id"]
            or not saved["embeds"][0]["title"].startswith("[TEST] ")):
        raise SystemExit("Test overview mismatch. Nothing sent.")
    link = f"https://discord.com/channels/{guild}/{channel}/{TEST_OVERVIEW}"
    for data in messages:
        embed = data["embeds"][0]
        embed["title"] = "[TEST] " + embed["title"]
        embed["description"] += f"\n\n[View all mods and versions]({link})"
        embed["footer"]["text"] += " • Preview only. No new release."
        result = discord(url, "POST", data)
        if (result["channel_id"] != channel or result["webhook_id"] != hook["id"]
                or result["embeds"][0]["description"] != embed["description"]):
            raise SystemExit("Check the test channel before retrying.")
        print("Verified preview:", embed["title"], result["id"], flush=True)


if __name__ == "__main__":
    send(os.environ.pop("DISCORD_WEBHOOK_URL").strip(), previews())
