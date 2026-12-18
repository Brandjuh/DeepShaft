"""Offline checks for BrandjuhNL test messages."""
from unittest.mock import patch
import preview

mid = preview.TEST_OVERVIEW
hook = dict(channel_id=mid, guild_id=mid, id=mid)
saved = dict(channel_id=mid, webhook_id=mid, embeds=[{"title": "Community"}])
messages = preview.previews()
with patch("preview.discord", side_effect=[hook, saved]) as request:
    try:
        preview.send("mock", messages)
    except SystemExit:
        pass
    else:
        raise AssertionError("Unexpected post")
    assert request.call_count == 2

saved["embeds"][0]["title"] = "[TEST] Overview"
def fake(url, method="GET", payload=None, mid=None):
    if method == "GET":
        return saved if mid else hook
    assert method == "POST"
    assert payload["allowed_mentions"]["parse"] == []
    assert payload["embeds"][0]["title"].startswith("[TEST] ")
    assert preview.TEST_OVERVIEW in payload["embeds"][0]["description"]
    return dict(saved, id="mock", embeds=payload["embeds"])

with patch("preview.discord", side_effect=fake) as request:
    preview.send("mock", messages)
    assert request.call_count == 4
