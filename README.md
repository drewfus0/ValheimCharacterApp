# 🛡️ Valheim Character Vault

A modern, standalone desktop companion, save inspector, and progression oracle for **Valheim** (`.fch` character files). Built from the ground up with **C# / .NET 9** and **Avalonia UI**, running with zero external runtime dependencies.

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Avalonia UI](https://img.shields.io/badge/Avalonia%20UI-11.2-8E44AD?logo=avalonia&logoColor=white)](https://avaloniaui.net/)
[![Release Build](https://github.com/drewfus0/ValheimCharacterApp/actions/workflows/release.yml/badge.svg)](https://github.com/drewfus0/ValheimCharacterApp/actions/workflows/release.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

---

## ✨ Features at a Glance

### 1. 📊 Overview & Statistics Dashboard
- **Top Metrics**: Survived Days, Total Play Time, Enemies Slain, Items Crafted, Pieces Built, and Deaths.
- **Crafting Stations**: Discovered crafting stations and upgrade tiers with authentic Viking rune badges and human-readable names (*Workbench*, *Forge*, *Galdr Table*, *Black Forge*, etc.).
- **Character Profile**: Health, Stamina, Eitr, Active Guardian Power & cooldowns, and beard/hair styles.
- **Save Integrity**: Displays PlayerData version, uncheated difficulty bucket ratings, and world keys.

### 2. 🎒 Visual 8×5 Inventory & Bag Inspector
- **Authentic Matrix**: Interactive 8×5 grid layout mirroring Valheim’s in-game inventory (Row 0 Hotbar + Rows 1–4 Bag).
- **Durability & Quality**: Exact durability percentage meters, item quality stars, custom data flags, and crafter attribution.
- **Equipped Status**: Glowing `[E]` badges and rune iconography for active armor, weapons, and accessories.

### 3. 🔮 Forge of Potential Upgrade Oracle (Ashlands)
- **Deterministic Upgrade Predictor**: Replays Valheim's exact Unity `xorshift128` PRNG (`seed + stable_hash(playerName)`).
- **Forecast**: Displays the immediate next roll (`▲ UPGRADE +1 ★`, `● UNCHANGED`, or `✖ DESTROYED`), consecutive safe upgrade counts, 12-roll deterministic roadmap, and predicted peak quality ceiling (`★5`–`★10`) before breaking.

### 4. ⚔️ Skills & Progression Explorer
- **Categorized Progression**: Categorized into *Weapons & Combat*, *Magic*, *Defense & Tactics*, *Tools & Gathering*, *Movement & Survival*, and *Crafting & Homestead*.
- **Level & XP Trackers**: Exact skill levels (0–100), accumulation progress, and instant multi-word search filter.

### 5. 🎲 Rare Creature Drop Counters & Star Grouping
- **Valheim 1.0.20+ Pity Mechanics**: Parses `m_pseudoDropCounters` using exact 32-bit Mono hashes (`stable_hash(item) + finalChance * 1000`) and first-drop guarantees ($K = \lfloor \frac{1}{\text{chance}} \times 2 \rfloor$).
- **Unified Star Tier Cards**: Collapses multiple star tiers for the same creature drop into a single card (e.g. Skeletons show 0★ and 1★ together; Greydwarfs show 0★, 1★, and 2★ together; Krigen shows all 3 mold tiers on one card) with live countdown bars and glowing green `⚡ NEXT KILL!` alerts.
- **Filters**: Scope (*Guaranteed Next Kill*, *Imminent $\le$ 5 Kills*, *Active Counters*, *Unstarted*), Star Levels, Biomes, Categories (*Trophies*, *Moulds & Keys*, *Gems & Treasure*, *Materials & Food*), and dot-notation syntax (`Wolf.1`, `greyd.troph`).

### 6. 🧱 Build Resources Planner
- **540 Build Pieces**: Complete database of all Hammer, Hoe, Cultivator, and Serving Tray buildables with authentic recipe costs, progression biomes, and station requirements.
- **Live Inventory Comparison**: Automatically aggregates required materials across all selected pieces, highlights `🚫 No Portal` metals/ores, and compares live against the loaded character's bag (`✓ In Bag` vs `Missing N`).
- **Station Upgrades Quick-Add**: Real-time station dependency scanner with one-click buttons to add required stations and station extensions (*Chopping Block*, *Anvils*, *Cauldron extensions*, etc.).
- **Saved Build Plans**: Built-in starter templates (*Portal Outpost*, *Viking Longhouse*, *Smelting Hub*, *Comfort 17 Quarters*) with custom saving, appending, deleting, and JSON export/import.

### 7. 🏆 Achievements & Lore Evaluator
- **Uncheated Evaluation**: Evaluates all Valheim 1.0.21 achievements strictly against uncheated difficulty buckets (`Bucket 1 = Any`, `Bucket 6 = Default`, `Bucket 7 = Hard`).
- **Checklists**: Bosses (incl. *Kall Fimbulbringer*), *The Pugilist* (unarmed kills), minibosses (*Lord Reto*, *Brenna*, etc.), *Ways to Die*, tree-variety deaths, and crafting tiers.
- **Compendium Lore**: Discovered runestones, vegvisirs, and Hugin/Munin tutorials.

### 8. 🗺️ Visited Worlds & Map Exploration Mask Viewer
- **Disc Fog-of-War Rasterizer**: Decodes Valheim's $2048 \times 2048$ exploration grids into a circular world disc ($10,500\text{ m}$ boundary radius at $12\text{ m/px}$) showing your exact path of travel.
- **Own vs. Cartography Sharing**: Distinguishes direct player exploration (illuminated parchment-gold) from shared Cartography Table data (runic cyan/blue), with toggleable layers.
- **Coverage Analytics**: Real-time KPI metrics displaying exact discovered tile counts and coverage percentage against the $2,405,197$ playable world tiles.
- **Vector Overlays & Map Pins**: Overlays bed spawn, last logout, grave death points, home waystones, and all custom map pins with coordinates and distance readouts.
- **3 View Modes**: Switch seamlessly between `⚲ Split View` (side-by-side Map + Pins), `🧭 Full Map`, and `📍 Pins List`.

### 9. 📂 One-Click Save Folder Access
- **Instant Discovery**: Discovers both local AppData (`AppData/LocalLow/IronGate/Valheim/characters`) and Steam Cloud userdata (`Steam/userdata/<id>/892970/remote/characters`).
- **Top App Bar**: One-click **`📂 Open Folder`** button reveals and selects the active character file in Windows Explorer (`xdg-open` on Linux, `open -R` on macOS).

---

## 🔒 Safe Read-Only Guarantee

**Valheim Character Vault NEVER modifies, overwrites, or alters your save files.**
- Save files are strictly opened in read-only mode using `FileShare.ReadWrite`.
- You can safely keep the application open while playing Valheim; the app will never lock or conflict with Valheim saving.

---

## 📥 Download & Installation

1. Navigate to the **[Releases](https://github.com/drewfus0/ValheimCharacterApp/releases)** page.
2. Download the latest `ValheimCharacterVault-win-x64.zip` (or `ValheimCharacterApp.exe`).
3. Extract and run `ValheimCharacterApp.exe` — **no installation or .NET runtime setup required!**

---

## 🛠️ Building from Source

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later.
- Git.

### 1. Clone Repository
```bash
git clone https://github.com/drewfus0/ValheimCharacterApp.git
cd ValheimCharacterApp
```

### 2. Build & Run (Debug)
```bash
dotnet run
```

### 3. Build Standalone Release (Option 2 — Standard Directory)
To compile a single-file, self-contained executable for Windows x64:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

Or run the bundled build script:
```powershell
.\scripts\publish.ps1
```

The resulting standalone executable will be located in:
```
bin/Release/net9.0/win-x64/publish/ValheimCharacterApp.exe
```

---

## 🚀 Releasing to GitHub

You can publish releases either using the automated local release script or via GitHub Actions.

### Method A: Automated One-Command Release (Recommended)
Run the release script in PowerShell. It automatically inspects your latest release tag, bumps the version (e.g. `v1.0.1` -> `v1.0.2`), builds the single-file binary, packages the zip, and publishes directly to GitHub Releases via `gh`:

```powershell
# Automatically bumps patch (v1.0.1 -> v1.0.2), builds, packages, and publishes
.\scripts\release.ps1

# Or bump minor (v1.0.1 -> v1.1.0)
.\scripts\release.ps1 -Bump minor

# Or bump major (v1.0.1 -> v2.0.0)
.\scripts\release.ps1 -Bump major

# Or specify an exact version
.\scripts\release.ps1 -Version 1.2.0
```

### Method B: GitHub Actions CI/CD
This repository also includes a preconfigured GitHub Actions workflow in [`.github/workflows/release.yml`](.github/workflows/release.yml).
Pushing any version tag (`v*`) triggers GitHub Actions to build and publish the release in the cloud:
```powershell
git tag v1.0.2
git push origin v1.0.2
```

---

## 🏗️ Architecture & Tech Stack

| Component | Technology | Description |
|:---|:---|:---|
| **Language & Runtime** | C# 13 / .NET 9.0 | High-performance managed code with AOT / single-file support |
| **GUI Framework** | Avalonia UI 11.2 | Hardware-accelerated cross-platform XAML GUI |
| **MVVM Architecture** | CommunityToolkit.Mvvm | Source-generated viewmodels, observable properties, and relay commands |
| **Save Parsing** | Custom `ZPackage` | Binary deserialization for Valheim format versions up to v46+ |
| **Embedded Databases** | Embedded JSON Assets | 6,064 localization keys, 2,368 prefabs, 540 build recipes, 144 drop counters |

---

## 🙏 Sources, References & Acknowledgements

Valheim Character Vault stands on the shoulders of the passionate Valheim modding, tool-building, and open-source communities. We extend our sincere thanks, appreciation, and credit to the following projects and developers:

- **[Melichor/ValheimSaveParser](https://github.com/Melichor/ValheimSaveParser)** by **[Melichor](https://github.com/Melichor)**
  - Invaluable reference for Valheim `.fch` binary deserialization, creature pseudo-drop counter mechanics (`m_pseudoDropCounters` formulas and guaranteed drop thresholds), achievement evaluation criteria, and the deterministic PRNG algorithms powering the Ashlands *Forge of Potential* upgrade oracle.
- **[jensbrak/Norn](https://github.com/jensbrak/Norn)** by **[jensbrak](https://github.com/jensbrak)**
  - Excellent open-source reference for Valheim world save data structures, unpacking circular fog-of-war exploration masks (`mapBytes` / `Explored` and `ExploredOthers` byte streams), and coordinate transformations for player pins and world markers.
- **[Valheim-Modding/Jotunn](https://github.com/Valheim-Modding/Jotunn)**
  - The premier Valheim modding library and API; an indispensable reference for Valheim game data structures, prefab naming conventions, piece tables, localization token mappings, and item definitions.
- **[AvaloniaUI/Avalonia](https://github.com/AvaloniaUI/Avalonia)**
  - The powerful, hardware-accelerated cross-platform UI framework that makes a responsive, zero-dependency dark Viking desktop experience possible across Windows and Linux.
- **[CommunityToolkit / .NET](https://github.com/CommunityToolkit/dotnet)**
  - Source-generated MVVM architecture, observable properties, and relay commands.
- **Iron Gate Studio & Coffee Stain Publishing**
  - For crafting and continually evolving the wonderful world of Valheim.

---

## 📄 License

Distributed under the MIT License. See `LICENSE` for more information. Valheim is a registered trademark of Iron Gate Studio and Coffee Stain Publishing. This application is an unofficial, community-developed tool.
