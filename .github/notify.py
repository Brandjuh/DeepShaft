"""BrandjuhNL release and catalog announcements. No external dependencies."""
import hashlib
import http.client
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time

BASE = "https://github.com/Brandjuh/DeepShaft"


def message(title, description, link):
    return {"allowed_mentions": {"parse": []}, "embeds": [{
        "title": title[:256], "description": description.strip()[:4000],
        "url": link, "color": 0xFFAC4E,
        "footer": {"text": "Deep Shaft Mods • BrandjuhNL"},
    }]}


def manager(tag, notes):
    if not re.fullmatch(r"v\d+\.\d+\.\d+", tag):
        raise ValueError("Invalid manager tag")
    url = BASE + "/releases/tag/" + tag
    return message("Deep Shaft Mod Manager " + tag,
                   notes.strip()[:3800] + "\n\n[Download the release](" + url + ")", url)


def mods(before, after, changes, folder):
    old = {r[0]: r[1] for r in (line.split("\t") for line in before.splitlines() if line)}
    notes = {(i, v): text for i, v, date, text in
             (line.split("\t") for line in changes.splitlines() if line)}
    result = []
    for line in after.splitlines():
        if not line:
            continue
        key, version, name, info, sha = line.split("\t")
        if old.get(key) == version:
            continue
        if not re.fullmatch(r"[a-zA-Z0-9]+", key):
            raise ValueError("Invalid mod ID")
        package = folder / ("BrandjuhNL." + key + ".dll")
        if hashlib.sha256(package.read_bytes()).hexdigest().upper() != sha:
            raise ValueError("Package checksum mismatch for " + key)
        change = notes[key, version]
        how = ("Open the manager and click **Refresh**, then **Update all**."
               if key in old else "Open the manager, click **Refresh** and select **Install**.")
        result.append(message(name + " v" + version, change + "\n\n" + how,
                              BASE + "/blob/main/changes.tsv"))
    return result


def discord(url, method="GET", payload=None, mid=None):
    if not re.fullmatch(r"https://discord\.com/api/(?:v\d+/)?webhooks/\d+/[\w.-]+", url):
        raise SystemExit("Check the Discord webhook secret format.")
    path = url[len("https://discord.com"):]
    if mid is not None:
        path += "/messages/" + snowflake(mid)
    if method == "POST":
        path += "?wait=true"
    for attempt in range(3):
        conn = http.client.HTTPSConnection("discord.com", timeout=15)
        try:
            conn.request(method, path, json.dumps(payload).encode() if payload else None,
                         {"Content-Type": "application/json"})
            response = conn.getresponse()
            raw = response.read()
            if response.status == 200:
                data = json.loads(raw)
                if snowflake(data["id"]) != (mid or data["id"]):
                    raise SystemExit("Unexpected Discord message ID.")
                return data
            if response.status != 429 or attempt == 2:
                raise SystemExit("Discord rejected the request (HTTP %d). Check the channel." % response.status)
            time.sleep(min(60, max(1, float(json.loads(raw)["retry_after"]))))
        except Exception:
            raise SystemExit("Discord delivery unconfirmed. Check the channel before retrying.") from None
        finally:
            conn.close()


def snowflake(value):
    if not re.fullmatch(r"\d{16,20}", value):
        raise SystemExit("Invalid Discord ID.")
    return value


def overview(catalog, tag, test=False):
    if not re.fullmatch(r"v\d+\.\d+\.\d+", tag):
        raise ValueError("Invalid release")
    rows = [line.split("\t") for line in catalog.splitlines() if line]
    lines = [f"**{name}** `v{version}`\n{info}" for _, version, name, info, _ in rows]
    if not lines:
        raise ValueError("Empty catalog")
    intro = f"[Download Mod Manager {tag}]({BASE}/releases/latest)  •  [Mod changelog]({BASE}/blob/main/changes.tsv)"
    description = intro + "\n\n" + "\n\n".join(lines)
    if len(description) > 4000:
        raise ValueError("Catalog exceeds one embed")
    title = ("[TEST] " if test else "") + f"Deep Shaft Mods • {len(rows)} available"
    data = message(title, description, BASE)
    data["embeds"][0]["timestamp"] = time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
    return data


