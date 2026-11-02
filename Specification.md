# Valheim Character Vault — v1 Current-State Specification & Feature Inventory

> **Document Purpose (Step 1 Baseline)**
> This document captures the **exact, ground-truth functional and technical specification** of **Valheim Character Vault (v1)** as currently implemented in source code. Because v1 evolved organically through rapid, ad-hoc feature exploration, this specification both:
> 1. **Catalogs every feature, screen, data pipeline, calculation, and user interaction** currently working in the app.
> 2. **Audits parsed-vs-displayed data gaps, approximations, and architectural seams** so we have an accurate factual foundation for **Step 2: First-Principles Redesign & Improvement**.

---

## 1. Product Summary & Core Constraints

- **Application Name**: **Valheim Character Vault** (*Subtitle: `INSPECTOR & RECORD VIEWER`*)
- **Core Purpose**: A standalone desktop save-file inspector and progression viewer for Valheim character files (`.fch`), enriched with world name correlation from Valheim world header files (`.fwl`).
- **Non-Negotiable Constraints**:
  1. **Strict Read-Only Save Handling**: The application never writes to, modifies, or locks Valheim save files. Character `.fch` files are opened strictly with `FileMode.Open`, `FileAccess.Read`, and `FileShare.ReadWrite` so saves can be inspected live while Valheim is running.
  2. **Zero-Dependency Single Binary**: Built on **C# / .NET 9.0** + **Avalonia UI 11.2.3** (`CommunityToolkit.Mvvm 8.4.0`), compiling all game localization tables, item definitions, and achievement icons directly into embedded Avalonia resources (`avares://`) for single-file self-contained distribution.
  3. **Cross-Platform Save Discovery**: File discovery targets both **Windows** (`LocalLow` & Steam `userdata`) and **Linux / Proton** (`~/.config/unity3d` & `~/.steam` / `~/.local/share/Steam`).

---

## 2. System Architecture & Data Pipeline

### 2.1 High-Level Data Flow

```mermaid
flowchart LR
    subgraph Disk ["Disk (Read-Only)"]
        FCH[".fch Character Save"]
        FWL[".fwl World Headers"]
    end

    subgraph Embedded ["Embedded Assets (avares://)"]
        ITEMS["items.json (2,365 prefabs)"]
        LOC["localization_en.json (6,049 keys)"]
        ICONS["Achievements/*.jpg (55 icons)"]
    end

    subgraph Services ["Parsing & Domain Services"]
        CFS["CharacterFileService + FileSystemWatcher"]
        ZPKG["ZPackage Binary Reader"]
        PARSER["FchParser"]
        IDB["ItemDatabase + ValheimHash"]
        ACHEV["AchievementEvaluator"]
        ICONSERV["AchievementIconService"]
    end

    subgraph UI ["Monolithic MVVM Layer"]
        PROFILE["CharacterProfile Model Graph"]
        MVM["MainViewModel (Search / Filter / Sort)"]
        MW["MainWindow (Shell + 6 Tabs)"]
    end

    FCH --> CFS --> PARSER
    FWL --> CFS --> PARSER
    PARSER --> ZPKG
    ITEMS & LOC --> IDB --> PARSER
    PARSER --> ACHEV --> PROFILE
    ICONS --> ICONSERV --> MW
    PROFILE --> MVM --> MW
```

### 2.2 Project File Inventory

