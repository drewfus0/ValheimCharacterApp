# Valheim Character Vault (Inspector) — Project Specification & Roadmap

A standalone, zero-dependency, cross-platform (Windows & Linux) single-window desktop application to load, inspect, and visualize Valheim character save files (`.fch`).

---

## 1. Project Overview & Core Requirements

- **Type**: Desktop GUI Application (Single-window).
- **Mode**: **Read-Only / Inspector** — parse and present all character data clearly; **no save editing or writing** for the initial version to guarantee zero risk of save corruption.
- **Packaging Constraint**: **Single standalone executable file** with **zero external runtime dependencies** (no installer, no separate runtime downloads, no shared library requirements on standard Windows or Linux desktops).
- **Target OS**: **Windows (x64)** and **Linux (x64)**.
- **Visuals**: Rich gaming aesthetic (Viking / Norse dark theme, clear typography, item icons, skill emblems, achievement badges, and status bars).
- **Agent Workflow**: Always create a focused git commit upon completing a task for the code/doc changes relating to that task (see `AGENTS.md`). Clear completed items from `Todo.md` and record milestones here in `Done.md`.

---

## 2. Valheim Character Save File (`.fch`) Specification

Valheim character saves are binary files located at:
- **Windows (Steam Cloud)**: `<SteamPath>/userdata/<SteamID>/892970/remote/characters/<CharacterName>.fch`
- **Windows (Local)**: `%USERPROFILE%/AppData/LocalLow/IronGate/Valheim/characters/<CharacterName>.fch`
- **Linux (Local/Proton)**: `~/.config/unity3d/IronGate/Valheim/characters/<CharacterName>.fch`

### 2.1 Binary Stream Layout
1. **Outer Header**:
   - `int32`: Payload byte length.
   - `byte[]`: ZPackage payload stream.
   - `int32`: Hash length (512-bit / 64 bytes).
   - `byte[]`: SHA-512 integrity hash.
2. **ZPackage Header & Global Metadata**:
   - `int32`: Save format version (current: `47+`).
   - `int32`: Number of stat types (e.g. `205`).
   - `int32`: Number of difficulty slots (`10` slots: RawStats, Any, Hammer, Casual, VeryEasy, Easy, Default, Hard, VeryHard, Hardcore).
   - `bool`: `firstSpawn` flag.
   - `int32`: World data count.
     - For each world: `int64` World ID, `bool` custom spawn, `Vector3` spawn, `bool` custom logout, `Vector3` logout, `bool` death point, `Vector3` death point, `Vector3` home point, `bool` has map data, `byte[]` map exploration bytes.
   - `string`: Player name.
   - `int64`: Player ID.
   - `string`: Start seed.
   - `bool`: `usedCheats` flag.
   - `int64`: Date created (Unix timestamp).
   - `bool`: `hasPlayerData` flag.
3. **Player Statistics (per difficulty slot)**:
   - `float[]`: 205+ numerical counters (Deaths, Kills, Crafts, Builds, Jumps, Distance Walked/Run/Sailed, Trees felled, Ore mined, Days survived, Max building height, Comfort, Fish caught, etc.).
   - `Dictionary<string, float>`: Known worlds & play time.
   - `Dictionary<string, float>`: Known world keys (global boss progression flags).
   - `Dictionary<string, float>`: Known console commands.
   - `Dictionary<string, float>[5]`: Specific enemy kills/hits/deaths tracking.
   - `Dictionary<string, float>`: Item pickup statistics.
   - `Dictionary<string, float>`: Item crafting statistics.
   - `Dictionary<string, float>`: Foraged/pickables statistics.
   - `Dictionary<string, float>`: Food eaten statistics.
   - `Dictionary<string, float>`: Building pieces placed statistics.
4. **Player Data Payload (`m_playerData`)**:
   - `int32`: PlayerData version (current: `34+`).
   - `float`: Current Health & Max Stamina.
   - `float`: Time since death.
   - `string`: Active Guardian Power (e.g. `GP_Eikthyr`, `GP_Elder`, `GP_Bonemass`, etc.) & cooldown timer.
   - **Inventory (`Inventory.Load`)**:
     - `int32`: Inventory format version (e.g. `110`).
     - `uint16`: Item count.
     - For each item:
       - `int32`: Durability (scaled by 0.01).
       - `byte`: Grid position X (0 to 7).
       - `byte`: Grid position Y (0 to 3).
       - `byte`: World level.
       - `byte`: Bitmask flags (PickedUp = 1, Equipped = 2, Quality = 4, Stack = 8, Variant = 16, Crafter = 32, PrefabHash = 64, CustomData = 128).
       - Conditional fields: Quality (`uint16`), Stack count (`uint16`), Variant index (`int32`), Crafter ID (`int64`), Crafter name (`string`), Prefab stable hash (`int32`), Custom data key-values (`Dictionary<string, string>`), Cheated item flag (`byte`).
   - **Crafting & Recipes**:
     - Known recipes (`List<string>`).
     - Known crafting stations & station levels (`Dictionary<string, int>`).
     - Known materials (`List<string>`).
   - **Compendium & Lore**:
     - Shown tutorials (`List<string>`).
     - Discovered unique items (`List<string>`).
     - Trophies collected (`List<string>`).
     - Discovered biomes (`List<string>`).
     - Known texts / Runestone lore (`Dictionary<string, string>`).
   - **Appearance**:
     - Beard style (`string`), Hair style (`string`).
     - Skin color (`Vector3` RGB), Hair color (`Vector3` RGB).
     - Player model / body type (`int32`).
   - **Active Food**:
     - Food item name (`string`), remaining duration (`float`), health bonus, stamina bonus, eitr bonus.
   - **Skills (`Skills.Load`)**:
     - Skills version (`int32`), count (`int32`).
     - For each skill: Skill ID (`int32`), Level (`float` 1-100), Accumulator / Progress to next level (`float`).
   - **Eitr & Stamina**:
     - Current Stamina, Max Eitr, Current Eitr.
     - Custom player key-value data.

---

## 3. Application Feature Roadmap

### Phase 1: Core Binary Engine & Data Models
- [x] Implement robust `ZPackage` / little-endian binary reader with variable-length 7-bit string and byte-array parsing.
- [x] Implement SHA-512 file integrity hash check.
- [x] Model all data structures:
  - `CharacterProfile` (name, ID, creation date, cheats, seed).
  - `CharacterStats` (205+ numerical stats mapped to human-readable names and categories).
  - `InventoryItem` (name/prefab hash, grid pos, stack, quality, durability, equipped, crafter).
  - `SkillEntry` (skill type enum, level, XP progress bar calculation).
  - `FoodBuff` (active food, remaining time, health/stamina/eitr contributions).
  - `WorldRecord` (world ID, spawn/logout/death coordinates, map markers).
  - `Compendium` (lore texts, known stations, biomes, fish species, trophies).
  - `Achievement` (all 30+ Valheim achievements evaluated from stats and world progression).
- [x] Implement Valheim string stable hash algorithm (`djb2` variant) to match prefab hashes to item names.
- [x] Build item database mapping (hash -> display name, icon path, category, max stack, base stats).

### Phase 2: File Discovery & Shell
- [x] Auto-detect Steam userdata and LocalLow Valheim character folders on both Windows and Linux.
- [x] Dropdown / quick-picker to switch between detected characters with one click.
- [x] "Open File..." file dialog + Drag-and-Drop support for custom `.fch` files.
- [x] "Open Folder" button to open the directory containing the active `.fch` character save file (selecting/highlighting the file in Explorer on Windows and opening the directory via `xdg-open`/`open` on Linux/macOS).
- [x] Quick reload button to refresh character data when a game session saves.
- [x] Read-only safeguard: file is opened in read-sharing mode (`FileShare.ReadWrite`), allowing the app to inspect files even while Valheim is running.

### Phase 3: Single-Window Dashboard Views
- [x] **Overview / Hero Tab**:
  - Viking portrait silhouette with customized hair/beard/skin color.
  - Character vitals (HP, Stamina, Eitr) with styled game-accurate status bars.
  - Active Guardian Power with icon and cooldown.
  - Active Food buffs showing remaining time and bar boosts.
  - Character metadata: Date created, days survived, total deaths, total play time, cheat status.
- [x] **Equipment & Inventory Tab**:
  - **Paper-Doll Equipment View**: Dedicated slots for Helmet, Chest, Legs, Shoulder/Cape, Utility (Megingjord/Wishbone), and Quick Hotbar (Slots 1–8).
  - **Grid Inventory View**: 8x4 bag grid faithfully matching the in-game inventory layout.
  - Item slots displaying item icon, quality star rating (★1–4), stack count, and durability bar.
  - Hover tooltip with rich stats (damage types, armor, block power, crafter name, custom flags).
