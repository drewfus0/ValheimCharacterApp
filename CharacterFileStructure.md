# Valheim Character Save File (`.fch`) Architecture & Specification

This document provides a comprehensive, ground-truth reference for how Valheim serializes and deserializes character (`.fch`) save files, based on decompiled source code from Valheim (`assembly_valheim.dll` v0.219+ / Ashlands & Deep North update), and details the exact causes of the parsing inaccuracies observed in the application.

---

## 1. High-Level File Container

On disk (in `%USERPROFILE%\AppData\LocalLow\IronGate\Valheim\characters` or Steam Remote Storage `892970\remote\characters\<name>.fch`), the file consists of a length-prefixed payload followed by an authentication/checksum block:

```
+-----------------------------------+-----------------------------------+
| Field                             | Type / Size                       |
+-----------------------------------+-----------------------------------+
| Payload Length                    | int32 (4 bytes, Little-Endian)    |
| Serialized PlayerProfile Payload  | byte[Payload Length]              |
| Hash Length                       | int32 (4 bytes)                   |
| SHA512 Signature Hash             | byte[Hash Length]                 |
+-----------------------------------+-----------------------------------+
```

---

## 2. Outer Package: `PlayerProfile` Structure

The payload is decoded using Valheim's internal `ZPackage` binary reader (standard Little-Endian binary format):

```
+-----------------------------------------------------------------------+
| PlayerProfile Binary Stream                                           |
+-----------------------------------------------------------------------+
| 1. Save Version (int32) - Current is 47 (Version.Player)              |
| 2. Statistics Matrix (PlayerStats[10])                                 |
|    - numStats (int32) = 205 (PlayerStatType count)                    |
|    - numDifficulties (int32) = 10 (DifficultyRequirement count)       |
|    - 10 x Difficulty Buckets (Each contains floats & dictionaries)   |
| 3. First Spawn Flag (bool)                                            |
| 4. World Data List (int32 count)                                      |
|    - worldUID (int64)                                                 |
|    - customSpawnPoint (bool + Vector3)                                |
|    - logoutPoint (bool + Vector3)                                     |
|    - deathPoint (bool + Vector3)                                      |
|    - homePoint (Vector3)                                              |
|    - hasMapData (bool) -> If true: compressed explored map & pins     |
| 5. Player Basics                                                      |
|    - m_playerName (string: 7-bit encoded length prefix + UTF8)        |
|    - m_playerID (int64 UID)                                           |
|    - m_startSeed (string)                                             |
| 6. Meta Status                                                        |
|    - m_usedCheats (bool)                                              |
|    - m_dateCreated (int64 Unix timestamp seconds)                     |
| 7. Inner Player Blob                                                  |
|    - havePlayerData (bool)                                            |
|    - m_playerData (byte[] length-prefixed blob)                       |
+-----------------------------------------------------------------------+
```

---

## 3. The 10 Difficulty Buckets & The "Hardcore" / "Very Easy" Stat Mystery

### Ground Truth from `assembly_valheim.dll`

In Valheim's source code, `m_playerStats` is an array of size **10**, indexed strictly by the game's `DifficultyRequirement` enum:

```csharp
public enum DifficultyRequirement
{
    RawStats,   // Index 0: Lifetime aggregate across ALL play sessions
    Any,        // Index 1: Uncheated achievement-eligible accumulator
    Hammer,     // Index 2: Creative / Hammer mode world modifier
    Casual,     // Index 3: Casual combat modifier
    VeryEasy,   // Index 4: Very Easy combat modifier
    Easy,       // Index 5: Easy combat modifier
    Default,    // Index 6: Standard / Normal Valheim gameplay
    Hard,       // Index 7: Hard combat modifier
    VeryHard,   // Index 8: Very Hard combat modifier
    Hardcore,   // Index 9: Hardcore combat modifier
    Count       // 10
}
```

### Why Did You See "Arrows Shot Combat Hardcore 1392" and "Very Easy"?

The application had a **hardcoded name array** that did not match Valheim's enum values:

| Index | Game's Actual Difficulty | Faulty Parser Mapping | What Happened in the UI |
|---|---|---|---|
| **0** | **`RawStats`** (Total) | `"Raw (All)"` | Correctly showed total lifetime stats. |
| **1** | **`Any`** (Uncheated Achievement Base) | **`"Very Easy"`** (WRONG) | Every normal shot, jump, or kill you performed was mirrored into the achievement accumulator (`Any`). The app labeled this bucket `"Very Easy"`, making it look like you had played on Very Easy! |
| **2** | **`Hammer`** | `"Easy"` (WRONG) | Mislabeled. |
| **3** | **`Casual`** | `"Casual"` | Matched by coincidence. |
| **4** | **`VeryEasy`** | `"Normal"` (WRONG) | Valheim has no difficulty named "Normal"; it is called "Default". |
| **5** | **`Easy`** | `"Hard"` (WRONG) | Mislabeled. |
| **6** | **`Default`** (Your Actual Difficulty!) | **`"Hardcore"`** (WRONG) | **You played on `Default` difficulty (Bucket 6). Because bucket 6 was mapped to `"Hardcore"`, your 1,392 default arrow shots were displayed as "Hardcore"!** |
| **7** | **`Hard`** | `"Immersive"` (WRONG) | Mislabeled. |
| **8** | **`VeryHard`** | `"Hammer"` (WRONG) | Mislabeled. |
| **9** | **`Hardcore`** | `"Custom"` (WRONG) | Mislabeled. |

### Hierarchical Kill Tracking in Game Code

When you kill a creature in Valheim, the game executes:
```csharp
// Decompiled from PlayerProfile.IncrementStatEnemy:
if (Achievements.CanGetAchievements(cheated))
{
    int currentDifficulty = Achievements.GetCurrentAchievementDifficultyIndex();
    m_playerStats[1].m_enemyStats[0].IncrementOrSet(name, amount); // Bucket 1: Any
    for (int i = 3; i <= currentDifficulty; i++)                   // Buckets 3..Current
    {
        m_playerStats[i].m_enemyStats[0].IncrementOrSet(name, amount);
    }
}
```
When playing on **Default (6)**, the game increments:
- `Casual` (3)
- `VeryEasy` (4)
- `Easy` (5)
- `Default` (6)

This hierarchical design allows players on higher difficulties to automatically qualify for lower difficulty achievement tiers. Because the parser's labels were offset, these entries appeared as baffling, phantom difficulty stats.

---

## 4. Inside Each Difficulty Bucket (The 205 Statistics)

Each of the 10 buckets serializes:
1. `float[205]`: Floats corresponding to `PlayerStatType` enum:
   - 0: Deaths
   - 1: CraftsOrUpgrades
   - 2: Builds
   - 3: Jumps
   - 4: Cheats
   - 5: EnemyHits
   - 6: EnemyKills
   - 51: ArrowsShot
   - 85: BossKills
   - 86: BossLastHits
   - 87: SetGuardianPower
   - 88–95: SetPower (Eikthyr, Elder, Bonemass, Moder, Yagluth, Queen, Ashlands, DeepNorth)
   - 96: UseGuardianPower
   - 97–104: UsePower (Eikthyr, Elder, Bonemass, Moder, Yagluth, Queen, Ashlands, DeepNorth)
   - 193–202: Tree-Variety Deaths (`TreeFir`, `TreePine`, `TreeBirch`, `TreeOak`, `TreeAncient`, `TreeBeech`, `TreeYggaShoot`, `TreeAshlands`, `TreeSwamp`, `TreeSnowPine` — tracks player deaths crushed by each tree species for *Timber!*, **not** trees felled)