| Layer | File | Responsibility |
| :--- | :--- | :--- |
| **Entry & App** | `Program.cs` | Desktop lifetime bootstrap + unhandled exception logging to `crash.log`. |
| | `App.axaml` / `App.axaml.cs` | Dark `FluentTheme`, Nordic color/brush palette resources, instantiates `MainWindow` + `MainViewModel`. |
| **View & Controls** | `Views/MainWindow.axaml` | Single-window layout (`1280×850`, min `1000×680`): Top App Bar, Hero Status Header, 6-Tab Workspace, Bottom Status Bar (~1,337 lines). |
| | `Views/MainWindow.axaml.cs` | Native `OpenFilePickerAsync` (`Browse...`) handler and `StatsScrollViewer` scroll-to-top reset listener. |
| | `Controls/VirtualizingWrapPanel.cs` | Custom uniform-cell `VirtualizingPanel` with viewport tracking, overscan rows, and container recycling pool (up to 48 controls) used by Statistics Explorer. |
| **ViewModel** | `ViewModels/MainViewModel.cs` | Central state container: save discovery, `FileSystemWatcher` auto-sync, async file loading, paper-doll slot resolution, and search/filter/sort logic for all 6 tabs (~940 lines). |
| | `ViewModels/ViewModelBase.cs` | Base `ObservableObject` wrapper. |
| **Services** | `Services/ZPackage.cs` | Little-endian binary reader matching Valheim's `ZPackage` (primitives, 7-bit length-prefixed UTF-8 strings & item counts, length-prefixed `byte[]`, `Vector3`, `Vector2i`). |
| | `Services/ValheimHash.cs` | Port of Valheim's 2-lane `djb2` `GetStableHashCode(string)` mapping prefab names to 32-bit signed integers. |
| | `Services/FchParser.cs` | Parses `.fch` outer `PlayerProfile` (v29–v47+), 10 difficulty stat buckets, GZip minimap pins, inner `m_playerData` blob (v4–v34+), builds stat search indexes, and correlates worlds (~1,425 lines). |
| | `Services/CharacterFileService.cs` | Scans Windows & Linux LocalLow and Steam `userdata/<id>/892970/remote` folders for `.fch` character saves and `.fwl` world headers. |
| | `Services/ItemDatabase.cs` | Lazy singleton indexing `items.json` (by hash & prefab name) and `localization_en.json`, plus regex stripping of Unity rich-text markup (`<color=...>`, `<b>`, etc.). |
| | `Services/AchievementEvaluator.cs` | Evaluates 55 Valheim achievement rules against stats, kills, inventory, trophies, uniques, and world keys, generating sub-part breakdowns (~1,080 lines). |
| | `Services/AchievementIconService.cs` | Thread-safe `ConcurrentDictionary` cache decoding embedded `Assets/Achievements/{id}.jpg` bitmaps. |
| **Models** | `Models/CharacterProfile.cs` | Root parsed character snapshot, vitals, appearance, collections, and summary helper properties. |
| | `Models/InventoryItem.cs` | Bag/equipped item metadata, grid coordinates, stack, quality, durability, crafter, and custom data dictionary. |
| | `Models/InventorySlotViewModel.cs` | Reactive cell wrapper for the 40-slot (`8×5`) visual inventory grid. |
| | `Models/SkillItem.cs` | Skill level (`0–100`), XP accumulator, Valheim next-level XP formula, and category color palette. |
| | `Models/StatItem.cs` | Single/multi-difficulty statistic card model, pre-indexed `SearchText`, lazy tooltip builder, and category color palette. |
| | `Models/AchievementItem.cs` | Achievement progress, `AchievementPartItem` breakdown chips, spoiler blur/reveal state, icon binding, and category palette. |
| | `Models/CategoryFilterChip.cs` | Reusable multi-select color-coded toggle pill (`✓` / `○`) shared across Skills, Stats, and Achievements. |
| | `Models/CraftingStationItem.cs` | Unlocked crafting station metadata, Valheim 1.0 max tier cap, and `StationLevelPip` (`★` / `☆`) items. |
| | `Models/CompendiumData.cs` | Raw lists/dictionaries for biomes, recipes, materials, tutorials, uniques, trophies, stations, and lore texts. |
| | `Models/LoreTextItem.cs` | Localized runestone, Vegvisir, or tutorial text entry. |
| | `Models/FoodBuff.cs` | Active food buff name and remaining duration in seconds/minutes. |
| | `Models/WorldRecord.cs` | Per-world UID, resolved name, playtime hours, spawn/logout/death/home coordinates, and map pin list. |
| | `Models/MapPinRecord.cs` | Extracted minimap marker with coordinates, pin type/icon, checked state, creator ownership, and computed distance. |

### 2.3 Embedded Data Assets

| Asset Path | Contents | Usage |
| :--- | :--- | :--- |
| `Assets/items.json` | **2,365** prefab entries (`hash` → `prefab`, `name`, `desc`, `category`) | Resolves compact bitpacked inventory item hashes (`invVer >= 108`) and legacy prefab names. |
| `Assets/localization_en.json` | **6,049** English localization keys | Translates `$item_...`, `$enemy_...`, `$piece_...`, `$lore_...`, `$tutorial_...`, and Guardian Powers. |
| `Assets/Achievements/*.jpg` | **110** images (55 `{id}.jpg` color + 55 `{id}_gray.jpg` grayscale) | Official 256×256 achievement icons displayed in the Achievements tab (`{id}.jpg` used; `_gray.jpg` currently unused). |
| `Assets/avalonia-logo.ico` | Window icon | Default Avalonia window icon. |

---

## 3. Global Shell & Persistent UI Regions

The main window (`Views/MainWindow.axaml`) is divided into 4 vertical rows (`Auto, Auto, *, Auto`) styled in a dark Nordic theme (`#0F1217` background, `#181D26` card surfaces, `#E5A93C` Viking Gold accents, `#4FB4B8` Valheim Cyan). Almost all text labels use `SelectableTextBlock` so any value, coordinate, ID, or lore passage can be highlighted and copied directly.