- [x] **Skills & Progression Tab**:
  - List of all skills (Swords, Bows, Clubs, Polearms, Knives, Axes, Jump, Run, Sneak, Swim, Fishing, Woodcutting, Pickaxes, Blood Magic, Elemental Magic, Crossbows).
  - Skill level badge (1–100) and smooth progress bar showing percentage to next level.
  - Filter by Weapon skills vs Utility / Movement skills.
- [x] **In-Depth Statistics Explorer Tab**:
  - Grouped player stats explorer with difficulty deduplication (matching values deduplicated to highest difficulty; non-zero values preserved; all zeros displayed).
  - Multi-line stat card layout: displays top 3 difficulty values on individual lines (`Default: 42`, `Hard: 10`), with a `+X more...` indicator and comprehensive hover popup listing all 10 difficulty values.
  - Detailed item-level game statistics parsed directly from save file dictionaries:
    - *Items Crafted*: individual items crafted with exact counts (e.g. Iron Pickaxes, Bronze Axes, Flint Axes).
    - *Harvested & Foraged*: individual crops and wild plants picked (e.g. Carrots, Turnips, Barley, Flax, Mushrooms).
    - *Building Pieces Placed*: individual structures and crops planted (e.g. Carrot saplings planted, Wood floors, Portals).
    - *Food Consumed*: individual food items eaten (e.g. Sausages, Onion Soup, Cooked Meat).
    - *Enemy Kills by Type*: individual kills per enemy species (e.g. Greydwarfs, Skeletons, Trolls, Goblins).
    - *Items Picked Up*: individual items collected from the world.
  - Difficulty tier selector (view stats recorded under Default, Raw (All), Any, Casual, Easy, Very Easy, Hard, Very Hard, Hardcore, Hammer).
  - Categorized breakdown: Combat, Enemy Kills, Mortality, Exploration & Travel, Crafting & Building, Items Crafted, Building Pieces, Gathering & Agriculture, Harvested & Foraged, Food Consumed, Items Picked Up, General.
- [x] **Achievements & Lore Tab**:
  - Complete 55 achievement list with completion status and component part breakdowns.
  - Decoupled filter controls: Status selector (`All`, `In Progress`, `Completed`), Category / Biome selector, and `Show Hidden / Secret` toggle.
  - Secret achievements blur spoiler protection with hover peek and click-to-lock reveal.
  - Lore & Runestones: reader for all discovered text entries.
  - Discovered trophies and crafting stations list.
- [x] **Worlds & Map History Tab**:
  - Table of visited worlds, time spent in each world.
  - Known world keys (boss defeated flags: `defeated_eikthyr`, `defeated_gdking`, etc.).
  - Coordinates for last logout, bed spawn, and grave/death points.

### Phase 4: Search & Ergonomics
- [x] Global search bar: instantly highlights or filters inventory items, skills, stats, achievements, and lore.
- [ ] Copy character ID / seed to clipboard.
- [ ] Export character summary to JSON or Markdown for sharing.

### Phase 5: Build & Packaging Pipeline
- [x] Single executable compilation for Windows (`.exe`) with embedded resources and icons.
- [ ] Single executable compilation for Linux (ELF binary) with embedded resources.
- [ ] Stripped binary optimization (trimming unused symbols, compression).
- [ ] CI/CD GitHub Actions workflow for automated cross-platform builds.


---

## 4. Technology Stack Evaluation & Recommendations

To satisfy the strict constraints:
1. **Single executable file**
2. **Zero external runtime dependencies**
3. **Single window desktop application**
4. **Compiles for both Windows and Linux**

