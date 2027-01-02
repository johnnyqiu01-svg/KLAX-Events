# Local diagnostics and bug reports

The optional offline installation checker reads file names and sizes in the selected folder. It reads KLAX.cm1, doorstop_config.ini and DLLs under BepInEx/plugins to verify the install and identify possible duplicate plugins. The checker sends nothing and never enables logging.

**KLAX Events starts with logging off.** You can play solo, join a room and save a bug report with it off. The plugin has no automatic upload of diagnostics. Each installation has its own preference, even in a shared room.

## Your choice

- The first time you start KLAX through the editor buttons, choose **Keep off** or **Enable logging**. An old default of Basic does not count as permission. Opening a map directly can skip the question and leaves an unanswered preference off.
- During a shift, use **Logs** above **KLAX / F6** or **F6 → Logs**. Enabling needs confirmation. **Turn off logging** ends Basic and Detailed logging. Previously recorded entries can finish saving. Existing files remain.
- The choice is stored in `BepInEx/config/local.klax.events.cfg` under Diagnostics. The host cannot change it for guests. Anyone sharing that installation shares this setting.

## What stays on this device

Look inside the Mini Airways folder under `BepInEx/KLAX/` on Windows or when running the Windows game through Proton.

| File | When created | Contents and retention |
| --- | --- | --- |
| `flight.log`, `previous.log` | After you opt in | Up to 1 MiB each. The older file rotates out as new entries arrive. Basic records performance (including peak elapsed frame time and physics step count), Steam send failure counts and result codes, traffic and event state, command results, synchronization and report markers. Detailed adds troubleshooting entries for up to two minutes, including simulated flight callsigns and runway activity. |
| `report-*.txt` | You select **Save locally** in **Report bug** | Your typed note, incident time in UTC and shift time, game frame and event. Recent timing and sync details are included if logging was enabled when you opened the form. |
| `export-*.txt` | You confirm **Export** | A copy of available rolling logs and a current summary. It can include earlier sessions even with logging now off. It excludes your written report. |

File headers can include game and plugin versions, platform, screen size, play mode, shift and session identifiers. The plugin does not add Steam account IDs or room join codes to these diagnostic files. Whatever you type in a report is saved as written. Keep personal information out of it.

**Logs → Delete logs** asks for confirmation, turns logging off and deletes only `flight.log` and `previous.log`. Saved reports and exports have no automatic expiry or shared size limit. Delete those files manually, including copies you made elsewhere. The game, BepInEx, Steam, other mods and any backup software have their own logging and data practices.

## Multiplayer and sharing

Steam multiplayer still exchanges lobby and game data, including player identifiers, gameplay actions, shared pointers and pause acknowledgments. The host assigns a random session label via Steam lobby metadata so players can match incidents across reports. It is separate from the join code. **Report bug** requests a shared pause. Your note and files stay on your device.

The developer only receives material you choose to share. A description alone is welcome. Before posting a GitHub issue, remove names, Steam IDs, codes, session identifiers, personal paths and anything private from text and screenshots. Public issues and attachments may be copied by others. Avoid uploading raw files. Deleting a local file cannot remove a copy that was shared.