### 3.1 Top App Bar (Row 0)
- **App Title Branding**: `⚔ VALHEIM CHARACTER VAULT` / `INSPECTOR & RECORD VIEWER`.
- **Save File Fuzzy Filter (`CharacterSearchText`)**: Real-time filter box (`🔍 Filter saves...`) that narrows the character dropdown by matching either character name or full file path. Normalizes Unicode `FormD` non-spacing marks (`RemoveDiacritics`) so accented Viking names (e.g., `Björn`, `Ástríðr`) match plain ASCII queries (`bjorn`, `astridr`).
- **Save Selector (`ComboBox`)**: Displays discovered `.fch` files formatted as `{Name} ({yyyy-MM-dd HH:mm})`, sorted newest-first (`LastModified` descending). On startup, automatically selects the newest save whose filename does not contain `_backup` (falling back to the first save if only backups exist).
- **`📁 Browse...` Button**: Opens the OS file dialog (`*.fch` / `*.*`) to inspect a save file outside standard Valheim directories.
- **`📂 Open Folder` Button**: Launches the OS file manager directly to the directory containing the active `.fch` character save file (selecting the `.fch` file via `explorer.exe /select` on Windows, or opening the folder via `xdg-open` on Linux / `open -R` on macOS), with a dynamic tooltip displaying the resolved folder path.
- **`↻ Reload` Button**: Re-parses the active `.fch` file on a background thread (or re-runs directory discovery if no file is selected).
- **`Auto-Sync` Live File Watcher**: Enabled by default (`IsAutoReloadEnabled = true`). Monitors the active `.fch` file via `FileSystemWatcher` (`LastWrite | Size | CreationTime`) with a **600 ms debounce timer** (allowing Valheim to finish flushing writes) before re-parsing on a background thread and displaying `⚡ Auto-synced at HH:mm:ss` in green.

### 3.2 Hero Status Header (Row 1)
Displayed whenever a `CharacterProfile` is loaded; provides an always-visible character summary across all tabs:
- **Identity & Meta**:
  - Circular gold-bordered rune badge (`ᛟ`).
  - **Character Name** + **Cheat Status Pill**: `✓ Clean (No cheats)` (green) or `⚠ Yes (Cheats used)` (red), driven by `m_usedCheats`.
  - **Metadata Row**: `ID: {PlayerId}`, `Created: {yyyy-MM-dd}`, and `Seed: {StartSeed}` (when present).
- **Vitals Bars**:
  - **Health** (`HEALTH`, red bar, `{Current:0} / {Max:0}`).
  - **Stamina** (`STAMINA`, amber bar, `{Current:0} / {Max:0}`).
  - **Eitr** (`EITR`, violet bar, `{Current:0} / {Max:0}`) — dynamically hidden when `MaxEitr <= 0`.
- **Survival Streak & Death Badges**:
  - **`☀️ ALIVE` (Current Streak)**: Displays `CurrentDaysAlive` (`Math.Max(CurrentDaysSurvived, (int)(TimeSinceDeath / 1200f))`, based on 1,200s = 20m per Valheim day). Hover tooltip shows exact hours/minutes alive since last death.
  - **`💀 DEATHS` (Graves Planted)**: Displays lifetime `TotalDeaths`.
- **Active Guardian Power & Food Buffs**:
  - **Forsaken Power Badge**: `⚡ Power: {GuardianPowerDisplayName}` (localized from e.g. `GP_Bonemass`).
  - **Active Food Strip**: Horizontal list of up to 3 active food buffs (`🍖 {DisplayName} {Minutes:0.0} min`).

### 3.3 Bottom Status Bar (Row 3)
- **Left**: Current operation/status text (e.g., `Loaded Ragnar (148.2 KB) successfully.`).
- **Center**: Red error message readout if file discovery or binary parsing throws an exception.
- **Right**: Full disk path of the loaded `.fch` file + indeterminate loading `ProgressBar` while background parsing runs.

---

## 4. Detailed Tab-by-Tab Feature Specification

### 4.1 Tab 1: `🛡 Overview`
Provides high-level lifetime counters, character attributes, and crafting station progression.

