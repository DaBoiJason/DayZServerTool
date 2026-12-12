# DayZ Server Tool

A Windows app for running a DayZ server: start, stop and restart it, manage mods, warn players before restarts, control it over RCON and edit its config, all from one window.

**[Download the latest release](https://github.com/DaBoiJason/DayZServerTool/releases/latest)** · [Discord](https://discord.gg/JYdvWZgaEb)

**New to this? [Jump to the beginner's guide](#beginners-guide)** or just watch: each screen highlights what to click and why.

![Ten-step beginner's guide to the DayZ Server Tool](Assets/DayZServerTool-guide.gif)

## Features

### Server
- **Start, Restart and Stop** buttons, with CPU and memory use of the server and the tool.
- **Profiles** that save all your settings, including ticked mods. The last one you used opens at startup.
- **Start the server minimised**, so its window stays out of the way.
- **Launch settings:** port, CPU cores, config file, profile folder, freeze check, custom BattlEye folder, log options and extra parameters.

### Mods
- Tick the mods you want, for players or server-only.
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

You need a DayZ Server installed (Steam → Library → Tools → **DayZ Server**). Then:

1. **Main tab.** Browse to `DayZServer_x64.exe`. Leave the port at `2302`, the config file as `serverDZ.cfg` and CPU cores at `4` if unsure. Type a name for the profile folder, for example `Profiles`.
2. **Mods tab** (skip for a vanilla server). Choose your `!Workshop` folder, tick the mods, press **Use ticked mods**, then **Copy keys** and **Copy mods to server**.
3. **Console → Rcon Settings.** Tick **Use RCON**, choose a port such as `2306` and press **Generate a strong password**. No config file yet? That is normal: Start makes it.
4. **Restart tab** (optional). Pick a countdown or fixed times, and check the warning messages players will see.
5. **Discord Webhook tab** (optional). Paste your channel's webhook address. In Discord: channel settings → Integrations → Webhooks.
6. **Server tab.** Type a profile name, press **Save**, then **Start server**.
7. **Console tab.** Once the server is up, press **Connect**.
8. **Console → Players.** Right-click a player to kick, ban or message them.
9. **Configs tab.** Change the server's name, password, player limit and more.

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
