# DayZ Server Tool

A Windows app for running a DayZ server: start, stop and restart it, manage mods, warn players before restarts, control it over RCON and edit its config, all from one window.

**[Download the latest release](https://github.com/DaBoiJason/DayZServerTool/releases/latest)** · [Discord](https://discord.gg/JYdvWZgaEb)

**New to this?** The tour below starts with an overview of the whole app. Watch it, then follow the [beginner's guide](#beginners-guide). Every tab is covered, and each numbered, coloured box matches a note under the picture.

![Guided tour of every tab in the DayZ Server Tool, an overview followed by twelve annotated steps](Assets/DayZServerTool-guidev4.1.1.gif)

## Features

### Server
- **Start, Restart and Stop** buttons, with CPU and memory use of the server and the tool.
- **Profiles** that save all your settings, including ticked mods. The last one you used opens at startup.
- **Start the server minimised**, so its window stays out of the way.
- **Launch settings:** port, CPU cores, config file, profile folder, freeze check, custom BattlEye folder, log options and extra parameters.

### Mods
- Tick the mods you want, for players or server-only.
- **Set the load order:** drag mods up and down, or use Top, Up, Down and Bottom. The server loads them from the top.
- Mods are locked while the server is running.
- Copy their keys and folders into the server folder, with progress bars.

### Restarts
- **Countdown** restarts, **set times** every day, or both.
- **In-game warnings** before each restart (2 hours down to 5 minutes by default). Add your own times and messages, and switch each one on or off. They are written into the mission's `db\messages.xml` at every start, and your other messages are left as they are.
- **AntiDupe/Rollback:** two minutes before a restart, everyone is kicked with "Server is restarting" and the server is locked.
- Restart settings are locked while the server is running.

### RCON
- Live console, plus lock, unlock and shut down buttons.
- **No setup chores for new profiles:** the BattlEye folder and config file are made for you when you press Start.
- **Online and offline players.** The tool remembers everyone it has seen, including previous names.
- Search by name, GUID, IP or SteamID64.
- Right-click to **kick** (with a reason), **ban** (permanent or timed, also for players who have left) or send a **private message**.
- **Ban list** with unban.
- **Admin alert:** a voice plays when someone writes "admin" in chat.

### Config editor
- Edit `serverDZ.cfg` as a list of settings with descriptions, instead of raw text.
- Pick the mission from a drop-down of your `mpmissions` folder.

### Discord webhooks
- Messages when the server starts and restarts, with your own name, colour, text, links and pictures.

### Window
- **Light or dark theme** (**Theme** menu). The dark one is a soft grey that is easy on the eyes.
- **Minimise to the tray:** the tool keeps running as an icon by the clock.
- Resizes and zooms for 2K and 4K screens (**View** menu, or `Ctrl` `+`, `Ctrl` `-`, `Ctrl` `0`).

## Requirements

- Windows
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- A DayZ server (`DayZServer_x64.exe`)

## Installation

1. Download the zip from the [Releases](https://github.com/DaBoiJason/DayZServerTool/releases/) page.
2. Unzip it into a folder of your choice.
3. Run `DayZ Server Tool.exe` (in the `DayZServerTool` folder, if your zip has one).

## Beginner's guide

You need a DayZ Server installed (Steam → Library → Tools → **DayZ Server**). The step numbers match the ones in the tour above.

### Your first start in 5 moves

1. **Main:** find `DayZServer_x64.exe`.
2. **Mods:** tick your mods and put them in order (skip for vanilla).
3. **Console → Rcon Settings:** turn on RCON and set a password.
4. **Server:** type a profile name and press **Save**.
5. **Server:** press **Start server**.

### Finding your way around

| Menu | What it does |
|---|---|
| **Profiles** | Refreshes the profile list after you add or copy a profile file |
| **About** | Version, update check, GitHub page and Discord |
| **Help** | A video tutorial is on the way |
| **View** | Zoom for 2K and 4K screens |
| **Theme** | Light or dark |

### Tab by tab

| Step | Where | What to do |
|---|---|---|
| 2 | **Main** | Browse to `DayZServer_x64.exe`. If unsure, keep port `2302`, config file `serverDZ.cfg` and `4` CPU cores. Type a name for the profile folder, for example `Profiles`. |
| 3 | **Mods** | Choose your `!Workshop` folder and tick the mods. In **Load order**, the top loads first, so drag frameworks such as `@CF` up. Then **Copy keys** and **Copy mods to server**. |
| 4 | **Parameters** | Optional. Extra launch options such as `-limitFPS=60`. |
| 5 | **Logs** | Choose what the server writes down. Keeping the admin log on is a good idea. |
| 6 | **Console → Rcon Settings** | Tick **Use RCON**, choose a port such as `2306` and press **Generate a strong password**. No config file yet? That is normal: Start makes it. |
| 7 | **Restart** | Optional. Pick a countdown, fixed times or both, and check the warnings players will see. |
| 8 | **Discord Webhook** | Optional. Paste your channel's webhook address (channel settings → Integrations → Webhooks). |
| 9 | **Server** | Type a profile name, press **Save**, then **Start server**. |
| 10 | **Console** | Once the server is up, press **Connect**. |
| 11 | **Console → Players** | Right-click a player to kick, ban or message them. |
| 12 | **Configs** | Change the server's name, password, player limit and more, then save and restart the server. |

**Common questions**

- **Where did the tool go when I minimised it?** If **Minimise tool to the tray** is ticked, it is by the clock, maybe behind the `^` arrow.
- **Why can't I change the restart settings?** They are locked while the server runs. Stop the server first.
- **Why is there no sound for "admin"?** Tick the alert on the Console tab, and check that `admin-alert.wav` or `.mp3` is next to the `.exe`.

## Where your files are kept

| What | Where |
|---|---|
| Profiles (`<name>.json`) | Next to the `.exe` |
| Admin alert sound | Next to the `.exe`: `admin-alert.mp3`, or else `admin-alert.wav` |
| Player history, window size | `%AppData%\DayZServerTool` |

> **Do not share your profile files.** They hold your RCON password and Discord webhook address in plain text.

Keep your own backup of your server config before updating.

## Contributing

Suggestions and bug reports are welcome. Open an issue or submit a pull request.

## License

Apache-2.0. See [LICENSE](LICENSE).

## Acknowledgments

- The DayZ community, for the ongoing support and feedback.
- Ryan Torzynski, whose [BattlEye RCON library](https://github.com/BytexDigital/BytexDigital.BattlEye.Rcon) powered earlier versions.

## Contact

[Discord](https://discord.gg/JYdvWZgaEb) or [Steam](https://steamcommunity.com/id/DaBoiJason/).