- **Top KPI Summary Strip (6 Cards)**:
  Extracted primarily from `Raw (All)` (difficulty index `0`) with fallback to `Default` (index `6`):
  1. **Play Time**: `{TotalHoursPlayed:0.0} hrs` (*Across all worlds* — sum of seconds in `knownWorlds` bucket 0).
  2. **Days Survived**: `{TotalDaysSurvived}` (*Consecutive max* — `ConsecutiveDaysSurvivedMax`).
  3. **Enemies Slain**: `{TotalKills:N0}` (*Total kills recorded* — `EnemyKills`).
  4. **Deaths**: `{TotalDeaths}` (*Graves planted* — `Deaths`).
  5. **Items Crafted**: `{TotalItemsCrafted:N0}` (*Forge & workbench* — `Crafts`).
  6. **Pieces Built**: `{TotalStructuresBuilt:N0}` (*Settlement blocks* — `BuiltPiecesNoDebt`).
- **Character Attributes Panel (Left Column)**:
  - `Appearance Style`: `Hair: {Profile.Hair}` (raw prefab identifier).
  - `Beard Style`: `{Profile.Beard}` (raw prefab identifier).
  - `Time Since Death`: `{TimeSinceDeath:0} seconds`.
  - `Known Biomes`: `{KnownBiomes.Count} biomes explored`.
  - `Known Recipes`: `{KnownRecipes.Count} crafting recipes`.
  - `Trophies Displayed`: `{Trophies.Count} trophies registered`.
- **Crafting Stations Unlocked Panel (Right Column)**:
  - Lists every station recorded in `Compendium.KnownStations` (`stationPrefabKey` → highest station level used).
  - Shows a station-specific icon (`🪵` Workbench, `🔥` Forge, `🍲` Cauldron, `🍯` Mead Ketill, `⚡` Black Forge, `🔮` Galdr Table, `⚙️` Artisan Table, `🪨` Stonecutter, `🔪` Food Preparation Table, `✨` Forge of Potential), localized station name, and raw key subtitle.
  - **Valheim 1.0 Level Cap & Visual Pips**: Maps known station max caps (`Workbench = 5`, `Forge = 7`, `Cauldron = 7`, `Black Forge = 6`, `Galdr Table = 5`, `Artisan Table = 2`, single-tier stations `= 1`, with `EffectiveMaxLevel = Math.Max(MaxLevel, Level)`). Renders a `Level X / Max` badge and individual `18×18` star pips (`★` gold unlocked vs. `☆` muted locked) with per-level hover tooltips.

---

### 4.2 Tab 2: `🎒 Equipment & Bag`
A 3-column master-detail inspector (`260px` | `*` | `320px`) covering equipped gear, the 40-slot inventory bag, and item-level metadata.

- **Left Column — Equipped Gear & Hotbar**:
  - **5 Paper-Doll Equipment Cards**: `Helmet`, `Chest Armor`, `Legs Armor`, `Cape / Shoulder`, and `Utility (Belt / Wishbone)`, displaying the equipped item's localized name (or `None`) and bag/hotbar slot location.
  - **Hotbar Quick Slots (1–8)**: Lists occupied slots in row `0` (`GridY == 0`, `GridX` `0..7`), showing `[1]`–`[8]`, item name, and `x{Stack}` badge.
- **Center Column — Dual-Mode Bag Browser**:
  - **Toolbar**:
    - **Category Dropdown**: `All`, `Weapon`, `Armor`, `Tool`, `Consumable`, `Utility`, `Material`, `Trophy`, `Misc`.
    - **Item Search Box**: Real-time substring match against `DisplayName`, `PrefabName`, `CrafterName`, and `Description`.
    - **Item Counter**: `{FilteredInventory.Count} items`.
    - **View Mode Toggle (`▦ In-Game Grid`)**: Toggles `IsGridView` between the 8×5 spatial matrix and the flat searchable list.
  - **View 1 — In-Game `8×5` Inventory Matrix (`IsGridView == true`, default)**:
    - Renders all 40 inventory slots (`UniformGrid` 8 columns × 5 rows; Row 0 = Hotbar `1–8`, Rows 1–4 = Bag).
    - Each `58×58` interactive slot displays: hotbar index (`1–8`, top-left), category rune (`⚔️`, `🛡️`, `⛏️`, `🍖`, `💍`, `💀`, `📦`, `ᛟ`), `[E]` equipped badge (top-right), `x{Stack}` count (bottom-right), and color-coded durability progress bar (`>50%` green, `21–50%` yellow, `<=20%` red).
    - Clicking any occupied slot highlights its border in Viking Gold and populates the **Item Inspector**.
  - **View 2 — Searchable List View (`IsGridView == false`)**:
    - Displays `FilteredInventory` ordered by `(GridY, GridX)` as full-width rows with localized name, `★{Quality}`, `EQUIPPED` badge, slot coordinate (`Hotbar #N` or `Bag (X, Y)`), category, `Made by {CrafterName}`, stack badge, and durability bar + percentage.
