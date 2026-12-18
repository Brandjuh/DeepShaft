# Updating the mod catalog

Use a Windows checkout of Brandjuh/DeepShaft. Each row of mods.tsv contains a plugin ID, version, English name and short description separated by tabs. IDs use letters and numbers and must match packages/BrandjuhNL.ID.dll.

1. Copy the reviewed release DLL into packages and add or edit its row in mods.tsv. For removal, remove its row and the matching file. Tell players to uninstall it before retirement. Removing a catalog entry does not delete anyone's local files.
2. Add one tab-separated line to changes.tsv per released mod version. Use the same ID and version as mods.tsv, followed by the public release date (YYYY-MM-DD) and a short English summary. Keep older entries for active mods. Remove the corresponding rows when retiring a mod. The manager sorts versions numerically, newest first.
3. Run .\Catalog.ps1 followed by .\Build.ps1 from PowerShell. Use .\Build.ps1 C:\Downloads\BepInEx_win_x64_5.4.23.3.zip to test with a local copy of the official archive. The build rejects missing, stale or duplicate entries.
4. Check the diff. Commit changes.tsv, mods.tsv, catalog.tsv, versions.tsv and the reviewed package changes together. Catalog.ps1 appends official hashes to versions.tsv. Keep past entries so older installs remain recognisable. Never reuse a published version for different bytes. Push main. Existing managers read the new catalog on Refresh. GitHub may cache the previous version briefly.
5. For manager releases, update the shared assembly version in Manager.cs and write Release.md. Run Build.ps1. Push main first, then the matching v-prefixed three-part tag. The workflow tests replacement of running executables and rollback, then publishes both ZIPs, SHA256.txt and manager-update.txt. Do not edit published assets in place.

Keep the update format compatible with 1.2.0. The three ASCII lines in manager-update.txt are the stable version tag, the uppercase SHA-256 of DeepShaft-Mod-Manager.zip and the uppercase SHA-256 of DeepShaft-Classic.zip. Keep both executable names and archive names stable. Only mark a fully tested release as latest. Verify the published assets using Tests.exe with the local BepInEx archive and the argument live.

Never include game assemblies, personal saves, configuration, local debug paths or development probes. Keep checksums synchronized. They detect inconsistent downloads. Access to the repository controls which binaries players receive.