def grouped(items):
    if not items:
        return None
    blocks = []
    for item in items:
        embed = item["embeds"][0]
        blocks.append("**" + embed["title"] + "**\n" + embed["description"].rsplit("\n\n", 1)[0])
    ending = "\n\nOpen the manager, click **Refresh**, then **Update all** or **Install** for new mods."
    body = "\n\n".join(blocks)
    if len(body) > 3500:
        body = "\n".join(item["embeds"][0]["title"] for item in items)
        body += f"\n[Read all changes]({BASE}/blob/main/changes.tsv)"
    if len(body) > 3500:
        body = f"[Read all {len(items)} changes]({BASE}/blob/main/changes.tsv)"
    return message("Deep Shaft • Mod update", body + ending, BASE + "/blob/main/changes.tsv")


def publish(url, index, update, mid, initialize=False):
    hook = discord(url)
    guild, channel = snowflake(hook["guild_id"]), snowflake(hook["channel_id"])
    if initialize:
        if mid:
            raise SystemExit("An overview already exists.")
        initial = message("[TEST] Preparing mod list", "Checking the catalog…", BASE) if update else index
        mid = discord(url, "POST", initial)["id"]
        print("Created overview. Message ID:", mid, flush=True)
    snowflake(mid)
    discord(url, "PATCH", index, mid)
    saved = discord(url, mid=mid)
    embed = saved["embeds"][0]
    expected = index["embeds"][0]
    if (saved["channel_id"] != channel or not saved.get("edited_timestamp") or
            any(embed[k] != expected[k] for k in ("title", "description"))):
        raise SystemExit("Could not verify the edited overview.")
    print("Verified edited overview:", embed["title"])
    if update:
        link = f"https://discord.com/channels/{guild}/{channel}/{mid}"
        announcement = update["embeds"][0]
        announcement["description"] += f"\n\n[View all mods and versions]({link})"
        result = discord(url, "POST", update)
        if (result["channel_id"] != channel or result["id"] == mid or
                link not in result["embeds"][0]["description"]):
            raise SystemExit("Check the update link in Discord.")
        print("Verified separate announcement and overview link:", announcement["title"])


def main():
    mode = sys.argv[1]
    mid = os.getenv("OVERVIEW_ID", "").strip()
    if mode in ("mods", "manager") and not mid:
        print("Community overview not activated. Skipping delivery.")
        return
    url = os.environ.pop("DISCORD_WEBHOOK_URL", "").strip()
    catalog = Path("catalog.tsv").read_text("utf-8-sig")
    tag = os.environ["LATEST_TAG"]
    update = None
    if mode == "manager":
        update = manager(os.environ["GITHUB_REF_NAME"], Path("Release.md").read_text("utf-8-sig"))
    elif mode == "mods":
        base = os.environ["BEFORE"]
        if not re.fullmatch("[0-9a-f]{40}", base) or base == "0"*40:
            raise SystemExit("Missing previous catalog revision.")
        previous = subprocess.check_output(["git", "show", base + ":catalog.tsv"]).decode("utf-8-sig")
        update = grouped(mods(previous, catalog, Path("changes.tsv").read_text("utf-8-sig"), Path("packages")))
    elif mode == "test":
        update = message("[TEST] Deep Shaft • Mod update",
                         "This is a delivery test. No new release was published.\n\n"
                         "**Build Grid**\nExample change to grid snapping.\n\n"
                         "**Belt Height**\nExample change to height controls.", BASE)
    elif mode != "initialize":
        raise SystemExit("Unknown mode")
    publish(url, overview(catalog, tag, mode == "test"), update, mid, mode in ("test", "initialize"))


if __name__ == "__main__":
    main()