- **Right Column — Item Inspector**:
  - Displays full details for `SelectedItem`:
    - Header card: `DisplayName`, `Prefab: {PrefabName}`, and English flavor `Description`.
    - Properties table: `Category`, `Quality Level` (`★ N`), `Stack Size`, `Durability` (`{Durability:0.0} durability`), `Grid Position`, `Crafter`, and `Cheated Item` (`True`/`False`).
    - **Custom Data Attributes**: Key-value list rendered dynamically when `CustomData.Count > 0` (supports enchanted/modded item metadata).

---

### 4.3 Tab 3: `⚔ Skills & Progression`
Visualizes all trained character skills on Valheim's `0–100` mastery scale alongside next-level XP progress.

- **Top Search & Summary Row**:
  - Search input with built-in clear button (`Classes="clearButton"`) filtering by `SkillName`.
  - Summary counter: `{Shown} of {Total} skills shown • Scale: 0–100` (or `0 skills trained`).
- **Color-Coded Category Filter Chips**:
  - `All` and `None` bulk buttons + 6 toggleable `CategoryFilterChip` pills sharing cached `ImmutableSolidColorBrush` palettes with the skill cards:
    1. `⚔️ Weapons & Combat` (Crimson — Swords, Knives, Clubs, Polearms, Spears, Axes, Bows, Unarmed, Crossbows)
    2. `🔮 Magic` (Arcane Purple — Elemental Magic, Blood Magic)
    3. `🛡️ Defense & Tactics` (Cobalt Blue — Blocking, Dodge)
    4. `⛏️ Tools & Gathering` (Bronze Timber — Pickaxes, Woodcutting, Fishing)
    5. `🏃 Movement & Survival` (Forest Emerald — Jump, Sneak, Run, Swim, Ride)
    6. `⚒️ Crafting & Homestead` (Forge Hearth — Cooking, Farming, Crafting)
- **Skill Cards Grid**:
  - Sorted by category order (`1..6`), then by `Level` descending.
  - Each `280px` themed card displays:
    - Category rune, `SkillName`, category tag, and `Level` badge (`{Level:0.0}`).
    - Mastery `ProgressBar` (`0` to `100`).
    - Bottom row: `Mastery: {Level:0.0}% (0–100)` and `Next Lv XP: {Percent}%` (or `MAX` at 100), computed from `Accumulator` divided by Valheim's XP requirement curve:
      $$\text{NextLevelReq} = \lfloor \text{Level} + 1 \rfloor^{1.5} \times 0.5 + 0.5$$
    - Hover tooltip detailing exact `Accumulator / NextLevelReq` XP values.

---

### 4.4 Tab 4: `📊 Statistics Explorer`
High-density, virtualized browser unifying Valheim's 205 built-in `PlayerStatType` float counters and 6 per-prefab stat dictionaries across all 10 game difficulty buckets.

- **Data Sources Unified**:
  - **10 `DifficultyRequirement` Buckets**: `0: Raw (All)`, `1: Any`, `2: Hammer`, `3: Casual`, `4: Very Easy`, `5: Easy`, `6: Default`, `7: Hard`, `8: Very Hard`, `9: Hardcore`.
  - **205 `PlayerStatType` Counters**: Formatted into human-readable PascalCase-split labels with automatic unit conversion (`Distance*` → `m` or `km`; `Time*` → `hrs`; counts → `N0`). Zero-valued entries are retained for `Raw (All)` and `Default` so all core stats remain discoverable, while zero entries in other difficulty buckets are suppressed to reduce noise.
  - **6 Detailed Item/Entity Dictionaries**: Localized via `ItemDatabase` (with Unity markup stripped) into dedicated categories: `Enemy Kills`, `Items Crafted`, `Building Pieces`, `Harvested & Foraged`, `Food Consumed`, and `Items Picked Up`.
- **Filtering & Search Controls**:
  - **Difficulty Selector (`ComboBox`)**: `All` (multi-difficulty aggregated cards) or any single difficulty tier.
  - **Debounced Multi-Word Search**: `55 ms` `DispatcherTimer` debounce + `clearButton`; splits multi-word queries by space and matches all tokens against a pre-built `SearchText` index (`Name + Category + DifficultyNames + FormattedValues`). Automatically resets scroll offset to top when filters change.
  - **12 Color-Coded Category Filter Chips** (`All` / `None` + individual toggles):
    `Combat`, `Enemy Kills`, `Mortality`, `Crafting & Building`, `Items Crafted`, `Building Pieces`, `Gathering & Agriculture`, `Harvested & Foraged`, `Food Consumed`, `Exploration & Travel`, `Items Picked Up`, `General`.