2. `knownWorlds`: Dictionary<string, float> (World names visited + seconds played in each).
3. `knownWorldKeys`: Dictionary<string, float> (e.g. `defeated_eikthyr`, `defeated_goblinking`, `nobossportals default`).
4. `knownCommands`: Dictionary<string, float> (Console commands executed).
5. `enemyStats[5]`: 5 sub-dictionaries of killed creatures split by combat style (`PlayerStatEnemyType`):
   - Index 0: `Total` — All kills per creature localization token (e.g. `$enemy_troll`)
   - Index 1: `Unarmed` — Kills with bare fists / claws (used by *The Pugilist* / `ach_allbossesunarmed`)
   - Index 2: `Magic` — Kills with elemental / blood magic weapons
   - Index 3: `Ranged` — Kills with bows, crossbows, or thrown weapons
   - Index 4: `Melee` — Kills with melee weapons
6. `itemPickupStats`: Dictionary<string, float>
7. `itemCraftStats`: Dictionary<string, float>
8. `pickableStats`: Dictionary<string, float>
9. `foodEatenStats`: Dictionary<string, float>
10. `piecesPlacedStats`: Dictionary<string, float>

---

## 5. Inner Player Blob (`m_playerData`) Layout

The `m_playerData` byte array is read by `Player.Load(pkg)` (save version 34):

```
+-----------------------------------+-----------------------------------+
| Field                             | Serialized Format                 |
+-----------------------------------+-----------------------------------+
| Version                           | int32 (34)                        |
| Max Health                        | float                             |
| Current Health                    | float                             |
| Max Stamina                       | float                             |
| Time Since Death                  | float                             |
| Guardian Power                    | string (e.g. "GP_Bonemass")       |
| Guardian Power Cooldown           | float                             |
| Inventory                         | Inventory Package (see below)     |
| Known Recipes                     | int32 count + string[]            |
| Known Stations                    | int32 count + (string, int32)[]   |
| Known Materials                   | int32 count + string[]            |
| Shown Tutorials                   | int32 count + string[]            |
| Discovered Unique Items           | int32 count + string[]            |
| Trophies Collected                | int32 count + string[]            |
| Known Biomes                      | int32 count + string[]            |
| Known Texts (Lore & Runestones)   | int32 count + (string, string)[]  |
| Beard Item Prefab                 | string                            |
| Hair Item Prefab                  | string                            |
| Skin Color                        | Vector3 (float R, G, B)           |
| Hair Color                        | Vector3 (float R, G, B)           |
| Player Model Index                | int32 (0 = male, 1 = female)      |
| Active Foods                      | int32 count + (string, float)[]   |
| Skills                            | Skills Package (see below)        |
| Custom Player Data                | int32 count + (string, string)[]  |
| Current Stamina                   | float                             |
| Max Eitr                          | float                             |
| Current Eitr                      | float                             |
| Build UI State (`pVer >= 33`)     | byte[] (int32 length + bytes)     |
| Pseudo Drop Counters (`pVer >= 34`)| int32 count + (int32, int32)[]   |
| Item Upgrade Seeds (`pVer >= 34`) | int32 count + (int32, int32)[]    |
+-----------------------------------+-----------------------------------+
```

> **Note on `ZPackage.ReadNumItems()`**: Unlike `.NET BinaryReader.Read7BitEncodedInt()`, Valheim's `ZPackage.ReadNumItems()` uses a **1-or-2-byte big-endian** variable length encoding: if `(b0 & 0x80) == 0`, count is `b0` (`0..127`); otherwise a single second byte `b1` is read and count is `((b0 & 0x7F) << 8) | b1` (`128..32767`).

### Rare Creature Drop Counters (`m_pseudoDropCounters`, `pVer >= 34` / Valheim 1.0.20+)

