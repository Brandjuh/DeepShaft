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
    intro = (
        "I built this unofficial Windows manager for solo Deep Shaft players. "
        "Pick the mods you want, switch them on or off, and check what changed before updating.\n\n"
        f"[Download Mod Manager {tag}]({BASE}/releases/latest/download/DeepShaft-Mod-Manager.zip)"
        f"  •  [Setup guide]({BASE}#getting-started)  •  [Release notes]({BASE}/releases)\n\n"
        "**Getting started**\n"
        "1. Back up your saves, close Deep Shaft and extract the ZIP.\n"
        "2. Run `DeepShaftManager.exe` and select `DeepShaft.exe` in your Steam library.\n"
        "3. Click **Install BepInEx** if needed. Select a mod, click **Install**, then launch through Steam.\n\n"
        "**Managing mods**\n"
        "Use **Disable** to keep a mod installed for later or **Remove** to move its file to a backup. "
        "Keep a separate save backup, especially before removing mods that change your world.\n\n"
        "**Keeping things up to date**\n"
        "The manager checks for updates on startup. Close the game and click **Update all** to update installed mods. "
        "Disabled mods stay disabled. Select a mod and click **Changelog** for its history. "
        "Use **Update & restart** to update the manager itself.\n\n"
        f"**Available mods ({len(rows)})**"
    )
    description = intro + "\n\n" + "\n\n".join(lines)
    if len(description) > 4000:
        names = [f"**{name}** `v{version}`" for _, version, name, _, _ in rows]
        description = intro + f"\n[Mod descriptions and controls]({BASE}#readme)\n\n" + "\n".join(names)
    if len(description) > 4000:
        raise ValueError("Catalog exceeds one embed")
    title = ("[TEST] " if test else "") + f"Deep Shaft Mod Manager {tag}"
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
        payload = announcement_embed(update, link)
        result = discord(url, "POST", payload)
        if result["id"] == mid:
            raise SystemExit("Unexpected overview ID.")
        verify_announcement(result, channel, payload)
        print("Verified separate announcement:", result["id"])


def announcement_embed(update, link):
    embed = dict(update["embeds"][0])
    embed["thumbnail"] = {"url": "https://raw.githubusercontent.com/Brandjuh/DeepShaft/main/.github/logo.png"}
    ending = f"\n\n[View all mods and versions]({link})"
    body = embed["description"]
    limit = 4096 - len(ending)
    if len(body.encode("utf-16-le")) // 2 > limit:
        more = f"...\n[Full changelog]({embed['url']})"
        body = body.encode("utf-16-le")[:2 * (limit - len(more))].decode("utf-16-le", "ignore") + more
    embed["description"] = body + ending
    return {"embeds": [embed], "allowed_mentions": {"parse": []}}


def verify_announcement(result, channel, payload):
    actual = (result.get("embeds") or [{}])[0]
    expected = payload["embeds"][0]
    if (result["channel_id"] != channel or result.get("content") or result.get("flags", 0) & 4
            or any(actual.get(k) != expected[k] for k in ("title", "description", "color"))):
        raise SystemExit("Check the Discord announcement before retrying.")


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