- **Virtualized Card Grid (`VirtualizingWrapPanel`)**:
  - Fixed `320×92` uniform cells (`10px` spacing, `2` overscan rows, recycled container pool) so 1,400+ stat cards scroll and filter without UI freezes.
  - In `All` difficulty mode, each card renders up to **3 inline difficulty rows** ordered from highest difficulty rank (`Hardcore` down to `Raw (All)`), a `+N more...` badge when >3 buckets have values, and a lazily constructed hover tooltip listing all 10 difficulty buckets.

---

### 4.5 Tab 5: `🏆 Achievements & Lore`
A 2-column split view (`*` | `*`) pairing an evaluated 55-achievement tracker on the left with a localized Compendium lore reader on the right.

- **Left Column — Valheim Achievements & Milestones (55 Rules)**:
  - **Completion Summary**: `{Completed} of 55 Completed ({Percent}%)`.
  - **Filter Controls**:
    - **Status Dropdown**: `All`, `In Progress`, `Completed`.
    - **`Show Hidden / Secret` Checkbox**: Unchecked by default (hides locked secret achievements to prevent spoilers; already-completed secret achievements remain visible).
    - **Search Box (`clearButton`)**: Matches `Title`, `Description`, or `Category`.
    - **6 Color-Coded Category Filter Chips** (`All` / `None`): `👑 Bosses & Biomes` (15), `🧭 Exploration & Travel` (10), `🔨 Building & Crafting` (15), `⚔️ Survival & Combat` (7), `⚰️ Mortality` (5), `🏆 Milestone` (3).
  - **Achievement Cards**:
    - Ordered by `IsCompleted` descending, then `ProgressPercent` descending.
    - **Official Game Icon**: `48×48` artwork loaded from embedded `Assets/Achievements/{id}.jpg` (gold border at `100%` opacity when unlocked; dimmed `72%` opacity when incomplete; rune fallback if missing).
    - **Spoiler Blur & Peek/Lock Controls**: Uncompleted secret achievements apply a `BlurEffect (Radius="7")` across icon, title, description, progress bar, and sub-parts. Hovering over the card temporarily clears the blur to peek; clicking the `👁 Reveal` / `🔓 Locked Revealed` button toggles persistent reveal per achievement.
    - **Component Breakdown Chips (`AchievementPartItem`)**: Multi-requirement achievements render color-coded green (`✓`) and red (`✗`) sub-goal badges (e.g., individual Forsaken bosses, all 3 Hildir minibosses verified across kills/trophies/world keys, all 12 fish species, 10 mortality causes, 5 tree types, building cluster types, and numeric milestone tiers).
- **Right Column — Compendium Runestones & Lore Tablets**:
  - **Search Box**: Real-time substring search across `Title`, `Content`, and `Category`.
  - **Lore Reader Cards**: Lists all discovered entries from `Compendium.KnownTexts`, categorized into `Runestones & Lore`, `Tutorials`, `Vegvisir`, and `Forsaken Lore`, showing localized title, raw localization key subtitle, category badge, and full markup-stripped English lore text.

---

### 4.6 Tab 6: `🌍 Visited Worlds & Map Pins`
A 2-column master-detail view (`420px` | `*`) inspecting per-world coordinates, playtimes, and extracted minimap markers.

- **Left Column — Known Realms & Play Duration**:
  - Lists every visited world combined from the character's binary world records and `knownWorlds` playtime dictionary.
  - **World Name & Playtime Correlation**: Scans local and Steam `.fwl` world headers to resolve 64-bit `WorldId` UIDs into actual world names, then pairs them with seconds recorded in `knownWorlds` to display `{PlayTimeHours:N1} hrs ({Days:N1} days)`.
  - **World Coordinate Summary**: Displays `Bed Spawn` (`X, Y, Z` or `Default`), `Last Logout` (`X, Y, Z` or `None`), `Grave (Death)` (`X, Y, Z` or `None`), and total `Map Markers` count (`{PinCount} pins saved`).
