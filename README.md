<p align="center">
  <a href="https://discord.gg/NMtXeTnkr"><img src="https://img.shields.io/badge/Discord-Join%20the%20Jondo%20server-5865F2?style=for-the-badge&logo=discord&logoColor=white" alt="Join the Jondo Discord server"></a>
</p>

> 💬 **Want to test or contribute?** Join the [Jondo Discord server](https://discord.gg/NMtXeTnkr) to report bugs, try new builds and talk about development.

High-performance server emulator for **Dofus 3 Unity (Client 3.6.10.11)** written in C# (**.NET 10**), with decoupled modular projects, a SQLite data layer, a combat engine driven entirely by client data — PvM, duels and Koliseo — a cross-platform launcher and a world editor.

> ⚠️ **Runs against Dofus 3 clients 3.6.10.11 and 3.6.10.10.** The live game is on 3.6.11.12, so the
> official launcher does not provide a client that works here — the [installer](#-quick-start)
> downloads the right one. Ankama renames every protobuf message on some patches; the toolchain for that is in
> [Surviving the next patch](#-surviving-the-next-patch).

## 🧙 Class spells: debug status

Every class spell is tried by an automated harness in real fights with the game client: alone
against Puchs, in 2v2 and 3v3 team fights against bots of every class, and in scenarios that replay
each class mechanic from its in-game sheet. A spell passes when every effect it declares shows on
the board. Each summon is brought out too: it must take its own turn (or none, if it is static) and
its spells must pass.

> ⚠️ **These are automated checks, not finished classes.** They do not see which element a spell
> picks, how many times a turn it is cast, who controls a summon and from when, a turn that cannot
> be passed, what the client previews or draws, or a cast refused on a cell the client offers.
> Playing the Foggernaut by hand turned up several such bugs
> ([#100](https://github.com/Keka-Bron/JondoEmu/issues/100)). Every class is now being played by
> hand in the client, its summons and signature mechanics first; until a class has been, its 100%
> only means its automated checks pass.

<!-- class-status:start -->
| Class | Automated checks | Spells passing | Mechanic checks | Summons: own turn | Summons' spells |
|---|:---|:---:|:---:|:---:|:---:|
| Feca | `██████████` **100%** | 44/44 | 23/23 | 4/4 | — |
| Osamodas | `██████████` **100%** | 44/44 | 8/8 | 14/14 | 34/34 |
| Enutrof | `██████████` **100%** | 44/44 | 13/13 | 7/7 | 4/4 |
| Sram | `██████████` **100%** | 44/44 | 31/31 | — | — |
| Xelor | `██████████` **100%** | 44/44 | 14/14 | 3/3 | — |
| Ecaflip | `██████████` **100%** | 44/44 | 19/19 | 2/2 | 4/4 |
| Eniripsa | `██████████` **100%** | 44/44 | 19/19 | 10/10 | 29/29 |
| Iop | `██████████` **100%** | 44/44 | 18/18 | 1/1 | — |
| Cra | `██████████` **100%** | 44/44 | 12/12 | 2/2 | — |
| Sadida | `██████████` **100%** | 44/44 | 18/18 | 6/6 | 9/9 |
| Sacrier | `██████████` **100%** | 44/44 | 13/13 | 2/2 | 4/4 |
| Pandawa | `██████████` **100%** | 44/44 | 13/13 | 4/4 | — |
| Rogue | `██████████` **100%** | 44/44 | 72/72 | 7/7 | 8/8 |
| Masqueraider | `██████████` **100%** | 44/44 | 15/15 | 1/1 | — |
| Foggernaut | `██████████` **100%** | 44/44 | 25/25 | 6/6 | 12/12 |
| Eliotrope | `██████████` **100%** | 44/44 | 20/20 | 1/1 | — |
| Huppermage | `██████████` **100%** | 44/44 | 30/30 | 1/1 | 3/3 |
| Ouginak | `██████████` **100%** | 44/44 | 24/24 | 1/1 | 1/1 |
| Forgelance | `██████████` **100%** | 44/44 | 21/21 | 1/1 | — |
| **All** | **100%** | **836/836** | **408/408** | **73/73** | **108/108** |
<!-- class-status:end -->

- ✅ Legendary items, Dofus and prismaradites: all 74 answer every trigger the fights provoke

### Classes checked beyond the harness

Played by hand in the client, or audited spell by spell over several turns, initiative orders and
chained sub-spells against what each spell's sheet says.

| Class | How | Bugs found | Fixed | Still open |
|---|---|:---:|:---:|---|
| Foggernaut | Played by hand ([#100](https://github.com/Keka-Bron/JondoEmu/issues/100)) | 9 | 9 | — |
| Xelor | Multi-turn audit of all 44 spells, every fix checked in a fight: **44/44 with no known bug** | 14 | 14 | — |

---

## 📑 Contents

| 🖥️ [Launcher](#%EF%B8%8F-launcher) | 🧩 [Server](#-server) | 🛠️ [Jondo Studio](#%EF%B8%8F-jondo-studio) |
|:---|:---|:---|
| The player's window, in Avalonia. A team of up to eight accounts, each with its character drawn from the client's own bones. | The emulator itself. Five listeners in one process, one session per socket, and guards that refuse to boot on bad data. | The world editor. Eleven pages over the client's data, writing a reviewable diff instead of a 240 MB binary. |

&nbsp;

> **New here?** [Quick Start](#-quick-start) is one installer that leaves everything ready ·
> [What you get](#-what-you-get) is what lands on disk ·
> [Playing together](#playing-together-over-the-network) opens your server to a friend's machine

&nbsp;

- 🌍 &nbsp;**World** &nbsp;— &nbsp;[Connection and authentication](#-connection-and-authentication) · [World and movement](#%EF%B8%8F-world-and-movement) · [Travel](#-travel) · [Houses, bins and haven bags](#%EF%B8%8F-houses-bins-and-haven-bags) · [Banks and marketplaces](#-banks-and-marketplaces) · [Social](#-social) · [Guilds and raids](#%EF%B8%8F-guilds-and-raids) · [Alliances](#-alliances)

- 🎒 &nbsp;**Character** &nbsp;— &nbsp;[Character and inventory](#-character-and-inventory) · [Appearances](#-appearances) · [Professions](#%EF%B8%8F-professions)

- 📚 &nbsp;**Content** &nbsp;— &nbsp;[NPCs and monsters](#-npcs-and-monsters) · [Quests](#-quests) · [Achievements](#-achievements) · [Almanax](#-almanax) · [Dungeons](#-dungeons) · [Infinite Dreams](#-infinite-dreams) · [Jondo Coin](#-jondo-coin)

- ⚔️ &nbsp;**Combat** &nbsp;— &nbsp;[One engine, nine rulebooks](#%EF%B8%8F-one-engine-nine-rulebooks) · [PvM](#-pvm-combat) · [Duels](#-duels) · [Koliseo](#%EF%B8%8F-koliseo) · [Cities' war](#%EF%B8%8F-cities-war) · [Head hunters](#-head-hunters) · [Spell effect engine](#-spell-effect-engine) · [Spell check-list](#-spell-check-list) · [Combat challenges](#-combat-challenges)

- 🔎 &nbsp;**Tools** &nbsp;— &nbsp;[Admin window (F10)](#-admin-window-f10) · [Jondo Studio](#%EF%B8%8F-jondo-studio) · [Surviving the next patch](#-surviving-the-next-patch)

- 🤝 &nbsp;**Community** &nbsp;— &nbsp;[Community projects](#-community-projects) · [Disclaimer](#%EF%B8%8F-disclaimer)

- 🧱 &nbsp;**Under the hood** &nbsp;— &nbsp;[Tests](#-tests) · [Source layout](#-source-layout) · [Database and persistence](#-database-and-persistence)

---

## 🚀 Quick Start

**⬇️ [Download `JondoEmu-Setup-win-x64.exe`](../../releases/latest/download/JondoEmu-Setup-win-x64.exe)** (always the latest release) **and run it.** That one window installs and configures everything: nothing has to be compiled, unpacked or copied by hand. On Linux the same file is `JondoEmu-Setup-linux-x64`.

Before it starts, the installer asks three things, each with a default:

* **Installation folder**: `C:\Program Files\JondoEmu` (Windows asks for permission once), or `~/.local/share/JondoEmu` on Linux.
* **Dofus 3.6 client**: download it, from Ankama's official CDN or from the link below, or **I already have it** and choose your `Dofus.exe` (on Linux, `Dofus.x64` or `zaap-start.sh` too). On Linux the download offers the native **Linux** client or the **Windows** one through Wine.
* **Server**: **On this computer**, or **On another machine (VPS, LAN…)** with its IP or name.

Then it goes through each step with an animated progress bar, the step's name, its percentage and an estimated time:

1. Find the latest version on GitHub
2. Download .NET 10, only if the machine lacks it (from Microsoft, hash-checked)
3. Prepare the folder and the shortcuts
4. Download and install the emulator
5. Check or download the Dofus client
6. Install MelonLoader 0.7.3 into the client
7. Install the bundled standalone client DLLs into the client's `Mods/`
8. The client's first decompilation: MelonLoader's first start, the long one, run hidden
9. Prepare the world database
10. Start the server, when it runs on this computer

Setup automates steps 6 to 8 on Windows. On Linux, the native client can launch after configuration.
For client mods, see [Mods on Linux](docs/linux-desktop.md#mods-on-linux).

When it is done the launcher opens on its sign-in screen with the server online. Sign in or **CREATE ACCOUNT**, tick one or several accounts of the team and press play. Up to eight Dofus clients can run at once.

**Updates.** Each time it starts, the launcher checks its configured GitHub or GitLab repository for releases. When a newer one is out, the game cannot be played until you press **UPDATE TO vX.Y.Z**: it stops the server, downloads only the files that changed (the whole release when most did) and puts them in place. Accounts, characters and settings stay: `bases/`, `config/` and `logs/` are never touched. The mods reach the client the next time it starts.

**Settings** holds the same choices for later: the server (this computer or another machine's address), the update repository (GitHub `owner/name` or a full HTTPS GitLab project URL), the installed version with **Check for updates**, and **Uninstall**, which can take the client along or leave it.

A GitLab project needs public releases whose links carry the same asset names and manifest as the GitHub ones.

The launcher speaks Spanish, English, French and Portuguese and starts in the system's language; the game's own language is chosen apart in **Settings**.

### The test account

On its first start the server unpacks `datos/world.zip` into `bases/world.db` (about 240 MB) and creates `bases/auth.db` with a test account:

```
Account: keka
Password: test
```

It is an **administrator**, so every command and the [admin window (F10)](#-admin-window-f10) can be tried with it, and it comes with characters already made. For a player account of your own, use **CREATE ACCOUNT** in the launcher.

> ⚠️ The test account's password is published right here. Before opening a server to other machines (`JONDO_PUBLIC_BIND=1`), change it or delete the account: anybody who knows it is an administrator.

### The Dofus client

The live game is on 3.6.11.12 and Ankama's launcher only provides the current version, which this emulator does not support. The installer fetches 3.6.10.11 by itself; the same client is here:

**⬇️ [Dofus 3.6.10.11 — download](https://mega.nz/file/EIcmDRaK#lRP1LPKjc1fBLzRHDNWieTxPWNeufdNhE-OYEUTj_f0)**

It is the stock Ankama client. A 3.6.10.11 or 3.6.10.10 install from before the patch also works: keep the official launcher from updating it.

What the mods do: **JondoFix** sends the client's sockets, Named Pipes and DNS queries to the emulator (ports `8888`, `5555`, `15881`, `6337`), accepts its self-signed certificate and injects the environment variables the client expects. It also adds the JondoBots card to the Koliseo window, the loot and achievements to the monster group tooltip, and the [admin window (F10)](#-admin-window-f10). **Headhunters** is the [head hunters' window](#-head-hunters) and **Heroes** the [hero mode](docs/heroes.md)'s window (Ctrl+Tab). The launcher uses the server’s client manifest. The server loads the bundled Heroes and Headhunters packages by default. See the [server package setup](docs/server-mod-migration.md).

MelonLoader drops a **`version.dll`** next to `Dofus.exe`: renaming it to `version.dll.disabled` turns the mods off to play the official game, and renaming it back turns them on. It writes a log per run under **`MelonLoader/Logs/`**: if the client starts but never reaches the emulator, look there first.

> **Antivirus warnings.** Several engines, Microsoft Defender among them since November 2026, flag the **v0.1.0** launcher as a generic trojan (`Gen:Variant.Midie`, `Trojan:Win32/Yomal!rfn`). It is a false positive: the release is built by GitHub Actions from this repository's source. Take the latest release, whose launcher is a new build. Why it happens and how it is reported: **[`docs/antivirus.md`](docs/antivirus.md)**.

### Other ways to run it

* **The full zip.** Each release also has `JondoEmu-vX.Y.Z-win-x64.zip` and `JondoEmu-vX.Y.Z-linux-x64.zip`: the same `JondoEmu` folder, unpacked by hand. Then install **MelonLoader 0.7.x** yourself from [its releases page](https://github.com/LavaGang/MelonLoader/releases), pointed at your `Dofus.exe` (it is published as a pre-release: tick *show pre-releases*, since **0.6.x does not work with this client**), and start **`Jondo Emulator Launcher.exe`**. The .NET 10 *Desktop Runtime* comes from [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0).
* **Docker:** the server also runs as a headless container: `docker compose up -d --build`. See [Jondo Server in Docker](docs/docker.md).
* **Linux from source:** all four desktop tools have a native Linux workflow. See [Linux desktop setup](docs/linux-desktop.md) for building, configuring `Dofus.x64` without a mod loader, and desktop verification.

**`Jondo Studio.exe`** is the third executable and needs nothing else running. See [Jondo Studio](#%EF%B8%8F-jondo-studio).

### Playing together over the network

One machine runs the server; everybody else only installs and starts the launcher.

**On the server's machine**

1. Change the test account's password or delete the account: anybody who knows it is an administrator.
2. Open the server to the network: run `setx JONDO_PUBLIC_BIND 1` in a terminal, then start the launcher again. The server's log says *Network binding: the whole network*.
3. Let the TCP ports **5555, 5556, 6337, 8888 and 15881** in: allow `Jondo Server.exe` when Windows asks. Over the internet, either forward those five ports on the router, or put every machine on one virtual network (Hamachi, ZeroTier, Tailscale…), which needs no forwarding.

**On each other player's machine**

1. Run the setup and pick **On another machine (VPS, LAN…)** with the server machine's address: its Hamachi, ZeroTier or Tailscale address, or its public IP when the ports are forwarded. It can be changed later in **Settings**.
2. The launcher starts no server of its own and takes the client to that address. Make an account on that server with **CREATE ACCOUNT**.

---

## 📂 What you get

```
Jondo Emulator Launcher.exe   ← this is what you run
Jondo Server.exe              the server; the launcher starts it
Jondo Studio.exe              the world editor
content/                      the only files edited by hand, versioned in git
datos/                        json and bin the emulator reads (maps, items, appearances, zaaps…)
bases/                        writable databases and backups
docs/                         technical documentation
launcher_assets/              launcher artwork and music
JondoFix/                     source for the MelonLoader redirect mod
ModSources/                   source for the optional mods (Heroes, Headhunters, DynamicEconomy)
Jondo.Unity.*/                source code
```

Player and administrator actions are logged in `logs/activity.jsonl`. Credentials, launcher tokens and game tickets are never included.

---

## ✅ Emulation status

✅ done · 🟡 partial · 🚧 in progress · ❌ missing

### 🖥️ Launcher
<img width="1280" height="720" alt="The installer: folder, client and server" src="docs/images/launcher-installer.png" />
<img width="1280" height="720" alt="Installing, step by step" src="docs/images/launcher-progress.png" />
<img width="1280" height="720" alt="The team of accounts, ready to play" src="docs/images/launcher-team.png" />

Built with **Avalonia**, the same toolkit as the Studio.

- ✅ Four screens — *Play*, *Accounts*, *News*, *Settings* — with the server status in the header
- ✅ Account cards with the character drawn in them, as they look in the world: head, equipment and cosmetics
- ✅ A team of up to 8 accounts, one independent Dofus process each
- ✅ Account creation and login; saved credentials are encrypted
- ✅ Embedded server log; single-file deployment; ES/EN/FR/PT
- ✅ One-click installer: .NET 10, the emulator, the Dofus client (from Ankama's CDN or the README's link, or one already on disk), MelonLoader, the mods and the client's first decompilation, each step with its progress bar, percentage and estimated time
- ✅ Updates from the repository's GitHub releases, required before playing: only the files that changed, or the whole release when most did
- ✅ Server on this computer, started by the launcher, or on another machine (VPS, LAN); update repository and uninstall in *Settings*
- ✅ HD and 4K scenery packs from Ankama's own CDN for the client's version: resumable and verified downloads
- ✅ The Windows or Linux client from Ankama's CDN in *Settings*: downloads it whole, or checks the one in use and fetches only what is missing or damaged; on Windows the Linux client can be saved to take to another computer
- ✅ *News* page: the notes of the latest GitHub release, kept for offline starts, and the roadmap
- ✅ Animated neon sign and falling stars
- 🟡 Sign-in through the website (browser, PKCE), for servers that have one configured

### 🧩 Server
<img width="2558" height="1508" alt="image" src="https://github.com/user-attachments/assets/df3cce87-166d-4f5a-8aff-a4fcd2575c87" />

`Jondo Server.exe`. The launcher starts it, but it can be run on its own — or on another machine.

The server uses one **Avalonia GUI on Windows and Linux**, including the live log, counters,
settings and restart controls. On Linux, run `sh Jondo.Unity.Server/run.sh` from a source checkout,
or `./"Jondo Server"` from an unpacked server package. Use `--headless` for a terminal/service;
Linux sessions without a display select headless mode automatically.
See [Server desktop and Linux deployment](docs/server-desktop.md) for requirements and publishing.

- ✅ Five listeners in one process — HAAPI (`8888`), Zaap (`15881`), game (`5555`), game node (`5556`) and chat (`6337`)
- ✅ One session per socket: eight clients on one machine never see each other's state
- ✅ Its own window, four pages (Ctrl+1..4): *Console* with the live log and counters, *Players* with the connected clients, *Events* and *Settings*
- ✅ Seasonal events switched from the *Events* page — Kwismas Island, Al Howin, Vulkania, St. Ballotwine's Day, Fleaster and Me Hearty Party — each *Calendar*, *Open* or *Closed*: their NPCs, boat passages and event monsters in the groups follow it
- ✅ Startup checks that refuse to boot when the shipped data is inconsistent — see [Tests](#-tests)
- ✅ Runs on another machine with `JONDO_PUBLIC_BIND=1`; the launcher relays the client to it
- ✅ A **Settings** window (the *SETTINGS* button) for what the game itself does not decide, stored in
  `config\server_settings.json`. *SAVE AND RESTART* warns every player, counts down a minute and
  restarts the server with the new values. At their defaults the settings leave the game as it is; the head hunters start off.
  Maximized, it spreads its cards over the whole screen; on a small screen the hints move into tooltips
  so that every setting is still in sight.

  | Setting | What it does |
  |:---|:---|
  | Fewest players to start a raid | Below the client's eight, for small guilds |
  | Most AP / most MP | A cap on what a character can stack |
  | Experience, drop and kamas bonus | A percent on top, for everybody |
  | Hardcore mode | Monsters at twice their size, with three times their life and characteristics |
  | Dying costs no energy | A lost fight keeps the energy |
  | Random loot | See below |
  | Welcome message | A line in the chat on coming into the world |
  | Simulate players | Jondobot-Xx bots of a random class, each over its own connection: they walk, fight monsters, gather, go to the Koliseo and accept every duel; how many are in varies under the maximum chosen. Three of every five go to the [cities' war](#%EF%B8%8F-cities-war) |
  | Server mods | Drop DLLs or unpack packages into `mods/`, set their load order, and restart. See [Server mods](docs/server-desktop.md#server-mods). |
  | Character slots | Characters per account (8 by default) |
  | Zaaps to discover | Off opens every zaap from the start |

  **Random loot.** Besides its own table, each monster beaten has a chance (10 % by default, raised
  by challenges and the drop bonus) of dropping two to five items around its level: ordinary
  equipment 25 %, cosmetics 15 %, mounts and pets 10 %, dofus 5 %, legendary equipment 0.5 %, a
  perfect piece with an exo 0.05 %, and consumables the rest. Every piece of equipment that drops
  comes with its characteristics rolled in its range.

### 🔐 Connection and authentication

- ✅ Zaap, HAAPI and connection server emulation
- ✅ Account creation and login, with hashed passwords and rate-limited attempts
- ✅ Server and character selection, showing the mount being ridden and each character's equipment,
  with the character played last at the top
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/c4c194ad-dcd1-407f-a3f1-b44c8f4baed2" />
<img width="2558" height="1504" alt="image" src="https://github.com/user-attachments/assets/70d02ad2-8fc0-4ec8-b836-1dda959ed271" />

- ✅ Character creation with a starter kit — Astrub zaap, adventurer set, 1,000,000 kamas, 100
  scrolled points per characteristic
<img width="2560" height="1504" alt="image" src="https://github.com/user-attachments/assets/881c9530-6631-46ed-b85e-c7fd92602455" />
<img width="2560" height="1502" alt="image" src="https://github.com/user-attachments/assets/09a94e1f-165a-407d-91f1-1dd7b18063de" />
<img width="2558" height="1510" alt="image" src="https://github.com/user-attachments/assets/a65407d0-7e65-4481-bdfe-ea65554bb29e" />

- ✅ Account roles
- ✅ Reconnecting into a fight: close the client mid-fight and the fight goes on; log back in and
  you are put back on the board as it stands

### 🗺️ World and movement
- ✅ World loading, spawn, last cell and map saved. Multiclient
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/8882de29-36b0-4af9-be22-2d5f3bd4c6d4" />

- ✅ **15,360 maps** with walkable and combat cells
- ✅ Movement, map changes, auto-pilot from the minimap and *travel to*
<img width="538" height="452" alt="image" src="https://github.com/user-attachments/assets/a6438938-00c2-4a76-b4e1-48abf3d56934" />

- ✅ Other players arriving and leaving
- ✅ Everybody is drawn wearing their gear — on the map, in fights and on the selection screen

### 🌀 Travel

- ✅ **62 zaaps** with the real cost and destination list
<img width="2560" height="1502" alt="image" src="https://github.com/user-attachments/assets/1524d485-a845-4b62-a71c-b88de3bb7b54" />

- ✅ Zaaps discovered on reaching their map, each character his own and his heroes with him, remembered (the server's settings file can open them all); Frigost's only from level 50
- ✅ Saving your position at a zaap: a lost fight and the recall potion bring you back there
- ✅ Zaapis of Bonta (24), Brakmar (21), Sufokia (6) and Frigost (7)
<img width="2560" height="1484" alt="image" src="https://github.com/user-attachments/assets/472e09f2-a49d-431e-8935-f60355457cdd" />

- ✅ Boats
- ✅ The karts of route 666 in the Landas de Sidimote: seven stops, 100 kamas a trip
- ✅ The Travelers' Tower: its seven rooms joined by their teleporters, and the dimensional portal —
  the mechanism opens it to Anutropía, Sramvil, Xelorium, Zurcalia or Osavora for those with that
  dimension's *Portal* alteration, everybody in the room sees it change, and each dimension's portal
  leads back to the tower
- ✅ Finding a fissure: each model in the localization room launches its dimension's legendary hunt
  (level 50) — five stages of five steps, flags, digs and four tries — that ends in a fight against
  the fissure and four of its dimension's monsters; whoever wins it gets the portal for good, and
  the hunter its divine chest; lost, the hunt is lost
- ✅ The hunts' steps name the landmark to look for — 166 of them on 3,947 maps, as the players have mapped them
- ✅ A nod to the old days: the portals to Anutropía, Sramvil, Xelorium and Zurcalia, gone from the game
  since version 3.2, stand for good in the Amakna village square by the vendors — anybody can talk to
  them or cross them, as often as they like
- ✅ Ecaflip's herald at Zurcalia's entry
- ✅ Osavora's seasons — Naissance, Chasse and Repos, one a week from Monday 8:00 — change the look of
  the dimension's maps
- ✅ Osavora's weekly quests come with their season, once a week each: the season is the game's world
  event and the quest's marker says when you last did it
- ✅ The seasons change Osavora's monsters: +1 MP in the Naissance, more damage in the Chasse, more life in
  the Repos, and every fifth blow they take, the season's own reaction
- ✅ The titan Gargandias, every weekend from Friday 19:00 to Monday 8:00: his temple in Osabana, the altar
  that takes the season's offering (1, 2, then 3 of it, five tries a week), the grate it opens and the
  fight in his room, four players at most
- ✅ **16 temporal anomalies** with their 120-minute countdown
- ✅ Their guardians: each anomaly opens on one of eleven places — Noximilian's workshop, Kelba's
  market, Bonta's palace, Brâkmar… — where its guardian waits with his brutoforme, cublaforme and
  kaxaforme; the zone shows the anomaly, its zaap the vestige, and the clocks tell the hour
<img width="2560" height="1514" alt="image" src="https://github.com/user-attachments/assets/942d4d71-9711-45f1-9156-5381f7ad14b8" />

- ✅ **5,328 interactive teleports** and passages that fire when you step on a cell — the suns and
  stars of houses and caves among them
- ✅ 510 more cells that move you on — the stairs and holes drawn into dungeons and caves, the Dragocerdo's
  labyrinth, the Gélifux caverns, Otomai's ark… —, the ones a quest gates only for those on it
- ✅ The GM prison's three maps joined in a round: trapdoor, hanging cage and treasure chest
- ✅ New passages can be created, both ways, from Jondo Studio
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/e3908060-2ad1-415c-a11a-cb6f323b9378" />

### 🏘️ Houses, bins and haven bags

- ✅ **765 houses** (1,652 doors on 605 maps), all enterable, with **261 house models**
<img width="1112" height="920" alt="image" src="https://github.com/user-attachments/assets/1506283c-f6cd-45b5-b9c4-f345273f67bb" />

- ✅ Every house can be bought, each with a model of its own neighbourhood
- ✅ Owning a house: plaque, selling and taking off sale, the access code and its keypad, the house
  chests with their lock code
- ✅ Houses with their own rooms and chests: 744 of the 765 doors lead into a house of their own
  neighbourhood with a chest, its stairs and trapdoors taking you through its rooms
- ✅ A house is private: only its owner, whoever knows its code, or its guild when he shares it
- ✅ Sharing a house with the guild, with its rights over the door and the chests
- ✅ Throwing someone out of your house
- ✅ Each house is its own copy of its interior: owners of different houses never meet inside
- ✅ The estate agency of Bonta and Brakmar: every house on sale, searched by price, area, rooms and
  chests
- ✅ Several owners per building, as in the real game: the Casa grande de Bonta has many copies, and
  the door lists each owner's and the next free one
- ✅ The Palacio de los Lagos encantados: its door leads into the palace, and its stars, doors and
  stairs take you through its fifteen rooms; the vault door opens on the treasure room's six chests
- ✅ **67 public bins**, shared by everybody
- ✅ Haven bags: entering and leaving, their own zaap, **four rooms** and **every theme** for every
  character, **4,083 furniture pieces** placed and saved, the chest, the lottery machine
- ✅ Each haven bag is its owner's alone, from level 10
- ✅ Sharing it with friends or the guild, who visit it from the friends and guild lists
- ✅ Inviting a player into it, and putting a visitor out
<img width="2560" height="1492" alt="image" src="https://github.com/user-attachments/assets/a81a3b24-8559-4ad5-8a27-e6913eef95a8" />

> The client does not say which interior sits behind each door: each door leads to one of the
> client's own houses of its neighbourhood (Bonta's and Brakmar's to their residences), with its
> rooms and its chests. The mapping lives in `datos/casas_mundo_3.6.10.10.json` and can be
> corrected by hand.

### 🏦 Banks and marketplaces

- ✅ The bank: the account's items and kamas, shared by all its characters, in all ten banks of the world
- ✅ The bank's transfer buttons: everything in or out, what is already on the other side, a selection
- ✅ The guild chest, in the 24 banks that have one, with the ranks' rights per tab and a new tab at
  guild levels 3, 7 and 11
- ✅ The guild chest's history: every deposit and withdrawal in the logbook's chest tab
- ✅ Items sent from one tab of the guild chest to another, joining their like there
- ✅ The bank from level 10: under it the banker says so and offers no chest
- ✅ The seven marketplaces — resources, equipment, consumables, runes, creatures, souls and
  cosmetics — across **40 counters**, the breeders' village's four among them: browse, buy lots of 1, 10, 100 or 1000, sell for the 2 % tax,
  take a lot back, change its price, the sales history
- ✅ Item tooltips show the average price items sell for in the marketplaces
- ✅ The shop's gifts window: take a gift, or all of them, with any of the account's characters
- ✅ The veteran rewards: the 76 the client lists, from 5 «Silbar» scrolls at a week to the as'hesin set,
  arrive as gifts as the account's days of subscription earn them
- ❌ Merchant mode: the 3.6 client has no screen for it

### 💬 Social

- ✅ Information messages in the client's own language
- ✅ Level-up window, with the new spells added to the bar
<img width="2560" height="1514" alt="image" src="https://github.com/user-attachments/assets/490997fc-1300-4a29-9963-32077efdf0dd" />

- ✅ Private messages
- ✅ Player cards («Mostrar perfil»): class, level, looks, whether they are playing and the background you pick for yours
- ✅ «Informaciones» on a player: the game date and who they are in the chat — account, area, server, guild and alliance
- ✅ Pings on players and creatures on the map, seen by your party
- ✅ Friends window: contacts, mutual friends seen playing (character, level, class, in a fight), blocked and ignored players
- ✅ Ankama friends: invite by nickname and tag, accept or refuse, see them connected
- ✅ Blocked and ignored players cannot whisper to you, and you do not hear them on the map
- ✅ Chat status: available, away with a message, idle, private (only friends whisper to you) and solo (no party invitations), seen by your friends, guild and party
- ✅ Parties — invite, accept, refuse, leave, hand over the lead, kick, follow the leader, and the leader's
  switch that has the whole party follow him
- ✅ Following any member of the party from his card, not only the leader
- ✅ Trading with another player: items and kamas
- ✅ Commands answer in Spanish, English or French
- ✅ Emotes, sitting included, and smileys; emotes learned from scrolls and potions
- ✅ Administrators' characters have every attitude of the game
- ✅ Party search: post an announcement, browse the board, apply or join at once, accept or reject
  applicants, edit it, leave it, take it down
- ✅ Automatic dungeon search: wait for the dungeons you choose, or any, alone or as a party; the ready
  check; then one party, the key spent and everybody in the first room (fewer than four players in the
  server settings for small servers)
- ✅ Inside a dungeon found by the search: unanimous votes to give up together (everybody back where
  they were, no penalty) or to put someone out; an hour without searching for whoever leaves a full
  group or is put out of one
- ✅ A group of the search short of players can ask to be completed: the newcomers join it in its room
- ✅ The party invitation's *Details* button
- ✅ Withdrawing an invitation still open, and the party window's lock
- ✅ The ladders window: experience, achievements, Koliseo (by mode, class and level band) and Infinite
  Dreams, the top 100 with your own place, and a search by name

### ⚜️ Guilds and raids

- ✅ Guilds: founding, emblem and renaming, ranks and rights, members, applications, logbook and directory
- ✅ The weekly tier, contributions, the oracle shop and the twelve weekly missions, counted as you play
- ✅ The guild chest, the houses shared with the guild and the guild halls of the seven nations
- ✅ Guild experience from missions and the raids ladder
- ✅ Raids on the client's own screens, bought in the guild shop: the Eternal Gardens Sanctuary and the Gigalodón Abyss
- ✅ The Abyss: its floors and lifts, the light bands, the luminomachines, the Exécrabe and the Gigalodón
- ✅ The Sanctuary: the four guardians and their enigmas, the castle, the Reina Escarlata and the Princesa Maldita
- ✅ The final score, the weekly frieze rewards and the raids ladder

Full list in **`docs/guilds.md`**.

### 🔱 Alliances

An alliance is made of characters, not guilds.

- ✅ Founding, the tag under the name, the directory, ranks and their eighteen rights, chat and bulletin
- ✅ Tax collectors: placed, gathering, collected, attacked and defended, with their equipment and spells
- ✅ Prisms: one per subarea, with their teleport, attacked and defended, weakened and then vulnerable
- ✅ Nuggets: recycling, the alliance's pot and the prisms' share
- ✅ Conquests (King of the Hill): the score, aggressions, roles, tombs and pacifying crystals
- ✅ Conquest times and protections in the server settings

Full list in **`docs/alliances.md`**.

### 🎒 Character and inventory

- ✅ Alignment: Chantal Inea, in Incarnam's militia, has you swear loyalty to Bonta or Brakmar, Morry
  Gann, in Amakna's, makes you neutral again for his fee, two weeks apart; your side shows on your
  sheet and to the others, and opens the cities' quests
- ✅ Alignment level and order: each of your city's hundred alignment quests raises your level, and the
  orders' apprenticeships give their ranks, from Néophyte to Héros Légendaire; leaving the city loses them
- ✅ PvP switch in the alignment tab: on, your wings show to everybody, and you may attack the other
  city's winged players up to fifty levels above you — see [Cities' war](#%EF%B8%8F-cities-war)
- ✅ **21,748 item templates** — spawning, equipping, bags, destruction, persistence
- ✅ **929 item sets** with their bonuses
- ✅ Quest progress flags stay hidden: no red crosses in the bag and no «you got» line for them
- ✅ Boxes that open with a double click, by their own drop tables
- ✅ Travel items: recall potion, city, class and quest potions, home potion, anklas
- ✅ Food and potions that restore life and energy; the lower the energy, the less life they give back
- ✅ Characteristic scrolls and breads
- ✅ Books and documents
- ✅ Experience and job scrolls
- ✅ Alterations, with their own window, and the items that grant them
- ✅ Candies and blessings in their bonus slots
- ✅ Perlequines: their flavour lasts its hour on the clock
- ✅ Spell scrolls: the special spells are learnt for good
- ✅ The guild hall and guild house potions
- ✅ Name and sex change potions: the name is asked for, and the sex changed, on the next connection
- ✅ Pets grow from level 0 to 100 fed with resources from their «Alimentar» window, each resource worth
  what the client says, their characteristics growing with the level; the Almanax's day 341 feeds them more
- ✅ Legendary pets: the bebemot's reflection makes a pet legendary, an impregnated croquette gives it a
  power, and the power is a spell in your fights
- ✅ Mutations: the Orbalantir de Meriana takes you to its nine epic fights, most of them turned into a
  monster with its look, spells and characteristics, until the fight is over or you go back
- ✅ Disguises, curses and followers: the camouflage and disguise potions turn you into what they say
  until a fight or your first step, the curses weigh on your characteristics, and the balloons and
  creatures some items call walk behind you
- ✅ **520 mounts** with their look, swapped and unequipped correctly
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/375da573-ab61-4bf0-83fd-6f2a8f872cde" />
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/581b105c-9569-4f54-ab77-01e122b8ce06" />

- ✅ Breeding: the gates of the six paddocks open the breeding window, each from its breeder level
- ✅ The stable and the paddocks: rides moved between them and the bag, and renamed
- ✅ The paddock gauges: fuel, two on at a time, serenity, love, maturity, stamina and experience
- ✅ Rides that level up to 200, their characteristics growing with their level
- ✅ Mating with its preview, mákinas and genetichas; cloning and extraction
- ✅ Catching wild rides with nets: the net in the consumables slot gives its spell, once a fight
- ✅ Characteristic points, with scrolled characteristics kept apart
- ✅ Dodge, withdrawal, escape, lock, initiative, prospecting and pods count what your equipment gives
- ✅ Builds («Conjuntos»): made empty, from what you wear or as a copy, with their own items, points,
  spells, name and icon; saved or thrown away, updated, deleted, and put on in one click
- ✅ The item bar keeps what you drag onto it — items, emotes and builds — between sessions, and either
  bar can be emptied in one go and stays empty
<img width="708" height="1048" alt="image" src="https://github.com/user-attachments/assets/b07f0ac2-f701-4f3a-82e2-c04f884d696d" />

- ✅ **17,113 spells**; **638 character heads**
<img width="2560" height="1508" alt="image" src="https://github.com/user-attachments/assets/02b5e575-20e3-47ed-b095-55443fb792ab" />

- ✅ **539 titles** and **167 ornaments**
<img width="2560" height="1498" alt="image" src="https://github.com/user-attachments/assets/0e579800-2776-4aba-8629-58bb2e6c7acf" />
<img width="2560" height="1502" alt="image" src="https://github.com/user-attachments/assets/25225e6b-2b6e-4aa6-8f56-12937b0754a0" />

- ✅ Life regeneration and energy
- ✅ Commands — `.teleport`, `.kamas`, `.shop`, `.size`, `.level`, `.item`, `.itemset`, `.receta`, `.sueno`, `.gremio`
- ✅ Monsters drawn at their size and colours
- ✅ Live administration over HTTP for administrators — see [`docs/live-character-admin.md`](docs/live-character-admin.md)

### 👕 Appearances
<img width="2560" height="1508" alt="image" src="https://github.com/user-attachments/assets/30ee645b-191b-4146-9966-d2c3fb72a9cf" />
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/2655dfd1-d565-484c-9735-54dd00f4f8b0" />

**2,371 of the 2,420 cosmetics** of the catalogue work.

| Type | Working / catalogue | | Type | Working / catalogue |
|---|---:|---|---|---:|
| Shields | 524 / 524 | | Petmounts | 151 / 151 |
| Hats | 464 / 464 | | Mounts | 121 / 121 |
| Capes | 357 / 357 | | Shoulders | 121 / 121 |
| Pets | 242 / 242 | | Costumes | 92 / 92 |
| Weapons | 194 / 194 | | Living objects | 61 / 61 |
| Wings | 44 / 44 | | Miscellaneous | 0 / 49 |

- ✅ Appearance weapons and living objects
- ✅ Mount and pet appearances are mutually exclusive
- ✅ Real equipment renders too, and a cosmetic replaces it
- ✅ Per-character colours: the ones chosen at creation are kept in the look
- ✅ The cosmetics collection: each account keeps its own, filled from the bag and emptied back into it
- ✅ The appearance window's draft switch
- ✅ Mimisymbics: a real item spent into an appearance, kept in the collection for good
- ✅ Hiding an empty slot hides the real piece under it
- ✅ The faces tab: any creation face of your class and sex
- ✅ The bodies tab: your class's «base» or «retro» body
- ✅ The colours tab: recolour your character, slot by slot
- ✅ Face, body and pose items unlock their payable look for every character of the account
- 🟡 The idles tab: your idle is kept and shown to everybody; not yet checked against the real client
- ✅ Saved outfits: keep a look under a name and an icon, star it, copy it, put it on with one click or throw it away
- ✅ A build can be given an outfit, and putting the build on puts the outfit on too
- ✅ Auras: the one you pick is kept between sessions, and other players see it

### ⛏️ Professions

- ✅ **25,090 resources on 4,507 maps** across the six gathering jobs, with their states
- ✅ Job levels and experience
- ✅ Resource protectors: from job level 20 a harvest may bring out its scarecrow, crackrock or kind, which attacks there and then
- ✅ **577 workshop stations** and the craft window with **4,858 recipes**
- ✅ Crafted equipment rolls each characteristic in its range
<img width="2488" height="1396" alt="image" src="https://github.com/user-attachments/assets/9651bea6-a649-4154-9389-f30c1da7ea58" />

- ✅ Smithmagic on the magus tables: success, partial success, failure, over and exo
<img width="2560" height="1508" alt="image" src="https://github.com/user-attachments/assets/b4b5f143-fe17-4e42-b656-407480a0414c" />
- ✅ Signature runes
- 🟡 The rune odds follow the community's model; Ankama never published theirs
- ✅ Maging for someone else
- ✅ Breaking items into runes, with the focus
<img width="1378" height="1218" alt="image" src="https://github.com/user-attachments/assets/acb6b847-1ab0-4966-83db-657fd0fa38c3" />
- ✅ The artisans' directory
- ✅ Transcendence runes
- ✅ `.oficios`, `.oficio` and `.receta`
- ✅ Forgegod mode for administrators (`.forjadios on|off`)
<img width="1370" height="1182" alt="image" src="https://github.com/user-attachments/assets/751cb412-d2de-4b21-b91e-498342754dce" />

### 👹 NPCs and monsters
<img width="954" height="836" alt="image" src="https://github.com/user-attachments/assets/78779a18-0cd2-4f5c-b403-0c39cd291bcb" />
<img width="2560" height="1510" alt="image" src="https://github.com/user-attachments/assets/43ebcfc4-fdbb-4924-b876-0c06743f8294" />
<img width="2558" height="1510" alt="image" src="https://github.com/user-attachments/assets/0b4adf75-9b36-4298-b428-d0444297adb3" />

- ✅ **6,468 NPC templates** with their looks and dialogue trees
- ✅ **422 NPCs** placed across **202 maps**
- ✅ **5,134 monsters**, quest monsters and archmonsters included — one archmonster of each per zone, back
  two hours after it is beaten
- ✅ Soul capture: wear an empty soul stone, cast Captura de Almas, win with its state still on —
  the group's souls go into full stones, each archmonster and guardian in its own, up to the stone's level
- ✅ Wanted criminals: 81 of them, and the two bounties no quest wants, each in one group of his zone and
  gone three hours once caught;
  beat him with his quest to take him — he walks behind you — and hand him to his jailer, in his prison, who
  also sells news of him for 500 kamas
- ✅ Every wanted poster can be read on its board — the militias of Astrub, Amakna castle, Frigost, Bonta and
  Brâkmar, the Justiciers' base, Sufokia, Saharach and the divine dimensions' outposts — and starts its quest
<img width="1700" height="930" alt="image" src="https://github.com/user-attachments/assets/02254e58-ec87-4839-82ac-f142ec5ef9cd" />

- ✅ **38,744 monster groups**, respawned and kept populated, across **562 sub-areas**
- ✅ No monsters in houses, shops or on zaaps; they stand in dungeons and in indoor hunting grounds (mines, sewers, mazes)
- ✅ Monster groups stroll a few cells around their map while players are there; dungeon rooms' groups wait in place
- 🟡 371 monsters have no spells in the client's own data: summoned objects, and six that roam (eggs, spirits)
- ✅ Dialogue trees authored in `content/npcs/dialogues.json`
<img width="1138" height="694" alt="image" src="https://github.com/user-attachments/assets/fc1182c3-a261-4bcd-9532-84a2ceda8dc8" />
<img width="1082" height="692" alt="image" src="https://github.com/user-attachments/assets/39cdf857-b506-4968-b2f9-c0c5f80b64c3" />

- ✅ Monster groups placed by hand in `content/monsters/groups.json`
- ✅ The kanojedo of the Amakna village and the training room of the Astrub Militia Tower:
  training fights against the Puch Ingball and its themed versions

### 📜 Quests
<img width="2560" height="1498" alt="image" src="https://github.com/user-attachments/assets/6dbe2000-4f3c-4b41-9409-5be932f84d6e" />
<img width="1452" height="1226" alt="image" src="https://github.com/user-attachments/assets/77256193-a9dd-48df-9d0a-5408613fef34" />

**1,976 quests**, with their 2,225 steps and 15,547 objectives.

<!-- quest-status:start -->
Quests played end to end in the game client — each step, conversation, NPC, item, interactive and
reward checked against the guides and the client's own data. The total includes assisted runs on separate Temporis worlds.

| Area | Played | Quests |
|---|:---|:---:|
| Frigost Island | `██████████` **100%** | 228/228 |
| World Quests | `██████████` **100%** | 145/145 |
| Sufokia | `██████████` **100%** | 57/57 |
| Astrub | `██████████` **100%** | 51/51 |
| Class Temple | `██████████` **100%** | 39/39 |
| Kingdom of Amakna | `██████████` **100%** | 38/38 |
| Wanted Notices | `██████████` **100%** | 82/82 |
| Srambad | `██████████` **100%** | 33/33 |
| Pandala Island | `██████████` **100%** | 55/55 |
| Enurado | `██████████` **100%** | 33/33 |
| Xelorium | `██████████` **100%** | 28/28 |
| Cania | `██████████` **100%** | 26/26 |
| Incarnam | `██████████` **100%** | 24/24 |
| Sidimote | `██████████` **100%** | 24/24 |
| Wabbit Islands | `██████████` **100%** | 23/23 |
| Vigilantes | `██████████` **100%** | 21/21 |
| Ohwymi | `██████████` **100%** | 36/36 |
| Krosmoz | `██████████` **100%** | 18/18 |
| Towers of the Brotherhood of the Forgotten | `██████████` **100%** | 18/18 |
| Archipelago of Vulkania | `██████████` **100%** | 60/60 |
| Otomai Island | `██████████` **100%** | 14/14 |
| Bwork and Goblin Camps | `██████████` **100%** | 12/12 |
| Bonta Alignment | `██████████` **100%** | 115/115 |
| Kwismas | `██████████` **100%** | 79/79 |
| Moon Island | `██████████` **100%** | 10/10 |
| Brakmar Alignment | `██████████` **100%** | 120/120 |
| Eliocalypse | `██████████` **100%** | 30/30 |
| Atoll of the Possessed | `██████████` **100%** | 8/8 |
| Ravagers’ Nightmare | `██████████` **100%** | 8/8 |
| Koalak Mountain | `██████████` **100%** | 7/7 |
| Osavora | `██████████` **100%** | 21/21 |
| Bonta | `██████████` **100%** | 5/5 |
| Brakmar | `██████████` **100%** | 5/5 |
| Guided Tutorial | `██████████` **100%** | 5/5 |
| Fleaster Island | `██████████` **100%** | 16/16 |
| Evil Forest | `██████████` **100%** | 4/4 |
| Almanax | `██████████` **100%** | 390/390 |
| Ecaflipus | `██████████` **100%** | 24/24 |
| Events | `██████████` **100%** | 25/25 |
| Nimaltopia | `██████████` **100%** | 7/7 |
| Archipelago of Scales | `██████████` **100%** | 6/6 |
| Archipelago of Valonia | `██████████` **100%** | 16/16 validated |
| **Classic quests** | **100%** | **1966/1966** |
| [Temporis VII & VIII](https://github.com/Keka-Bron/JondoEmu/blob/cc89e486a2462a89fd1f6527742dcffe8fa9f46c/docs/temporis-quest-validation.md) (temporary servers only) | `██████████` **100%** | 10/10 |
| **All quests** | **100%** | **1976/1976** |

<!-- wakfu-quest-status:start -->
### Wakfu quests

**220 of 1,465 quests completed in the client (15.0%)** across 182 areas and journal categories in Wakfu 1.94.3.

Each quest counts once when a test character finishes it in the [game client](https://github.com/MaelHan/JondoEmu/blob/18728e84e6915d2cc29983044c25389b097bcc7f/docs/qa/wakfu-astrub-pts-fr.md). Replays and additional heroes do not increase the count. Some runs use saved checkpoints or adjusted levels.

**241 distinct quests across client and protocol checks** · 220 completed in the client and 39 through ordinary player messages, with 18 in common. The protocol-only IDs are 1112, 1125, 1224, 1418, 1568, 1761, 1764, 1859, 1860, 1949, 1955, 1976, 1978, 1986, 1995, 2448, 2963, 3233, 3238, 3243 and 4249. The table counts client playthroughs.

**[Tour of Astrub and Melmac](https://github.com/MaelHan/JondoEmu/commit/2002f5a91)** · Heroes who join near a quest giver now receive local offers according to their own progress. At [Melmac’s enclosure](https://methodwakfu.com/quetes/principales/astrub/), one shared permit let three level 35 characters collect one mount each. A level 34 follower received none. The test verified receipts and inventory after reconnecting. Quest 5594 was already in the client count. The Tour tests start with earlier quests prepared and add no completions.

**Pandora (1 January 2027).** In [The Mission](https://methodwakfu.com/quetes/principales/la-voyageuse-prelude/), the portal used to land on an isolated tile. The new test follows the dialogue from Astrub to Chillberg, checks that the landing tile has an exit and verifies the position and 5,000 kamas per eligible character after reconnecting. A separate test checks that Pandora at home cannot complete 1955. Only her machine-room encounter counts.

**The Voyager.** Three more quests passed the server checks. In Srambad, the party spoke to Chad after the militia encounter (1978). The [Enurado banker](https://methodwakfu.com/quetes/principales/enutrosor/) now pays only after the third reply (1995). The [Xelorium house](https://methodwakfu.com/quetes/principales/xelorium-passe/) now lets the party enter after the conversation (2448). Each test starts beside the speaker with earlier quests prepared, checks zero, two and three eligible characters and verifies rewards after reconnecting.

**Three-character reports.** The Amakna tests now cover the exchanges in 2712–2714, including both items at the Bibliotemple. Two Ohwymi reports (1859–1860) check the village chief and the clan member. On Mount Zinit, all three characters have the report active but only those with the required artifact history earn credit for 3233, 3238 or 3243. These tests begin beside the speaker.

**Magnum Bairefute (1 January 2027).** Three separate tests start at the Amakna camp with the preceding quest complete and the current report active for zero, two or three characters. They check four replies for 2705, two for 2707 and three for 2709. The tests verify each eligible character’s XP, the 500 kamas per eligible character for 2707, duplicate reply rejection and persistence after reconnecting. Travel between reports is outside these tests.

**Quest checkpoints (1 January 2027).** The sunken temple test starts at the door with quest 2700 complete. It checks five scene actors and waits for scene 2055 to reach moment 16299 before crediting 2701. Three interviews then complete 2702–2704 in order. Laura Craft (2699) has a separate starting point. In Srambad, the party walks six steps to Chad and completes 1976. Starting the militia fight leaves 1977 incomplete.

**Astrub turn-ins (1 January 2027).** Local tests started beside Wikan Dewitt and Ruel with the relevant quest active for zero, two or three party members. Seed of Chaos (2159) paid 250 kamas, 577 XP and item 32788 per eligible character. First Bounty (3974) paid 3,000 kamas and 8,077 XP each and unlocked title 518 and emote 20230 for the account. The tests checked the rewards after reconnecting and rejected duplicate claims. Both quests already counted in the client total.

**Ullu in Astrub (1 January 2027).** Heroes who joined after the leader arrived missed the offer from Pappy Pal. In four local tests, only characters at level 21 or above who had finished quest 2170 qualified. Starting beside Pappy Pal, the party completed five dialogue replies. After reconnecting, each eligible character had one item 18768 and 2,308 extra XP. This includes a party where two of the three characters qualified. Quest 2675 already counted in the client total.

**Ruel in Astrub (1 January 2027).** After staff travel to the courthouse, all three characters spoke to Ruel twice. The client showed three completions of 3971 and started 3972. With staff travel between stops, the party inspected four trails of dropped kamas, entered the hideout through the mine and completed 3972. In court the group questioned the Ouginak and Sadida, challenged the conflicting accounts about the piano and accused the Sadida to finish 3973. No staff items were used in court. After staff travel back to Astrub, all three turned in 3974 to Ruel outside the courthouse. A separate local test checked refusal at level 14, acceptance at level 15 and the saved completion after reconnecting. A second test began inside the courtroom with 3972 complete. It verified that an early accusation failed, collected the clues through dialogue and checked the verdict, the next quest and 6,235 XP per character after reconnecting.

**Almanax (1 January 2027).** Three level 245 characters used staff travel to the Bibliotemple, clicked the altar and each received one Almaton and 11,538 XP. The launcher now displays the localized Almanax label. A separate local test began beside the altar at level 10 and advanced the clock between prayers. It checked the reward on day 50, rejected duplicate payments and checked all three inventories after reconnecting.

**[Enurado vault golem](https://github.com/MaelHan/JondoEmu/commit/3cd16ab915b9ec98bd99c46ac1b4fc23b85c850e)** · Defeating the exposed glob now destroys its shell. If the glob survives three turns, it can rebuild the shell. All 113 targeted combat tests passed on both branches. The quest total stays unchanged until the full route is verified.

**[Enurado vault key](https://github.com/MaelHan/JondoEmu/commit/c701b8b38864878746d3506e152a8478545c913b)** · Each eligible hero now receives one key when the party opens the chest. Tests covered zero, two and three eligible characters, repeated openings and reconnection. These checks start at the chest and do not count as a full quest completion.

**[Grandmeow’s House](https://github.com/MaelHan/JondoEmu/commit/1faf2319ad03b9fc75f4fc8d2990160c4759b33d)** · The three rooms now have separate combat areas. A test drew starting cells 100 times per room and kept both teams off the flea border. In the client, three heroes and Percedal won the second room and the boss fight in three rounds each. The leader skipped both ending scenes, returned to Astrub and finished quest 5568 with Goultard. This replay started after room one and adds no new quest to the count.

**[Flexington](https://github.com/MaelHan/JondoEmu/commit/5c5df4225)** · Combat tests checked the opening cannon in four directions across Stasis 1–10. Deployment starts on turn four and repeats every other turn. A distant summon can draw the boss away, provided there is room for him to land.

**Automated survey · 1 January 2027** · 310 tests passed · [Dungeon and journey tests](https://github.com/MaelHan/JondoEmu/compare/9884c40ce...54d615ac9b2755d2bd1971f1d2edb73ef8f4b331) build on [PR #562](https://github.com/Keka-Bron/JondoEmu/pull/562) · [How to reproduce](https://github.com/MaelHan/JondoEmu/blob/54d615ac9b2755d2bd1971f1d2edb73ef8f4b331/Jondo.Wakfu.Tests/Survey.md)

| Assisted quest replays | Count |
| --- | ---: |
| Reached the end with assistance | 930 |
| Skipped at least one step | 170 |
| Blocked or unavailable | 365 |
| **Visible quests surveyed** | **1,465** |

**Assisted hunts.** The simulator could replace the boss’s escorts with extra copies of the boss. It now preserves the room roster. At Koko the Nutt the test character aims Nodkokos toward the boss to break its protection. In quarantine the character lures the infected Bwork toward the casks and breaks them over three separate rounds.

**Assisted combat.** The sanctuary replays allow the scripted defeat in 5146 and 5161. In Astrub, the simulator closes to melee range in the crypt (2161) and uses the barrel and traps in the nest (2162).

**Rii training.** The assisted run for 5143 completed all seven training fights without skipping an objective. The server sent moments 22540–22546 of scene 2543. The test used spell and movement requests for the positioning exercise, including pushing and pulling the dummy onto a glyph.

**Rii ecosystem.** Two assisted replays (5145 and 5155) gathered seeds from live Wodents and celestial flowers, then planted them from inventory. Both received completion messages without skipping an objective. They used staff travel and boosted combat strength.

Of the 930 successful assisted runs, 58 credited a subquest directly and 16 credited an objective in another quest. Four did both, for 70 distinct runs. The logs also show 18 runs with adjusted kill counts and two with a level increase after defeat. These groups can overlap.

The simulator can supply items, move characters and change its clock. A blocked replay can reflect an inactive event or a missing test route. Results vary with sampled fights. 811 routes received dialog messages and 92 received scene messages. The server sent the requested completion ID in all 930 successful assisted replays. The last two successful surveys shared 922 completed quest IDs. These observations cannot establish what appeared on screen.

**Dungeon checks** · All 3,164 terrain checks passed after excluding isolated starts in room 6 of dungeon 149. Tests at Stasis 1–10 checked the Bilby Queen’s distance rule and alternating attack sectors at 35% health. 3,154 of 3,164 deployment checks passed across 136 dungeon IDs and 320 groups. All ten remaining alerts concern the Steamers boss room, with six documented monster starts for eight enemies. Seventeen nonstandard records were excluded.

**Royal Piwi.** Across Stasis 1–10 the ally four cells away gained 50 Block and 25 Critical Hit. The ally five cells away, the boss and the players received neither bonus. Both bonuses expired at the start of the boss's next turn.

**Abraknelle.** At Stasis 1–10 the ring hit the first two cells and spared the third. Two marked characters more than doubled the damage compared with a single mark. The test applies the spells directly.

**Schnek Queen.** At Stasis 1–10, a two-character test checks the transformation on the glyph and damage at the edge of the queen’s footprint before and after the shield breaks. It uses a synthetic arena.

**Wild Gobball.** At Stasis 1–10, a scout used the spirit glyph and broke the boss’s shield so a second attacker could deal damage. The shield returned on the next turn. This test used a synthetic arena and extra movement points.

The survey also ran 3,164 opening AI decisions, including 1,324 boss decisions. No actor tested ended outside the arena. In 51 cases the actor stayed put with no net AP cost or player damage. Some bosses act through passives. A separate test at each Stasis level checked that breaking seven Giant Moon fragments removed the pack's protection and that recharging restored it. Another test at Stasis 1–10 checked that Minibulia replaces the Ancient Egg and that walking to a shell removes its protection. At Stasis 1–10, isolated Royal Tofu tests checked the opening cry and the 80% health threshold for Tearing. Other tests covered Shin Larva movement, cocoon hatching and Royal Gobball charge and shield cooldowns. At Stasis 1–10, Scarador summoned four different Scarafons. The tests checked the resistance changes, healing and second wave on turn four. Chuchoku now calls three reinforcements at the end of turn three instead of opening with them. These combat tests do not establish dungeon clears.

**Client checks** · Three test characters accepted the same five daily assignments from Mod’Ule at the haven bag entrance. In the first room of the Tofu dungeon at Stasis 10, the level 18 Tofurby showed 1,562 HP, 9 AP and 6 MP. These checks add no completions. The visual record remains at 12 distinct dungeon clears including the story encounter at Grandmeow's House.

**Tofu dungeon (1 January 2027).** Three level 245 characters cleared Stasis 3 in 4, 4 and 5 rounds. The level 26 Royal Tofu started on the nest with 1,083 HP. The trio used staff travel to reach the entrance, then automated clicks in the client to play through all three rooms and leave through the exit. This replay adds no quests to the total. [PR #559](https://github.com/Keka-Bron/JondoEmu/pull/559) checks the groups, combat stats and starting cells.

**Mount Zinit and Bilbiza (30 December 2026).** Three level 180 test characters with adjusted aptitude points defeated the Queen in seven rounds, handed over one egg each and examined the water (3093). On Bilbiza they collected the programme, took the boat, defeated five dancers in two fights, spoke to Bilby King and entered the dance venue with their VIP passes (1260-1263). The runs used saved checkpoints and staff travel between locations. [PR #536](https://github.com/Keka-Bron/JondoEmu/pull/536) covers these five quests. The trio returned for the amulet on 31 December.

**Bilbiza dance floor (30 December 2026).** The leader passed the dance challenge. All three journals recorded the win and the two conversations with Bilby King and Bring Comedead (1264, 1266, 1267). The client runs included a wrong move, a loss and a retry. [PR #542](https://github.com/Keka-Bron/JondoEmu/pull/542) follows the VIP entrance.

**Pacgelax and the Gelax Show (30 December 2026).** Alizane cleared the Citron maze in 29 rounds. The trio returned to the King, repeated a colour to check the reset, solved the sequence and defeated the Bilbyboys and the Gelificator. The final fight took 11 rounds. All three journals recorded 1268–1272. The total excludes hidden Citron entry 1471. These runs used level 180 characters, saved checkpoints, staff travel between venues and automated client clicks. The Menthe route remains untested. [PR #550](https://github.com/Keka-Bron/JondoEmu/pull/550) covers Citron and the show.

**Bilbiza by boat (31 December 2026).** Three level 245 characters took the boat from Bonta. Each received 17,307 XP and started the beach programme quest on arrival. The run used a saved checkpoint, staff travel to the Astrub port and automated clicks. Only invitation 1512 counts. Its alternative, 1510, remains unplayed. [PR #552](https://github.com/Keka-Bron/JondoEmu/pull/552) covers the invitation.

**Castuc village and cemetery (31 December 2026).** The lead character won the three language lessons and the chief's trial. All three heroes completed quests 1754, 1755 and 1756. The cemetery entrance was replayed after fixing an immediate return to the desert. Tests used checkpoints, automated input and staff travel to the entrances. The crossing itself remains uncounted. [PR #556](https://github.com/Keka-Bron/JondoEmu/pull/556)

**Ohwymi (31 December 2026).** Three level 180 heroes finished 11 more quests (1745–1753 and 1846–1847). They fought six Castucs in the inn, crossed the mountain pass, defeated the spring sentry, collected ten sap each and spoke to the village chief. The runs used saved checkpoints, automated clicks and staff travel between locations. [PR #555](https://github.com/Keka-Bron/JondoEmu/pull/555) covers the inn, spring and disguise.

**Lower Slope and Ohwymi (31 December 2026).** Three level 180 heroes swam through the cave, defeated the Nostalgic Gravedigger, handed over four tears each and watched Ullu at the rocks (3094, 3095, 3231). They then sailed from Astrub via Sufokia and knocked on two doors and a trapdoor (1845, 1744). These runs used saved checkpoints, automated clicks and staff travel between locations. [PR #554](https://github.com/Keka-Bron/JondoEmu/pull/554) covers the Lower Slope fixes.

**Luminescent Amulet (31 December 2026).** Three level 180 heroes replayed the Gelificator fight in ten rounds. The waterproof chest granted one shared amulet. After the final dialogue, each hero earned 11,538 XP and started quest 3094. Only quest 3229 counts. The run used a saved checkpoint, increased strength, automated clicks and staff travel to the cave. [PR #553](https://github.com/Keka-Bron/JondoEmu/pull/553) covers the chest and handover.

| Area | Played | Quests |
|---|:---|:---:|
| Almanax | `██████████` **100%** | 1/1 |
| Astrub | `█████░░░░░` **50%** | 1/2 |
| Astrub - City | `██████████` **100%** | 5/5 |
| Astrub - Dragoturkey Quest | `██████████` **100%** | 12/12 |
| Astrub - Plains | `██████████` **100%** | 5/5 |
| Astrub - Prologue | `██████░░░░` **60%** | 6/10 |
| Astrub - Ruel the Bounty Hunter | `██████████` **100%** | 4/4 |
| Astrub - Secondary Quests | `██████████` **100%** | 9/9 |
| Astrub - Sewers | `██████████` **100%** | 5/5 |
| Bilbiza - Main Quest | `█████████░` **92.9%** | 13/14 |
| Boss Hunt [006-020] | `████████░░` **75%** | 3/4 |
| Boss Hunt [021-035] | `██████████` **100%** | 3/3 |
| Celestial Island of Rii | `██████████` **100%** | 9/9 |
| Extra | `█████░░░░░` **50%** | 3/6 |
| Kelba - Chapter 1 | `█████████░` **93.8%** | 15/16 |
| Kelba - Chapter 2 | `█████████░` **88.9%** | 8/9 |
| Level Group [006-020] | `█░░░░░░░░░` **14.3%** | 1/7 |
| Level Group [021-035] | `█░░░░░░░░░` **14.3%** | 1/7 |
| Mentorship | `██████████` **100%** | 1/1 |
| Mineral Tower | `██████████` **100%** | 2/2 |
| Mount Zinit - Chapter 1 | `██████░░░░` **57.7%** | 15/26 |
| Nations - Chapter 1 | `██████████` **100%** | 9/9 |
| Nations - Chapter 2 | `██████████` **100%** | 20/20 |
| Nations - Chapter 3 | `█████████░` **90.5%** | 19/21 |
| Nations - Chapter 4 | `██████░░░░` **60%** | 3/5 |
| Nations - Chapter 5 | `█████████░` **85.7%** | 6/7 |
| Ohwymi | `█████░░░░░` **50%** | 16/32 |
| Otomai's Disciples | `██░░░░░░░░` **20%** | 2/10 |
| Wild Estate | `██████████` **95.8%** | 23/24 |
| **All quests** | **15.0%** | **220/1465** |

<details>
<summary>Show the 153 remaining areas and categories with no recorded completion</summary>

| Area | Played | Quests |
|---|:---|:---:|
| Abandoned Workshop | `░░░░░░░░░░` **0%** | 0/4 |
| Adjustable Level | `░░░░░░░░░░` **0%** | 0/2 |
| Adjustable Level - Bosses 6 to 50 | `░░░░░░░░░░` **0%** | 0/13 |
| Adjustable Level - Bosses 51 to 95 | `░░░░░░░░░░` **0%** | 0/25 |
| Adjustable Level - Bosses 96 to 140 | `░░░░░░░░░░` **0%** | 0/21 |
| Adjustable Level - Bosses 141 to 185 | `░░░░░░░░░░` **0%** | 0/21 |
| Adjustable Level - Bosses 186 to 230 | `░░░░░░░░░░` **0%** | 0/24 |
| Al Howin | `░░░░░░░░░░` **0%** | 0/7 |
| Amakna - Contract Rank III (156-170) | `░░░░░░░░░░` **0%** | 0/1 |
| Amakna - Contracts Rank I (036-050) | `░░░░░░░░░░` **0%** | 0/3 |
| Amakna - Contracts Rank II (096-110) | `░░░░░░░░░░` **0%** | 0/1 |
| Amakna - Subquests | `░░░░░░░░░░` **0%** | 0/14 |
| Autumn Festival | `░░░░░░░░░░` **0%** | 0/2 |
| Battlefield - Score | `░░░░░░░░░░` **0%** | 0/6 |
| Battlefield - Victory | `░░░░░░░░░░` **0%** | 0/6 |
| Bellaphone Island | `░░░░░░░░░░` **0%** | 0/3 |
| Bellaphone Lineages | `░░░░░░░░░░` **0%** | 0/18 |
| Bestial | `░░░░░░░░░░` **0%** | 0/2 |
| Bilbiza - Secondary Quests | `░░░░░░░░░░` **0%** | 0/3 |
| Bitter-Hammer Caverns | `░░░░░░░░░░` **0%** | 0/3 |
| Bonta - Contracts Rank I (66-80) | `░░░░░░░░░░` **0%** | 0/1 |
| Bonta - Contracts Rank II (126-140) | `░░░░░░░░░░` **0%** | 0/1 |
| Bonta - Subquests | `░░░░░░░░░░` **0%** | 0/1 |
| Boss Hunt [036-050] | `░░░░░░░░░░` **0%** | 0/6 |
| Boss Hunt [051-065] | `░░░░░░░░░░` **0%** | 0/11 |
| Boss Hunt [066-080] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [081-095] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [096-110] | `░░░░░░░░░░` **0%** | 0/7 |
| Boss Hunt [111-125] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [126-140] | `░░░░░░░░░░` **0%** | 0/7 |
| Boss Hunt [141-155] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [156-170] | `░░░░░░░░░░` **0%** | 0/7 |
| Boss Hunt [171-185] | `░░░░░░░░░░` **0%** | 0/6 |
| Boss Hunt [186-200] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [201-215] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [216-230] | `░░░░░░░░░░` **0%** | 0/8 |
| Boss Hunt [231-245] | `░░░░░░░░░░` **0%** | 0/6 |
| Brakmar - Contracts Rank I (81-95) | `░░░░░░░░░░` **0%** | 0/1 |
| Brakmar - Subquests | `░░░░░░░░░░` **0%** | 0/2 |
| Bwork Swamps | `░░░░░░░░░░` **0%** | 0/2 |
| Charred Forest | `░░░░░░░░░░` **0%** | 0/3 |
| Chillberg Island | `░░░░░░░░░░` **0%** | 0/7 |
| Cosmo Canyon | `░░░░░░░░░░` **0%** | 0/2 |
| Cursed Beach | `░░░░░░░░░░` **0%** | 0/3 |
| Cweatures! | `░░░░░░░░░░` **0%** | 0/3 |
| Death is a Way of Life | `░░░░░░░░░░` **0%** | 0/1 |
| Ebony Dofus | `░░░░░░░░░░` **0%** | 0/4 |
| Eliocalypse Chapter 1 (Resonance) | `░░░░░░░░░░` **0%** | 0/5 |
| Eliocalypse Chapter 2 (Resonance) | `░░░░░░░░░░` **0%** | 0/8 |
| Eliocalypse Chapter 3 (Resilience) | `░░░░░░░░░░` **0%** | 0/5 |
| Eliocalypse Chapter 4 (Resilience) | `░░░░░░░░░░` **0%** | 0/7 |
| Eliocalypse Chapter 5 (Reminiscence) | `░░░░░░░░░░` **0%** | 0/5 |
| Fleaster | `░░░░░░░░░░` **0%** | 0/4 |
| Forfut | `░░░░░░░░░░` **0%** | 0/5 |
| Frigost - Main Quest | `░░░░░░░░░░` **0%** | 0/19 |
| Grambos' Desolation | `░░░░░░░░░░` **0%** | 0/2 |
| Grampar - Secondary Quests | `░░░░░░░░░░` **0%** | 0/3 |
| Harebourg Castle Courtyard | `░░░░░░░░░░` **0%** | 0/2 |
| Haunted Cemetery | `░░░░░░░░░░` **0%** | 0/3 |
| Haven Places | `░░░░░░░░░░` **0%** | 0/6 |
| Huppermage School | `░░░░░░░░░░` **0%** | 0/20 |
| Ice Floe - Secondary Quests | `░░░░░░░░░░` **0%** | 0/3 |
| Ivory Dofus | `░░░░░░░░░░` **0%** | 0/3 |
| Kelba - Lands | `░░░░░░░░░░` **0%** | 0/5 |
| Kelba - Peaks | `░░░░░░░░░░` **0%** | 0/5 |
| Kwismas | `░░░░░░░░░░` **0%** | 0/53 |
| La Mädrague | `░░░░░░░░░░` **0%** | 0/9 |
| Level Group [036-050] | `░░░░░░░░░░` **0%** | 0/11 |
| Level Group [051-065] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [066-080] | `░░░░░░░░░░` **0%** | 0/17 |
| Level Group [081-095] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [096-110] | `░░░░░░░░░░` **0%** | 0/13 |
| Level Group [111-125] | `░░░░░░░░░░` **0%** | 0/17 |
| Level Group [126-140] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [141-155] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [156-170] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [171-185] | `░░░░░░░░░░` **0%** | 0/13 |
| Level Group [186-200] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [201-215] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [216-230] | `░░░░░░░░░░` **0%** | 0/15 |
| Level Group [231-245] | `░░░░░░░░░░` **0%** | 0/11 |
| Mercenary - Lower Slope - Drhellers | `░░░░░░░░░░` **0%** | 0/5 |
| Mercenary - Lower Slope - Whirlies | `░░░░░░░░░░` **0%** | 0/5 |
| Miniarch and the Archies | `░░░░░░░░░░` **0%** | 0/56 |
| Misses Ugly | `░░░░░░░░░░` **0%** | 0/1 |
| Misty Isle | `░░░░░░░░░░` **0%** | 0/7 |
| Monster Hunt | `░░░░░░░░░░` **0%** | 0/31 |
| Moon - Archmonsters | `░░░░░░░░░░` **0%** | 0/3 |
| Moon - Secondary Quests | `░░░░░░░░░░` **0%** | 0/6 |
| Moon Island - Depths | `░░░░░░░░░░` **0%** | 0/5 |
| Moon Island - Surface | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Chapter 2 | `░░░░░░░░░░` **0%** | 0/18 |
| Mount Zinit - Chapter 3 | `░░░░░░░░░░` **0%** | 0/15 |
| Mount Zinit - Chapter 4 | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Dor'Mor Cave | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Mount Zinit Summit - Dreggons | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Mount Zinit Summit - Ethernals | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Schnek Cave | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Upper Slope - Badgerox | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Upper Slope - Kali's Henchmen | `░░░░░░░░░░` **0%** | 0/5 |
| Mount Zinit - Wild Beach | `░░░░░░░░░░` **0%** | 0/5 |
| Nations | `░░░░░░░░░░` **0%** | 0/1 |
| Nations Quests | `░░░░░░░░░░` **0%** | 0/2 |
| Necroworld | `░░░░░░░░░░` **0%** | 0/2 |
| Neo Adventure | `░░░░░░░░░░` **0%** | 0/3 |
| Neo Quests | `░░░░░░░░░░` **0%** | 0/14 |
| New Sufokian Mine | `░░░░░░░░░░` **0%** | 0/3 |
| Nogord Wungleezared | `░░░░░░░░░░` **0%** | 0/6 |
| Ocean Prison | `░░░░░░░░░░` **0%** | 0/3 |
| Ouginak Story Arc | `░░░░░░░░░░` **0%** | 0/5 |
| Pandalucia | `░░░░░░░░░░` **0%** | 0/1 |
| Pandissident Village | `░░░░░░░░░░` **0%** | 0/3 |
| Percedal's Training | `░░░░░░░░░░` **0%** | 0/29 |
| Pirate Beach | `░░░░░░░░░░` **0%** | 0/3 |
| Primal Forest | `░░░░░░░░░░` **0%** | 0/2 |
| Return of Count Harebourg | `░░░░░░░░░░` **0%** | 0/11 |
| Sadida Kingdom - Secondary Quests | `░░░░░░░░░░` **0%** | 0/2 |
| Sanctuaries | `░░░░░░░░░░` **0%** | 0/5 |
| Savannah | `░░░░░░░░░░` **0%** | 0/2 |
| Secondary Quests - Citadel of Horror | `░░░░░░░░░░` **0%** | 0/3 |
| Secondary Quests - Dementya | `░░░░░░░░░░` **0%** | 0/3 |
| Secondary Quests - Kingdom of Despair | `░░░░░░░░░░` **0%** | 0/3 |
| Secondary Quests - Route of the Dead | `░░░░░░░░░░` **0%** | 0/3 |
| Secondary Quests - Void Spiral | `░░░░░░░░░░` **0%** | 0/3 |
| Shadofang | `░░░░░░░░░░` **0%** | 0/5 |
| Sham Moon | `░░░░░░░░░░` **0%** | 0/6 |
| Shhhudoku Kingdom - Main Quest | `░░░░░░░░░░` **0%** | 0/4 |
| Shhhudoku Kingdom - Secondary Quests | `░░░░░░░░░░` **0%** | 0/2 |
| Spring Has Sprung | `░░░░░░░░░░` **0%** | 0/9 |
| Sufokia - Contracts Rank I (051-065) | `░░░░░░░░░░` **0%** | 0/1 |
| Sufokia - Contracts Rank II (111-125) | `░░░░░░░░░░` **0%** | 0/1 |
| Sufokia - Contracts Rank III (156-170) | `░░░░░░░░░░` **0%** | 0/1 |
| Sufokia - Subquests | `░░░░░░░░░░` **0%** | 0/8 |
| Swamps | `░░░░░░░░░░` **0%** | 0/3 |
| The Bestial Pact | `░░░░░░░░░░` **0%** | 0/3 |
| The Crimson Spark | `░░░░░░░░░░` **0%** | 0/7 |
| The Gleat Histoholic | `░░░░░░░░░░` **0%** | 0/2 |
| The Snowbound Snowbound Village | `░░░░░░░░░░` **0%** | 0/11 |
| The Voyager - Chapter 1 | `░░░░░░░░░░` **0%** | 0/19 |
| The Voyager - Chapter 2 | `░░░░░░░░░░` **0%** | 0/11 |
| The Voyager - Chapter 3 | `░░░░░░░░░░` **0%** | 0/10 |
| The Voyager - Chapter 4 | `░░░░░░░░░░` **0%** | 0/12 |
| The Voyager - Prologue | `░░░░░░░░░░` **0%** | 0/12 |
| Tundra - Secondary Quests | `░░░░░░░░░░` **0%** | 0/3 |
| Turquoise Dofus - Secondary Quests | `░░░░░░░░░░` **0%** | 0/3 |
| Tutorial | `░░░░░░░░░░` **0%** | 0/5 |
| Upwoaw at the Wa's Castle | `░░░░░░░░░░` **0%** | 0/8 |
| Wabbit - Main Quest | `░░░░░░░░░░` **0%** | 0/4 |
| Wabbit - Main Quest III | `░░░░░░░░░░` **0%** | 0/14 |
| Wabbit - Secondary Quests | `░░░░░░░░░░` **0%** | 0/1 |
| Wakfu Birthday (5 years) | `░░░░░░░░░░` **0%** | 0/6 |
| Xelorium - Past | `░░░░░░░░░░` **0%** | 0/5 |
| Xelorium - Present | `░░░░░░░░░░` **0%** | 0/5 |

</details>

<details>
<summary>How to check the counts and completed quest IDs</summary>

The total includes visible epic, main, secondary, repeatable and event quests in the client data, even when an event is inactive. It excludes achievements and hidden entries. A zero means no completed playthrough has been recorded.

Group [Quest.All](https://github.com/MaelHan/JondoEmu/blob/18728e84e6915d2cc29983044c25389b097bcc7f/Jondo.Wakfu.Server/Data/Quest.cs) entries with `Visible` set and `Kind` from 1 to 5 by `Category`. Combine categories that share the same English name. Match their IDs against the completed quests below. The client lists the tutorial and Rii separately.

| Area | Completed IDs |
|---|---|
| Almanax | 5259 |
| Astrub | 1676 |
| Astrub - City | 2135, 2137, 2140, 2141, 2142 |
| Astrub - Dragoturkey Quest | 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2025, 2026, 2027, 2048, 5594 |
| Astrub - Plains | 2138, 2143, 2144, 2145, 2146 |
| Astrub - Prologue | 2165, 2166, 2170, 5491, 5568, 5569 |
| Astrub - Ruel the Bounty Hunter | 3971, 3972, 3973, 3974 |
| Astrub - Secondary Quests | 1721, 1726, 2158, 2159, 2160, 2161, 2162, 2190, 2191 |
| Astrub - Sewers | 2139, 2147, 2149, 2150, 2151 |
| Bilbiza - Main Quest | 1260, 1261, 1262, 1263, 1264, 1266, 1267, 1268, 1269, 1270, 1271, 1272, 1512 |
| Boss Hunt [006-020] | 4140, 4141, 4142 |
| Boss Hunt [021-035] | 4144, 4145, 4146 |
| Celestial Island of Rii | 5143, 5144, 5145, 5146, 5155, 5156, 5160, 5161, 5163 |
| Extra | 1323, 1647, 2798 |
| Kelba - Chapter 1 | 2534, 2535, 2536, 2537, 2538, 2539, 2540, 2541, 2542, 2543, 2544, 2570, 2571, 2572, 2573 |
| Kelba - Chapter 2 | 2548, 2549, 2550, 2551, 2552, 2553, 2555, 2556 |
| Level Group [006-020] | 3766 |
| Level Group [021-035] | 3765 |
| Mentorship | 2966 |
| Mineral Tower | 3907, 3908 |
| Mount Zinit - Chapter 1 | 3091, 3092, 3093, 3094, 3095, 3220, 3222, 3223, 3224, 3226, 3227, 3228, 3229, 3231, 3277 |
| Nations - Chapter 1 | 2675, 2676, 2684, 2687, 2688, 2689, 2690, 2691, 5492 |
| Nations - Chapter 2 | 2692, 2698, 2699, 2700, 2701, 2702, 2703, 2704, 2705, 2706, 2707, 2708, 2709, 2710, 2711, 2712, 2713, 2714, 2720, 5493 |
| Nations - Chapter 3 | 2715, 2753, 2754, 2755, 2756, 2757, 2758, 2759, 2760, 2761, 2762, 2763, 2764, 2765, 2766, 2767, 2770, 2799, 5494 |
| Nations - Chapter 4 | 2927, 2929, 5495 |
| Nations - Chapter 5 | 2930, 3010, 3011, 3012, 3013, 3014 |
| Ohwymi | 1744, 1745, 1746, 1747, 1748, 1749, 1750, 1751, 1752, 1753, 1754, 1755, 1756, 1845, 1846, 1847 |
| Otomai's Disciples | 1695, 1708 |
| Wild Estate | 1616, 1617, 1618, 1620, 1621, 1622, 1623, 1631, 1632, 1637, 1638, 1639, 1640, 1641, 1646, 1665, 1666, 1677, 1678, 1679, 1684, 1686, 1688 |

</details>
<!-- wakfu-quest-status:end -->

#### Dofus quest validation reports

[60 assisted client runs](https://github.com/MaelHan/JondoEmu/blob/b96b5c8362108033727815682dbff2793dd9d81d/docs/classic-quest-validation.md) complete the tracked classic quest list across Eliocalypse, the Atoll, the Nightmare and Events. The report lists payouts, test assistance and known differences from the official game. [PR #398](https://github.com/Keka-Bron/JondoEmu/pull/398) tracks integration. The ten Temporis quests are counted separately.

[Brakmar alignment](https://github.com/MaelHan/JondoEmu/blob/9956d95a09364773b1f728d083c2b0fea9de5234/docs/brakmar-alignment-quest-validation.md) covers 120 client completions including the alternate branches and all three orders. The report lists final payments and explains the test assistance used. See [#397](https://github.com/Keka-Bron/JondoEmu/pull/397) for integration status.

[Fleaster Island](https://github.com/Keka-Bron/JondoEmu/blob/1fb8d9dd2b00c75a6b7241c9e2f49b2d9a2bc4af/docs/qa/pwak-native-validation.md) includes the eleven client completions merged in [#319](https://github.com/Keka-Bron/JondoEmu/pull/319).

[Bonta alignment](https://github.com/MaelHan/JondoEmu/blob/4afc9f89862cfd24c329b2c6eba744299455c3a2/docs/bonta-alignment-quest-validation.md) covers missions 8–9 and 27–100, the fifteen order quests, final rewards and the limits of assisted client testing. See [#396](https://github.com/Keka-Bron/JondoEmu/pull/396) for integration status.

**Vulkania and Kwismas (20 December 2026).** The fork now counts 45 additional [Vulkania runs](https://github.com/MaelHan/JondoEmu/blob/eee558f4f87f50e504e6b1f81d56672403d70e84/docs/vulkania-quest-validation.md) and 69 additional [Kwismas runs](https://github.com/MaelHan/JondoEmu/blob/b9a33f9abb7372b0dd4d3c425c20a5326763f218/docs/kwismas-quest-validation.md). The reports describe the client checks, rewards and QA assistance. See [#389](https://github.com/Keka-Bron/JondoEmu/pull/389) and [#393](https://github.com/Keka-Bron/JondoEmu/pull/393) for integration status.

**Osavora (17 December 2026).** All 21 quests were played through payout. The total includes 15 new completions and six replays (2515, 2516 and 2520–2523). Each quest counts once. See [PR #385](https://github.com/Keka-Bron/JondoEmu/pull/385), the [client report](https://github.com/MaelHan/JondoEmu/blob/f61f8e776a1dc3ab030f7cbbfa448bf4bb546734/docs/osavora-quest-validation.md) and [reward checkpoints](https://github.com/MaelHan/JondoEmu/blob/f61f8e776a1dc3ab030f7cbbfa448bf4bb546734/docs/osavora-client-checkpoints.csv).

**17 December 2026.** The fork counts 65 more [World Quests](https://github.com/MaelHan/JondoEmu/blob/000010a2c333613c8225652b96b993b045a25bfc/docs/world-quests-native-validation.md) and 22 more [Ecaflipus quests](https://github.com/MaelHan/JondoEmu/blob/b90cbd7c20ffda6e651885e94032cdc807cf2ea0/docs/ecaflipus-quest-validation.md). The linked reports describe the native client runs and QA limitations. The changes are tracked in [#375](https://github.com/Keka-Bron/JondoEmu/pull/375) and [#382](https://github.com/Keka-Bron/JondoEmu/pull/382).

**Inferno (608), 13 December 2026.** The isolated native client used a prepared secret key, entered the Obsidiantre cave, received and shed the Lava Residue transformation, won the fight with seven QA support characters, looted the box and returned it to Mamie Rexpress. The handover took one box and 25 Ice Kamas and awarded 2,282,027 XP and one item 27975. Opening the dialogue again paid nothing. The replay used travel shortcuts between areas.

**Tous pour un (609), 13 December 2026.** The isolated native client used a prepared secret key and entered the Crevasse Perge cave. The transformed party placed on the arena’s marked cells and cast the eight waves before winning and looting the box. Mamie Rexpress took one box and 25 Ice Kamas and awarded 2,355,863 XP and one item 27977. Reopening the dialogue paid nothing. The replay used travel shortcuts and seven QA support characters.

**Voleur en tout genre (610), 13 December 2026.** The isolated native client used a prepared key and entered through the floor of the Petrified Forest. The gate remained shut with seven eligible players and opened when the eighth stepped on a numbered plate. The player collected the box from the skeleton and gave it and 25 Ice Kamas to Mamie Rexpress for 2,437,385 XP and one item 27976. The dialogue paid only once. The test used a prepared prerequisite, travel shortcuts and seven QA support characters.

**Le travail c’est la santé (611), 13 December 2026.** The isolated native client used a prepared key to enter the Crocs de verre cave. The grille stayed shut with seven level-200 artisans, and a quest holder opened it after an eighth took a numbered plate. The player collected the box from the chest and gave it and 25 Ice Kamas to Mamie Rexpress for 2,526,971 XP and one item 27978. Reopening the dialogue paid nothing. The replay used a prepared prerequisite, nine separately staged Ice Kamas, travel shortcuts and eight QA artisans.

**Dépôt de ravitaillement (596), 13 December 2026.** The native replay resumed from recorded quest progress. Two remaining frozen loggers were thawed through separate interactions. The Adelaide and Grand-Pa dialogue was then replayed for 4,874,771 XP and 71,960 kamas. QA transferred the prior checkpoint and its potion, and shortened travel between areas.

**Chaud du S.L.I.P. (678), 13 December 2026.** The native replay used the night refuge, the sulphur plants, the Royalmouth belt challenge and the tailor's delivery. The journal closed after the native final report. The reward was 4,874,771 XP, 71,960 kamas, 10 Ice Kamas and one item 14977. QA used a clock override for night-time steps and staged ordinary test gear.

**Un ami qui ne vous veut pas que du bien (597), 13 December 2026.** The native client found Francis, earned Wolvero quest loot, gave the required materials to Aimé and Asselo, and escorted Francis through the fourth Kolosso room into the final chamber. After Moira, Grobidet awarded 5,053,943 XP, 79,760 kamas, five Ice Kamas and one item 11925. QA prepared the remaining components and the dungeon key, and used travel shortcuts between regions.

**Maya la belle (598), 13 December 2026.** The isolated native client turned each of the seven valves, used the original copper handle, inspected the honey outside, and rescued Maya by winning the fight against three Gloursaya. The reward included five Ice Kamas, one item 11940 and Maya's scarf. The scarf is paid on victory by the scripted fight. The final encounter was replayed from its recorded QA checkpoint. QA shortened travel and temporarily removed two ambient groups that obscured the controller. The ambient groups remain in the published content.

**Les rescapés du Village Enseveli (1330), 13 December 2026.** Grobidet offered the quest on the isolated native client. Its journal credited the three completed village quests and Grobidet awarded 6,064,732 XP, 95,712 kamas and four Ice Kamas. QA carried forward a prior recorded completion of Les rescapés de Frigost.

**Mission Solution (1318), 13 December 2026.** The isolated native client tested the Bonta route, the oil purchase and actual Blérice loot, the S.L.O.P., the cart ambush, the scarecrow, the Djaulien escort and fight, and the ritual at Judas's marked position. The native final report paid 5,849,726 XP, 86,352 kamas, seven Ice Kamas and two each of items 11333 and 11943. QA prepared the remaining hearts and the Slip Iholo, shortened traversal and replayed the follower handover and fight from the affected checkpoints. The claw comes from the monster's original drop.

**Au-delà du mur (1323), 13 December 2026.** The isolated native client accepted the quest from Hazieff, used the laboratory apparatus, defeated Nileza, searched the warehouse, used the invitation and questioned all four guests. The Stalak and Krakal fight, the phoenix and the final report completed the journal. The server paid 5,249,999 XP, 87,960 kamas, six Ice Kamas and two Nileza Embroideries per the bundled catalog. QA restored the four previously validated Garde quest receipts on the test character and used map shortcuts, including to reach the final Nileza room.

**Crise d'ex-Emma (1324) and Les derniers rescapés (1325), 13 December 2026.** The isolated native client delivered and analyzed Mina's biscuits, interviewed Idrissa and the Garde, collected Missiz Frizz's notes in the tower, defeated Emma and obtained her original notebook drop. The Baron consumed all three pieces of evidence and paid 5,249,999 XP, 87,960 kamas, six Ice Kamas and a Strigide Beak. The full Garde journal then closed with Mina for 6,299,999 XP, 105,552 kamas and three Ice Kamas. QA shortened travel and resumed from the already played quests in the chain.

**Tous pour un (609), 13 December 2026.** The isolated native client used a prepared secret key and entered the Crevasse Perge cave. The transformed party placed on the arena’s marked cells and cast the eight waves before winning and looting the box. Mamie Rexpress took one box and 25 Ice Kamas and awarded 2,355,863 XP and one item 27977. Reopening the dialogue paid nothing. The replay used travel shortcuts and seven QA support characters.

**Chaud et froid (1326), 13 December 2026.** The isolated native client accepted the assignment from Cantile, found and repaired the damaged diving suit, wore the replacement to cross the Géofourneaux door, defeated the cemetery spirit, picked all six shoots and exchanged them for wax. Mina combined both components, Hazieff took the resulting earplugs, the loom produced the Veil of Sadness, and Cantile's letter opened from the inventory. The client defeated Nileza, Sylargh, Klime and Missiz Frizz and turned in all three original artisan drops. QA supplied the remaining repeat-farming components and weaving ingredients on the test character and used map shortcuts to the boss chambers.
The final native handover paid 6,299,999 XP, 105,552 kamas, ten Ice Kamas and two of each of the four artisan materials in the bundled quest rewards.

**Le givre des révélations (1327), 13 December 2026.** The private native client read both temperature gauges, equipped the vibrating pick and mined the Taroudium, exchanged it for the enriched block, and received the winter-glass vial. The three Nordes accepted their offerings. The client defeated Count Harebourg through the telefrag mechanic, used the watch, drew the fluid from the Clepsydre and finished the discussion with Djaul and Jiva on the Bonta route. The journal closed with 6,299,999 XP, 105,552 kamas, ten Ice Kamas and one Count Harebourg scapula. QA shortened map travel and restored two prerequisites from earlier quests on the isolated character.

**Mille et un jours, un destin (1328), 13 December 2026.** The private native client delivered the Clepsydre fluid, watched Nileza's experiment, recovered the potion and handed it to Cantile. Fine Razil accepted the Bonta report and the chosen Bienfaiteur de Frigost title was persisted in the wardrobe. The native final choice paid 1,574,999 XP, 26,388 kamas and three Ice Kamas. The final choice was replayed on the isolated character to verify the title grant. QA shortened map travel.

Native run through both plate rooms with private QA characters, Grolloum, Frimar drops and three Anomalies. Nine repeat-farmed golden cogs supplied to the QA character. Verified final experience, kamas, five Ice Kamas and ten Cycloid Eyes.

Native Bonta route with Jiva. Verified 787,499 XP and 13,194 kamas, then claimed achievement 922 through the game rewards panel and confirmed the Ice Dofus in inventory.

Played the throne-room book, Plénie, Cantile and the banker, then handed the chest to the treasurer and the four prepared food stacks to Umo. Used the native Ystrion and Shea dialogues, crate and tool props, and delivered Ystrion to Deor. Looted all 20 Brikoléreux pieces in real Remparts à vent fights and won the brewery entrance ambush before collecting the quest rewards. Used a separate boosted QA character and travel shortcuts.

Resumed the recorded native inquiry and first four brewery victories after restoring the isolated test checkpoint. Won the Dazak fight with genuine displacement and resistance changes on the boosted QA character, returned the repaired hammer, played La bible des rancunes, and collected the native rewards from Plénie.

**Pandala Island (12 December 2026) reached 55/55 (100%).** Quest 2157 (Présence d’esprits) was completed in the isolated native client. Fourteen previously missing encounters now use original offerings, landmarks, and solo and companion fights, with clues available when opening Dikoyokai. All 22 prerequisites were completed in play on the same character. QA used travel shortcuts, ordinary offering materials supplied for the test, boosted combat equipment and a companion. Surivitna awarded 4,311,803 XP, 44,760 kamas and one item 23307. A second report paid nothing.

**Pandala Island (12 December 2026): 54/55 (98%).** Quest 2203 was completed in the isolated native client. The seven roaming haiku sources and their collection with Kigob were exercised in a dedicated replay. QA shortened the cooldown, scheduled the next marker, and guaranteed five of the drops. Production uses a two-hour cooldown and random drops. The full native handover test used prepared tradable poems for its eight collections. The quest paid 5,249,999 XP, 87,960 kamas, and items 23942 and 24043.

Surivitna's report for Présence d’esprits (2157) rejected an incomplete journal. With the prerequisites prepared on a separate checkpoint, it paid 4,311,803 XP, 44,760 kamas, and item 23307 once. The encounters still to be played keep quest 2157 open.

**Pandala Island (12 December 2026): 53/55 (96%).** Quest 2406 (Quand l’éveil n’est qu’un songe) closed after its three quest requirements and the return to Draconiros. It paid 1,312,499 XP, 21,990 kamas and five items 23902.

**Pandala Island (12 December 2026): 52/55 (95%).** Quest 2160 (Une bien étrange prophétie) passed the parade fight, the cave with Barnabé, the second fight and the return to Surivitna. It paid 2,624,999 XP, 43,980 kamas and five items 23825. The native run used prepared supplies, fast travel and boosted characteristics.

**Pandala Island (12 December 2026): 51/55 (93%).** Quest 2408 (Par ce serment s’écrit le monde) reached the final dragon dialogue and paid 5,249,999 XP, 87,960 kamas, one item 24999 and five items 23824. The run resumed previously played oath checkpoints. The Fire Spirit uses a temporary visible appearance while its original model is unavailable in this client.

The three completions and all item grants persisted across a restart. The Pandala count was reconciled against the 55 native quest IDs. The upstream table reported 30 at the starting point, with 29 individual Pandala IDs in its ledger. Présence d’esprits (2157) still requires complete native coverage.

**Pandala Island (12 December 2026): 51/55 (93%).** Quest 2407 (Le Dernier Rempart) was completed in the isolated native client. The rescue of Supahi, Go game, parchment collection and assembly, Shumu's memories, Migi Ude fight, six votes and final hearing were checked. The three fragments dropped in native fights. The isolated test used travel shortcuts, boosted combat equipment, and a loot multiplier. The final dialogue also granted five Flexible Crystals (23903). The quest paid 2,624,999 XP and 43,980 kamas.

**Pandala Island (12 December 2026): 50/55 (91%).** Quest 2202 (En ce jardin qui nous unit) was completed in the isolated native client. The native client verified the temple and ritual, both Dofus in the garden, the apparition's solo encounter, and the final dialogue. The reflection summoned twenty breaths. An earlier defeat granted no quest credit and a real victory required a uniform color. The isolated retest resumed the previously played ritual checkpoint, used fast travel and filtered background idle turn passes. The quest paid 2,624,999 XP and 43,980 kamas. The Dofus Tacheté was claimed from achievement 3082.

**Pandala Island (12 December 2026): 49/55 (89%).** Quest 2162 (Si loin, si proches) was completed in the isolated native client. Restored and checked the idol recipe, three Oniyami groups, spring, shrine guardian, library, Grobe quest dialogues, lunar travel, final encounters and Mona's reunion. The test used one previously validated prerequisite fixture, prepared ordinary crafting materials and an isolated combat character. On the mushroom map the fixture kept a single original monster group, and the isolated client filtered immediate idle turn passes. The fight and victory still ran through the native client. The quest paid 4,711,727 XP, 64,560 kamas, 5 Madura Eyes (7403) and 5 Kapokaza (7408).

**Pandala Island (12 December 2026): 48/55 (87%).** Quest 2205 (Des aliments extraordinaires pour un chacha extraordinaire) was completed in the isolated native client. The four dishes were obtained and handed over through real craft, crypt and wild fights, and the last Bakénéko encounter was won with Nemaki as an ally. Niki gave the Mam Coon sauce. The test used boosted stats, travel shortcuts, ordinary prepared ingredients, and a drop bonus on isolated one-monster groups. The fried mosquito was restored once after the first handover exposed a double debit. The quest paid 2,624,999 XP and 43,980 kamas.

**Pandala Island (12 December 2026): 47/55 (85%).** Quest 2172 (Sombre mystère) was played through the witness investigation, three quest encounters, the O-fuda, the exorcism and final reports in the isolated native client. The quest rewarded 4,711,727 XP, 64,560 kamas, five Kaokurimono and five Lanternes usées. The test used travel shortcuts, boosted combat statistics, and ordinary prepared ritual supplies. The spiritual essence came from a real fight.

**Pandala Island (12 December 2026): 46/55 (84%).** Quest 2204 (De l’encre spectaculaire) was completed in an isolated native client. The player obtained all five silhouettes, handed them over together and received 2,624,999 XP, 43,980 kamas and La légende du sage et de la sousouris. The test used travel shortcuts, boosted combat statistics, and ordinary prepared fish and crafting materials. The indelible ink and the Chtigre silhouette came from native combat. The trap was tested before and after its wait.

**Pandala Island (11 December 2026): 45/55 (82%).** Quest 2200 (Hand in Hand) was completed. The native client verified the repaired brewing machine, brewed beer, and carried the restored quest through Pandawa's conversation with Keltra, the pilgrim prerequisite and the final reply. The rewards were 5,249,999 XP and 87,960 kamas. Routine materials were prepared on the isolated test character. The native run used boosted characteristics and travel shortcuts.

**Pandala Island (11 December 2026): 44/55 (80%).** Quest 2201 (Two Breaths) was completed. The two dungeon branches were played in the native client, including both bosses and their three thresholds. The white-well offering, the five summit offerings, the council, the dream and the palace ambush with Wulan were completed. The final conversation with the Grandapan triggered the quest payout. The rewards were 5,249,999 XP and 87,960 kamas. Routine materials were prepared on the isolated test character. The native run used boosted characteristics and travel shortcuts.

**Pandala Island (11 December 2026): 43/55 (78%).** Quest 2191 (Godanwa: Transcendance) was completed in the native client. The three characters were recovered and placed on the dojo's scroll. The pearl called Pandhidharma for the last duel. The final rewards were 2,624,999 XP and 43,980 kamas. The completed Yondanwa timestamp was aged on the isolated test character. The native run used boosted characteristics and travel shortcuts. The duplicate scripted grant of the character for Four was removed because it already drops from the fight.

**Pandala Island (11 December 2026): 42/55 (76%).** Quest 2190 (Yondanwa: Maîtrise absolue) was completed in the native client. The Pandawushu master reached 1 HP and summoned the three avatars. Both solo duels and the final report passed. The rewards were 2,526,971 XP, 39,880 kamas, the title and a grade pass. The 24-hour condition was checked in automated tests. The completed Sandanwa timestamp was aged on the isolated test character. The native run used boosted characteristics and travel shortcuts.

**Pandala Island (11 December 2026): 41/55 (75%).** Quest 2189 (Sandanwa: Pluralité martiale) was completed in the native client. The player crafted and deposited the offering, defeated Byakou unarmed, passed Eiji's trials, delivered the milk, returned the pebble in time, broke the rock with the training cloak, observed both Cygrues and defeated Tai-Lee. The rewards were 2,437,385 XP, 35,980 kamas, the master's carapace and a dated grade pass. Routine craft materials and two Bworker nails were prepared on the QA character. The test used boosted characteristics and travel shortcuts.

**Pandala Island (11 December 2026): 40/55 (73%).** Quest 2158 (L'épopée du moine pèlerin) was accepted and completed in the native client. The player freed Shun Gokong, rescued Porcos, used five pieces of charcoal paper, protected Zangzang until his tenth turn, crossed into Pandalousie and handed the manuscript to Daimya Hikomi. The quest paid 5,249,999 XP, 87,960 kamas and ten beers. The test used ordinary prepared charcoal paper, boosted characteristics and QA travel shortcuts. The manuscript earned during the dream was restored once after a failed handover to replay the corrected reward path.

**Pandala Island (11 December 2026): 39/55 (71%).** Quest 2199 (Pour que son cœur batte comme des ailes) was completed in the native client. The player examined the broken crate, looted Fougo's delivery, returned the paper, won two further quest fights, folded and released the cranes, and spoke with the freed crane. The quest paid 2,624,999 XP, 43,980 kamas and five Pandako cranes. The dedicated test used a prepared prerequisite, travel shortcuts and boosted combat statistics. The final crane was verified on reentering the map from the saved transformation checkpoint.

**Pandala Island (11 December 2026): 38/55 (69%).** Quest 2188 (Nidanwa: Harmonie intérieure) was completed in the native client, including the tailored kimono, ceremony, headband worn in the duel, natural Kozaru Incense drop, the shaman's handover, and the two manifestations. It paid 2,355,863 XP, 32,280 kamas and a dated Passage de grade. The dedicated test character used prepared tradeable resources, boosted characteristics and travel shortcuts.

**Pandala Island (11 December 2026): 37/55 (67%).** Quest 2187 (Shodanwa: Perfection martiale) was completed in the native client. The player defeated the twenty Grobe monsters, meditated at the altar, lost the scripted first duel, handed all eight types of component to Nasumara, won the three-wave defense and the two remaining duels, and returned Kitetsu. The quest paid 4,564,055 XP and 57,560 kamas; the character retained Musamune. The isolated test used travel shortcuts, boosted characteristics, prepared crafting materials and fixed monster groups.

**Pandala Island (11 December 2026): 36/55 (65%).** Quest 2165 (Où est mon samouraï ?) was completed in the native client. The player escorted Zhou’tan, won both fights, gathered three distinct tavern clues and returned the Harusame to Nasumara. The quest paid 2,282,027 XP, 28,780 kamas, five Tsukinochi crescents and five Tambourai breastplates. The isolated test used fast travel, boosted characteristics and prepared prerequisites.

**Pandala Island (11 December 2026): 35/55 (64%).** Quest 2169 (L’effet dragon) was played in the native client from Daoh’s dialogue to final rewards. The correct spirit on each of eight maps credited eight defeats, while another species gave zero credit. The isolated test used boosted stats, fast travel, and fixed fight groups; the quest paid 5,249,999 XP, 87,960 kamas and three petals from each realm.

**Pandala Island (11 December 2026): 34/55 (62%).** Quest 2186 (Ikwa: Voie du guerrier ivre) was completed in the native client. The player collected the offering from Hintikou, visited the five sanctuaries, won the four fights and received 4,430,999 XP, 50,960 kamas and the Ikwa headband. The test used fast travel, a prepared quest katana and boosted combat statistics.

**Pandala Island (11 December 2026): 33/55 (60%).** Quest 2185 (Nikwa: Voie des cinq griffes) was accepted in the dojo and completed in the native client. The five meditation interactions used Pandaburg, five essences dropped in native fights, and the player defeated the five disciples before receiving 2,155,901 XP, 22,380 kamas and the Nikwa headband. The test used fast travel, prepared supplies, boosted combat statistics and the isolated server's loot bonus. The rank change follows the emulator's existing prerequisite handling.

**Pandala Island (11 December 2026): 32/55 (58%).** Quest 2171 (Cent kamas pour un Kwapa) was accepted from the Akwadala notice in an isolated native client. Real combat victories credited all four sets of 25 monsters. The final reward was 3,971,945 XP and 20,000 kamas. The level 200 test character had boosted combat statistics, a prepared prerequisite, and test fast travel. The four counters were earned in combat.

**Pandala Island (11 December 2026): 31/55 (56%).** Quest 2184 (Sankwa: Voie du bouclier) completed in a separate native test client. All 11 objectives, both duel victories and the final award of 19,480 kamas, 1,985,972 XP and item 23111 were verified. The test used a level 200 character with seeded prerequisites, fast travel, standard materials provided for the handover, and an isolated loot bonus. One newly credited quest. Global coverage **893/1976 (45.2%)**.
<!-- quest-status:end -->

<!-- almanax-native-evidence-20261213 -->
**Almanax native validation (13 December 2026): 390/390 (100%), +386 distinct quests.** Restoration and validation submitted in [PR #354 — Almanax full restored and tested](https://github.com/Keka-Bron/JondoEmu/pull/354). [Native walkthrough and reward report](https://github.com/MaelHan/JondoEmu/blob/101f8fbe48995c46c510c60fc8a22ed6b9fec8a2/docs/validation/almanax/2026-12-13/almanax-native-report.md) · [Per-quest evidence manifest](https://github.com/MaelHan/JondoEmu/blob/101f8fbe48995c46c510c60fc8a22ed6b9fec8a2/docs/validation/almanax/2026-12-13/almanax-native-manifest.json). The evidence describes the isolated QA preparation and reconstruction limits.

The overall counter also reconciles an existing arithmetic gap: the existing area rows already summed to 1079 validations, while the overall counter displayed 1008. The new total is 1079 + 386 = **1465/1976 (74.1%)**; the 71-quest reconciliation is separate from the 386 new Almanax validations. Other area rows are unchanged.
<!-- almanax-native-evidence-20261213:end -->

**Valonia native validation (11 December 2026) — 16/16.** Une dernière volonté and L’heure des adieux were completed in the native client with their one-time rewards. The fork’s main branch contains 14 quest implementations. The two remaining implementations are included in [PR #316](https://github.com/Keka-Bron/JondoEmu/pull/316). See the [2480 native validation](docs/valonia-2480-native-validation.md) and [2481 native validation](docs/valonia-2481-native-validation.md).

**Earlier Valonia milestone (11 December 2026).** Quest 2479, Par l’héritage qui vous lie, completed all 33 objectives in the native client. The final payout was 2,624,999 XP, 43,980 kamas and three each of items 25182 and 22203. Returning to Nascherite yielded no duplicate payout. See the [2479 native validation](docs/valonia-2479-native-validation.md), [2478 native validation](docs/valonia-2478-native-validation.md), [2482 validation](docs/valonia-2482-native-validation.md) and [earlier Valonia results](docs/valonia-quest-validation.md).

**Ohwymi native validation (10 December 2026): 36/36 (100%).** Project coverage **892/1976 (45.1%)**. Quest2084 is newly validated through its unchanged native prerequisites, the actual duel and a measured one-item reward with zero repeated payout.

[Native validation report and detailed history](docs/ohwymi-quest-validation.md).

**Nimaltopia complete (9 December 2026): 7/7 (100%).** Quest 1846 (Frais de porc inclus) reached all 23 native objectives, including the witness investigation, actual victory, provisions exchange, disguise drop and equipment, camp infiltration and final rewards (2,526,971 XP, 39,880 kamas, item 18732 x5). Global coverage **867/1976 (43.9%)**. [Native validation report and caveats](docs/nimaltopia-quest-validation.md).

**Nimaltopia (9 December 2026): 6/7 (86%).** Quest 1850 (Shyriiwook) reached all 23 native objectives, actual material exchanges, hidden passage, final hunter victory and final rewards (2,526,971 XP, 39,880 kamas, item 18731 x5). Global coverage **866/1976 (43.8%)**. [Native validation report and caveats](docs/nimaltopia-quest-validation.md).

**Nimaltopia (9 December 2026): 5/7 (71%).** Quest 1854 (La valse des manuels) reached all 15 native objectives, five actual dungeon victories and final rewards (5,053,943 XP, 79,760 kamas, item 18729 x3). Global coverage **865/1976 (43.8%)**. [Native validation report and chase caveats](docs/nimaltopia-quest-validation.md).

**Nimaltopia (9 December 2026): 4/7 (57%).** Quest 1849 (Il a fui, il a tout compris) reached all 11 native objectives and its actual final reward (1,263,485 XP, 19,940 kamas, item 18735 x1); the wrong-adventurer fight did not bypass the clue. Global coverage **864/1976 (43.7%)**. [Native validation report and remaining variant/lifecycle retest caveats](docs/nimaltopia-quest-validation.md).

**Nimaltopia (9 December 2026): 3/7 (43%).** Quest 1848 (Nos amies les betes) completed all 22 native objectives, five scripted/ordinary combat stages, capture material exchanges, actual contract drop and laboratory entrance, and final rewards (2,526,971 XP, 39,880 kamas, item 18733 x5). Global coverage **863/1976 (43.7%)**. [Native validation report](docs/nimaltopia-quest-validation.md).

**Nimaltopia (9 December 2026): 2/7 (29%).** Quest 1847 (A armes egales) completed all 16 native objectives, three actual recipes, phase-specific dialogues, trap placement, escort, rifle collection and final rewards (2,526,971 XP, 39,880 kamas, item 18730 x5). Global coverage **862/1976 (43.6%)**. [Native validation report](docs/nimaltopia-quest-validation.md).

**Archipelago of Scales (9 December 2026): 6/6 (100%).** Quest 2088 (Le tort tue) completed all four 20-monster hunts, the camp-clear prerequisite, the final goblin dialogue and actual rewards (4,199,999 XP, 70,368 kamas and item 21209 x5). Global coverage **861/1976 (43.6%)**. [Native validation report](docs/crocuzko-quest-validation.md).

**Archipelago of Scales (9 December 2026): 5/6 (83%).** Quest 2087 (Le sens du sacrifice) completed all 18 native objectives: the sanctuary, captured albino frog, five algae, 8,000-energy ritual, goddess dialogue, paid Zaap escort and final rewards (5,249,999 XP, 87,960 kamas and item 21208 x3). Global coverage **860/1976 (43.5%)**. [Native validation report](docs/crocuzko-quest-validation.md).

**Archipelago of Scales (9 December 2026): 4/6 (67%).** Quest 2086 (Plongee dans un bain de sang) completed all 14 native objectives, including inspection, quest-item reading, the escort passage, priest and wave victories, and final rewards of 2,624,999 XP, 43,980 kamas and item 21210 x5. The overlapping skeleton passage was corrected and independently replayed without an unintended map transition. Global coverage **859/1976 (43.5%)**. [Native validation report](docs/crocuzko-quest-validation.md).

**Archipelago of Scales (9 December 2026): 3/6 (50%).** Quest 2090 (Oeufs dans l eau) completed 7/7 objectives in the native client: real repellent preparation, five clutches, final dialogue and persisted reward of 1,312,499 XP, 21,990 kamas and item 21211 x5. Wrong-side input is safely rejected; exact official penalty remains unverified. Global coverage **858/1976 (43.4%)**. [Native validation report](docs/crocuzko-quest-validation.md).

**Archipelago of Scales (9 December 2026): 2/6 (33%).** Quest 2085 (Perdu dans le temps) completed all 19 objectives in the native client, including two victories, the book and quiz, and travel through the anomaly to Crocuzko. Final rewards: 2,624,999 XP, 43,980 kamas, item 21206 x2. One new credit; global coverage **857/1976 (43.4%)**. [Native validation report](docs/crocuzko-quest-validation.md).


**Enutrosor complete (9 December 2026): 33/33 (100%).** Six previously uncredited quests (1500, 1492–1496) completed in the native client, including the full Phossile and King Nidas encounters, royal mine investigation and private audiences. Verified final rewards total 18,868,494 XP and 292,850 kamas. Global coverage **856/1976 (43.3%)**. [Native validation report](docs/enutrosor-quest-validation.md).

**Kingdom of Amakna (8 December 2026): 37/38 (97%).** Quest 2487 (Cultures et turpitudes) completed in the native client: 24 objectives, three scripted victories, 120 collected and delivered ingredients, and final rewards of 87,960 kamas and 5,249,999 XP. One newly credited quest; global coverage **848/1976 (42.9%)**. Quest 2488 remains incomplete. [Validation report](docs/amakna-quest-validation.md).

**Kingdom of Amakna complete (9 December 2026): 38/38 (100%).** Native quest 2488 (Qui nous protege du Protecteur ?) completed all 24 objectives, including Silvosse restored to 200,000/200,000 life and a real victory. Final rewards: 87,960 kamas and 5,249,999 XP. Linked World Quest 2489 (Flovoraison) completed all 8 objectives, with 105,552 kamas and 6,299,999 XP. Two newly credited IDs: 2488 in Amakna and 2489 in World Quests (80/145). Quest 2446 was already counted. Global coverage **850/1976 (43.0%)**. [Native validation report](docs/amakna-quest-validation.md).

**Release integration (8 December 2026):** The v1.0.61 baseline credits 843/1976 quests. The four additional, previously native-validated local quest IDs are 494 and 1481 (Cania) and 1582 and 1601 (Xelorium). Sufokia and the Brotherhood Towers overlap with the release and are not counted twice. The combined figure of 847/1976 is a union of existing native-validation evidence, not a claim that the new build has replayed every quest.


**Cania completed (8 December 2026): 26/26 (100%).** Quest 1481 (Boulétisation) completed with a native victory against Belxénobuth on round 6, Gralahad alive, all 13 objectives and final rewards verified. Global coverage **745/1976 (37.7%)**. [Validation report](docs/cania-quest-validation.md).

**Cania (8 December 2026): 25/26 (96%).** Six prerequisites of quest 1481 replayed from acceptance to native rewards (93 objectives). Quest 1480 was missing from the public content lock and is now credited once. Repositioned Ripley Scott to free the candle and doll interactions; fixed Gralahad to the ritual monster grade, confirmed initial invulnerability and native casts of his ritual axe. Quest 1481 is still in progress (10/13); no completion credit. Global coverage **744/1976 (37.7%)**. [Validation report](docs/cania-quest-validation.md).

**Cania native validation (8 December 2026): 24/26 (92%).** Manitou quests 2484 and 494 replayed through real victories, item consumption and rewards. Fixed Bob the Enutrof selecting a finished predecessor over active quest 494. One new credit (494); 2484 was already recorded. Global coverage **743/1976 (37.6%)**. [Validation report](docs/cania-quest-validation.md).

**Sufokia native validation (8 December 2026): 57/57 (100%).** Profession quests 948 completed through actual collection and reward; total 742/1976. [Validation report](docs/sufokia-quest-validation.md).

**Sufokia native validation (8 December 2026): 56/57 (98%).** Profession quests 947 completed through actual collection and reward; total 741/1976. [Validation report](docs/sufokia-quest-validation.md).

**Sufokia native validation (8 December 2026): 55/57 (96%).** Profession quests 946 completed through actual collection and reward; total 740/1976. [Validation report](docs/sufokia-quest-validation.md).

**Sufokia native validation (8 December 2026): 54/57 (95%).** Profession quests 945 completed through actual collection and reward; total 739/1976. [Validation report](docs/sufokia-quest-validation.md).

**Sufokia native validation (8 December 2026): 53/57 (93%).** Profession quests 944 completed through actual collection and reward; total 738/1976. [Validation report](docs/sufokia-quest-validation.md).

**Sufokia native validation (8 December 2026): 52/57 (91%).** Profession quests 943 completed through actual collection and reward; total 737/1976. [Validation report](docs/sufokia-quest-validation.md).

**Xelorium native validation checkpoint (8 December 2026):** quests 1591, 1592, 1595 and 1596 replayed through rewards. Quest 1601 completed all 21 objectives including its solo scripted fight and rewards in segmented native QA; the Vortex dungeon victory is still unverified because the exit was reached with a QA travel shortcut. Quest 1582 remains pending. Fully validated coverage stays **26/28 (93%)**. [Native validation report](docs/xelorium-quest-validation.md).

**Xelorium follow-up (8 December 2026):** quests 1588 (14/14 objectives) and 1593 (8/8 objectives) replayed through their final rewards in the native client. The soap workshop and Temple of Time device were restored, and Fraktale was defeated through all five waves with normal entry and exit. Both quests were already included in the historical ledger; coverage remains **26/28 (93%)** and **734/1976 (37.1%)** overall. The two outstanding validations still require Vortex and the 1582 prerequisite chain.

**Xelorium quest 1579 replay (8 December 2026):** Juste une illusion, all four objectives and final rewards verified. Doctor Lebb now appears for both 1579 and 1580; five distinct root interactions and their consumption were verified. The 16 focused regressions passed. The primary content was backed up and reloaded. This prerequisite was already credited, so Xelorium stays **26/28 (93%)** and overall coverage **734/1976 (37.1%)**.

**Xelorium prerequisite chain completed (8 December 2026):** quests 1579, 1580 and 1581 fully replayed in the native client (23/23 objectives), including the required scripted victories and all final rewards. The three IDs were already credited; Xelorium remains **26/28 (93%)**, global coverage **734/1976 (37.1%)**. Vortex victory and final quest 1582 remain outstanding.

**Xelorium final-chain checkpoint (8 December 2026):** quest 1582 accepted and first three of eight objectives verified. Entered the Eye of Vortex through Tessie Oude using one ordinary key. Vortex victory and final rewards remain unverified; coverage stays **26/28 (93%)** and **734/1976 (37.1%)** overall.

**Xelorium quest 1582 completed (8 December 2026): 27/28 (96%).** La verite est au fond du puits, all eight objectives and final rewards verified. The native Vortex fight #1023 was won on round 30 after five waves, followed by the actual exit, well passage and god Xelor dialogue. Global coverage increases to **735/1976 (37.2%)**. Quest 1601 has prior segmented objective/reward evidence and the shared Vortex victory now verified, but a continuous quest replay remains outstanding.

**Xelorium complete (8 December 2026): 28/28 (100%).** Quest 1601 (Les sables du temps) replayed from acceptance through all 21 objectives, including a new Vortex victory in fight #1024 on round 47, the actual dungeon exit and the Elvis solo fight, then the final reward. Both formerly missing quests 1582 and 1601 now have continuous native completion evidence. Total validated coverage: **736/1976 (37.2%)**.

**Xelorium continuation (8 December 2026):** four additional historically credited prerequisites (1583, 1584, 1585, 1586; 25 objectives) were completed in the native client, including the five XLII waves and final rewards. Quest 1579 is active at 1/4; its laboratory NPC is missing. Coverage remains **26/28 (93%)** and **734/1976 (37.1%)**. [Validation details](docs/xelorium-quest-validation.md).

<!-- fork-quest-qa:start -->
**Fork validation update (7 December 2026): Sidimote 24/24 (100%)**.
All 24 distinct Sidimote quest IDs are independently completed in our **real native game client**, with persisted quest journals and verified rewards. IDs: **1858, 1859, 1860, 1861, 1862, 1863, 1864, 1865, 1866, 1870, 1871, 1872, 1873, 1874, 1875, 1876, 1877, 1878, 1879, 1880, 1881, 1882, 1883, 1884**.
See [the native-client report](docs/sidimote-quest-validation.md) for per-quest evidence, fixes and test limitations.

The earlier additive estimate of 23/24 (731/1976 overall) did not identify all five upstream baseline quest IDs. The individual verification now resolves the overlap: Sidimote contributes exactly 24, and the global total increases by one to 732/1976. Other area counts are unchanged. This describes our fork's tested completion coverage, not exact official parity or upstream maintainer acceptance. Tests used a boosted isolated QA character, ordinary material supplies and map travel shortcuts where appropriate; quest objectives and rewards were earned through the native game.

<!-- fork-quest-qa:end -->

<!-- evil-forest-qa:start -->
**Evil Forest native-client QA (7 December 2026): 3/4 whole quests completed and reward-verified; 28/39 individual objectives.** The fork's own isolated QA character finished quests 2450, 2452 and 2453 from ordinary interactions and actual combat in the native client. Quest 2451 remains blocked by its official quest-chain prerequisite 2446 and earlier required quests (no quest flags injected).

| Forest quest | Native objectives | Native conclusion and reward |
|---|---:|---|
| 2450 | 6/6 | Completed: +1,190 kamas and +63,566 XP; quest item use verified |
| 2451 | 0/11 | Not accepted: prerequisite chain incomplete |
| 2452 | 11/11 | Completed: +2,215,499 XP, +25,480 kamas, 5 quest items (26317); five real Malter battles, including the three-wave fight |
| 2453 | 11/11 | Completed: +2,215,499 XP, +25,480 kamas, 5 quest items (26318); two real ritual battles, a live glyph/Putrefaction failure and subsequent win, herd follower delivered |
| **Native total** | **28/39** | **3/4 quests fully validated**, previously 1/4 and 19/39 |

See [the detailed native quest validation report](docs/evil-forest-quest-validation.md). This advances independent in-game verification by **two whole quests and nine objectives**, not by presumed upstream coverage. The inherited area estimate already reads 3/4 (75%) and all-quests 732/1976 (37.0%); retain these aggregate numbers rather than counting possibly overlapping completed quest IDs twice.

**Prerequisites and remaining work:** six prerequisite quests 231, 232, 1958, 1959, 2009 and 1969 completed with verified rewards; 439 accepted; quest 1960 was completed 18/18, with +60,031 XP and +1,326 kamas; quest 1962 also completed 5/5, with +43,077 XP and +888 kamas; quest 2192 accepted next. Quest 2451 requires objective 18502 in 2446, following 2442-2445 and their prerequisites. Fallanster's missing appearance was fixed in commit a95b1ec and its revised NPC content reloaded on the primary at approximately 14:01 with a rollback backup; the Council NPC and its actual dialogue have since been verified on the native client at 14:26 and 14:35. The opt-in background-QA combat clock (98f1dc7) passed 7,889 tests but its staged executable has **not** been deployed to the primary. Native background input was guarded against foreground activation throughout.


**Quest 1960 + 1962 native follow-up (7 Dec 2026, 14:26–14:36):** Quest 1960, Ça sent le gaz, now **18/18** completed (+60,031 XP, +1,326 kamas). Quest 1962 now **5/5** completed (+43,077 XP, +888 kamas). Real fights, NPC dialogue and quest items and final rewards were verified on the same isolated native test client. Quest 2192 has been accepted next. These are **two additional prerequisite completions**, not two additional Forest quests. Forest stays 3/4 (28/39 objectives), and the inherited global 732/1976 is retained to avoid double-counting unknown historical coverage.


**Further native prerequisite completions (7 December 2026, through 15:24):** Seven further prerequisites completed in the native client, with actual final XP and kama deltas checked: 827, 2192, 2193, 2194, 2195, 1462 and 1781 (**47/47 objectives**). The 2442–2446 chain is now unlocked; 2442 is accepted and at 2/13. The remaining Forest quest 2451 still requires objective 18502 of 2446. Forest remains 3/4 (28/39), and the inherited overall 732/1976 count is retained pending legacy overlap resolution. See the detailed report for exact rewards and test caveats.


**Akademia entry fix and remaining combat blocker (7 December 2026):** Gobmelia now offers the individual key reply (67773); 26/26 targeted dungeon tests pass. The correction is deployed as a live content reload and published on fork main (0f7327a). Native key consumption and entry into room 1 were verified at 15:33:33. Quest 2442 remains 2/13: the background client repeatedly auto-passes combat turns, so no room victory or quest completion is claimed. The staged opt-in QA clock is not yet deployed, and the primary server was not restarted while another connection was present. Counts remain unchanged.


**Akademia cleared in the native client (7 December 2026):** The previously tested QA-only combat-clock build (98f1dc7, 7,889 passing tests at build time) is now deployed on the primary, following a graceful restart with only the dedicated QA game client connected. The unrelated connection was identified as local BlueStacks ADB. All five rooms of dungeon 138 were won in the native client, including Director Grunob (6903). The director handed over notebook 26669, its native use completed objective 18463, and arrival completed 18464. Quest 2442 is now **6/13 objectives** (18459-18464), not completed. Jykel remains inaccessible at the next dialogue on map 121899010; the normal supporting quests 1423 and 718 are not yet completed. Forest coverage remains 3/4 quests, 28/39 objectives; overall inherited coverage 732/1976. No quest completion or final rewards claimed for 2442. The combat timer mitigates automatic AFK passes, but the background client can still emit IsAfk=true when ending a turn and require a full timer expiry.


**Prerequisite checkpoint (2026-12-07, 16:17 local):** Native quest 1423 (Proteger et sevir) completed, 4/4 objectives, including three victories and Captain Amakna turn-in; observed final reward +2,099,999 XP, +0 kamas. Quest 718 (Attention a la Bete !) is at 7/21 objectives: first step completed, hunter trap delivered, six baits obtained and first bait placed. Second bait (objective 4675, map 193331715, cell 155, element 516093) remains unvalidated; the delivered native map declares the interactive and its correct cell, but attempted client clicks produce no interaction. Quest 2442 remains 6/13; no new Forest completion is claimed. Next: resolve second bait interaction, finish 718, then retest Jykel access.



**Two additional verified prerequisite completions (7 December 2026):** Quest 718 (Attention a la Bete !) now **21/21**, completed at 16:34 with +34,397 XP and 0 kamas, including all six native bait placements and the creature fight. Quest 2442 (La raison du plus fort) now **13/13**, completed at 17:55 with +305,121 XP and +5,712 kamas; all five Akademia rooms, the notebook and potion, the Cybwork fight and the Hakam nest fight, final Jykel dialogue and persisted reward were checked in the native client. The earlier checkpoints are superseded. These are **two fully verified prerequisites (34 objectives)**; Forest remains 3/4 (28/39 objectives) until 2451 itself is completed. Overall inherited coverage remains 732/1976 to avoid duplicate historical IDs. Next: 2443, 2444, 2445 and the required 2446 objective.



**Quest 2443 completed in the native client (7 December 2026, 18:00):** After the Flood (Apres lui, le deluge), **5/5 objectives** and +489,037 XP / +8,352 kamas verified. Individual key consumed, five Grotto Hesque rooms won in order including Corailleur Magistral, coral amber collected in the post-boss exit, Ocre ring equipped through inventory, amber purified and consumed, genuine NPC exit and final Hel Munster dialogue verified. Quest 2444 accepted next. Three additional fully verified prerequisite quests (39 objectives) since the 16:17 checkpoint, including 718, 2442 and 2443. Forest remains 3/4 (28/39); legacy aggregate 732/1976 unchanged pending overlap reconciliation.



**Quest 2444 checkpoint (7 December 2026, 18:07):** Comme un corbac sur sa branche, **5/12 objectives** persisted. Native Tronkny entry, ancestral ritual combat, negotiation, Reine Nyee boss victory and black egg handover verified. Sylvan athanor in the cuerboks clearing opens its genuine recipe interface for enchanted amber (26369). Craft itself not yet validated: required ordinary resources missing (30 amber, 6 ancestral-tree amber, 6 dark-tree amber, 6 yellow metaria, 1 thicket concentrate; item IDs 463/464/1660/1528/2540), no market listings available. No completion or reward claimed. Three prerequisite completions (39 objectives) remain independently verified; Forest 3/4 (28/39), legacy global 732/1976 unchanged pending overlap reconciliation.



**Quest 2444 corrective pass (7 December 2026, 18:18):** Fixed duplicate black egg loot from Reine Nyee and the ancestral-tree dialogue that skipped confiscating enchanted amber on reopening. Three focused regression tests and the broader 420-test quest/criteria suite passed. In the native client, 14 ordinary resource fights were won, acquiring 30 amber, 7 ancestral-tree amber and 6 dark-tree amber (all sufficient), plus 9 earth kwak feathers and 1 beak toward yellow metaria. Yellow metaria and thicket concentrate still needed. The corrected source is not yet reloaded on the live server; actual crafting, subsequent combat and final reward remain unverified. Quest remains **5/12**; Forest 3/4 (28/39); legacy global 732/1976 unchanged.



**Ocre and Forest chain corrective pass (7 December 2026):** Nine focused integration tests and 426 quest/criteria tests passed in the isolated source environment. Native resource collection added nine ordinary victories, now 23 total; all raw ambers and 24 earth kwak feathers collected, 1/6 beaks. Enchanted amber crafting and ring purification verified using the actual server handlers in test fixtures. Corrected the three-troll encounter, seal visibility from alteration 80, consumption of all three purified ambers, and the maze/capture dialogue prerequisites. Quest 2451 starts while objective 18502 of 2446 is pending after maze entry, not after 18502 is completed. Live crafting, later combat and rewards still pending; quest 2444 remains 5/12. Forest remains 3/4 (28/39); legacy global 732/1976 unchanged. Source fixes have not been deployed to the running game.

**Quest 2444 completed in the native client (7 December 2026, 19:06):** Comme un corbac sur sa branche, 12/12 objectives; native crafting consumed the five ingredients, the amber confiscation, Cuerbok victory, recovery and purification all succeeded. Silvosse's authored quest condition was shadowed by the official map layer; both quest conditions now survive. After a successful content reload, talking to Silvosse completed 2444 and awarded 1,896,785 XP, 23,712 kamas and 3 Truk divin (26264), confirmed by the native chat and persisted journal. Quest 2445 was then accepted normally. 20/20 focused NPC placement tests passed. QA used a boosted character, map-travel shortcuts, and ordinary supplied yellow metaria and thicket concentrate; no quest flags or rewards were injected. This is one further independently verified prerequisite, not another Evil Forest quest: Forest remains 3/4 (28/39); legacy global 732/1976 retained because its historical per-ID overlap is unknown.

**Quest 2445 native checkpoint (7 December 2026, 19:14):** Accepted normally, defeated all eight Moskitos in three successive waves (4/2/2), completed second meditation, and spoke with the restored Esprit serein. Objectives 18487, 18488 and 18489 are persisted. The official placement now preserves the quest-2445 meditation phase while retaining the captured cell 383 and quest-2446 conditions. 27/27 focused regression tests passed; the live reload and four native dialogue choices were confirmed. Full completion of 2445 and the final Forest quest remain pending; no area or global count increase claimed.

**Quest 2445 completed in the native client (7 December 2026, 19:22):** Rester plante la, all 15 objectives completed; eight Moskitos, three golden lights, five consecutive Damadrya dungeon rooms (normal key consumed), three Troolls, bamboo planting, spiritual amber and its purification. Native reward delta 3,116,628 XP, 34,272 kamas and 3 Truk divin (26264). Quest 2446 accepted normally; its first objective and acceptance of 2451 by Hell Mina were verified. This is the second additional prerequisite completed in this QA session, not a second new Evil Forest category entry. The global historical count is unchanged pending deduplication.

**Quest 2451 native checkpoint (7 December 2026, 19:30):** Arrete-la si tu peux accepted; objectives 18565, 18566, 18567, 18569 and 18570 persisted. Bush trail, meeting Karnhell, four natural monster-group victories, 20 evil berries gathered and handed over through the normal dialogue. Quest 2446 objective 18501 also persisted. The capture, Hell Mina dungeon and final reward remain unverified; 2451 is not counted as complete.

**Quest 2451 capture fixes (7 December 2026, 21:48):** Two fixes deployed and published: recognize capture nets in equipped consumable slot 31 (3cf10ee), and initialize encounter-specific capture permission through actual initial spell 32711 (36d4683). 40 focused tests passed before the first successful full build/publish gate; 11 focused regression tests passed for the second content fix. Native inventory equipped item 32521; Karnhell offered and accepted the capture dialogue. The first attempt reached Chasseur chasse V but the client refused to send the capture cast before permission initialization was fixed. The restarted native encounter confirmed state 7114 on the player (server event 21:45:59) and the initial spell was present in the encounter setup. The corrected capture, Hell Mina dungeon and final reward have not yet been verified.

**Native QA End Turn fix (7 December 2026):** 35 targeted regression tests passed. Five consecutive native-client turn transitions took 0.140-0.703 s (mean 0.353 s), including four AFK-marked requests accepted with an explicit one-shot local QA acknowledgement. The Astrub fight was won normally. The tested implementation and its existing QA prerequisites are published on the contribution branch ([commit](https://github.com/MaelHan/JondoEmu/commit/946effad95f7ce0d38bc025c626727847f9ccad4)); not yet merged into main because of divergent engine changes. [Test report](docs/native-qa-endturn.md). Quest counts unchanged.

**Evil Forest completed (8 December 2026): 4/4 (100%), 39/39 objectives.** All four distinct quest IDs (2450, 2451, 2452, 2453) are now finished in the actual native game client with persisted journals and verified rewards. Quest 2451, Arrête-la si tu peux, completed at 00:20:11: Karnhell captured with the equipped net, follower 26728 received, dungeon key consumed, all five Tertre du long sommeil rooms won, Hell Mina defeated after her elemental Rage mechanic, and the final dialogue paid 4,430,999 XP, 50,960 kamas and item 26321 x3. The previously published capture and local-only background End Turn fixes were verified in gameplay. Four of four independently verified quests resolve the unidentified 3/4 legacy baseline; the aggregate increases by exactly one to 733/1976 (37.1%), not by four. No forced victories, quest flags or quest rewards were injected. See [the full native-client report](docs/evil-forest-quest-validation.md).

<!-- evil-forest-qa:end -->

**Towers of the Brotherhood of the Forgotten (8 December 2026): native QA started.** Quest 1938 (La colère des dieux) is completed, 4/4 objectives, 656,249 XP received. The existing 17/18 (94%) legacy count is unchanged until its unidentified quest IDs are reconciled. The final goddess dialogue required leaving and re-entering the map; same-map conditional NPC refresh is still a defect to investigate. [Native validation report](docs/brotherhood-towers-quest-validation.md).

**Quest 1939 (L’arme fatale) completed in the native client:** 18/18 objectives, all four sacrifice items earned in real fights and consumed through the inventory, final dialogue with Sadida, 5,249,999 XP and 87,960 kamas received. Two distinct Brotherhood quests (1938 and 1939) are now independently validated; the unidentified 17/18 legacy baseline prevents adding them a second time. Quest 1954 has been accepted. [Evidence](docs/brotherhood-towers-quest-validation.md).

**Brotherhood Towers: quest 1940 completed; historical count reconciled.** La guerre des Marches: 19/19 objectives, native ambush and Arak’Imperitax victories, all four horns collected and spent, 2,624,999 XP and 43,980 kamas received. The upstream played-quest lock identifies the sole remaining ID as 1954 (Les cœurs livides). Three distinct quests have been replayed locally (1938, 1939, 1940); the total remains 17/18 (94%) and 733/1976. A quest-driven same-map NPC visibility correction passes 428 focused quest/content regressions; its native-client deployment and verification are still pending. [Evidence](docs/brotherhood-towers-quest-validation.md).

**Brotherhood quest 1955 (La quête sous l’eau) completed in the native client:** 6/6 objectives, ten ocean shards earned and delivered, water spirit defeated, Rimanda visited, final reward 5,249,999 XP, 87,960 kamas and item 19412 x1. Duplicate pearl loot fixed and deployed by content reload; seven focused tests passed. Four distinct Brotherhood quests have now been replayed locally. Quest 1954 remains pending, so totals stay 17/18 (94%) and 733/1976.

**Brotherhood ritual gates (quest 1956):** four encounters now require the correct active objective; deployed via content reload. The full quest/content regression run passed 910 tests (including the new ritual scenario). Native replay remains blocked at the first shaman dialogue (client sends movement rather than NPC interaction); 1956 is still at 2/12 objectives and 1954 remains pending. Area and global validated totals are unchanged (17/18; 733/1976).

**Brotherhood quest 1956 (Craquements de cœur) completed in the native client (8 December 2026):** all 12 objectives, three successful shaman-defense encounters (3, 2 and 4 sentinels), ancestral craqueleur defeated, heart delivered to Iop, 2,624,999 XP, 43,980 kamas, items 543 and 545 x3 each. Explicit revealed-objective NPC markers were corrected, the full build passed 7,938 tests, and the dedicated QA client replay succeeded after deployment and a clean client restart. Quest 1954 advanced automatically to its next objective. Quest 1956 belongs to the historical 17/18 baseline and is not counted twice.

**Quest 1954 (Les cœurs livides): native Solar tower checkpoint.** All prerequisite dialogues through objective 13727 are persisted (8 objectives), the Solar key was consumed at the actual entrance, and rooms 1–4 were won in the native client. Solar room 5 is reached, but boss victory and quest rewards are not yet verified. The learned Nécronyx spell (9348) was added to the dedicated QA spell bar and successfully applied to Solar; the installed spell data ends the caster’s turn, so the solo boss strategy needs further work. Area/global totals remain 17/18 and 733/1976.

**Brotherhood quest 1954: two-tower regression and multi-client QA preparation (8 December 2026).** The native Solar attempt ended in defeat: the fatal hit killed Solar during Nadir but his death effect struck down the unmarked party. The isolated server fixture passes both tower routes, heart interactions, final dialogue, positive XP/kamas rewards and completion persistence without duplicate payment. All 26 focused tests pass, including the two Solar death-effect cases and account-scoped multi-client launcher configuration. The new launcher is built but not deployed or exercised with two live clients. Native completion is still outstanding; area/global totals remain 17/18 (94%) and 733/1976 (37.1%). [Validation details](docs/brotherhood-towers-quest-validation.md).

**Brotherhood quest 1954: native two-client party verified; QA-only party clock correction (8 December 2026).** The second real native client joined Solar fight #1011 successfully, but the existing solo-only turn policy caused both background clients to auto-pass and lose. The new opt-in clock protects only the exact configured local PvM QA party (and preserves the original solo behavior); normal/mixed/remote/PvP fights remain unchanged. All 44 targeted regressions and all 7,955 release-gate tests passed. The corrected server binary is deployed. Native boss victories and rewards remain unverified, so the area/global counts stay 17/18 and 733/1976.

**Brotherhood quest 1954: Solar defeated and Bethel rooms 1-4 cleared in the native client (8 December 2026).** Both QA clients displayed victory against Solar in fight #1001 after Necronyx and the Nadir phase. The heart interaction and Sram dialogue persisted; the Bethel entrance consumed its key, and all four preliminary rooms were won with verified map transitions. Bethel boss fight #1006 ended in defeat after the allied Dagon died; a second attempt was started. The final boss, heart, report and rewards are not yet certified. Validated counts remain 17/18 and 733/1976.

**Brotherhood quest 1954: native Bethel retry and controlled-summon QA correction (8 December 2026).** Fight #1007 ended in defeat after the allied Dagon died. Fight #1008 was exercised with both background QA clients; normal enemies were defeated and revived, but the boss remained unmarked and no victory was certified. The new source change extends the existing local-only QA turn policy to directly controlled summons of the exact selected participants, not autonomous, foreign or enemy actors; 28 focused tests passed. The change is published on the contribution branch (f77f4f4), not deployed on the active server. The native journal remains at 13 objectives and the area/global totals remain 17/18 and 733/1976.

**Brotherhood quest 1954: native Necronyx and three neutralizations verified; controlled-summon QA build deployed (8 December 2026).** Fight #1008 confirmed Necronyx on Bethel and all three ordinary monsters, their marked deaths and neutralized resurrections, and the Monolith kill with allied Dagon summon. A mixed healing/damage area spell healed the Dagon but also struck invulnerable Bethel, triggering fatal reflected damage and a defeat. The full release gate passed 7,960 tests; the controlled-summon QA build was deployed after a QA-only restart. Native victory, reward and live summon-clock replay remain outstanding; 13 objectives persist and the counts remain 17/18 and 733/1976.

**Brotherhood quest 1954: native solo Dagon control verified (8 December 2026).** Following a restart of the disconnected QA clients, the primary character successfully re-entered the game. Solo fight #1001 confirmed all three ordinary monsters marked and neutralized, Bethel marked, the Monolith defeated and Dagon summoned. Six actual Dagon turns (rounds 37-42) used the deployed QA-only 120-second clock and explicit native End Turn. A pure heal restored 1,410 HP to the Dagon, but Warm Breath was not cast in the client; erosion and subsequent boss damage caused defeat. The actual Dagon template, its two spells and its ability to damage invulnerable Bethel passed the added regression; 29 focused tests passed. Native victory and final quest rewards remain unverified. Coverage stays 17/18 and 733/1976.

**Towers of the Brotherhood of the Forgotten completed (8 December 2026): 18/18 (100%).** Quest 1954 (Les c?urs livides), the last outstanding quest, is complete: all 18 objectives, all ten rooms of the Solar and Bethel towers, both boss victories, the heart and final dialogues, and actual rewards of 5,249,999 XP and 87,960 kamas. Native Bethel fight #1002 was won on round 65 using the allied Dagon's Warm Breath, single-target healing and N?cronyx. The persisted journal confirms completion; all 30 focused regressions passed. The reconciled ledger increases by exactly one quest to **734/1976 (37.1%)**. [Native validation report](docs/brotherhood-towers-quest-validation.md).

- ✅ Quests handed over by NPCs
- ✅ Objectives completed by clicking, by beating monsters and by bringing the souls they ask for in full soul stones
- ✅ Quest items dropped by monsters to whoever is on the quest, and hunters' meat
- ✅ Step rewards: experience, kamas and emotes
- ✅ The followed quests' box keeps the quests you follow, in the order you put them
- ✅ The yearly events' quests only while their event runs: Halouine, Sain Ballotin, the island of Pwâk,
  Vulkania and the Ripate's feast
- 🟡 Start conditions: 1,964 of the 1,976 are fully understood — the class quests by class, the job
  quests by job level, the Almanax's by the day, Osavora's weekly ones by the season and their marker's week
- ✅ Items that validate a quest objective when used (316 of them)
- ✅ Treasure hunts at the Malle aux trésors: Cano Dhain hands out the daily, archaeological and
  saints' hunts, the Enutrof box draws the map — three or four stages, flags, digs, four tries —
  and the Treasure is fought at the end, hitting the chest on legs among its four Vigicofres; its
  chest closes the quest, one hunt a day from 7:00
- ✅ Legendary hunts: put a criminal's map together from its fragments at the Pupitre, start it at
  the planning table and fight the criminal at its end; a defeat gives the map back
- ✅ The guidebook's suggestions: cards drawn from the client's 1,410 activities by level, category and
  area, and the ones you lock stay

Full workings in **`docs/quests.md`**.

### 🏆 Achievements

**2,780 achievements** in 134 categories.

- ✅ The achievement window with each objective's progress
- ✅ Earned by quests, exploration, levels, crafting, monsters, dungeon challenges and items —
  **2,410 of 2,780** fully judged
- ✅ Rewards claimed from the window: kamas, experience, items and emotes
- ✅ Breeding, ride hunting, sweets, breaking items, Koliseo leagues, guild missions and tokens, challenge
  tallies and the guild hall's achievements
- ✅ Players nearby read in their chat the achievements one unlocks
- ✅ Incarnam's maps, the Infinite Dreams' fragments, monsters and guardians, and the dream trials
- 🟡 Alignment achievements: the level and the order are earned

Full workings in **`docs/achievements.md`**.

### 📅 Almanax

- ✅ **376 days**, each with its saint, offering quest and bonuses
- ✅ Ontoral Zo hands over the day's offering once a day
- ✅ The temple follows the seasons: the sanctuary's door opens on the hall of today's season, its door on
  the room of today's month, and the other seasons' rooms lie asleep
- ✅ Every day its saint, alone in the room of its month
- ✅ The day's bonuses, for everybody: fights, dungeons, the Koliseo, quests, jobs, crafting, breeding,
  tax collectors, pets, the Dreams and more
- ✅ «El año del dragón»: every offering gives a page of the calendar, and Ontoral Zo trades 365 of them
  for the Dolmanax

### 🏰 Dungeons
<img width="2550" height="1498" alt="image" src="https://github.com/user-attachments/assets/f79f7881-c68e-45b5-ae29-b4aaba928a1d" />
<img width="2560" height="1510" alt="image" src="https://github.com/user-attachments/assets/3c73a696-1de3-46ae-bea6-149bc06009fb" />
<img width="2560" height="1508" alt="image" src="https://github.com/user-attachments/assets/7b481a47-2fea-43da-a8a0-5b2692030473" />
<img width="2560" height="1510" alt="image" src="https://github.com/user-attachments/assets/a6347069-3d31-45bc-b40f-f4d942674e48" />

**187 dungeons**, with their **763 rooms**, their key and their boss.

- ✅ Hand over the key to the guardian, fight room after room, beat the boss and come out
- ✅ Leave a dungeon, or the haven bag, from the map panel
- ✅ The monster side grows with each player in the fight, up to eight
- ✅ Dungeon challenges and their achievements
- ✅ Played through in the client, room by room and boss mechanics included: **148/187 (79%)**

Full workings in **`docs/dungeons.md`**.

### 🌙 Infinite Dreams

Entered from the Plano Astral's well: a dream of 26 rooms in depth, walked band by band.
<img width="2560" height="1504" alt="image" src="https://github.com/user-attachments/assets/f33f6c10-6889-41f6-8a25-cc17068b7191" />
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/3bd5a03b-10e0-4dad-8227-627a5f2abf7d" />
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/65ae17bf-b8cc-4b3c-a811-3258e7c9bfd4" />
<img width="2560" height="1502" alt="image" src="https://github.com/user-attachments/assets/27bdff8a-abac-49da-8e6b-1dc2c72b6095" />
<img width="2560" height="1496" alt="image" src="https://github.com/user-attachments/assets/002bdcb9-da34-44ff-95c3-b2f84e578c6b" />
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/7b2732db-be45-44a2-b405-282091d35f4a" />

- ✅ Ten difficulties in three families (Sueño, Paradoja, Pesadilla), five bands and the **Fin du rêve** in waves
- ✅ Fountains, dream favours, dream spells, rewards, loot and dreamer levels
- ✅ Goblins, astral storms, Draconiros arenas and the Dream Market
- ✅ Dreams in a group, dream codes and training mode; a dream survives a disconnection or a restart
- ✅ The trials (FONSOCAC, REVERSED, NILEZAFF, SINJSONJ…), each with its achievement

Full list in **`docs/dreams.md`**.

### 🪙 Jondo Coin

A currency of this server's own.
<img width="1676" height="1102" alt="image" src="https://github.com/user-attachments/assets/aee2eb3f-b2a3-4c35-a35c-fafe69669355" />

- ✅ Drops from every monster: one coin per 25 monster levels, up to 9 per monster
- ✅ Its own description in the five client languages
- ✅ Vendors that charge in coins, appearance shops among them

See `docs/jondo-coin.md`.

---

## ⚔️ One engine, nine rulebooks

One fight engine serves nine kinds of fight: against monsters, duels, the Koliseo, training,
aggressions, tax collectors, prisms, dreams and the Gigalodon's escape. The four most common:

| | Against monsters | Duel | Koliseo | Training |
|---|:---:|:---:|:---:|:---:|
| Challenges offered | yes | no | no | no |
| Placement clock | 45.0 s | — | 59.2 s | 45.0 s |
| Monster loot and experience | yes | no | no | no |
| Koliseo payout | no | no | yes | no |
| Clears the group on a win | yes | no | no | no |
| A defeat costs energy, half the life and the way home | yes | no | no | no |

### 🐉 PvM combat
<img width="2560" height="1510" alt="image" src="https://github.com/user-attachments/assets/d5fdf2d1-0244-4529-b2b9-06cf3dcdc1e5" />

- ✅ Tactical arenas, placement phase and cell swapping
- ✅ Swapping places with an ally during the placement: he is asked and accepts or refuses
- ✅ Line of sight, turns with their timer (40 s, 90 s in a dream, ten minutes in the guided tutorial's first fight), AP and MP; unused turn time partly kept
- ✅ Movement, tackle and escape
- ✅ Loot, victory and defeat screens, experience over **1,889 levels**, group respawn
- ✅ End-of-fight statistics
- ✅ Monsters and bosses run their own spells' mechanics — see **`docs/bosses.md`**
- ✅ Monster AI that plans its turn
- ✅ Weapon strikes, with their slash
- ✅ Push and collision damage; along a diagonal a push goes half its cells, rounded up, as in the real game
- ✅ Joining someone else's fight; party fights and their options
- ✅ Cells marked for your side
- ✅ The Forgelance's spells drawn as in the real game, and its Immortal Lance's states
- ✅ Watching a fight: the map's list of fights, or a friend's, guild mate's or alliance mate's from
  their lists; the fight's sides can close it to spectators
- ✅ A won fight is shared among the players
- ✅ Experience as the monster group's tooltip counts it: group bonus, levels, wisdom and the 5 % bonus
- ✅ The monster group's tooltip also lists the achievements beating it can still earn (the boss's
  challenges too) and what it drops, each item with its chance at your prospecting (JondoFix)
- ✅ Limit on earned experience, from the characteristics panel
- ✅ As in Dofus 3, mounts gain experience by breeding and guilds by their weekly activity
- ✅ Losing costs energy and half the life, and sends you back to the zaap; no ghosts or phoenixes,
  as in Dofus 3 (tombs only in conquests)

### 🤺 Duels
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/286367e0-6342-4aef-b07b-52d3bdbdf9d4" />
<img width="2560" height="1502" alt="image" src="https://github.com/user-attachments/assets/c1f3f058-81ea-4189-8f4b-312e3209f63a" />

Player against player, on the map, by challenging somebody standing there.

- ✅ Offer, accept and refuse
- ✅ Both fighters with their own look, level, characteristics and equipment
- ✅ Victory and defeat screens, and both sides back on the map
- ✅ Nothing is won and nothing is lost

### 🏟️ Koliseo
<img width="2560" height="1504" alt="image" src="https://github.com/user-attachments/assets/2b19a035-4124-41d6-9c43-0c6881f69e40" />
<img width="2560" height="1498" alt="image" src="https://github.com/user-attachments/assets/417c9bf9-c895-4a7a-8de3-ef394ce5392c" />
<img width="2560" height="1498" alt="image" src="https://github.com/user-attachments/assets/0a3bc3d6-ce61-4729-aa23-958a024c07fb" />
<img width="2560" height="1496" alt="image" src="https://github.com/user-attachments/assets/dfb0aeb1-b507-48b0-8e05-286c3fa1945e" />

Ranked PvP through a queue. Open the window, pick a format, get matched, fight, get paid.

- ✅ 1v1, 2v2, 3v3 and a fourth card, **1v1 against a JondoBot**
- ✅ **JondoBots**: a random class at level 200, dressed in an epic set and riding a mount, played by
  the server's tactics
<img width="2560" height="1506" alt="image" src="https://github.com/user-attachments/assets/7506287d-71b4-40a6-ad76-d4e67625aeac" />
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/53350da7-e8e9-42b3-85a2-cc8c473a4310" />
<img width="2560" height="1512" alt="image" src="https://github.com/user-attachments/assets/f468a367-7a7e-485b-a552-2ee143b0f05a" />
<img width="2560" height="1500" alt="image" src="https://github.com/user-attachments/assets/71b362a6-6893-4652-ad38-e4073343ddb1" />

- ✅ A JondoBot plans its whole turn, trying sequences of casts on a copy of the fight, and plays its
  class: the Xelor's telefrags, the Pandawa's drink and throws, the Masqueraider's masks, the Sadida's dolls,
  the Rogue's bombs and walls, the Foggernaut's turrets, the Eliotrope's portals, and the rest of the
  classes' states
- ✅ Giving up a fight against JondoBots
- ✅ Giving up a fight of people: leave alone, or vote with your team to surrender
- ✅ Matchmaking by rating, with levels kept apart and parties kept together
- ✅ Leaving the queue
- ✅ The winner is paid — kamas, Kolichas, Vitorichas and experience
- ✅ Fights on the Koliseo's own arenas
- ✅ The ladder: hidden rating, the client's **26 leagues**, placement fights, seasons
- 🟡 The payout is fixed amounts, not the game's formula
- 🟡 The rating curve and the season length are this server's own
- ✅ The *match found* popup with accept and refuse, and the sanction for letting it run out
- ✅ The ranking lists, per mode, class and level band, in the ladders window

### 🛡️ Cities' war

Bonta against Brakmar, wherever the map allows it.

- ✅ **Aggressions**: with your wings out, *Attack* a winged player of the other city on any map that
  allows it — not in Astrub, its fields or the cities' streets
- ✅ **Honour and ten grades**, up to 20,000 honour; the alignment tab shows your grade and its bar
- ✅ Winning pays honour by how even the fight was: beating someone stronger, or more of them, is
  worth more, up to 300; the losers lose six tenths of it
- ✅ Beating the same player again within the hour pays nothing
- ✅ **Dishonour**: attackers who beat someone under half their level get dishonour instead of honour;
  each even win washes a point of it away, and while you have any you cannot hunt heads
- ✅ The results screen shows the honour won or lost on the grade's bar
- ✅ JondoBots go to war: three of every five swear to a city, and from level 20 they wear their wings
  on the Cania Plains beside Astrub, look for the enemy and attack someone their size

### 🪓 Head hunters

With the [Headhunters server package](docs/server-mod-migration.md#headhunters) active, players can hunt a player of the other city for a bounty. **F7**, or the *HEAD HUNTERS* button beside the honour bar in the alignment tab, opens its window.

- ✅ **Board**: the enemies within reach — winged, level 30 or more, from 20 levels below you to 50
  above — online first, each with its bounty and its hunters (three at most)
- ✅ **Hunt order**: from level 50, sworn, wings out and no dishonour; one at a time, for three days;
  giving it up costs ten minutes
- ✅ The hunt opens when both of you are in the world: 15 minutes, then the prey rests 30 before it
  can open again (both in the server's settings)
- ✅ While it is open, the hunter is told where the prey was seen every 45 seconds, with a map link,
  and a strip at the top of the screen counts down; the prey is warned and cannot fold their wings
- ✅ While it is open, the prey fights nobody but the hunter and cannot hide: no monsters, no duels,
  no Koliseo, no Merkasako, no dungeon, no house
- ✅ Beat your prey in an aggression: 3 to 13 **chapeuvepés**, by its grade, its kill streak and its
  level, and 50 honour
- ✅ The prey who beats their hunter gets a chapeuvepé and 50 honour, and the hunter waits an hour
- ✅ Chapeuvepés buy scrolls, Alicha and gems from Tomás Sacre in Bonta's militia and Ema Sacre in
  Brakmar's
- ✅ *My hunt*: grade, honour, dishonour, chapeuvepés, kills, survivals and streak
- ✅ JondoBots at war take orders too, and come after their prey

### ✨ Spell effect engine

One engine for all nineteen classes, driven entirely by the client's spell data. Of the **179 effects
the 836 class spells use, 116 have a branch in the engine and 63 are plain characteristics** — none
is missing. The table is [`docs/effect-coverage.txt`](docs/effect-coverage.txt).

- ✅ Effects, triggers and target masks read from each spell
- ✅ Area shapes, pushes and pulls, teleports, swaps, carry and throw, illusions
- ✅ Criticals, steals, erosion, damage and resistance percentages, healing, shields
- ✅ Buffs and states, cooldowns and cast limits, spell modifiers
- ✅ Sub-casts, glyphs, traps and runes, summons, bombs and their walls, portals, poisons
- ✅ Class passives and item attitudes
- ✅ AP and MP removal against dodge

### 🔬 Spell check-list

Every class spell resolves in the engine. *Seen working* counts the spells checked against the real
game; the list is generated by `tools/spell_checklist.py`.

**836/836** class spells seen working: the 44 of each of the 19 classes.

### 🎯 Combat challenges

- ✅ The preparation phase: two candidates, marked and validated
- ✅ **39 of the 43** general challenges watched live, *Hired Killer* among them (the other four are a breach's)
- ✅ The bonus folded into experience, kamas and drops
- ✅ Dungeon and anomaly challenges
- ✅ Dungeon bosses' special challenges, judged live by the client's own rules (kill order, summons, pushes,
  turns), with their achievements

---

## 🔑 Admin window (F10)

An administration panel inside the game. Press **F10** with an administrator's character in the
world and a window opens over the map, drawn with the client's own pieces. Press F10 again, or its
cross, to close it.

It started as [JimmyMtl's item window](https://github.com/Keka-Bron/JondoEmu/pull/49) and grew into
five tabs.

An administrator's characters also carry the spells Ankama keeps for its team — *Doom de Masas* and
the «[!] Sorts admins» set — and every attitude of the game.

<img width="2050" height="1426" alt="image" src="https://github.com/user-attachments/assets/e126bd4c-00ef-4266-ab2a-10c57cd872fa" />

- ✅ Needs an administrator account (see `docs/role.md`) and the game started from the Jondo launcher
- ✅ **Items**: search the catalogue, give with max or random stats, or gift one to an account
- ✅ **Character**: level, characteristics, kamas and mounts
- ✅ **Teleport**: find a place, go to a player or bring one
- ✅ **Spawn**: NPCs and monster groups on your cell, and removing them from the map
- ✅ **Jail**: ten minutes in the GM prison, with early release from the list
- ✅ Right-click a character for the client's own admin menu; **F11** for the staff console
- ✅ Every button is a request to the server's control API, checked against the account's role

<img width="2560" height="1498" alt="image" src="https://github.com/user-attachments/assets/1b35bc2b-56b6-41ce-af52-6f43f79cc6d5" />

Full workings in **`docs/admin-window.md`** and **`docs/live-character-admin.md`**.

---

## 🛠️ Jondo Studio
<img width="2560" height="1508" alt="image" src="https://github.com/user-attachments/assets/14ee4541-d473-4bd1-81dd-617d03c8ba82" />
<img width="2558" height="1502" alt="image" src="https://github.com/user-attachments/assets/21917c8d-4e7a-43a1-a7bc-73dddee31137" />
<img width="2558" height="1496" alt="image" src="https://github.com/user-attachments/assets/39afe77a-c451-43a2-a67b-8ab5e6abe4c4" />
<img width="2558" height="1508" alt="image" src="https://github.com/user-attachments/assets/c139b38c-232d-4a58-9f45-572e643ccd93" />

> ⚠️ **Very early.** The Studio changes often. Keep a copy of `content/` before a long session. Nothing
> in it can damage `world.db` or a running server.

The world editor: a third executable that needs neither the launcher nor the server running. Built
with **Avalonia**, so it runs on Windows, macOS and Linux.

The client holds every item, spell and monster, but not what the real server decided: which reply in
a dialogue leads to which line, where an NPC stands, which passage leads where. Those are authored in
`content/`, as versioned JSON, so every change is a reviewable diff.

- ✅ **Overview**, **Traffic** (the live client-server conversation) and **Packets**
- ✅ **NPCs**, **Dialogues** and **Monsters**
- ✅ **Spells** — every spell with its effects and its reach drawn on the map
- ✅ **Quests** — every quest with its steps and objectives (read-only)
- ✅ **Passages** — join two maps both ways
- ✅ **Map cells** — paint the walkable, line-of-sight and combat layers
- ✅ Spanish, English and French
- 🚧 NPC actions, editing spells, shops, loot tables, dungeons and quests

Architecture notes and history in **`docs/world-editor.md`**.

---

## 🧪 Tests

All four xUnit suites target portable .NET 10 and run in CI on Linux and Windows.
`Jondo.Unity.Tests` contains the general tests grouped by domain, including headless
Avalonia rendering. The focused suites cover the connection and game protocol codecs and
the server's transport and window.

```bash
dotnet test Jondo.Unity.Tests
dotnet test Jondo.Unity.Protocol.Connection.Tests
dotnet test Jondo.Unity.Protocol.Game.Tests
dotnet test Jondo.Unity.Server.Tests
```

**Publishing the server runs them first and fails if any is red.** The escape hatch is
`-p:SkipTests=true`; the Linux `run.sh` script uses it for normal development launches.

For database-backed general tests, extract `datos/world.zip` into `bases/` first,
as both CI platforms do. Those tests use writable database fixtures. Cases requiring
optional installed-client assets still return early when those assets are absent.

The server also checks its shipped data at startup and refuses to boot when it is inconsistent.

---

## 🔎 Surviving the next patch

Every protobuf message in Dofus 3 is named with three random letters, and on some patches Ankama
reshuffles them. **`protocolbuilder`** is the command line for that; **`Jondo Desofuscador.exe`** is
the same engine behind one window. The `Op` layer is one generated file, `Jondo.Unity.Protocol/Op.cs`,
so applying a mapping never means editing the emulator by hand.

```bash
protocolbuilder proto    <client dll> [out.proto]      the client's own message shapes
protocolbuilder mapear   <old client> <new client>     who is who between two versions
protocolbuilder capa     <client> <anchors> . --aplicar  regenerate Op.cs and migrate call sites
protocolbuilder bajar    3.6.4.3 3.6.10.10 clientes    fetch old clients from the CDN
protocolbuilder cadena   clientes                      measure each patch on its own
```

Full write-up in `docs/deobfuscation.md`.

---

## 🧱 Source layout

The three executables:
* **`Jondo.Unity.Server`** → `Jondo Server.exe` — network, handlers, managers, database and the server window
* **`Jondo.Unity.Launcher`** → `Jondo Emulator Launcher.exe` — the player's window, in Avalonia
* **`Jondo.Unity.Studio`** → `Jondo Studio.exe` — the world editor, in Avalonia

Shared:
* **`Jondo.Unity.Contract`** — paths, settings and the shared palette
* **`Jondo.Unity.Core`** — the file lookup: `datos/`, then `bases/`, then the root
* **`Jondo.Unity.Protocol`** — message definitions and the generated `Op` layer
* **`Jondo.Unity.Protocol.Connection`**, **`Jondo.Unity.Protocol.Game`** (and their `.Wire`) — the connection and game message codecs
* **`Jondo.Unity.World`** — world and fight logic, buffs, areas, geometry and criteria
* **`Jondo.Unity.Sprites`** — draws characters and NPCs out of the client's own bones and skins
* **`Jondo.Unity.Cytrus`** — reads Ankama's Cytrus manifests for the texture packs
* **`Jondo.Unity.Tests`** and the three `*.Tests` suites — the xUnit tests, and the gate on publishing
* **`Jondo.Unity.Mcp`** — the MCP server that plays the emulator through the real client, for testing

The protocol toolchain, which the emulator does not depend on:
* **`Jondo.Unity.Reversing`**, **`Jondo.Unity.ProtocolGenerator`**, **`Jondo.Unity.ProtocolBuilder`** → `protocolbuilder`, **`Jondo.Unity.Deobfuscator`** → `Jondo Desofuscador.exe`

Client integration and optional packages:

* **`JondoFix`** — core MelonLoader client integration.
* **`Headhunters`** and **`Headhunters.Server`** — optional head hunters client and server code.
* **`Heroes`** and **`Heroes.Server`** — optional hero mode client and server code.

Documentation index in `docs/README.md`.

---

## 💾 Database and persistence

Three **SQLite** databases in `bases/`, and one folder of text:

* **`world.db`** — characters, inventories, positions, guilds, alliances, houses and every other saved
  state. Distributed compressed as `datos/world.zip` and extracted on first run.
* **`auth.db`** — accounts and sessions, created on first run.
* **`paquetes.db`** — packets the server does not yet answer. It can be deleted.
* **`content/`** — the authored layer, in versioned JSON. See [Jondo Studio](#%EF%B8%8F-jondo-studio).

---

## 🤝 Community projects

Projects other people build on top of Jondo. They live in their own repositories, with their own authors and licences.

| Project | Author | What it is |
|:---|:---|:---|
| [Jondo.Unity.WebClient](https://github.com/leonardo-spy/Jondo.Unity.WebClient) | [leonardo-spy](https://github.com/leonardo-spy) | The Dofus 3 client running in the browser (Unity, WebGL), connecting to Jondo over WebSocket. |

Building something on Jondo? Open an issue or a pull request adding it to this table.

## ⚖️ Disclaimer

Jondo is a non-commercial community project for game preservation and research. The Jondo team does not run,
endorse or promote any private server, and in particular none that charges players or sells in-game advantages.
Anyone who hosts a server built from this code does so on their own and is solely responsible for it. Jondo is not
affiliated with or endorsed by Ankama; Dofus and its assets are property of Ankama Games.

Any use of Jondo, and of any server run with it, is entirely at the user's own risk and responsibility. The software
is provided "as is", without warranty of any kind (see [LICENSE](LICENSE)); its authors and contributors accept no
liability for how it is used, and no legal relationship of any kind with its users or with third parties arises
from its use.
