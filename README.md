# KLAX Events 1.6.2 Beta 8

**[Download Beta 8 r24 for players](https://github.com/johnnyqiu01-svg/KLAX-Events/releases/download/v1.6.2-beta.8/KLAX-Mod.zip)** · [Windows](#install-or-update-on-windows) · [SteamOS / Proton](#proton) · [Two-page event guide](KLAX-Events.pdf) · [Play with friends](#play-with-steam-friends-beta)

**Both players need the same KLAX-Mod.zip** (plugin 1.6.2.8, room revision r24). Replace every earlier private Beta 8 build too, even if its version number is also 1.6.2.8. The download includes the map, plugin and guides. GitHub's source archives omit the compiled plugin. No Workshop subscription is required.

### Playing with a friend for the first time?

1. Both players select **mod_feat** in Steam. Follow the [Windows](#install-or-update-on-windows) or [SteamOS](#proton) steps on each device. A Steam Deck needs the Windows game running under Proton. Live cross-platform multiplayer is experimental.
2. Check the installation on both devices. Open a blank **Level Editor** and look for **KLAX Solo** and **KLAX Multiplayer**.
3. Open **KLAX Multiplayer** or press **F9**. The host creates a room. The guest enters the code using **Keys** or a keyboard. Follow the [room steps](#play-with-steam-friends-beta) to join and start.

## Optional local diagnostics and Report bug

**Logging starts off.** The first time you choose KLAX Solo or Multiplayer in the editor, select **Keep off** or **Enable logging**. Each installation remembers its own choice. Older installations with logging on by default start off too. You can play and save bug reports either way.

**Change your choice anytime** with **Logs** above **KLAX / F6** during a shift, or open **F6 → Logs**. Choose **Enable logging** and confirm to start, or **Turn off logging** to stop immediately. Detailed logging lasts up to two minutes and requires logging to be on. **Delete logs** asks for confirmation, turns logging off and removes only the two rolling files.

**Everything you save stays local.** The plugin never uploads diagnostic files or sends report text to other players. Basic logging records timing, traffic, events, commands and multiplayer sync in `BepInEx/KLAX/flight.log` and `previous.log`, up to 1 MiB each. Switching off preserves existing files.

**F6 → Report bug** marks the incident time and requests a shared pause. Wait for **Paused**, write your note and choose **Save locally**. With logging enabled, the report also includes recent timing information. **Logs → Export** saves a separate local copy that may cover several shifts. Saved reports and exports stay until you remove them manually. Review and redact files before sharing. See `KLAX Events/PRIVACY.md` in the download.

## Check the install

Once the ZIP is extracted, open the local file `KLAX Events/Check installation.html` in a desktop browser. Choose the Mini Airways folder with the Windows executable. The offline check compares the supplied map and plugin with this exact package, flags duplicate KLAXEvents.dll copies and checks for the loader and game mods. It reads the supplied map, Doorstop configuration and DLLs under `BepInEx/plugins` locally. It can flag renamed KLAX copies. It sends nothing. It cannot start the game or confirm that the loader ran. Repeat on each machine. The lobby also checks the loaded game dependencies and compares the room revision and map before joining.

In the room menu, use **Keys** or controller **Y** to toggle the code keypad. Controller **B** closes the keypad. These shortcuts require a layout exposing the standard gamepad buttons. Use the trackpad as a mouse and the right trigger as a click to select letters. Tapping the code, waypoint name or report text box on Steam Deck or in Big Picture requests Steam’s floating keyboard. If unavailable, focus the field and use **Steam + X** or a physical keyboard. The report keyboard accepts multiple lines and uses the visible text area to position the floating keyboard, even after you scroll.

## Before you join

- Windows and SteamOS players should select the **mod_feat** branch. Windows build 27838915 was tested with Base Mod and Mini Realistic Airways. SteamOS under Proton and live cross-platform co-op are experimental.
- **Upgrading from an earlier beta?** Close the game and merge the new files into the game directory on each computer. Replace the matching files. Leave the rest of BepInEx and your settings in place. Keep one copy of `KLAXEvents.dll` under `BepInEx/plugins`. Move any old copies outside the game folder. Back up personal edits to `KLAX.cm1` first.
- After installing, start from Steam and open a **blank Level Editor**. Check for **KLAX Solo** and **KLAX Multiplayer**. Try solo, return to a blank editor, then use [the room instructions](#play-with-steam-friends-beta).
- The lobby accepts different valid Steam build IDs when the KLAX versions and map fingerprints match. Use the same game build when possible. A version mismatch usually means an older DLL or a different map. Use the original bundled `KLAX.cm1` on both machines.

For the map alone, stay on the regular game and open `KLAX.cm1` in **Level Editor → Load Map** or subscribe to [KLAX on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3867416225) if available. Base multiplayer requires a Public Workshop item. Its lobby can be private. Custom events and shared radar require the MOD branch.

## Install or update on Windows

1. Close Mini Airways. Right-click it in your Steam Library, open **Properties → Game Versions & Betas**, select **mod_feat** and wait for the download.
2. Choose **Manage → Browse local files**. Copy the folder path from File Explorer. This is the folder containing `MiniAirways.exe`. Back up any personal edits to `KLAX.cm1` before updating.
3. Right-click **KLAX-Mod.zip → Extract All…**. Replace the suggested destination with that exact folder path. Select **Extract** and merge the existing folders. Allow replacement of the matching KLAX files on upgrade. Keep your existing BepInEx folder and configuration.
4. Check that `KLAX.cm1` is beside `MiniAirways.exe` and that `BepInEx\plugins\KLAXEvents.dll` exists. If you see an extra `KLAX-Mod` folder, move its contents up one level. Keep just one copy of the plugin under BepInEx. The player guides are in `KLAX Events`.

## Proton

**SteamOS and Steam Deck** · Start with the Windows MOD build under Proton. If you already see the KLAX buttons with Proton, keep your working compatibility and launch settings. Update the files in step 2 and check step 5.

1. In Desktop Mode, open the Steam Library, then Mini Airways → **Properties → Game Versions & Betas** and select **mod_feat**. In **Properties > Compatibility**, select **Proton Experimental** from the compatibility tool list. If Steam shows a checkbox to force a specific tool, enable it first. Wait for the Windows build to finish downloading.
2. Use **Manage > Browse local files**. For Proton, look for `MiniAirways.exe`, `winhttp.dll` and `BepInEx`. Before extracting, check for `BepInEx/core/BepInEx.Preloader.dll`. If only a `plugins` folder exists, confirm that **mod_feat** is selected for the Windows build and use **Properties → Installed Files → Verify integrity of game files**. The plugin ZIP cannot replace a missing loader. Open the ZIP in Ark and drag its three top-level items (`KLAX.cm1`, `BepInEx` and `KLAX Events`) directly into the game folder. Merge folders, replace matching files and preserve capitalization. Avoid an extra `KLAX-Mod` subfolder. Verify `KLAX.cm1` and `BepInEx/plugins/KLAXEvents.dll`.
3. Start through Steam. If the Windows loader does not start and the supplied `winhttp.dll` exists, use `WINEDLLOVERRIDES="winhttp.dll=n,b" %command%` under **Properties → General → Launch Options** if the field is empty. If your options already include `%command%`, add only the override before the existing command, keeping a single `%command%`. Restart through Steam. [BepInEx Proton instructions](https://docs.bepinex.dev/master/articles/advanced/steam_interop.html#protonwine)
4. Set the right trackpad to mouse and R2 to left click in Steam Input. Map L2 to right click to cancel a guest selection. Use the buttons below. **Keys** opens a room-code keypad without the Steam keyboard. Full View expands the sector until restart.
5. If the buttons are missing in a blank Level Editor, look for `KLAX Events 1.6.2.8` in a fresh `BepInEx/LogOutput.log`. A missing or stale log suggests the loader did not start. Check the branch, launch options and extraction folder.

Proton runs the Windows version through Wine. The override lets the MOD branch load its own winhttp.dll before Wine's built-in copy. Use it only for this game under Proton. The plugin looks for Windows and Linux fonts, then tries fonts already loaded by the game. If no font covers the controls, it uses English and logs a KLAX font warning. Select the game language again after restarting with suitable fonts installed.

For native Linux, remove the Proton override, disable forced compatibility and check the installed Linux loader, Base Mod and Mini Realistic Airways before extracting again. Follow the [Linux launcher instructions](https://docs.bepinex.dev/master/articles/advanced/steam_interop.html) for that loader. The room checks the Steam build ID, plugin version and map. A matching build alone does not guarantee cross-platform play.

## Language

The editor buttons, in-flight controls, lobby, keypad, errors and event alerts follow the language selected in Mini Airways. The instructions below use the English names. The game supports English, Arabic, Simplified Chinese, Traditional Chinese, Dutch, French, German, Japanese, Korean, Polish, Portuguese, Russian, Spanish, Turkish and Ukrainian on the tested MOD build.

Switching language refreshes the text and font. Arabic labels are shaped for right-to-left reading. Room codes, player names, map labels, callsigns and F7/F8/F9 stay unchanged. Unknown languages use English for the controls. See the [translated event guide](Languages.md).

## Beta 8 quick start

Use the same Beta 8 build on every seat. Beta 7 rooms use an older protocol. Exit Mini Airways before updating. Your existing logging choice is preserved. On a new installation, diagnostics stay off until you opt in.

- **Before a shift**, the host can cycle the traffic preset before creating a room. In play, open **F6 → Difficulty** to review the current rates or prepare a custom shift. Each player can turn **Event sounds** off there.
- **In a room**, wait for the first complete radar picture. Both players can work on different flights at once. If a departure is already being handled, wait for the selection to clear. A level change during takeoff should retain the assigned route.
- **On radar**, tap for a short forecast. Hover alone leaves the route hidden. The guest sees the host’s delivered count, departure slots, exit markers and holding direction. The final curve near a waypoint is a visual estimate when the host prediction ends early.
- **Watch for WX** as weather forms. The timer is approximate. Green, yellow and red cells all matter. The weather itself comes from the realism mod. An ENG mark identifies an engine return even after the bonus expires.
- **TCAS** arrows show the automatic level instruction. A deliberate altitude command can take over. Check for the manual indicator and keep the aircraft separated.

- **Same-runway arrivals** still need safe spacing. The close-spacing check accounts for the speed of both aircraft and how long the lead aircraft needs to clear the runway. If the follower is catching up, the forecast remains in force.
- **Delayed commands** get one receipt retry for a departure. The host recognizes a repeated request. Opening a menu or report preserves the original takeoff request while you wait for confirmation. A brief amber runway label identifies the selected end after a rejected clearance. During reconnection, wait for a fresh radar picture and waypoint controls before trying again.
- **Guest radar** shows weather cells from the host and status badges on special flights. A tap selects an aircraft and briefly previews its path. Drag to issue a heading. Departure previews are shortened close to LAX. The actual flight path is unchanged. A held departure follows the other controller’s pointer when pointer sharing is on.
- **Parallel Approach** permits a same-direction departure alongside an aligned arrival on the upgraded partner. Keep the actual landing runway clear. The game still checks other traffic.
- **Practice** any of the 27 events from F6. Review the enabled events if you customized an earlier build.


Press **F6** or use **KLAX / F6** during a shift. The simulation continues while the panel is open.

- **Host and solo**. Choose wind, event spacing and adaptive delays. Click an event name to enable or disable it, and cycle through three pages. Practice replaces the current event in your live shift. Traffic and normal loss conditions continue. Practice waives the extra KLAX zone penalty. Select **End event** to release the current restrictions.
- **Wind**. Events only is the default. Wind activates during Santa Ana and Over-ocean operations. Off and On apply throughout the shift. Runway rules still apply with wind off. Guest radars follow the host. The previous wind setting returns when you leave.
- **Timing**. Standard uses your configured breaks, initially 60–150 seconds. The other presets use 120–240, 45–105 or 25–75 seconds. Adaptive timing waits up to 35 more seconds when ten or more aircraft are active or the departure queue is full. It favors events that preserve capacity during heavy traffic.
- **Coordination**. P or middle-click pings a location. Hover a flight and press H to offer a handoff. Press H on the marked flight to acknowledge it. The cue expires automatically. Aircraft stay available to both controllers. Brackets show an active selection. Switch off shared pointers with **Cursors**.
- **Guest waypoints**. Hold an unused heading or holding waypoint for 0.6 seconds until the ring fills, release, then click its new position. Right-click or press Esc to cancel. You can also open F6 to choose an editable point. The host selects a waypoint upgrade as usual. While a heading or holding point awaits placement, choose the + entry, select Place and tap the radar. Select an existing point to name it, move it or edit ALT and SPD where available. The dash clears a level. Link a heading point by selecting Link and tapping another heading point. Changing its heading clears the link. Held aircraft, active routes and built-in exits limit which edits are allowed.
- **Runway ends** show red crosses for restrictions and amber crosses for nearby arrivals on very short final. A triangle warns of a change or points along the permitted over-ocean flow. Hover for details. Drag a flight to check its operation. During marine layer the outer strips still support departures.
- **Takeoff spacing**. An arrival on short final or rollout can hold a departure on the same strip. A neighboring arrival alone gives a brief advisory. Native checks still apply. The aircraft stays in the waiting bar. When the alert clears, give the takeoff instruction again. A parallel approach upgrade does not remove this check.
- **Warnings**. Red pulses follow the host's traffic warning cycle. Radio alerts use the guest's installed game audio and volume settings. A late join shows active alerts without replaying old radio calls. Network delay and local radio priorities can affect timing.
- **Statistics**. GA counts missed approaches including alignment misses and scripted events. Immediate runway conflicts are tracked separately. A runway restriction can affect future assignments before an aircraft reaches short final.
- **Retry**. The host can retry a failed shift in the same lobby. Guests should stay in the room and wait for fresh radar data. If the Steam room closes, return to a blank Level Editor for a new code.

## Report a bug and review alerts

1. In a running shift open **KLAX / F6** and select **Report bug**. The form marks UTC and the time since the host loaded the shift. Guests should wait for **Paused** before typing. **Waiting** means the host has yet to confirm a shared pause.
2. Optionally choose a category with the arrow next to the description. Describe what happened and which flight was involved. Avoid personal details. **Save locally** writes a UTF-8 report in `BepInEx/KLAX` inside Mini Airways. **Cancel** discards the note. The host releases the shared pause after the last reporter closes the form. If a guest disconnects, their pause request expires. A pre-existing pause stays in place.
3. Use **Logs → Export** if you also want a separate copy of the rolling logs, including any earlier sessions. The export omits the report text. Compare the shift identifier and host-relative times on both devices. No upload is required. The Logs page also shows recent alerts, compact banners and guest resync. Opening the normal F6 menu leaves the shift running.

See [Local files and privacy](PRIVACY.md) for details. The [MIT license](LICENSE) covers the original KLAX Events plugin code. The game, map, artwork, Steam services and third-party dependencies have separate terms.

## Start a shift

1. Complete the installation above. For solo play, the bundled map works without a Workshop subscription.
2. Launch through Steam. Open **Level Editor**, select **KLAX Solo** in a blank editor to launch immediately. **F7** loads the map for editing instead. Select **Play** when ready. You can also use **Load Map** and choose the CM1 file.
3. Look for **KLAX / Extended airspace** above the map. Select **Full View** or press **F8** to open the maximum view immediately. Restart the shift to return to the starting view.
4. Use the game's speed controls to fast-forward. For 5× speed, close the game and set `EnableFiveSpeed = true` in `BepInEx\config\com.mini.airways.basemod.cfg` before restarting. Base Mod 1.2.37 disables this option by default. Both aircraft and the event countdown accelerate. At 5× the first event arrives about 9–15 seconds into normal gameplay. The intro and paused time are excluded.

### Why a departure can fly through its exit

In Realistic mode an aircraft at Low can pass through the correct marker without leaving the sector. Give departing traffic a climb to Normal or High and check that it completes the climb before reaching the matching color and shape. The default altitude-up key is **W**. One step takes a Low aircraft to Normal. The flashing indicator is the requested level. The steady indicator is the current level. If a plane has already passed the marker, turn it back through the exit once it is high enough.

The host, solo and connected guest views show a brief amber reminder when a low departure heads toward its exit without a climb order. It clears when you order the climb. The reminder never orders a climb or grants handoff credit. Guests can request a climb with **ALT +**. To hide the reminder, set **LowDeparture = false** under **[Alerts]** in the config with the game closed.

The circled wind arrow points downwind. For an arrow pointing inland, use westbound 24 or 25 toward the ocean. For an arrow pointing toward the ocean, use eastbound 06 or 07. Watch for temporary restrictions during an event.

## Play with Steam friends (beta)

The host runs the only live shift. Guests can release waiting flights and direct arrivals and departures on the shared radar. The host checks every order. Beta 8 was checked with simulated guests on Windows. Live play across Windows and SteamOS still needs verification.

1. Everyone extracts the same **KLAX-Mod.zip** into their own game folder on **mod_feat**. Use separate online Steam accounts that are friends with the host. Windows is the tested platform.
2. In a **blank Level Editor**, select **KLAX Multiplayer** or press **F9**. The host selects **Create room** and shares the code privately with friends. Use **Copy** to share it exactly. The code identifies a Steam lobby. Never post it publicly.
3. Guests type the code or use **Keys** and select **Find code**. Check the host name and choose **Join**. The host clicks **Approve** for each expected guest. Guests click **Ready**. Everyone must have the exact supplied map file next to the game executable. Re-exporting the map changes its file fingerprint.
4. Choose **Start shift** on the host. The room loads the map for all ready players. A host can also start alone, select **Multiplayer** or press **F9** during play and approve late guests. If the host sees **Steam timeout / F9** after automatic retries, open **Multiplayer** and choose **Retry start notification**. This resends the signal without resetting the shift. If the room closed, create a new room from a blank editor. Close the panel before controlling aircraft. The shift continues while the panel is open.
5. Hold a flight and drag directly to a target. Release to send. The button strip stays out of the way while you drag. A short tap opens the alternative controls, useful for Steam Input. Right-click cancels the selection. Tap the selected aircraft again to close its controls. Use **Callsigns** on either radar to show or hide local flight labels.
6. Everyone can clear waiting departures and direct ordinary traffic. The host manages upgrades, simulation speed, pause and Full View. Guest controls depend on flight phase and the host's flight rules. The clock, day, wind indicator, parallel runway links and event notices follow the host. The guest gets a separate radar overlay. Progress, upgrade menus and achievements stay on the host.
7. If the link drops, use **Reconnect** when the host is still available. The waiting screen also provides **Multiplayer** and **Leave**. Leave returns to the editor. If your guest game has ended locally, only **Leave** is available. Open a blank Level Editor and rejoin with the host’s code. You can still save or cancel an open report if the connection drops. A lost connection can release the shared pause. A brief network interruption clears the guest display after three seconds. The plugin retries the link while the Steam room is intact. If you leave the room, rejoin with its code from a fresh editor. The host can approve you again. Exiting the host shift closes the room. There is no host migration.
   
### Guest flight controls

Each player renders the map, aircraft symbols, callsigns and previews locally at their own resolution. A lower-resolution host screen does not reduce guest detail. The clock and wind indicator use the local game UI at normal brightness. Both are read-only for guests. Both players should use the same realism mod version. Waiting aircraft follow the host's parking positions. The bar stays put when the queue changes. Drag an empty section of the departure bar to move it on your own screen. Right-click the empty bar to reset it. Hover or tap to show the slot number. After the host accepts a heading or a waypoint order for an airborne flight, white arrows briefly trace the host’s predicted path. Each flight fades independently. The preview hides during a radar interruption. Landing previews also fade. The dashed connection between a landing waypoint and its runway is separate.

An inbound diamond at the edge shows the distance to the sector. Hover to identify the flight. Tap it to preview its route. Small marks beside and below the aircraft show altitude and speed. Pale green marks show a requested increase and amber marks show a requested decrease. The tap controls choose a position clear of traffic when possible and stay there during the selection. Successful, pending and rejected orders give brief feedback.


- **Takeoff**. Select a colored departure in the bottom queue. Drag to a runway end or tap its runway number. Each end has its own button. Red means unavailable for the selected operation. The host checks the runway and traffic before releasing the flight. During a supported takeoff roll, drag into open air to preset the first heading or onto a waypoint to set the first route. For an exit, order a climb after liftoff. Speed controls appear when the realism mod exposes them.
- **Heading**. Drag from the flight into open air. The arrow shows your order, rounded to five degrees. Tap to see the current route from the host. When there is no cached route, the short trail shows the current heading only. Correct a flight already on approach by assigning a new heading before touchdown.
- **Landing**. Drag an arrival to the desired runway end or select one of the eight runway numbers. The host still checks wind, runway closures and approach geometry. Green indicates an established approach. If the host disables manual runway-end selection, the approach uses the side nearest the aircraft.
- **Waypoint**. Drag to a visible waypoint. The host resolves the target, including navigation and holding points. Use the matching exit to hand off a departure. Use F6 for guest waypoint editing.
- **Keys**. Hover over a plane or hold it while dragging. Your local Mini Realistic Airways bindings apply. The defaults are **W / S** or the wheel for altitude and **D / A** for speed. The wheel follows the local mod's input rules. A short queue lets you adjust a level and then release a heading. Expired inputs are discarded. Tap a plane to use the buttons instead.
- **ALT** and **SPD** use the host's Mini Realistic Airways controls when available. Use **+** and **-** to change one step at a time. ALT 1, 2 and 3 mean Low, Normal and High. SPD 1, 2 and 3 mean Slow, Normal and Fast. The number before the arrow is the current level and the number after it is the requested level.
- **Direct to exit** uses the departure's matching waypoint. At Low, order a climb first and wait for ALT 2 or 3. If the aircraft has already passed its marker, send it back through.
- Check the reply under the controls. **Accepted** confirms the host took the order. Watch the aircraft to confirm the result. **Busy** means another controller is working the flight or orders arrived too quickly. Wait for a fresh radar update before retrying. Confirm the aircraft's position after **No reply**. Closed approaches, unavailable levels and safety restrictions can cause a refusal.

Ground movements and touchdown run automatically. Scripted traffic such as Air Force One, its escorts, rescue helicopters and flyovers follows its event route. A guest cannot override a host selection or a flight that refuses commands.

### Troubleshooting a room code

Compare **You** with **Host**. The current room identifier is `1.6.2-beta.8-r24`. A red **Plugin** row means both players should update to Beta 8 and check for duplicate DLLs. A red **Map** row means to restore the supplied KLAX.cm1 next to the game executable. The displayed fingerprint is shortened. The room checks the entire file. The **Base / MRA** line shows the registered Base Mod and Mini Realistic Airways versions. On the comparison screen the values on the left are yours and those on the right are the host’s. An amber version difference is a reason to compare installations. Steam build IDs can differ. If play fails across builds, try the same MOD build on both machines and use the Windows build via Proton on Steam Deck.

The controls, lobby and radar use your game language. Other players can choose a different language. If a code fails, confirm both players are online, are Steam friends and have matching versions. Ignore old Role and SteamFriends config entries. For solo, choose **KLAX Solo** or use F7 and Play.

## Parallel Approach

The host selects each pair. Guests see the same handle highlight, hold progress and runway identifiers. A mint line between aircraft and two small mint bars beside each aircraft mean the game is actively protecting those two arrivals on different strips of an upgraded pair. White arrows trace a landing path even for a single arrival. The mint marks clear on a go-around or when the pairing ends. The runway connectors alone show which pair has been upgraded. Upgrading suppresses the partner-runway amber reminder. Other runway limits still apply. The game can overlap collision circles during a landing roll and a takeoff roll on adjacent strips, including 24L and 25R. KLAX ignores that overlap only when the game reports both aircraft grounded on their own centerlines with sufficient lateral separation. This gives no airborne protection across the inner gap.

On an established KLAX final, ordinary arrivals can start their turn onto the centerline earlier when there is room. Keep the approach clear. Tight turns, traffic, speed, altitude and wind can still force a go-around.

Pick **Parallel Approach** when offered. Hold the marker at either end of the intended pair for about one second. The connecting lines mark the upgraded pair. A second upgrade opens the other pair. Keep aircraft separated until both have landing clearance on their respective runways. A go-around breaks the parallel approach. Choose the direction that agrees with the current wind.

## Adjust the pace

Choose **F6 → Difficulty** in a shift. The top line shows what is running now. Solo players and hosts can set the next shift below it. A guest sees the host’s rates. Start a fresh shift to apply changes. Each player controls event sounds locally. After a retry, check the new active rates at the top.

**Crossing alerts** are on by default. An amber **Traffic** label can appear over converging aircraft at the same altitude. On different finals, including long approaches, it also covers arrivals one altitude step apart as they descend. It estimates up to seven seconds ahead at normal speed. It needs a landing aircraft and recent motion samples. Keep monitoring spacing through turns, altitude changes and parallel operations. This cue never changes a clearance or prevents a collision. TCAS arrows still show during another controller’s selection. To take over a TCAS altitude change, issue a fresh instruction for that advisory.

**FPS** starts at **Off**, which follows the game’s settings. Under **F6 → Difficulty**, cycle through 60, 90, 120 and 144 to try a local limit. While active, KLAX requests the selected frame rate and turns off in-game VSync for this shift. Off or leaving the shift restores the earlier settings. This preference stays on your device. If SteamOS already controls the frame rate, start with Off.

| Preset | Arrivals | Departures | Break between KLAX events |
| --- | --- | --- | --- |
| Relaxed | 75% | 75% | 120–240 seconds |
| Standard | 100% | 100% | Configured range, initially 60–150 seconds |
| Busy | 115% | 115% | 45–105 seconds |
| Challenge | 125% | 125% | 25–75 seconds |

Use **−** or **+** to set ARR (scheduled arrivals) and DEP (scheduled departures entering the waiting area) separately, from 50% to 150% in steps of five. Cycle the break range to change it independently or switch KLAX events off. The base game’s capacity limits, special flights, realism incidents, wind and Adaptive timing still apply. Actual counts can vary.

During a KLAX shift, the plugin limits how much missed time the game simulates in a single frame after a stall. A long interruption can briefly slow the shift relative to a wall clock. The selected speed, physics step and display settings stay unchanged. Leaving the shift restores the previous catch-up limit.

Close the game, edit `BepInEx\config\local.klax.events.cfg`, save and restart. The plugin creates this file on first launch.

```ini
[Events]
FirstMin = 45
FirstMax = 75
BreakMin = 60
BreakMax = 150

[Airspace]
Start = 9
Maximum = 14
```

Times are whole seconds at normal speed. The first delay starts when regular gameplay begins. Each break starts when the previous event ends. The clock stops in the pause menu. The 27 KLAX events run one at a time in shuffled sets, with no immediate repeats. Native traffic continues independently.

For busier play try a 30–55 second break. For more recovery time try 120–180 seconds. Both delay ranges accept 5–3600 seconds. A maximum below its minimum uses the minimum.

Start accepts 7.5–14 and Maximum accepts 11.5–14. The background limits the view on wider screens. At 16:9, the defaults give 44% more visible area at the start and 48% more at maximum compared with the standalone map. The editor still displays the native limits.

## Event guide

The host chooses the route once per event. Rescue, VFR crossing and stadium routes change on the next occurrence, and each can run in either direction. The dotted preview and the moving marker follow the same route on every radar, including for late arrivals to a room. The wind, runway availability and traffic can still limit the host's choices.

| Event | What to do |
| --- | --- |
| Santa Ana winds | After the warning and traffic check, use the ocean end for eastbound arrivals and departures. With the bundled realism mod's wind enabled, the event temporarily turns the wind easterly. |
| Marine layer | Ten seconds after the warning, the outer strips stop accepting arrivals. Departures remain available. |
| Runway debris | Watch for a flagged strip. After 8 seconds the crew waits for traffic to clear before closing both ends. The check is deferred if too little time remains. |
| Coastal helicopter transit | Keep clear of the moving HELI ring. The helicopter follows one of four coastal routes in either direction after a 9-second warning. |
| Air Force One | Check the indicated entry side and three rings during the 10-second warning. Keep clear as they move. The 747 lands automatically on 24R or 06L. The two F-16s break away before touchdown. |
| Wildfire emergency | Avoid the fire at one of four foothill sites. Watch for FIR101 and FIR102. The ring contracts during the final 18 seconds. |
| Runway inspection | The banner names both ends of the selected strip. The inspection starts after at least ten seconds and waits for traffic to clear. |
| LAX departure bank | Clear space for up to three or four extra departures. A busy sector can delay or reduce the bank. |
| Pacific arrival rush | Space up to four additional arrivals from the west. The counter shows how many have entered and when the next slot will be checked. |
| Pacific evening bank | Land the cyan PAC arrivals for one point each. The next available target is highlighted. At ten or more active aircraft, the event looks for existing western arrivals to avoid adding load. |
| Runway preferences | Earn one point per outer landing or new inner departure. All runways remain available. |
| Shoreline departure | Keep new westbound departures within 18° of runway heading until they pass the temporary SHORE mark. Each successful departure earns one point. |
| Over-ocean operations | Clear both complexes. Land eastbound from the Pacific on 06L/R in the north. Depart westbound toward the Pacific on 25L/R in the south. The flow change waits for committed traffic and may be deferred. |
| Bay rescue | Look for the helicopter at one of four offshore search sites. Avoid the shrinking amber ring. |
| Medical diversion | Land the tagged MED arrival before the deadline for three points. |
| VFR crossing | Watch the diagonal crossing. Its cyan track is advisory and carries no penalty. |
| Heavy wake | A HEAVY tag designates a simulated heavy. After touchdown the strip blocks new arrivals for 18 seconds. Use the adjacent runway. |
| Stadium flyover | Keep clear of the inland flyover ring. It crosses once and leaves. |
| Earthquake response | Up to two staggered 19-second inspections, with a reopening interval. Only one strip closes at any time. An occupied strip can delay or cancel a check. |
| Engine failure | Return the departure marked ENG to LAX. Landing it in time earns three points. |
| Bird strike | Keep aircraft outside the moving BIRD zone near the coast. |
| Presidential departure | Clear the north outer strip and avoid the protected 747 and escort formation. |
| Low fuel | Land FUEL before the deadline for three points. |
| Catalina shuttle | Keep clear of the AVX traffic crossing the southern sector. |
| Santa Monica traffic | Give the SMO crossing room in the northern sector. |
| Radio failure | The NORDO flight keeps its last instruction for 9–12 seconds. Reissue commands after contact returns. |
| Missed approach | A flight on final can go around. Resequence it and issue another landing clearance. |

The KLAX point counter is specific to this shift and separate from the base game's score. The six moving routes preview for nine seconds. The rescue, coastal and flyover rings allow an additional eight seconds of grace. MED and HEAVY select a regular controllable flight. If none is available within 30 seconds, the event stands down. The medical deadline and runway preferences are bonus challenges without additional loss conditions.

The presidential departure releases its runway once the formation and protected rings clear the departure corridor. The moving zones can remain active after the runway reopens.

### Air Force One

The formation uses one of five entries in the active direction. It can fly straight in or join from a shallow or wider offset on either side. The 747 settles on the centerline before the escorts peel away. All three protected zones follow the actual aircraft positions through the turn.

During the arrival, the north outer runway closes to regular traffic. After ten seconds the formation arrives. Wind at the start determines the approach direction when the realism mod supplies a wind reading. The default direction is westbound. The escorts turn away separately and the central ring shrinks on final. The runway reopens after rollout. The timer counts down to reopening based on the distance to the runway.

The three aircraft are scripted radar tracks with original silhouettes. They have no player controls, fuel incidents, regular landing points or campaign achievements. Their moving zones affect real traffic through the game's restricted-area counter. An amber ring turns red when traffic gets close. A continuous incursion lasting at least 1.25 seconds incurs one penalty across overlapping rings. Initial grace is three seconds after formation entry and eight seconds for the fire. Clear the rings completely before re-entering.

Rush arrivals and tankers use regular aircraft. They wait while ten or more aircraft are active or the entry point is occupied and may be skipped if the event expires. Rush arrivals are at least 18 seconds apart. Aircraft stay in play after their event ends.

## Workshop and removal

The CM1 map works on its own. For the Workshop, use the regular Steam release and the original CM1, cover and description. Resaving in the older MOD editor can drop the regular release's weather and parallel-runway fields. The MOD add-on registers the two pairs through Base Mod at runtime. Distribute this add-on separately.

To disable the add-on, close the game and move `KLAXEvents.dll` out of `BepInEx/plugins`. The map and guides can stay. Keep BepInEx and other plugins installed. For a source build, download the GitHub source separately. Run `./build.ps1 -game 'E:\steam\steamapps\common\Mini Airways'` from the source folder in Windows PowerShell, adjusting the path to your MOD installation.

Map geography uses 2024 U.S. Census Bureau TIGER/Line roads and water for Los Angeles, Orange and Ventura counties. Airspace and runway spacing are simplified for play.