- **Right Column — Map Markers / Pins Explorer**:
  - **Binary Minimap Pin Extraction**: Decompresses GZip minimap streams (`mapVer >= 7`), skips the fog-of-war exploration bitmap, and parses every player/system pin (`RawName`, localized `DisplayName` including `Day N Death` formatting for `$hud_mapday`, `Position`, 16+ `PinType` mappings with runes, `IsChecked` crossed-out state, `OwnerId`, and `Author`).
  - **Creator Ownership Badge**: Compares `OwnerId` against `Profile.PlayerId` to render green `You (Local Player)` badges vs. purple `Shared by {Author}` / `Shared (Player {OwnerId})` badges (for Cartography Table shared pins).
  - **Dynamic Distance Calculator**: Computes horizontal 2D distance ($\sqrt{\Delta x^2 + \Delta z^2}$ formatted in `m` or `km`) from a selectable reference point:
    - `Player Logout Location` (default; falls back to Spawn Point)
    - `Player Bed / Spawn Point` (falls back to Logout Point)
    - `World Origin (0,0,0)`
  - **Sorting & Filtering**:
    - **Sort Order**: `Distance: Closest First` (default), `Distance: Farthest First`, `Name (A - Z)`, `Type`, `Checked Status`, `Creator (My Pins First)`.
    - **Pin Type Filter**: `All`, `Portal`, `Base / House`, `Death / Tombstone`, `Boss Altar`, `Point of Interest`, `Campfire`, `Rune Marker`.
    - **Pin Search**: Matches `DisplayName`, `TypeName`, `RawName`, or `Author`.

---

## 5. Ground-Truth Audit: Gaps, Approximations & Ad-Hoc Seams (Input for Step 2)

Because v1 was built iteratively to explore what was possible with `.fch` files, several features were wired up partially, duplicated, or approximated. Below is an objective inventory of current technical and UX seams to inform **Step 2 (First-Principles Redesign)**:

### 5.1 Data Parsed or Bundled, Yet Invisible in the UI
1. **Compendium Collections Only Shown as Counts (or Unused)**:
   - `Compendium.KnownBiomes` (`List<string>`) — Only `.Count` is shown on Overview; user cannot see *which* biomes were discovered.
   - `Compendium.KnownRecipes` (`List<string>`) — Only `.Count` is shown on Overview; user cannot browse or search unlocked recipes.
   - `Compendium.Trophies` (`List<string>`) — Only `.Count` is shown on Overview; user cannot inspect collected vs. missing trophies visually.
   - `Compendium.KnownMaterials` (`List<string>`) — Parsed into memory, **completely unused** everywhere.
   - `Compendium.Uniques` (`List<string>`) — Parsed into memory, only checked as a fish fallback; never shown.
   - `MainViewModel.FilteredTutorials` (`ObservableCollection<LoreTextItem>`) — Populated from `Compendium.ShownTutorials` and filtered on every `CompendiumSearchQuery` keystroke, **but never bound to any control in `MainWindow.axaml`**.
2. **Character & World Metadata Parsed, Never Displayed**:
   - `SkinColor` (`RGB`), `HairColor` (`RGB`), `PlayerModel` (`0 = Male, 1 = Female`), `FirstSpawn` — Parsed, never shown (`Hair` and `Beard` display raw internal strings like `Hair2` / `Beard5`).
   - `GuardianPowerCooldown` — Parsed, never shown on the Hero Header's Forsaken Power badge.
   - `CustomPlayerData` (`Dictionary<string, string>`) — Parsed, never shown.
   - `WorldRecord.HomePoint` (`HomeDisplay`) & `Profile.KnownWorldKeys` (global boss defeat flags & world modifiers) — Parsed, never shown in the `Visited Worlds` tab.
3. **Save Data Skipped in Binary Stream**:
   - **SHA-512 Hash Block**: Present at the end of `.fch` files; currently ignored rather than verified for file integrity.
   - **`knownCommands`**: Console commands executed per difficulty bucket are read and discarded.
   - **`enemyStats[1..4]`**: Tamed creature kills, starred/elite kills, spawners destroyed, and level-modified kills are read and discarded (only `enemyStats[0]` is retained).
   - **Minimap Fog-of-War Exploration Matrix**: Skipped (`zp.Position += ...`); neither map exploration percentage nor a visual 2D map / pin plot is rendered.
4. **Unused Embedded Assets & Unpopulated Model Fields**:
   - **55 Grayscale Achievement Icons (`Assets/Achievements/*_gray.jpg`)**: Bundled into the executable alongside the 55 color icons, but `AchievementIconService` only loads `{id}.jpg` and dims incomplete icons via `Opacity = 0.72`.
   - **`FoodBuff` Stat Bonuses**: `HealthBonus`, `StaminaBonus`, and `EitrBonus` exist on `FoodBuff`, but are always `0` because `items.json` only contains `prefab`, `name`, `desc`, and `category`.

