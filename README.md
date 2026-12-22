# Deep Shaft Mod Manager

**Deep Shaft 0.5.0 upgrade:** Back up your save and close the game. In manager v1.4.1 or later, select **RoadheaderOperator** in the removed mods list and click **Remove**. With older managers, manually remove `BepInEx/plugins/BrandjuhNL.RoadheaderOperator.dll`. **Update all** only updates installed catalog mods. Install the replacements you need separately before loading your world. Keep Advanced Crew for extra crew and Advanced Grading for unfinished levelling jobs.

An unofficial Windows mod manager for solo Deep Shaft players, by BrandjuhNL.

[Download the Windows manager](https://github.com/Brandjuh/DeepShaft/releases/latest/download/DeepShaft-Mod-Manager.zip) · [Mod list](Discord.md)

## Getting started

1. Back up your saves. Close Deep Shaft and extract the ZIP to a writable folder.
2. Run **DeepShaftManager.exe** and select **DeepShaft.exe** in your Steam library.
3. On a clean installation, click **Install BepInEx**. The manager downloads BepInEx 5.4.23.3 for Windows x64 from its official GitHub release. Existing loaders are left in place.
4. Select a mod and click **Install**. Repeat for the mods you want. Launch the game normally through Steam.

## Mods removed from the catalog

Both managers check for retired mods at startup and when you click **Refresh**. If you still have one installed, a single window lists all affected files, including disabled copies in subfolders. Select a row to see its path.

- **Keep** leaves that file alone. **Keep remaining** or closing the window leaves all remaining files alone. Kept files appear again on the next successful check.
- **Remove** asks for confirmation and moves the file into **BrandjuhNL-Backups** in the game folder. Close the game first. An unknown or locally modified build requires a second confirmation.
- Only filenames from this project's published version history qualify. A failed catalog check never triggers automatic removal. Back up your saves separately.

## Updating installed mods

The manager checks installed mods when it opens and when you click **Refresh**. The first time, select your game folder. Close the game and click **Update all** to apply every available mod update, or select a single mod and click **Update**.

The number on the button counts older official builds installed in BepInEx/plugins. Disabled mods stay disabled. Missing mods are never installed by a bulk update. Open **Skipped** to see unrecognised files, local changes or conflicts. Only official files with a known older checksum are replaced.

All downloads are verified before any replacement. Previous files are backed up in BrandjuhNL-Backups. If replacement fails, the manager attempts to roll back the batch. **Disable** keeps a mod on disk. **Remove** moves it to a backup.

## Updating the manager

If you're on 1.1.0 or earlier, download and extract 1.2.0 or later once. Keep the executable in a writable folder. Starting with 1.2.0, the manager checks the latest stable GitHub release on startup. Click **Update & restart** to download the matching edition, verify the ZIP checksum and executable version, and restart. You can also click the version button to check again.

The update replaces only the running manager. Your mods, settings and saves stay in place. The previous executable is kept alongside it with a unique `.previous` suffix. If the new program fails to launch immediately, the manager tries to restore the previous version. To roll back manually, close the manager, move the new file aside and rename the backup to the original filename.

**Classic edition** is the optional bulk enable/disable tool for existing installations. Place BrandjuhNL.ModLoader.exe next to DeepShaft.exe. Save pending changes before clicking **Update & restart**. Both editions stay on their own update channel.

## What's changed in each mod?

Select a mod to see its latest change below the description. Click **Changelog** to see all public versions, newest first. You can read the notes before selecting a game folder or installing anything. Press **Esc** to close the history.

The [changelogs](changes.tsv) start with each mod's first public release. The version numbers belong to individual mods. If you have an older manager, download version 1.1.0 or later once. After that, **Refresh** loads new entries from GitHub.

## English controls

All mods use English for their own interface and alerts. Names and messages supplied by the game follow its language settings.

| Mod | How to use it |
|---|---|
| Belt Height | **H** switches between **World height** and **Above ground**. **Page Up / Down** adjusts height. **Home** restores automatic routing. |
| Build Grid | **Shift + G** toggles the 0.471 m grid. **G** controls the official grid. |
| Manual Rock Bolts | Use **Z** with the Rock Drill to select **Rock bolts**. Hold left click to install or right click to remove. Both need compressed air. |
| Advanced Machine Automation | Solo. Remove BrandjuhNL.RoadheaderOperator.dll first. Use O in the cab for the native operator. Adds experimental map-edge turns and safety checks. |
| Rail Automation Plus | Solo. Remove the old Roadheader Operator DLL first. F9 toggles Bridge Conveyor rail extension. Uses the game's rail planner. |
| Advanced Crew | Solo. Remove the old Roadheader Operator DLL first. Crew capacity grows to 32. Areas up to 40,000 m² and galleries up to 600 m. |
| Advanced Grading | Solo. Remove the old Roadheader Operator DLL first. Install before loading saves with unfinished legacy levelling jobs. New jobs use the game menu. |

| [Tablet Manager (Experimental)](#tablet-manager-experimental) | Press **M** on foot and select **MODS**. Install the mods you want to control separately. |
| Train Routes | Press **Shift + F6**, then choose **Load at** and **Unload at** for each train. |
| [Shaft Sinking (Experimental)](#shaft-sinking-experimental) | Press **F5** on foot at the headframe to plan the passenger shaft and stations. |
| [Kibble Tools](#kibble-tools) | Solo. Press Space to stop the Kibble, then use your hand tools normally. W/S moves the Kibble and locks tools again. E exits when safe. |
| [Headframe Lift Stop](#headframe-lift-stop) | Solo. On foot in the passenger cage, press End to stop. Page Up/Down changes depth by 1 m, Shift by 10 m or Ctrl by 0.1 m. Enter starts travel. |
| [Museum Sales](#museum-sales) | Solo. Automatically records intact finds, delivers matching museum orders first and sells the rest. No key required. Existing stock is untouched. |
| [Mini Dumper Lift Transport (Experimental)](#mini-dumper-lift-transport-experimental) | Drive into the passenger cage. **Page Up / Page Down** select a floor. **Enter** starts the trip. |
| [Mini Dumper Pocket Unloading](#mini-dumper-pocket-unloading) | Wait for the Measuring Pocket prompt, then left-click or press **Space** to unload. |
| Mega Power Reel | Press **B**, select **Cable reel (electric machines)** and scroll to **5,000 m**. The reel costs **$85,000**. |
| Native Flight (Fly / Noclip) | Press **F6** on foot to toggle flight. Move with **WASD**, rise with **Space** and descend with **Ctrl**. Hold **Shift** to boost. Use the **scroll wheel** to change speed. |
| Money Trainer | **F10** opens the money controls. |
| Workbench | Toggle **No Materials** in the Workbench. Closing the menu resets the option. |

Use **O** in the cab to assign the official operator. Advanced Machine Automation checks turning space and the loading connection near the map edge. Watch the first turn and take over if necessary.

For the TBM, enable rail mode and automatic track laying. For the Roadheader, connect and power the Bridge Conveyor. With Rail Automation Plus installed, enabling the operator enables bridge extension. Turning off the operator leaves the rail setting unchanged. Press **F9** to change it.

NPC Refuel automatically requests fuel at 12% for eligible NPC vehicles. With the official operator controlling the TBM, it also requests cooling water at 360 L or less. The service fills the water tank to 3,000 L after 30 game seconds. A full diesel tank means you pay only the $150 callout fee. Missing diesel costs an additional $2.60/L.

Train Driver, Status Lights and Elevator Belt Fix work automatically.

## Tablet Manager (Experimental)

For solo play. Install Tablet Manager alongside one or more of the three mods below. Back up your save before removing stations.

Open the mine tablet on foot (default M), then select MODS. Use Tab or Shift+Tab to cycle through pages.
- Rail Automation Plus: toggle bridge rail extension. Check the official driver status here and use O in the cab to change it.
- Train Routes: Select Manage routes to edit loading points and Dump Stations on the tablet. Shift + F6 still opens the original overview outside the tablet.
- Shaft Sinking: Next cycles through headframes in key order. Check the coordinates, depth and job status before using Manage shaft. Manage shaft opens the full editor on the tablet. F5 at the headframe still opens the original menu.

Restart after installation. Route and shaft controls require their respective mods.

### Manage routes
Click Load at to cycle between Game default, TBM and Roadheader (via the Bridge Conveyor). Click Unload at to cycle through Dump Stations and Game default. Match stations by coordinates. Y is world height. Previous and Next appear when more than three locomotives are available.

Changes save immediately for that train and save slot. Reset clears both choices for one train. A coupled train finishes loading first. If a target is missing or unreachable, the game chooses a fallback. Enable automatic mode in the cab.

### Manage shaft
Use the station list on the right to review installed and planned stops by depth. Previous, Next, First and Last change pages. Check the headframe coordinates at the top.

For an active job, review the depth, current stop reason, suggested action, costs and sales. Pause or resume work, or confirm cancellation to keep the excavated shaft and installed stations.

For a new job, tap Target and use the keypad to enter whole metres. Single mode adds individual stations. Interval mode counts from the headframe and includes the end depth where possible. Cycle Front, Back, Front / Back or Back / Front, then Preview. Preview replaces the draft stops. Adjust individual sides or remove stops before starting. Continue shaft plans below the existing excavation. Reset or leaving the editor discards an unstarted draft.

Remove opens a confirmation with depth, side and refund. Keep cancels. Installed stations use the normal demolition refund. Planned stops have no refund. A moving or nearby cage, people, equipment and obstructions can block removal. Removing a station also takes it out of the current plan. A newly generated plan can include that depth again. Demolition does not fill the shaft or repair the opening. Back up saves before demolition.

## Shaft Sinking (Experimental)

**Single-player test version for Deep Shaft 0.5.0. Back up your saves and try a separate world first.** Digging, purchases and station placements remain in the world after you cancel a job or remove the mod. In sandbox mode, F5 can also spawn a dozer.

The crew can repair shallow gaps directly outside the station door using paid fill. Loose sand or unsuitable flooring can cause a landing to be skipped after repeated attempts. Check the station list in F5. Water, objects and insufficient funds still pause work.

### Starting a shaft

1. Close the game. In the mod manager, click **Refresh**, select **Shaft Sinking (Experimental)** and click **Install**. No other gameplay mod is required.
2. Launch the game. Stand on foot beside the surface headframe or winding house. Press **F5** when the Shaft Sinking prompt appears.
3. Enter **Target depth** in whole metres below the headframe. This is the final depth, even if part of the shaft is already open.
4. Plan stations as described below, or leave the list empty to dig just the passenger shaft. **Repair shallow wall holes** buys fill automatically. Large gaps and open galleries are left alone.
5. Review the list and click **Start shaft sinking**. Return to the headframe and press **F5** to check progress, pause, resume or cancel. Keep the mod enabled when saving and reloading an unfinished job.

### Planning stations

- **One at a time** — Enter the station depth, choose **Front** or **Back** relative to the headframe, then click **Add station**.
- **Regular intervals** — Click **Single / Every X m**, enter the spacing and choose a door pattern. **Front / Back** and **Back / Front** alternate the doors, starting with the first side listed. Click **Replace plan** to replace the draft. Existing stations stay in place and are not charged again.
- **Example** — Set a target of **125 m** and an interval of **50 m**. With **Front / Back**, the planned doors are at **50 m front**, **100 m back** and **125 m front**, provided the locations are clear. You can change the side on any row or click **Remove** before starting.

Spacing starts at the headframe. The first station must be at least 4 m down. Leave at least 3 m between stations. The planner skips conflicts with built stations and gives the target depth priority over a nearby interval when possible.

### Continue a shaft

Open **F5** at the headframe. The list shows installed stations and planned stops. Choose **Continue shaft**, enter a deeper target, check the spacing and door direction, then choose **Preview** and **Confirm continuation**. Without a saved interval the defaults are 10 m and Front. The crew starts at the measured floor. Existing stations are skipped without another charge. Confirmed plans and drainage status are saved per headframe. Version 0.3 cannot read new plans.

### Stop notifications

Shaft notifications last 10 seconds. Open **F5** for the cause, depth and next step. **STOPPED** means the crew checks again automatically. Clear the obstruction or meet the requirement and close the menu. **PAUSED** requires **Resume** after a manual pause or technical error. A restart message appears when work actually resumes. If only the final check remains, you get the completion message instead.

### While the crew works

Available diggers use a free, powered cage when possible and can relocate if it is unavailable. They need no excavation machines. They dig the **passenger shaft** and a small pad for each station. You dig the connecting galleries. The game handles the separate Skip compartment when you place the Skip Hoist and Measuring Pocket.

Excavated material sells automatically. Crew wages, fill and station costs apply. If work stops, check for free diggers, sufficient funds, company level 4 for stations and a clear station floor. If water reaches 30 cm at the work point, install and power a pump. The crew retries when the water recedes.

Local automated tests covered new and resumed jobs, station placement and Cargo Skip clearance. The menu and animations still need visual testing. Rotated headframes and very deep shafts need more testing.

Free diggers trim one extra metre beyond new and existing station exits. Fill low spots yourself. The crew also removes small terrain remnants blocking a powered Cargo Skip and its active Measuring Pocket. Normal wages apply. Work waits for drainage, obstacles or dense layers and retries automatically. A manual shaft pause suspends clearance. A solo save test confirmed a full cycle from a pocket at 268.63 m to the surface conveyor.

## Kibble Tools
Stop the Kibble with Space. Select and use a hand tool as usual. Tool controls lock again when the Kibble moves. Normal reach, consumables, tool ownership and air requirements apply. W/S and E remain ride controls.

## Headframe Lift Stop
Stand inside the passenger cage on foot. Press End during closing or travel to stop at the current depth. Page Down increases depth, Page Up decreases it. Each press changes the target by 1 m, Shift changes it by 10 m and Ctrl by 0.1 m. Press Enter to travel. Depth is measured from the headframe. Existing power, shaft and water limits apply. An intermediate stop does not build a station or open a gate in solid rock.

## Museum Sales
New intact finds retain their notebook records. A matching museum contract receives the item first. Otherwise you receive the normal spare price, including for the first intact find. Damaged items earn the damaged price and do not unlock an intact notebook entry. Existing stock is left alone. No key required.

## Mini Dumper Lift Transport (Experimental)

Back up your save before testing. This solo mod works independently of Shaft Sinking. Wait for the passenger lift doors to open. Drive straight in, lower the bed and stop in the middle. If the doorway warning stays on, adjust your position.

Use **Page Up / Page Down** to choose a reachable station or the surface and **Enter** to travel. Wait until the lift stops before pressing **E** to exit. You can also park the dumper in the cage and use the normal lift controls. The tracks bridge small sill gaps when the outer edge has support within 45 cm of the floor. Repair deeper holes yourself. Move the dumper off the lift before disabling this mod.

## Mini Dumper Pocket Unloading

This standalone solo mod works with or without Mini Dumper Lift Transport. Fully restart the game after installation.

Face the front of a loaded Mini Dumper towards the dark rectangular opening on the Measuring Pocket. Move closer until you see **Measuring Pocket** and its current contents and capacity. Stop, **left-click** or press **Space**, and stay seated until the bed comes down. Without the prompt, normal tipping rules apply and the load can spill onto the ground.

Whole ore pieces go in first, followed by loose material. Anything that does not fit stays in the bed. The Cargo Skip handles onward transport as usual.

## Mega Power Reel

Scroll past 1,000 m to select **Mega Power Reel**. The preview uses the same model as the 1 km reel. Check the length before placing it. Connect power and press **E** at the reel to connect your machine as usual. The game measures horizontal distance. All four standard sizes remain available. Keep the mod enabled for the correct resale value of 5 km reels.

## Before playing

- Reference environment: Windows x64, .NET Framework 4.8, Deep Shaft Steam build 27470053. Game updates can break mods.
- Native Flight lets you pass through terrain and objects in single-player. You take no damage and use no oxygen in flight. If a wall blocks your exit, flight stays on. Get close to the ground before switching off to avoid fall damage. Saving in flight records your takeoff position. **Shift + F6** still opens Train Routes.
- Native Flight, Money Trainer and Workbench are optional cheats.
- Automatic steering is experimental. The bridge can stop at its swivel limit. Check train power and the unloading route.
- Removing mods does not undo terrain or money changes. Keep a backup before saving without Advanced Crew or Advanced Grading.
- The manager and plugins are unsigned. Only install files from sources you trust.

## Maintaining the catalog

[Adding, updating and retiring mods](MAINTAINING.md)