Valheim 1.0.20+ tracks anti-dry-streak counters for creature drops where `0 < finalChance <= 0.1` (`≤ 10%`) and the world modifier `NoPseudoDrops` is not active:
- **Counter Key**: `unchecked(itemPrefab.GetStableHashCode() + (int)((double)finalChance * 1000.0))` (note Mono's `float -> double` promotion before `* 1000.0`, e.g., `0.03f` truncates to `+29`). Drops sharing both the item prefab and effective drop rate share the same counter key.
- **First-Drop Guarantee (`K`)**: `K = (int)(1.0 / (double)finalChance * 2.0)`. If a drop misses, the counter increments (`+1`). Once `savedValue >= K`, the next eligible kill forces `chance = 100%` and resets the counter to **`-1`** (meaning subsequent dry-streak guarantees can take at most `K + 1` kills).

### Forge of Potential Seeds (`m_itemUpgradeSeeds`, `pVer >= 34` / Valheim 1.0.20+)

Maps `itemPrefab.GetStableHashCode()` to a 32-bit seed (`UnityEngine.Random.Range(int.MinValue, int.MaxValue)` on first roll). Each attempt at the Forge of Potential advances the stored seed via `unchecked(seed + m_playerName.GetStableHashCode())` and initializes Unity's 4-state `xorshift128` PRNG (`state[i] = 1812433253u * state[i - 1] + 1u`, float scale `0x34000001` / `5.9604648e-8f`) to draw two floats: `r1 < 0.70f` upgrades (`+1 ★`), else `r2 < 0.85f` stays unchanged, else the item breaks (`35%` material refund).

### Inventory Item Structure (`Inventory.Save`)

Each item in the bag or equipment slots uses a compact bitmask serialization format:
```
- int32 durability * 100
- byte gridX
- byte gridY
- byte worldLevel
- byte bitmask:
    bit 0 (1):   m_pickedUp
    bit 1 (2):   m_equipped
    bit 2 (4):   m_quality != 1      -> ushort quality
    bit 3 (8):   m_stack != 1        -> ushort stack
    bit 4 (16):  m_variant != 0      -> int32 variant
    bit 5 (32):  m_crafterID != 0    -> int64 crafterID + string crafterName
    bit 6 (64):  hasPrefab           -> int32 stableHashCode of prefab name
    bit 7 (128): hasCustomData       -> numItems + (string, string)[]
- byte cheatedBitmask:
    bit 0 (1):   m_cheated
```

### Skills Structure (`Skills.Save`)

```
- int32 version (2)
- int32 count
- For each skill:
    - int32 skillType (SkillType enum)
    - float level (0.0 to 100.0)
    - float accumulator (progress towards next level)
```

### World Map Exploration Blob (`m_mapData`)

Stored per-world when `hasMapData == true`:
```
- int32 mapVersion (current: 8 / PinsAuthor)
- If mapVersion >= 7 (Compressed):
    - int32 compressedByteLength
    - byte[] gzippedPayload (decompressed via GZipStream)
- Inside payload:
    - int32 textureSize (standard: 2048)
    - byte[textureSize * textureSize] m_explored (1 byte per tile, != 0 means explored by character)
    - If mapVersion >= 5 (NewExplore):
        - byte[textureSize * textureSize] m_exploredOthers (shared cartography table tiles)
    - If mapVersion >= 2:
        - int32 pinCount
        - For each pin:
            - string text / name
            - Vector3 pos (world position: X, Y, Z)
            - int32 pinType
            - bool isChecked (if mapVersion >= 3)
            - int64 ownerID (if mapVersion >= 6)
            - string author (if mapVersion >= 8)
    - bool publicReferencePosition (if mapVersion >= 4)
```

#### Map Geometry & Coordinates:
- **Pixel Scale**: `12.0 meters per pixel` (`Minimap.m_pixelSize = 12`).
- **World Disc Boundary**: Radius `10,500 meters` (`WorldGenerator.waterEdge = 10500f`).
- **Playable Disc Texture Radius**: `10,500 / 12 = 875 pixels` centered at `(1024, 1024)`.
- **Texture Orientation**: Row 0 is stored at the southern (-Z) edge; displayed inverted (`imageRow = size - 1 - y`) so row 0 is North (+Z).

---

## 6. The "Forsaken Slayer: Yagluth Alive" Mystery

### Ground Truth from Valheim Binaries

Valheim uses internal prefab names for bosses that differ from their public names:

| Boss | Biome | Internal Prefab | Enemy Kill Key | Trophy Internal Key | World Key |
|---|---|---|---|---|---|
| **Eikthyr** | Meadows | `Eikthyr` | `$enemy_eikthyr` | `TrophyEikthyr` | `defeated_eikthyr` |
| **The Elder** | Black Forest | `gd_king` / `TheElder` | `$enemy_gdking` | `TrophyTheElder` | `defeated_gdking` |
| **Bonemass** | Swamp | `Bonemass` | `$enemy_bonemass` | `TrophyBonemass` | `defeated_bonemass` |
| **Moder** | Mountains | `Dragon` | `$enemy_dragon` | `TrophyDragonQueen` | `defeated_dragon` |
| **Yagluth** | Plains | **`GoblinKing`** | **`$enemy_goblinking`** | **`TrophyGoblinKing`** | **`defeated_goblinking`** |
| **The Queen** | Mistlands | `SeekerQueen` | `$enemy_seekerqueen` | `TrophySeekerQueen` | `defeated_queen` |
| **Fader** | Ashlands | `Fader` | `$enemy_fader` | `TrophyFader` | `defeated_fader` |
| **Kall Fimbulbringer** | Deep North | `FrozenKing` | `$enemy_frozenking_p3` | `TrophyFrozenKing` | `defeated_frozenking` |

### Why Did the App Show Yagluth as Alive?

In `AchievementEvaluator.cs`, the check for whether a boss was slain was implemented as:

```csharp
private static float CheckBoss(CharacterProfile profile, string bossKey)
{
    // Looked for "yagluth" in trophies:
    if (profile.Compendium.Trophies.Any(t => t.Contains(bossKey, StringComparison.OrdinalIgnoreCase))) 
        return 1f;

    // Looked for "yagluth" in currently equipped guardian power:
    if (profile.GuardianPower.Contains(bossKey, StringComparison.OrdinalIgnoreCase)) 
        return 1f;

    // Looked for "SetPoweryagluth" or "UsePoweryagluth":
    float kills = GetStat(profile, $"SetPower{bossKey}") + GetStat(profile, $"UsePower{bossKey}");
    return kills > 0 ? 1f : 0f;
}
```

When evaluated for Yagluth (`bossKey = "yagluth"`):
1. **Trophies**: Your character has `TrophyGoblinKing` recorded in the compendium. The word `"yagluth"` **never appears** in `TrophyGoblinKing`, so `Contains("yagluth")` returned **`false`**.
2. **Enemy Kills**: Your save records **5 kills** for `$enemy_goblinking`. The evaluator did not check `EnemyKillsByType` for bosses at all!
3. **World Keys**: Your save records `defeated_goblinking` = 147. The evaluator did not check world keys either!
4. **Guardian Power**: Your active power is `GP_Bonemass`, so `GuardianPower.Contains("yagluth")` was **`false`**.
5. **Stats**: Because you activated and used Bonemass power rather than Yagluth's, `UsePowerYagluth` was 0.

Because the code tested for `"yagluth"` instead of `"goblinking"` / `TrophyGoblinKing` / `$enemy_goblinking` / `defeated_goblinking`, **Yagluth was incorrectly evaluated as alive despite your 5 kills, your registered `TrophyGoblinKing`, and your world defeat key!**

---

## 7. Summary Matrix of Findings

| Feature | What the Save File Actually Contains | What the App Inaccurately Did |
|---|---|---|
| **Difficulty 6** | `DifficultyRequirement.Default` (Normal gameplay) | Mislabeled as `"Hardcore"` |
| **Difficulty 1** | `DifficultyRequirement.Any` (Achievement accumulator) | Mislabeled as `"Very Easy"` |
| **Difficulty 4** | `DifficultyRequirement.VeryEasy` | Mislabeled as `"Normal"` |
| **Yagluth Trophy** | Saved as `TrophyGoblinKing` | Searched for `"yagluth"` (Failed) |
| **Yagluth Kills** | Saved as `$enemy_goblinking` (5 kills) | Completely ignored in boss check |
| **Yagluth Defeat** | Saved as `defeated_goblinking` in world keys | Completely ignored in boss check |
| **Moder Trophy** | Saved as `TrophyDragonQueen` | Searched for `"moder"` |
| **The Elder Trophy** | Saved as `TrophyTheElder` | Searched for `"elder"` |