### 5.2 Functional Approximations & Subtle v1 Quirks
1. **Inventory Durability Assumes `MaxDurability = 100f`**: `InventoryItem.MaxDurability` is hardcoded to `100f`. Because upgraded Valheim gear frequently has max durability well above `100` (e.g., `200`–`400`), items appear at `100%` durability until their raw durability falls below `100.0`.
2. **Paper-Doll Equipment Relies on Prefab Substring Heuristics**: `MainViewModel` populates `EquippedHelmet` / `Chest` / `Legs` / `Cape` / `Utility` by checking `PrefabName.Contains("Helmet" / "Chest" / "Armor" / "Legs" / "Cape" / "Belt" / "Wishbone" / "Demister" / "Trinket")`. Items whose internal prefab names don't match those substrings (e.g., `DvergerCirclet`, hats/crowns, `RootHarnesk`, `FenrisCoat`, `LoxCape` if named differently) can be missed in the paper-doll view even when `IsEquipped == true`.
3. **Equipment List-View & Toggle Quirks**:
   - In List view (`MainWindow.axaml` line 581), a `32×32` icon box binds `{Binding Category}` (full text like `"Consumable"`) at `14pt` instead of an icon/rune, clipping the label.
   - The view toggle button always reads `▦ In-Game Grid` regardless of whether Grid or List mode is active, and category/search filters only affect List view (not highlighting/filtering slots in Grid view).
4. **Achievement Rule Approximations**:
   - `AchievementEvaluator.GetStat()` checks `DifficultyIndex == 0 || DifficultyIndex == 4` (`4` is `Very Easy`, a leftover from before the difficulty bucket index fix where `Default` is `6`), using repeated linear scans and `.Replace(" ", "")` string allocations.
   - Collection-based rules (`The Master Chef`, `The Gourmet`, `The Artisan`, `The Blacksmith`) check cumulative action counters (`CraftFood >= 20`, `FoodEaten >= 25`, `Crafts >= 100`) rather than distinct recipe/prefab dictionary counts (`FoodsConsumed`, `ItemsCrafted`).
   - `The Tough Viking` (`ach_allbossesnormal`) checks `CheckBoss` (any difficulty) instead of `CheckBossDifficulty(..., 6)`, `Child of Odin` hardcodes two of its four sub-parts (`Toughest Viking` and `Pathfinder`) to `false`, and the `allbosses*` rules evaluate 7 bosses (`eikthyr`..`fader`) while `ach_boss8frozenking` evaluates an 8th boss.
5. **World `.fwl` Read Sharing & Positional Fallback**:
   - `CharacterFileService.DiscoverWorlds()` reads `.fwl` files via `File.ReadAllBytes(file)` (without `FileShare.ReadWrite`), which could contend with Valheim writing `.fwl` during world saves.
   - Unresolved worlds (e.g., remote multiplayer servers with no local `.fwl`) are paired by list index with unmatched `knownWorlds` names, which is order-dependent if multiple remote servers were visited.
6. **Documentation Drift in `Done.md`**: Earlier roadmap notes marked Drag-and-Drop `.fch` loading, a Global Search Bar, RGB-tinted Viking portrait silhouettes, and weapon/armor stat tooltips as `[x]`, though none of those four exist in the actual v1 codebase.

### 5.3 Architectural & UX Fragmentation
- **Monolithic View & ViewModel**: All 6 tabs live inside one `1,337`-line `MainWindow.axaml` and one `940`-line `MainViewModel.cs`, making individual tabs harder to evolve or test independently.
- **UI Presentation Coupled into Data Models**: Models in `Models/` (`SkillItem`, `StatItem`, `AchievementItem`, `CraftingStationItem`, `MapPinRecord`) directly instantiate `Avalonia.Media.IBrush` palettes and UI strings alongside parsed domain state.
- **Inconsistent Search, Filter & Virtualization Patterns Across Tabs**:
  - **Search**: Only `Statistics Explorer` has debounced multi-word token search + scroll reset; `Skills` and `Achievements` have `clearButton` single-substring search; `Character Saves`, `Inventory`, `Runestones`, and `Map Pins` lack `clearButton` and token matching; there is no cross-tab global search.
  - **Category Filtering**: `Skills`, `Statistics`, and `Achievements` use multi-select color-coded `CategoryFilterChip` pills, whereas `Inventory` and `Map Pins` use single-select `ComboBox` dropdowns.
  - **List/Grid Virtualization**: `Statistics Explorer` uses custom `VirtualizingWrapPanel`, whereas `Skills` (`ItemsControl` + `WrapPanel`) and `Runestones` (`ItemsControl` in `ScrollViewer`) realize all items eagerly.
  - **Hardcoded Fallback Paths**: `ItemDatabase.cs` and `AchievementIconService.cs` contain hardcoded developer machine paths (`c:\Users\drewf\vscode\ValheimCharacterApp\...`) in their disk fallback arrays.
