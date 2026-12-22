# Updating the mod catalog

Use a Windows checkout of Brandjuh/DeepShaft. Each row of mods.tsv contains a plugin ID, version, English name and short description separated by tabs. IDs use letters and numbers and must match packages/BrandjuhNL.ID.dll.

1. Copy the reviewed release DLL into packages and add or edit its row in mods.tsv. For removal, remove its row and the matching file. Keep its entries in versions.tsv. Both managers use this history to recognise removed mods after a successful catalog and changelog check. Removing a catalog entry does not delete anyone's local files.
2. Add one tab-separated line to changes.tsv per released mod version. Use the same ID and version as mods.tsv, followed by the public release date (YYYY-MM-DD) and a short English summary. Keep older entries for active mods. Remove the corresponding rows when retiring a mod. The manager sorts versions numerically, newest first.
3. Run .\Catalog.ps1 followed by .\Build.ps1 from PowerShell. Use .\Build.ps1 C:\Downloads\BepInEx_win_x64_5.4.23.3.zip to test with a local copy of the official archive. The build rejects missing, stale or duplicate entries.
4. Check the diff. Commit changes.tsv, mods.tsv, catalog.tsv, versions.tsv and the reviewed package changes together. Catalog.ps1 appends official hashes to versions.tsv. Keep past entries so older installs remain recognisable. Never reuse a published version for different bytes. Push main. Existing managers read the new catalog on Refresh. GitHub may cache the previous version briefly.
5. For manager releases, update the shared assembly version in Manager.cs and write Release.md. Run Build.ps1. Push main first, then the matching v-prefixed three-part tag. The workflow tests replacement of running executables and rollback, then publishes both ZIPs, SHA256.txt and manager-update.txt. Do not edit published assets in place.

Keep the update format compatible with 1.2.0. The three ASCII lines in manager-update.txt are the stable version tag, the uppercase SHA-256 of DeepShaft-Mod-Manager.zip and the uppercase SHA-256 of DeepShaft-Classic.zip. Keep both executable names and archive names stable. Only mark a fully tested release as latest. Verify the published assets using Tests.exe with the local BepInEx archive and the argument live.

Never include game assemblies, personal saves, configuration, local debug paths or development probes. Keep checksums synchronized. They detect inconsistent downloads. Access to the repository controls which binaries players receive.

## Discord announcements

Keep the manager, mods, release notes and announcements in English. Use repository Actions secrets only for webhook URLs. Never include a URL in code or logs.

- DISCORD_WEBHOOK_URL is reserved for the test server. A main push with the exact commit subject and no body "Test Discord overview [test-server]" creates two test posts. Inspect the channel before repeating.
- DISCORD_COMMUNITY_WEBHOOK_URL is the community webhook. Adding it alone does nothing. With approval, run Discord overview setup manually on main with CREATE once. Save the returned numeric message ID as the repository Actions variable DISCORD_OVERVIEW_ID. Never repeat setup to recover an ID. Copy it from the existing post instead.
- Once activated, a main push changing catalog.tsv edits the overview and sends one combined update for new versions using changes.tsv. Publish DLLs, catalog and notes together. A stable manager tag updates the same overview and announces Release.md after publication. Mentions are disabled.
- Run python -B .github/test_notify.py before publishing. Failed edits stop delivery. Check the channel before retrying. Do not rotate the webhook to another channel without setting up a new overview.

## Release checks
Build mod DLLs with dotnet build -c Release --no-incremental -p:DebugType=None. Run Catalog.ps1 with Python 3 installed. The guard checks every package for debug records, common local paths and unexpected files. To enable the local Git check in a fresh checkout, review .githooks/pre-push and run git config --local core.hooksPath .githooks if no other hooks are configured. It checks the outgoing commit, including DLL hashes.

Every push and pull request runs the Windows manager tests, package checks and offline Discord tests. Only the first successful run on a main push with catalog changes can announce updates. A direct main push changes downloads immediately. Use a pull request before merging for pre-publication CI. Game physics and save tests still require a local game installation.