### Option A (Recommended): C# (.NET 9) + Avalonia UI
- **Language**: C# (.NET 9 is already installed on the machine).
- **GUI Framework**: [Avalonia UI](https://avaloniaui.net/) (v11+)
  - 100% cross-platform (Windows Win32/DirectX, Linux X11/Wayland via Skia).
  - Single-window desktop app architecture (`ClassicDesktopStyleApplicationLifetime`).
  - Supports modern dark themes, custom styling, animations, and high-DPI scaling.
- **Why it fits Valheim perfectly**:
  - Valheim is written in C# (Unity). The binary serialization format (`ZPackage`, `PlayerProfile`, `Player`, `Inventory`, `Skills`) was designed in C#.
  - Binary parsing logic can be ported with 100% fidelity directly from decompiled game assemblies with zero conversion friction.
- **Single-File Packaging**:
  - `dotnet publish -r win-x64 -c Release -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=true --self-contained true`
  - `dotnet publish -r linux-x64 -c Release -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=true --self-contained true`
  - Produces a single `.exe` on Windows (~35–45 MB trimmed) and a single binary on Linux with zero user installation requirements.
- **Asset Bundling**:
  - All icons, item images, fonts, and data tables embed directly into the assembly via `<EmbeddedResource>`.
- **Key Libraries**:
  - `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`
  - `CommunityToolkit.Mvvm` (clean MVVM reactive architecture)
  - `System.Text.Json` (built-in)

---

### Option B (Strong Alternative — Ultra-compact & Fast): Rust + egui / Slint
- **Language**: Rust (`cargo 1.100.0-nightly` is already installed).
- **GUI Framework**:
  - **`egui` + `eframe`**: Immediate-mode GUI. Compiles to a tiny native binary (~10–15 MB), runs with minimal RAM (<30 MB), renders via hardware acceleration (OpenGL / Vulkan / DirectX), zero system library dependencies.
  - Or **`Slint`**: Declarative UI toolkit designed for desktop and embedded apps, with smooth CSS-like styling and native look.
- **Single-File Packaging**:
  - Rust naturally outputs a single statically linked binary (`cargo build --release`).
  - Cross-compilation via `cross` or GitHub Actions produces native Windows `.exe` and Linux ELF binaries.
- **Asset Bundling**:
  - `include_bytes!` embeds all sprites and data tables directly into the binary at compile time.
- **Trade-off**: Requires rewriting the binary parser in Rust (straightforward using `byteorder` or `binrw`, but requires manual struct definitions).

---

### Option C: Go + Fyne
- **Language**: Go.
- **GUI Framework**: Fyne (Canvas / OpenGL).
- **Verdict**: Not recommended. Go is not currently installed on the host system; Fyne's default mobile-first layout engine makes custom dark Viking-themed gaming UIs difficult to build; Cgo requirements make cross-compilation between Windows and Linux more complex.

---

### Option D: Web Technologies (Tauri / Electron)
- **Verdict**: **Fails constraint**.
  - Tauri on Linux requires `webkit2gtk-4.0` / `webkit2gtk-4.1` packages installed on the host distribution, violating the "zero dependencies / standalone executable" rule.
  - Electron generates large multi-file directories (150MB+) requiring an installer or zip extraction, not a true standalone single binary.

---

## 5. Decision Matrix

| Criterion | C# + Avalonia UI (Recommended) | Rust + egui / Slint | Go + Fyne | C++ + Qt / ImGui |
| :--- | :--- | :--- | :--- | :--- |
| **Zero Runtime Dependencies** | **Yes** (Self-contained single file) | **Yes** (Static native binary) | **Yes** (Static binary) | Needs static Qt build |
| **Single Executable Output** | **Yes** (`PublishSingleFile=true`) | **Yes** (Default) | **Yes** (Default) | Complex linking |
| **Windows & Linux Support** | **Yes** (Native backends) | **Yes** (Native backends) | **Yes** | Toolchain setup needed |
| **Valheim Code Compatibility** | **100% (Direct C# port)** | High (Rewritten parser) | Medium | Medium |
| **Installed Toolchains on Host**| **.NET 9.0.202 ready** | **Rust nightly ready** | Missing | C++ missing from PATH |
| **UI Aesthetics & Styling** | **High** (XAML / Themes / Vector) | Medium / Game-like (`egui`) | Basic | Variable |
| **Binary Size** | ~35–45 MB (Trimmed) | ~10–15 MB | ~20–30 MB | ~15–30 MB |

---

## 6. Implementation Status & Milestones

- [x] **Stack Selected**: C# (.NET 9) + Avalonia UI 11.2 (MVVM).
- [x] **Core Binary Engine**: `ZPackage`, `ValheimHash` (djb2 stable hash), `FchParser` (v47+ SHA-512, 10 difficulties, inventory, player stats).
- [x] **Embedded Asset Database**: 6,064 localization keys, 2,368 prefab definitions, 245 rare creature drop rows, and full Valheim 1.0.21 achievement & upgrade tables compiled into standalone binary.
- [x] **Single-File Self-Contained Binary**: Windows `x64` standalone executable with zero external dependencies verified.
- [x] **7 UI Dashboard Tabs**: Overview, Equipment & Inventory (with Forge of Potential Oracle), Skills & Progression, Rare Drop Counters, Statistics Explorer, Achievements & Lore, Visited Worlds & Map Markers.

---

## 7. Completed Feature Tweaks & Enhancements (From Todo.md Archive)

1. **Overview Tab**:
   - [x] Fixed top metric summary cards (Total Play Time, Days Survived, Enemies Slain, Deaths, Items Crafted, Pieces Built) displaying 0 by avoiding empty difficulty slot overwrites.
   - [x] Crafting Stations display clean human-readable names as primary label (e.g. "Workbench", "Forge", "Galdr Table") and raw keys as secondary subtitle.
   - [x] Added distinct Viking rune/category icons for every station type alongside their current level badges.

2. **Equipment & Bag Tab**:
   - [x] Implemented in-game visual **8×5 inventory matrix** (Row 0 = Hotbar slots 1–8 with gold badges; Rows 1–4 = Bag slots), with interactive slot selection.
   - [x] Fixed durability progress bar overflow by applying fixed width and adding numeric percentage readouts (e.g. `100%`, `45%`).
   - [x] Replaced raw boolean `"True"` equipped text with stylized item category icons, runes, and glowing gold `[E]` equipped badges.
   - [x] Expanded Item Inspector detail pane to show quality stars, durability ratio, crafter name, cheated flag, custom data, and English flavor lore.

3. **Skills & Progression Tab**:
   - [x] Categorized skills into groups: *Weapons & Combat*, *Magic*, *Defense & Tactics*, *Tools & Gathering*, *Movement & Survival*, and *Crafting & Homestead*.
   - [x] Added instant search filter for skills.

4. **Statistics Explorer Tab**:
   - [x] Added dedicated search input at the top to filter across all 205+ player statistics in real-time.
   - [x] Filter by difficulty slot and statistic category.

5. **Achievements & Compendium Tab**:
   - [x] Added detailed part breakdowns for achievements showing completed components vs remaining tasks (e.g. which Forsaken bosses are slain vs left to conquer).
   - [x] Filter achievements by *Completed*, *In Progress*, *Bosses & Biomes*, *Survival & Combat*, *Building & Crafting*, and *Exploration & Travel*.
   - [x] Localized all Compendium Runestones, tutorials, and Vegvisir tablets to English (removed raw `$tutorial_...` and `$lore_...` tags) and stripped Unity markup tags.
   - [x] Added instant search filter for lore runestones and tutorials.

6. **Visited Worlds & Map Markers Tab**:
   - [x] Fixed world play times displaying `0.0 hrs` by parsing `knownWorlds` play times and cross-referencing with discovered local/steam `.fwl` world headers.
   - [x] Correlated world UIDs to actual world names (e.g. `TheOneWorld`, `Vermund2`).
   - [x] Implemented map marker / pin parser from compressed minimap byte stream, extracting 370+ player pins with coordinates, pin types, localized names, and checked status.
   - [x] Added map pin search and pin type filter (Portals, Bases, Crypts, Boss Altars, Deaths, Campfires).

7. **General & UX Polish**:
   - [x] Added file monitoring via `FileSystemWatcher` with debounced auto-reload when Valheim saves to disk.
   - [x] Added character saves search with diacritic/accent normalization (e.g. fuzzy matching characters with accents).
   - [x] Converted all readouts, labels, statistics, coordinates, and lore texts to `SelectableTextBlock` for easy copy/pasting.

---

## 8. Latest Feature Tweaks & Enhancements (From Todo.md Archive — Round 2)

1. **Crafting Stations Visual Level Indicators**:
   - [x] Implemented Station Level Pips: renders filled icons (`[★]`) for currently unlocked levels and empty outline placeholder icons (`[☆]`) for remaining levels up to the station's max level.
   - [x] Accurately mapped Valheim station max tiers (Workbench = 5, Forge = 7, Cauldron = 5, Black Forge = 4, Galdr Table = 3, Artisan Table / Stonecutter = 1).
   - [x] Clear textual indicator: `Level X / Max` badge for stations with upgrades, and `Level 1` / `Unlocked` for single-tier stations.

2. **Equipment & Bag Tab**:
   - [x] Resolved runtime crash (`InvalidCastException`) when clicking the Equipment tab caused by boolean converters bound to `BorderBrush` and `Background`.
   - [x] Replaced with safe ViewModel color properties (`SlotBorderBrush`, `SlotBorderThickness`, `SlotBackground`).

3. **Skills & Progression Tab Tile Grouping & Color Coding**:
   - [x] Color-coded each skill card by skill type / category:
     - *Weapons & Combat*: Crimson red theme (`#201215` bg, `#8B2222` border, `#EF4444` bar, `⚔️` rune).
     - *Magic*: Arcane purple theme (`#1B1226` bg, `#7E22CE` border, `#A855F7` bar, `🔮` rune).
     - *Defense & Tactics*: Cobalt blue theme (`#0F1A26` bg, `#0369A1` border, `#0EA5E9` bar, `🛡️` rune).
     - *Tools & Gathering*: Bronze timber theme (`#221A0F` bg, `#B45309` border, `#F59E0B` bar, `⛏️` rune).
     - *Movement & Survival*: Forest emerald theme (`#10221A` bg, `#047857` border, `#10B981` bar, `🏃` rune).
     - *Crafting & Homestead*: Forge hearth theme (`#24160F` bg, `#C2410C` border, `#F97316` bar, `⚒️` rune).
   - [x] Skills are grouped and ordered by skill category, then by level descending.

4. **Statistics Explorer Tab Tile Grouping & Color Coding**:
   - [x] Color-coded each stat card with custom background, border, category rune, and value color:
     - *Combat*: Crimson theme (`⚔️`, `#FCA5A5` value).
     - *Mortality*: Amethyst death theme (`💀`, `#F0ABFC` value).
     - *Exploration & Travel*: Deep ocean blue theme (`🧭`, `#BAE6FD` value).
     - *Crafting & Building*: Hearth orange theme (`🔨`, `#FED7AA` value).
     - *Gathering & Agriculture*: Forest emerald theme (`🌾`, `#A7F3D0` value).
     - *General*: Viking slate theme (`📜`, `#F7CA6D` value).
   - [x] Stats are grouped and ordered by category sort order, then alphabetically.

5. **Achievements with Detailed Green & Red Parts Breakdown**:
   - [x] Color-coded parts breakdown: every completed component renders in a green badge with checkmark (`[✓]`), while incomplete components render in a red badge with cross (`[✗]`).
   - [x] *Master Angler*: Explicitly checks and displays all 12 Valheim fish species (Perch, Pike, Tuna, Tetra, Trollfish, Giant Herring, Grouper, Coral Cod, Anglerfish, Northern Salmon, Magmafish, Pufferfish) with exact catch counts.
   - [x] *Bane of Beasts (Enemy Slayer)*: Parsed enemy kill statistics from save payload; displays specific enemy species slain (Greydwarfs, Trolls, Skeletons, Draugr, Wolves, Fulings, Seekers, Gjall, etc.) with exact kill counts and green/red status.
   - [x] *A Thousand Ways to Die (Mortality)*: Displays breakdown across all 13 mortality causes (falling tree, fall, drowning, freezing, burning, poison, smoke, world edge, incinerator, etc.) in green/red chips.
   - [x] *Forsaken Slayer*: Displays all 7 Forsaken bosses with individual slain vs alive status chips.

6. **Map Markers Metadata, Distance & Sorting**:
   - [x] Added Creator Metadata: displays whether each map marker was placed by the local player (`"You (Local Player)"` / `"My Marker"` green badge) or was shared by another player (`"Shared by {Author}"` purple badge).
   - [x] Distance Calculation: dynamically calculates horizontal Euclidean distance to each marker from a selectable reference point:
     - *Player Logout Location* (Default)
     - *Player Bed / Spawn Point*
     - *World Origin (0,0,0)*
   - [x] Multi-criteria Sorting: sort map markers by:
     - *Distance: Closest First* (Default)
     - *Distance: Farthest First*
     - *Name (A - Z)*
     - *Marker Type*
     - *Checked Status*
     - *Creator (My Pins First)*

7. **Official In-Game Achievement Icons**:
   - [x] Extracted and bundled official high-resolution (256×256) Valheim game achievement artwork for all 55 achievements into `Assets/Achievements/`.
   - [x] Zero-dependency embedded assets: automatically included into standalone executable via `<AvaloniaResource Include="Assets\**" />`.
   - [x] Memory-efficient caching via `AchievementIconService` with instant resource stream decoding and disk fallback.
   - [x] Visual badge styling: 48×48 rounded game icon with gold border and 100% opacity for completed achievements; dimmed 72% opacity and muted border for in-progress achievements.
   - [x] Seamless spoiler protection: secret achievements blur the icon with Gaussian `BlurEffect Radius="7"` until revealed or hovered, with fallback rune/symbol support.

8. **Stats Name Markup Cleanup & Performance Optimization**:
   - [x] Stripped raw Unity rich text formatting tags (such as `<color=orange>...</color>`) from localized enemy names and item statistics across `ItemDatabase`, `FchParser`, and `AchievementEvaluator`.
   - [x] Performance optimization: cached 10-difficulty aggregated statistics (`_cachedAllDifficultyStats`), eliminating redundant LINQ groupings across 3,600+ stats during searching and filtering for snappy zero-lag search.

9. **Odin is Pleased (Miniboss Achievement) Accurate Evaluation**:
   - [x] Mapped all 3 Hildir minibosses (Brenna, Geirrhafa, Zil & Thungr) with multi-source fallback checking across:
     - Direct kill counters: `$enemy_skeletonfire` (Brenna), `$enemy_fenringcultist_hildir` (Geirrhafa), `$enemy_goblinbrute_hildircombined` / `$enemy_goblin_hildir` (Zil & Thungr).
     - Known world keys: `bosshildir1`, `bosshildir2`, `bosshildir3`.
     - Compendium trophies: `TrophySkeletonHildir`, `TrophyCultist_Hildir`, `TrophyGoblinBruteBrosBrute`.
   - [x] Correctly evaluates Brenna, Geirrhafa, and Zil & Thungr as slain and unlocks `Odin is Pleased` (3/3).

10. **Statistics Explorer UI Virtualization & Search Optimization**:
   - [x] Implemented `VirtualizingWrapPanel` (`Controls/VirtualizingWrapPanel.cs`) with `EffectiveViewportChanged` tracking and warm container recycling (~21–30 realized containers instead of 1,450+ cards), cutting cold tab load from ~4s down to ~73ms (~27ms warm).
   - [x] Flattened stat card template (inline top-3 difficulty rows instead of nested `ItemsControl`), cached `ImmutableSolidColorBrush` instances per category, and made multi-line tooltip generation lazy on hover.
   - [x] Pre-computed and pre-sorted `AllDifficultyStats`, `StatsByDifficulty`, and composite `SearchText` indexes on the background thread in `FchParser`, with `[GeneratedRegex]` markup/word splitting.
   - [x] Replaced per-item `ObservableCollection` thrashing with single-notification list swaps, 55ms debounced multi-word search, a built-in search clear button, and automatic scroll-to-top on filter changes.

11. **Color-Coded Toggleable Category Filter Chips (Stats, Skills & Achievements)**:
   - [x] Replaced single-select category dropdowns across **Statistics Explorer** (12 categories), **Skills & Progression** (6 categories), and **Achievements & Lore** (6 categories) with multi-select toggleable `CategoryFilterChip` pills (`Models/CategoryFilterChip.cs`) plus quick `All` / `None` bulk actions.
   - [x] Color-coded every category toggle chip (background, border, rune icon, and accent foreground) using shared cached `ImmutableSolidColorBrush` palettes matching the tile cards in each tab, and added matching category color-coding to `AchievementItem` cards and badges.
   - [x] Removed unused biome entries (`Meadows`, `Black Forest`, `Swamp`, `Mountains`, `Plains`, `Mistlands`, `Ashlands`, `Ocean & World`) and redundant `Hidden / Secret` dropdown entry from the Achievement category filters.

12. **Valheim 1.0 Crafting Station Max Levels & Level Pips Fix**:
   - [x] Fixed `$piece_meadcauldron` (*Mead Ketill*) falsely matching `cauldron` and showing `1 / 5` pips; gave it its own `🍯` icon and single-tier max level (`Level 1 / 1`).
   - [x] Updated all crafting station max level caps to match Valheim 1.0 / Deep North game data: *Workbench* = 5, *Forge* = 7, *Cauldron* = 7 (incl. *Smoker*), *Black Forge* = 6 (incl. *Smith's Aprons*), *Galdr Table* = 5 (incl. *Standing Loom*), *Artisan Table* = 2 (incl. *Artisan Press*), and single-tier stations (*Mead Ketill*, *Food Preparation Table*, *Stonecutter*, *Forge of Potential*) = 1.
   - [x] Standardized `CraftingStationItem.LevelDisplay` (`Level X / Max` with `EffectiveMaxLevel = Math.Max(MaxLevel, Level)`), cached `ImmutableSolidColorBrush` pip colors, and added unlocked/locked pip tooltips.

13. **Rare Creature Drop Counters Tab, Forge of Potential Oracle & Valheim 1.0.21 Save Parser / Achievement Upgrades**:
   - [x] **New `🎲 Drop Counters` Tab**: Parses `m_pseudoDropCounters` (`pVer >= 34` / Valheim 1.0.20+) and computes exact 32-bit Mono counter keys (`stable_hash(item) + (int)((double)finalChance * 1000.0)`) and first-drop guarantees (`K = (int)(1.0 / finalChance * 2.0)`) across all 129 creatures and 245 counter-eligible rare drop rows (`≤ 10%` rate). Includes KPI cards (*Saved Counters*, *Next Kill Guaranteed*, *Imminent ≤ 5 Kills*), legacy save / `NoPseudoDrops` world-key warning banner, Scope / Stars / Biome / Sort selectors, color-coded category chips (*Trophies*, *Moulds & Keys*, *Gems & Treasure*, *Materials & Food*), shared-counter peer tooltips, and both free-text and dot-filter syntax (`greyd.troph`, `Wolf.1`, `krigen.1.mold`, `.coins`, wildcards `*`) rendered via `VirtualizingWrapPanel`.
   - [x] **Forge of Potential Upgrade Oracle (Equipment & Bag Inspector)**: Parses `m_itemUpgradeSeeds` (`pVer >= 34`) and replays Valheim's exact Unity `xorshift128` PRNG (`seed + stable_hash(playerName)`) to display whether an item has a saved seed, its immediate next roll (`▲ UPGRADE +1 ★`, `● UNCHANGED`, or `✖ DESTROYED`), consecutive safe upgrades, next 12 deterministic attempts, and predicted peak quality (`★5`–`★10`) before breaking.
   - [x] **Valheim 1.0.21 Achievement Evaluator Overhaul**: Evaluates achievements strictly from Valheim's uncheated difficulty buckets (`Bucket 1 = Any`, `Bucket 6 = Default`, `Bucket 7 = Hard`, with `Bucket 0` fallback only for pre-v46 saves) and exact 1.0.21 checklists embedded in `Assets/achievement_lists.json`: all 8 bosses (incl. *Kall Fimbulbringer* `$enemy_frozenking_p3`), *The Pugilist* (`enemyStats[1]` unarmed kills), all 5 minibosses (incl. *Lord Reto*), *The Fisherman* (reeled-in `PickablesHarvested`), all 16 *Ways to Die*, all 10 *Tree-Variety Deaths* (`TreeFir`..`TreeSnowPine`), *The Artisan* (414), *The Blacksmith* (145), *The Master Chef* (82), *The Gourmet* (96), *The Carpenter* (394), *The Hunter* / *Master Hunter* (108), *The Trophy Collector* (69), capped *The Forager* (`min(berries,250) + min(mushrooms,250)`), and post-pass Milestones (*Child of Odin*, *Kings and Queens*, *The Most Worthy*), with missing-first biome-tagged parts and instant expand/collapse previews.
   - [x] **Binary & Discovery Fixes + Localization Enrichment**: Fixed `ZPackage.ReadNumItems()` to Valheim's 1-or-2-byte big-endian format, reclassified `StatNames[193..202]` as tree-variety deaths under *Mortality*, added Linux Debian Steam discovery path (`~/.steam/debian-installation/userdata`), enforced `FileShare.ReadWrite` stream opening on `.fwl` world headers, and enriched 543 Ashlands/Deep North display names & categories in `Assets/items.json` + `Assets/localization_en.json`.

14. **Open Character Save Folder Button**:
   - [x] Added **`📂 Open Folder`** button to the Top App Bar (`Views/MainWindow.axaml` / `OpenSaveFolderCommand`) with a dynamic tooltip showing the resolved save folder path.
   - [x] Opens the active character's `.fch` folder in the OS file manager (`explorer.exe /select,"..."` on Windows to highlight the save file directly, `xdg-open` on Linux, and `open -R` on macOS), with fallback to discovered default Valheim character folders when no save is loaded.

15. **Build Resources Planner Tab (`🧱 Build Resources`)**:
   - [x] Bundled all **540** Valheim 1.0.21 buildable pieces with resource costs into `Assets/build_pieces.json` (*Hammer*: 394 incl. 7 seasonal pieces, *Cultivator*: 22, *Hoe*: 5, *Serving Tray*: 119) with localized & disambiguated names, authentic categories (*Building*, *Heavy Build*, *Crafting*, *Furniture*, *Misc*, *Farming & Terrain*, *Feasts & Platters*), crafting stations, progression biomes, non-teleportable flags, and exact inventory prefab mappings (plus enriched 40 food/seed/feast-material entries in `Assets/items.json`).
   - [x] Added **3-column `🧱 Build Resources` tab** (`Views/MainWindow.axaml`, `Models/BuildPlannerModels.cs`, `ViewModels/MainViewModel.cs`):
     - **Find & Add Build Pieces**: Multi-word diacritic-insensitive search across piece names, prefabs, stations, biomes, and ingredient names; Tool, Station, Biome, and Sort dropdowns; color-coded `CategoryFilterChip` pills; live `[×N in list]` badges; and `+1` / `+5` / `+10` quick-add buttons.
     - **Selected Pieces**: Editable quantity input with `-10`, `-1`, `+1`, `+10`, remove (`✕`), `🗑 Clear All`, and live per-piece resource subtotals.
     - **Total Resources**: Automatically sums shared materials across all selected pieces, highlights `🚫 No Portal` metals/ores, compares live against the loaded character's bag (`✓ In Bag` vs `Missing N`), shows per-piece breakdown tooltips, and provides one-click **`📋 Copy List`** clipboard export.

16. **Saved Build Plans & Presets (Reuse, Append, Export & Import)**:
   - [x] Created `Services/BuildPlanStorageService.cs` and `Models/BuildPlannerModels.cs` (`SavedBuildPlan`, `SavedBuildPieceRecord`) with local persistence in `%LOCALAPPDATA%/ValheimCharacterApp/saved_build_plans.json`.
   - [x] Built-in starter templates: *Portal Outpost*, *Viking Longhouse*, *Smelting Hub*, and *Comfort 17 Quarters*.
   - [x] Added Saved Plans Toolbar to the Build Resources tab:
     - Dropdown selector displaying plan titles, total piece counts, and type counts.
     - **`Load`**: Replaces current selection with the saved plan and immediately calculates total resources and bag coverage.
     - **`+ Add`**: Appends the saved plan's pieces to the existing selection.
     - **`💾 Save`**: Saves current pieces under a custom plan name or updates an existing plan.
     - **`✕`**: Deletes a saved plan with confirmation notice.
     - **`📤 Export` / `📥 Import`**: Save and load build plans to/from `.json` files via system file dialogs for backup and sharing.

17. **Crafting Station Upgrades Quick-Add & Missing Station Requirements Assistance**:
   - [x] **Missing Station Requirements Assistance**:
     - Automatically scans all selected build pieces for required crafting stations (*Workbench*, *Stonecutter*, *Forge*, *Black Forge*, *Artisan Table*, *Galdr Table*).
     - Highlights missing required station pieces with amber alert badges both in the **Required Stations** KPI card and in a dedicated **Missing Required Stations** quick-add banner above the selected pieces list.
     - Provides one-click buttons (`[+1 StationName]` and `[+ Add All]`), plus inline alerts on every individual piece card requiring that station (e.g. `⚠️ Requires Stonecutter in build [+ Stonecutter]`).
     - Fully handles chained dependencies (e.g. adding *Stone Wall* needs *Stonecutter*, and *Stonecutter* needs *Workbench*).
   - [x] **Station Upgrades / Extensions Quick-Add**:
     - Maps all 25 station extensions across *Workbench* (Chopping Block, Tanning Rack, Adze, Tool Shelf), *Forge* (6 extensions), *Cauldron* (6 extensions), *Black Forge* (5 extensions), *Galdr Table* (4 extensions), and *Artisan Table* (Artisan Press).
     - When any crafting station is in the selected pieces list, reveals an interactive upgrades panel both on the station's card and in a dedicated **Station Upgrades Available** toolbar banner.
     - Shows real-time inclusion status (`✓ Included` vs `+ UpgradeName`), tooltips with material costs, and a one-click **`+ Add All Missing`** button to instantly upgrade stations to maximum tier.








18. **Drop Counters Catalog Disambiguation & Shared Counter Scope Filtering**:
   - [x] **Disambiguated Variant & Archer Prefabs**:
     - Renamed `Draugr_Ranged` from generic `"Draugr"` to `"Draugr Archer"` and `GoblinArcher` to `"Fuling Archer"` in `Assets/drop_counters.json`.
     - Explicitly tagged dungeon spawn variants as `(Sleeping)` (`Draugr (Sleeping)`, `Draugr Archer (Sleeping)`, `Draugr Elite (Sleeping)`, `Bear (Sleeping)`, `Ghost (Sleeping)`, `Troll (Sleeping)`).
     - Stripped raw Unity rich text `<color=orange>` tags on Hildir mini-bosses (`Brenna`, `Lord Reto`, `Geirrhafa`, `Zil & Thungr`, `Thungr`, `Zil`).
   - [x] **Scope Filter Deduplication & Alignment**:
     - In `Services/DropCounterService.cs`, updated canonical ranking order so base melee enemies (`Draugr`) have higher canonical rank than archers (`Draugr_Ranged`) and internal sleeping prefabs.
     - In `ViewModels/MainViewModel.cs`, updated `"Guaranteed Next Kill"`, `"Imminent (≤ 5 Kills)"`, and `"Unstarted Only"` scopes to filter by unique primary counter keys (`d.IsPrimaryForCounterKey`), ensuring displayed card counts match the KPI summary headers (`⚡ NEXT KILL GUARANTEED` and `⚡ IMMINENT ≤ 5 KILLS`) with no duplicate cards.
     - Added explicit `"Guaranteed (All Creatures)"` and `"Imminent (All Creatures)"` scope options for players who want to inspect all creature variants eligible to advance or claim a shared drop counter.
   - [x] **Pruned 22 Internal World-Generator & Dungeon Clone Prefabs**:
     - Removed 9 redundant skeleton spawner variants (`Skeleton_Meadows`, `Skeleton_Meadows_noarcher`, `Skeleton_Mountains`, `Skeleton_Mountains_noarcher`, `Skeleton_NoArcher`, `Skeleton_Swamps`, `Skeleton_Swamps_noarcher`, `Skeleton_DeepNorth`, `Skeleton_aspect`), reducing standard skeleton cards from 19 down to exactly 2 legitimate cards (`0★ Base` at 10% and `1★` at 20%), plus distinct mini-boss/variant cards (`Rancid Remains` and `Brenna`).
     - Removed 6 sleeping dungeon ambush prefabs (`Bjorn_sleeping`, `Draugr_sleeping`, `Draugr_Ranged_sleeping`, `Draugr_Elite_sleeping`, `Ghost_sleeping`, `Troll_sleeping`), 4 dungeon chest duplicate clones (`_nochest`), and internal clones (`BlobAspect`, `Leech_cave`, `Morgen_NonSleeping`).
     - Preserved all 144 out of 144 unique Valheim drop counter keys with 100% fidelity.
   - [x] **Comprehensive Audit & 100% Unique Creature Names**:
     - Audited all remaining creatures in `Assets/drop_counters.json` to ensure zero duplicate creature names across the entire database.
     - Disambiguated Dvergr mage variants (`Dvergr Fire Mage`, `Dvergr Ice Mage`, `Dvergr Support Mage`), Dvergr biome variants (`Dvergr Rogue (Ashlands)`), Deep North frozen variants (`Frozen Greydwarf`, `Frozen Greydwarf Shaman`), giant weapons (`Krigen (Dual Wield)`), and lantern bearers (`Elaking (Lantern)`).
     - Pruned redundant internal spawner clones (`TheHive`, `Bat_Swamp`, and legacy `Ghost_old`).
     - Result: 0 duplicate display names remain across the entire database, with all 144 drop counter keys 100% intact.

19. **Unified Drop Counter Star Tier Grouping (One Card Per Creature Drop)**:
   - [x] **Multi-Tier Unified Card Architecture**:
     - Introduced `DropCounterTierItem` in `Models/DropCounterItem.cs` to represent each star level (`0★ Base`, `1★`, `2★`) with its exact chance, first-drop guarantee, saved counter, live countdown status, progress percentage, and color-coded status badges.
     - Added `Tiers` collection and multi-tier summary properties (`HasNextKill`, `HasImminent`, `HasStarted`, `BestKillsRemaining`, `ActiveTiersCount`, `StarRangeDisplay`, `HeaderStatusText`) to `DropCounterItem`.
     - Cards containing a guaranteed drop illuminate with the glowing green Next Kill theme and top-right `⚡ NEXT KILL` badge; cards with imminent drops display amber borders.
   - [x] **Precomputed Grouped Drop Table**:
     - In `Services/DropCounterService.cs`, precomputed `Profile.GroupedDropCounters`, collapsing 218 individual drop rows into **106 clean, unified cards** (e.g. Skeletons show 0★ and 1★ together; Greydwarfs show 0★, 1★, and 2★ together; Krigen shows all 3 mold tiers on a single card).
   - [x] **Toolbar Toggle & Dynamic Filtering**:
     - Added a `Group Stars` checkbox in the Drop Counters toolbar (default: ON) allowing players to toggle between compact grouped cards (106 cards) and individual star cards (218 cards).
     - Enhanced Scope, Star, Biome, and dot-notation search filters in `ViewModels/MainViewModel.cs` to filter seamlessly across grouped tiers.
   - [x] **Redesigned Card UI Layout (`Views/MainWindow.axaml`)**:
     - Modernized card template (`VirtualizingWrapPanel ItemWidth="385" ItemHeight="165"`) featuring category rune, item name, overarching status badge, creature & biome pill, compact star tier rows with mini progress bars and countdown badges, and shared peer footers.


20. **GitHub Release Setup & Documentation**:
   - [x] **GitHub Actions Automated Release Workflow (`.github/workflows/release.yml`)**:
     - Configured automated release packaging triggered on version tags (`v*`) or manual `workflow_dispatch`.
     - Sets up .NET 9 SDK on Windows, publishes standalone single-file binary with native libraries bundled (`Option 2`), packages into `ValheimCharacterVault-win-x64.zip`, and automatically attaches both the zip and standalone `.exe` to a GitHub Release via `softprops/action-gh-release@v2`.
     - Supports manual dispatch testing with artifact uploads via `actions/upload-artifact@v4`.
   - [x] **Comprehensive Project Documentation (`README.md`)**:
     - Complete feature breakdown with icons for Overview, 8×5 Inventory, Forge of Potential Oracle, Skills, Drop Counters with Star Grouping, Build Resources Planner with station upgrades, Achievements & Lore, World Explorer, and Save Folder Access.
     - Documented Safe Read-Only Guarantee, zero-dependency standalone execution, prerequisites, and build/publish instructions for Option 2.
     - Added dedicated Sources, References & Acknowledgements section crediting and thanking upstream projects and open-source references (Melichor/ValheimSaveParser, jensbrak/Norn, Valheim-Modding/Jotunn, Avalonia UI, CommunityToolkit, and Iron Gate Studio).
   - [x] **PowerShell Publish Automation Script (`scripts/publish.ps1`)**:
     - Single-command local release publisher running Option 2 (`dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`) and reporting output paths and binary size.
   - [x] **License**: Added standard permissive MIT `LICENSE` file.
   - [x] **Automated Version Increment & Publishing Script (`scripts/release.ps1`)**:
     - One-command automated release publishing: inspects latest tag (`v1.0.1`), computes increment (`patch` / `minor` / `major` or explicit `-Version`), builds standalone release executable, packages `.zip`, pushes git tag, and publishes GitHub Release with assets and release notes via `gh`.


21. **World Map Exploration Fog-of-War Mask Viewer (`🌍 Visited Worlds & Map Pins`)**:
   - [x] **Map Exploration Binary Decoding (`Services/FchParser.cs` & `Models/WorldMapData.cs`)**:
     - Parsed per-world compressed `mapBytes` blobs (`mapVer >= 7` GZip decompression).
     - Decoded the $2048 \times 2048$ exploration grids ($4,194,304$ bytes each):
       - `Explored`: direct character exploration.
       - `ExploredOthers`: shared Cartography Table exploration (`mapVer >= 5`).
     - Computed exact coverage metrics strictly within the playable world boundary ($R \le 10,500\text{ m} / 12\text{ m/px} = 875\text{ px}$, $2,405,197$ total playable tiles) to report precise discovered tile counts and coverage percentages.
   - [x] **High-Performance Disc Rasterizer (`Services/WorldMapRenderer.cs`)**:
     - Fast unsafe direct-memory rasterizer (~16 ms per 4.2-megapixel disc render) into an Avalonia `WriteableBitmap`.
     - Circular boundary mask (transparent margin outside world edge radius), subtle golden world rim outline, deep Norse charcoal/obsidian fog of war, warm illuminated parchment-gold for own exploration, and runic cyan/blue for cartography table sharing.
     - Implemented coordinate conversion helper `WorldToNormalized` mapping world coordinates $(X, Z)$ to normalized image space with vertical axis inversion (`imageRow = size - 1 - y`).
   - [x] **Interactive Vector Markers Overlay (`Models/WorldMapMarkerItem.cs`)**:
     - Overlaid key player points (Bed Spawn, Last Logout, Grave/Death, Home/Waystone) and custom map pins on top of the map image via a normalized $1000 \times 1000$ canvas inside an Avalonia `Viewbox`.
     - Provided rich hover tooltips displaying marker rune icons, names, types, and exact in-game $(X, Y, Z)$ coordinates.
   - [x] **Integrated UI & View Modes (`Views/MainWindow.axaml` & `ViewModels/MainViewModel.cs`)**:
     - Updated Visited Worlds tab with three versatile view modes: `⚲ Split View` (side-by-side Map and docked Pin List), `🧭 Full Map` (maximized map canvas), and `📍 Pins List` (full-width pin table).
     - Added real-time exploration KPI badges in world cards and top toolbar (`🧭 X% Discovered`, `🗺️ +Y% via Cartography`).
     - Interactive toggles for Cartography Shared data, Key Points, and Pin overlays with live filtering based on pin search queries.


22. **Interactive World Map Pan & Zoom, Point Picking & Coordinate Distance Inspector**:
   - [x] **Cursor-Centered Zoom & Drag Panning (`Controls/WorldMapViewer.cs`)**:
     - Created custom high-performance interactive Avalonia panel with smooth mouse-wheel zooming centered around the cursor: the content point directly under the pointer remains fixed on-screen during zoom transitions ($T_{new} = P - (P - T_{old}) \cdot (S_{new} / S_{old})$).
     - Fluid pointer drag-to-pan with cursor state transitions (`Cross` on hover, `SizeAll` during active pan drag).
     - Floating on-map glass HUD controls: Zoom In `[+]`, Zoom Out `[-]`, and Full Extent `[⛶ Full]` with live zoom percentage indicator and real-time world coordinate tracker (`X: ..., Z: ... (Dist: ...m)`).
   - [x] **Inverse Coordinate Mapping & Arbitrary Point Picking (`Services/WorldMapRenderer.cs`)**:
     - Added exact inverse transformations `NormalizedToWorld(normX, normY)` and `CanvasToWorld(canvasX, canvasY, canvasSize)` converting user clicks on the canvas back into true 3D Valheim world coordinates.
     - Click detection (pointer movement $< 5\text{px}$) triggers point picking anywhere on the map disk.
   - [x] **Bidirectional Selection & Visual Beacon Reticle (`Models/SelectedMapPoint.cs` & `Views/MainWindow.axaml`)**:
     - Rendered an on-map selection beacon reticle (`🎯`) at the exact target location with a glowing Norse gold indicator.
     - Clicking any map marker or pin in the list selects it, centers the map viewer, and updates the beacon.
   - [x] **Selected Point Inspector Card (Top of Pins Column & Full Map View)**:
     - Prominently anchored at the very top of the pins list (and bottom-left floating HUD in Full Map view).
     - Displays location title, category/type badge, exact $(X, Y, Z)$ coordinates, `🎯 Center on Map` button, and `✕` deselect button.
     - Live distance matrix displaying real-time Euclidean distances in meters to:
       - `🌐 Origin (0,0)`
       - `🛏️ Bed / Spawn Point`
       - `🚪 Last Logout Location`
       - `💀 Grave / Death Location`
       - `🏠 Home / Waystone Point`
   - [x] **Safe Direct Model Command Binding**:
     - Exposed `SelectCommand` directly on `WorldMapMarkerItem` and consolidated map layers under a single root canvas inside `WorldMapViewer`, preventing runtime type resolution failures (`ArgumentException: Unable to resolve type vm:MainViewModel`) when instantiating marker button templates in compiled Avalonia XAML upon switching to the Map tab.
   - [x] **Center-Preserving Window Resize**:
     - Updated `WorldMapViewer.ArrangeOverride` to calculate viewport dimension deltas ($\Delta W / 2, \Delta H / 2$) during window resize and adjust `PanOffsetX` and `PanOffsetY` proportionally, ensuring the content point at the center of the viewport remains anchored in the center regardless of zoom level or window dimensions.
   - [x] **Constant Marker Size on Zoom**:
     - Added `MarkerScaleTransform` (`ScaleTransform(1/ZoomScale, 1/ZoomScale)`) dynamically updated by `WorldMapViewer.ApplyTransform()` and applied to both `WorldMapMarkerItem` borders and the `SelectedMapPoint` selection reticle with `RenderTransformOrigin="50%,50%"`.
     - Markers and selection beacon reticles remain a crisp, constant physical screen size ($20\text{px}$ for markers, $28\text{px}$ for beacon) across all zoom levels while remaining anchored to their exact in-game world coordinates.
    - [x] **Exploration Layering & Color Order Correction (`Services/WorldMapRenderer.cs`)**:
      - Fixed `Bgra8888` `uint` color constants which had inverted Red and Blue channels due to manual byte swapping on little-endian architecture:
        - `ExploredOwnColor`: Restored to warm parchment-gold `0xFFD8A04D` (`#D8A04D`, R=0xD8, G=0xA0, B=0x4D) matching the UI legend.
        - `ExploredOthersColor`: Restored to runic cyan / sea blue `0xFF3898D8` (`#3898D8`, R=0x38, G=0x98, B=0xD8) matching the UI legend.
        - `UnexploredFogColor`: Restored to obsidian charcoal `0xFF131518` (`#131518`).
        - `WorldRimColor`: Restored premultiplied Viking bronze `0xA055371E`.
      - Ensured personal player exploration is rendered on top of the shared cartography table layer: any cell explored personally (`explored[idx] != 0`) is painted with `ExploredOwnColor` (Gold), while cells known only through the cartography table (`exploredOthers[idx] != 0`) remain in the background in `ExploredOthersColor` (Cyan).
    - [x] **Marker Hover Selection Indicator Scaling Fix (`Views/MainWindow.axaml`)**:
      - Moved `RenderTransformOrigin="50%,50%"` and `RenderTransform="{Binding MarkerScaleTransform}"` directly onto the marker `Button` element (`Classes="map-marker"`) instead of the child `Border`.
      - Suppressed Avalonia's unstyled default `Button:pointerover` content presenter background, which previously expanded to $80\times 80\text{px}$ (4x the marker's size) at 4x zoom due to unscaled button bounds inside the zoomed canvas.
      - Styled a dedicated, crisp circular hover overlay (`Border.marker-hover`) with smooth opacity transitions (`DoubleTransition`), perfectly matching the $20\text{px}$ marker badge geometry across all zoom scales without oversized square artifacts.
- [x] **Milestone 23: Columnar Character Picker Dropdown (Name, Last Save, Cloud/Local)**:
    - [x] **Cloud vs. Local Save Classification (`Services/CharacterFileService.cs`)**:
      - Extended `CharacterFileEntry` with `IsCloud`, `LastSaveDisplay`, `StorageLabel`, styled badge properties (`☁ Cloud` vs `💻 Local`), and detailed `TooltipText`.
      - Tagged Steam Cloud (`userdata/<id>/892970/remote/characters`) saves as `Cloud` and local `IronGate/Valheim/characters*` saves as `Local` across Windows and Linux discovery paths.
    - [x] **Aligned 3-Column Dropdown & Selection Template (`Views/MainWindow.axaml`, `ViewModels/MainViewModel.cs`)**:
      - Replaced the single-line character dropdown with a 3-column `Grid` layout (`Name` | `Last Save` | `Cloud/Local`) with stretched `ComboBoxItem` alignment, monospace timestamp formatting (`yyyy-MM-dd HH:mm`), and color-coded Cloud/Local pills.
      - Added a compact `SelectionBoxItemTemplate` for the closed dropdown and expanded fuzzy search filtering to also match `"cloud"` and `"local"`.
- [x] **Milestone 24: Accurate Remote Server World-Name Correlation (`Services/FchParser.cs`)**:
    - Fixed an issue where remote/friend server names from `m_knownWorlds` (such as `FinalVoyage`) were mismatched to ancient, barely explored `MapVer 3–4` worlds instead of the active `MapVer 8` server map record.
    - Updated `PopulateStats` world correlation to restrict `m_knownWorlds` matching to modern map records (`MapVer >= 7`), prioritized by highest `MapVersion` and personal exploration/pin activity descending against unmatched `knownWorlds` sorted by playtime descending.
- [x] **Milestone 25: Concise Tab Names & Dedicated Achievements / Lore Compendium Tabs**:
    - [x] **Streamlined Tab Bar (`Views/MainWindow.axaml`)**:
      - Shortened tab labels to save horizontal space: `🎒 Inventory`, `⚔ Skills`, `📊 Stats`, `🎲 Drops`, `🏆 Achievements`, `📜 Lore`, `🌍 Maps`, `🧱 Build`.
    - [x] **Dedicated `🏆 Achievements` Tab (`Models/CompendiumModels.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
      - Added a dedicated left summary sidebar displaying overall completion percentage & bar, unlocked vs. remaining counters, per-category progress bars (`AchievementCategorySummaries`), and top-5 **Closest to Unlocking** highlights alongside the full-width filterable achievement checklist.
    - [x] **Dedicated `📜 Lore` Compendium Tab (`Models/CompendiumModels.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
      - Left panel: Runestones & Raven Tutorials switcher (`ᚱ Runestones` / `🐦 Raven Tutorials`) with dynamic runestone category filter and full-text search.
      - Right panel: Discovery & Collection Tracker with sub-tabs for **🏆 Trophies** (collected vs. missing against canonical `ValheimGameData.Trophies` with progress bar & biome badges), **🗺️ Biomes & Milestones** (visited biomes + world keys/uniques), and **🧪 Materials & Recipes** (searchable localized unlocked materials & recipes).
- [x] **Milestone 26: Build Tab Character Unlock & Built Status Filtering**:
    - [x] **Per-Piece Unlock & Built Tracking (`Models/BuildPlannerModels.cs`, `ViewModels/MainViewModel.cs`)**:
      - Added `HasCharacterStatus`, `IsUnlocked`, `BuiltCount`, and `HasBuiltCountTracking` properties to `BuildPieceItem`.
      - Computes character unlock state by verifying all piece ingredients against `Compendium.KnownMaterials` and `ItemPickups` (plus `PiecesPlaced > 0` override).
      - Reads exact placement counts from `Profile.PiecesPlaced` (`SaveVersion >= 46`) to distinguish pieces already built (`🔨 Built ×N`) from unlocked-but-unbuilt pieces (`Not Built`).
    - [x] **Status Filter & Visual Badges (`Views/MainWindow.axaml`)**:
      - Added `BuildStatusFilters` dropdown (`All Statuses`, `Unlocked Only`, `Locked Only`, `Built Before`, `Unlocked (Not Built)`) to the Build catalog filter bar.
      - Added `✓ Unlocked` / `🔒 Locked`, `🔨 Built ×N`, and `Not Built` badges on each piece card, subtly dimming locked pieces.
- [x] **Milestone 27: Two-Row Responsive Hero Status Header (`Views/MainWindow.axaml`)**:
    - Refactored the top character status bar into a two-row layout so Guardian Power and long Active Food buff names never collide with the character identity, vitals bars, or survival badges.
    - Row 0 holds Character Identity on the left and Vitals + Alive/Deaths badges on the right; Row 1 is a dedicated full-width wrapping buff strip (`⚡ Power` + `🍖 Active Foods` with a `"None"` fallback when empty).
- [x] **Milestone 28: Valheim 1.0.30+ Forge of Potential Seed Formula Update (`Services/ForgeUpgradePredictor.cs`, `Models/ForgeUpgradePrediction.cs`, `Services/FchParser.cs`)**:
    - Updated initial upgrade seed derivation from `ValheimHash.GetStableHashCode(profile.Name) + key` to `profile.DateCreated.GetHashCode() + key` to match Valheim Patch 1.0.30 / 1.0.31 (`Player.GetItemUpgradeChance`).
    - Added the exact legacy fallback `new DateTime(2021, 2, 2)` for `SaveVersion < 38` in `FchParser.cs` (matching `PlayerProfile.LoadPlayerFromDisk`).
    - Updated Forge prediction tooltip and seed source notes in `ForgeUpgradePrediction.cs` to reflect creation-date seeding.
- [x] **Milestone 29: Dedicated `🍖 Food` Tab & 3-Slot Meal Planner**:
    - [x] **Valheim 1.0.31 Food & Feast Recipe Catalog (`Assets/food_recipes.json`, `Services/ValheimGameData.cs`, `Models/FoodRecipeItem.cs`)**:
      - Added 76 craftable foods & feasts spanning Meadows through Deep North with Health, Stamina, Eitr, Duration, HP Regen, Station & Level, Biome, Focus type, and Ingredients.
    - [x] **Character Craftability & Inventory Matching (`ViewModels/MainViewModel.cs`)**:
      - Matches each food's recipe tokens (including oven-baked dough/uncooked variants) against `Compendium.KnownRecipes` and `ItemsCrafted`, defaulting the view to **Craftable Only** for the active character.
      - Displays live **In Bag** stack counts (`🎒 ×N`), **Active** buff status (`🔥 Active`), and cooked/eaten history counts.
      - Computes the character's **Best Craftable** Health, Stamina, and Eitr foods automatically.
    - [x] **Food Catalog & 3-Slot Meal Combo Planner UI (`Views/MainWindow.axaml`)**:
      - Filterable by craftability (`Craftable Only`, `All Foods`, `Locked Only`, `In Bag`), Biome, Cooking Station, Focus chips (`Health`, `Stamina`, `Eitr`, `Balanced`, `Feast`), search query, and 7 sort orders.
      - Interactive **3-Slot Meal Planner** sidebar lets players pick up to 3 foods to preview combined Max Health, Max Stamina, Max Eitr, and HP Regen (including base 25 HP / 50 Stamina).
    - [x] **Official In-Game Food Icons & Structured Ingredient Lists (`Assets/FoodIcons/*.png`, `Services/FoodIconService.cs`, `Models/FoodRecipeItem.cs`, `Views/MainWindow.axaml`)**:
      - Extracted 76 official 64×64 PNG food & feast icons directly from Valheim 1.0.31's `SoftRef` `IconAtlas` bundle into embedded Avalonia resources (`Assets/FoodIcons/`).
      - Added cached `FoodIconService` and displayed crisp in-game food icons on both recipe cards and 3-Slot Meal Planner slots (with graceful rune fallback).
      - Replaced comma-separated ingredient strings with a structured bulleted `IngredientList` (`• 3× Carrot`) inside each food card.
    - [x] **Official In-Game Ingredient Icons (`Assets/FoodIcons/ing_*.png`, `Services/FoodIconService.cs`, `Models/FoodRecipeItem.cs`, `Views/MainWindow.axaml`)**:
      - Extracted 61 official 32×32 PNG ingredient icons from Valheim 1.0.31's `IconAtlas` into embedded resources (`Assets/FoodIcons/ing_*.png`).
      - Added `FoodIconService.GetIngredientIcon()` and displayed crisp `18×18` ingredient icons next to every ingredient in each recipe's `INGREDIENTS` list (with bullet fallback).
- [x] **Milestone 30: Full In-Game Icon Library Across Inventory, Drops, Build, Lore & Header**:
    - [x] **Complete IconAtlas Extraction (`Assets/GameIcons/*.png`, `Assets/game_icons_index.json`, `Services/GameIconService.cs`)**:
      - Extracted all **1,412 official 48×48 PNG item, weapon, armor, trophy, resource, food, and build-piece icons** from Valheim 1.0.31's `SoftRef` `IconAtlas` bundle into embedded Avalonia resources (~5.08 MB total).
      - Built unified O(1)-indexed, cached `GameIconService` with prefab, token, display-name, and alias resolution.
    - [x] **App-Wide Icon Integration (`Models/*`, `Views/MainWindow.axaml`)**:
      - **`🎒 Inventory`**: Added official icons to the 8×5 visual inventory grid, Equipped Gear cards, Hotbar quick slots, List/Table view, and Item Inspector.
      - **`🎲 Drops`**: Added official drop/trophy icons to every rare drop counter card.
      - **`🧱 Build`**: Added official piece icons to the Build Catalog and Selected Pieces list, plus material icons on the Total Resources shopping list.
      - **`📜 Lore`**: Added official trophy icons to the Trophies checklist.
      - **Character Header**: Added official food icons to Active Food buff pills.
    - [x] **Meads & Potions in Food Tab (`Assets/food_recipes.json`, `Services/GameIconService.cs`, `Services/FoodIconService.cs`, `Models/FoodRecipeItem.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
      - Added all 21 craftable Valheim Meads & Potions (Healing, Stamina, Eitr, Resistances, Tasty, Fire Resistance Barley Wine, and Bog Witch tonics/brews) with `🧪 Potion` focus chip, `Mead Ketill` station filter, craftability matching against `$item_meadbase*` / `$item_mead*` in `KnownRecipes`, official in-game potion & ingredient icons, and teal effect pills.
- [x] **Milestone 31: Required Forge of Potential Idol in Inventory Item Inspector**:
    - [x] **Exact Valheim 1.0.31 Item-to-Idol Mapping (`Assets/forge_idols.json`, `Services/ValheimGameData.cs`)**:
      - Extracted all 274 official `ItemPrefab -> Idol` mappings directly from Valheim 1.0.31's `SoftRef` recipes (incorporating Patch 1.0.30's idol pairing fixes) covering all 16 Battle and Protection Idols (`Wooden` through `Bloodgold`).
    - [x] **Idol Display, Icon & Bag Count (`Models/ForgeUpgradePrediction.cs`, `Services/ForgeUpgradePredictor.cs`, `Services/GameIconService.cs`, `Views/MainWindow.axaml`)**:
      - Mapped all 16 `Upgrader0..7Weapon/Armor` prefabs to their official in-game Idol icons (`upgrader0..7.png` & `upgrader0a..7a.png`).
      - Displayed a dedicated **Required Idol** row inside the Item Inspector's **Forge of Potential Oracle** card showing the Idol's official icon, localized name, and live `🎒 N in bag` count.
- [x] **Milestone 32: Manual World Links Manager & Persistent Storage (`Services/WorldLinkStorageService.cs`, `Services/FchParser.cs`, `Models/WorldRecord.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
    - Added `WorldLinkStorageService` storing manual `WorldId -> WorldName` overrides in `%LOCALAPPDATA%\ValheimCharacterApp\world_links.json` (shared across sessions & characters without touching `.fch` / `.fwl` saves).
    - Refactored `FchParser.ResolveWorldLinks(profile)` with explicit priority: **📌 Manual** > **💾 Local `.fwl`** > **🔮 Auto-Match** > **○ Unlinked**, displaying link-source badges on every realm card.
    - Added **`🔗 World Links`** view mode in the **`🌍 Maps`** tab showing the two raw `.fch` lists side by side (`m_worldData` Map Records vs. `m_knownWorlds` Playtime Stats), with custom name editing, 1-click linking, and reset-to-auto controls.
- [x] **Milestone 33: Forge of Potential Upgrade Highlights & `+N` Badges in Inventory (`Models/InventoryItem.cs`, `Models/InventorySlotViewModel.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
    - Precomputed `ForgeUpgradePredictor.Predict(item, Profile)` for every item in the character's inventory on load.
    - Highlighted Forge-upgradable slots on the **8×5 Visual Inventory Grid** with a subtle emerald border (`+N` safe upgrades) or muted crimson border (`0` safe upgrades / breaks next attempt), plus a compact bottom-left `+N` / `0` pill positioned cleanly above the durability bar.
    - Added hover tooltips showing item name, Forge of Potential upgrade headline, and required Idol bag count, plus a `+N Forge Safe Upgrades` legend entry below the grid.
    - Added compact `✨ +N` / `✨ 0 (breaks)` Forge upgrade badges to the **Inventory List / Table View** alongside each item's quality stars.
- [x] **Milestone 34: Dynamic Inventory Grid & Wider / Deeper Pockets Support (`Models/CharacterProfile.cs`, `Services/FchParser.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml`)**:
    - Parsed Valheim 1.0+ pocket upgrade keys from `m_uniques` (`invslot1` = **Wider Pockets**, `invslot2` = **Deeper Pockets**, `invrows N` = authoritative row count, base `8×4` = 32 slots, expanded to `8×5` = 40 or `8×6` = 48 slots, plus automatic bounds expansion for modded/console-resized inventories so no items are clipped off-grid).
    - Replaced hardcoded `8×5` inventory matrix with a dynamically sized `UniformGrid` bound to `InventoryColumns` and `InventoryRows`.
    - Added live slot usage counter (`Used / Total slots`) and **Wider Pockets (+8)** / **Deeper Pockets (+8)** unlock status pills above the inventory grid.
