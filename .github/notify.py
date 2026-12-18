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


def post(url, payload):
    if not re.fullmatch(r"https://discord\.com/api/(?:v\d+/)?webhooks/\d+/[\w.-]+", url):
        raise SystemExit("Check the Discord webhook secret format.")
    for attempt in range(3):
        conn = http.client.HTTPSConnection("discord.com", timeout=15)
        try:
            conn.request("POST", url[len("https://discord.com"):] + "?wait=true",
                         json.dumps(payload).encode(), {"Content-Type": "application/json"})
            response = conn.getresponse()
            raw = response.read()
            if response.status == 200 and json.loads(raw).get("id"):
                return
            if response.status != 429 or attempt == 2:
                raise SystemExit("Discord rejected the announcement (HTTP %d)." % response.status)
            time.sleep(min(60, max(1, float(json.loads(raw)["retry_after"]))))
        except Exception:
            raise SystemExit("Discord delivery unconfirmed. Check the channel before retrying.") from None
        finally:
            conn.close()


def main():
    secret = os.environ.pop("DISCORD_WEBHOOK_URL", "").strip()
    if sys.argv[1] == "manager":
        payloads = [manager(os.environ["GITHUB_REF_NAME"], Path("Release.md").read_text("utf-8-sig"))]
    elif sys.argv[1] == "mods":
        base = os.environ["BEFORE"]
        if not re.fullmatch("[0-9a-f]{40}", base) or base == "0"*40:
            raise SystemExit("Missing previous catalog revision.")
        previous = subprocess.check_output(["git", "show", base + ":catalog.tsv"]).decode("utf-8-sig")
        payloads = mods(previous, Path("catalog.tsv").read_text("utf-8-sig"),
                        Path("changes.tsv").read_text("utf-8-sig"), Path("packages"))
    else:
        raise SystemExit("Expected manager or mods")
    if not secret:
        print("Discord not configured. Skipping delivery.")
        return
    for payload in payloads:
        post(secret, payload)
        print("Discord confirmed delivery:", payload["embeds"][0]["title"])


if __name__ == "__main__":
    main()
