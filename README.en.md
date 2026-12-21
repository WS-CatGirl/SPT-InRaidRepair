# SPT-InRaidRepair

[中文](README.md) · [Contributing & referencing](Contribution.md) · [MIT License](LICENSE)

An in-raid repair mod for **SPT 4.1.6** (Escape from Tarkov), written and maintained by WS-CatGirl (路边一只萝莉控芙芙) and independently implemented. The design was informed by the earlier In-Raid Repair project; see [License, references and special thanks](#license-references-and-special-thanks). It does not modify `items.json`, item templates, traders or player save files; all gameplay runs client-side and reuses the game's own durability, repair-kit, skill and rouble data.

> UI languages: Simplified Chinese / English (follows the game language automatically).
>
> Environment: EFT 0.16.9.5.40743 (build 731d7a2), SPT 4.1.6, BepInEx 5.4.23.5 (x64), single-player only.

> **AI Agent development notice:** AI agents took part in the analysis, implementation and documentation work for this project. AI output can be wrong; the maintainer reviews and tests it as far as practical. See [AI Agent development statement and disclaimer](#ai-agent-development-statement-and-disclaimer) for the full statement.

## Features

- **Repairable items:** body armor, helmets, face covers (`FaceCover`), ballistic plates and firearms (all `Weapon` types; no melee, no weapon attachments). Only items you carry can be repaired, wherever they are: equipment slots, pockets, tactical rig, backpack or secure container.
- **Right-click menu:** right-click a repairable item and the game's own **Repair** entry becomes available in the native context menu. Clicking it opens this mod's repair dialog, where a slider and method tabs select Free, Roubles or Repair kit (the native repair flow is never entered, and nothing is repaired instantly to full).
- **Slider with live preview:** a small window lets you choose how much to restore. It previews the resulting durability/max durability, actual restored amount, max-durability loss, rouble price, repair-kit consumption, XP and free-repair uses/cooldown. Confirming applies the repair immediately — no channeling.
- **Drag a repair kit onto an item:**
  - For armor, helmets and face covers the whole group is handled: the item itself plus every damaged repairable part attached to it (plates, face shields, etc.) is quoted, previewed and repaired together.
  - If the kit has enough resource for a full repair, the item is fully repaired at once and the kit resource is deducted (no dialog).
  - If not, the slider dialog opens with the maximum capped at what the kit can afford; if nothing is affordable, a toast explains why.
  - Found-in-raid (FiR) and brought-in repair kits both work; only kit type and remaining resource matter.
- **Three payment options** (each can be disabled):
  - **Free repair:** no XP, higher max-durability loss multiplier, per-item cooldown and per-raid use cap.
  - **Roubles:** spends carried physical rouble stacks first (splitting stacks and giving change automatically), then stash roubles if needed.
  - **Repair kit:** consumes the kit's own `RepairKitComponent.Resource`; **it never lowers the target's max durability**.
- **Kit compatibility:** armor repair kits → body armor / helmets / face covers / ballistic plates; weapon repair kits → firearms. Kits cannot be mixed; the kit's own `CanRepair` and repair strategy types are checked. Group repairs only process parts the kit is compatible with.
- **Skills:**
  - Weapon Maintenance (`WeaponTreatment`): firearms.
  - Light Vests (`LightVests`) or Heavy Vests (`HeavyVests`): chosen from the armor's `ArmorType` (light/heavy); helmets, face covers and plates use their own armor type.
  - Intellect (`Intellect`): a small global bonus for all repairs.
  - The relevant skill and Intellect levels together reduce max-durability loss, rouble price and kit consumption (default combined cap: 50%).
- **XP:** the relevant skill gains XP based on actual durability restored; Intellect gains a smaller share. Per-item per-raid and total per-raid XP caps apply. Free repair gives no XP.
- **Scope:** appears in raid only. No entry when durability is full; items at 0 durability can be repaired. Only your own carried items are eligible (items in the stash, loot containers or on the ground never show the entry; dragging only accepts owned targets).
- **No save-file edits, no new persistence:** free cooldown/uses and XP-cap counters live in memory and reset for a new raid. Durability, max durability, kit resource, roubles and skills change only through the game's normal end-of-raid save. **Fika compatibility:** not supported — see [Limitations and unverified items](#limitations-and-unverified-items).

## Installation

1. Close the game and server completely. Back up any existing `BepInEx\plugins\InRaidRepair\` and `SPT_Runtime\user\mods\InRaidRepair\` folders.
2. Place the release files at:

   ```text
   <game folder>\BepInEx\plugins\InRaidRepair\InRaidRepair.Client.dll
   <game folder>\SPT_Runtime\user\mods\InRaidRepair\InRaidRepair.dll
   <game folder>\SPT_Runtime\user\mods\InRaidRepair\package.json
   <game folder>\SPT_Runtime\user\mods\InRaidRepair\config.json
   ```

3. Start the server and game. On first load the client creates default settings at `BepInEx\plugins\InRaidRepair\config.json`. The server `config.json` is only a packaged placeholder without gameplay settings; all gameplay settings are client-side.
4. Optional: enable **BepInEx ConfigurationManager** (`F12`) to change settings in game.

### Uninstall

Close the game, then remove these two folders (back up your custom settings first):

```text
<game folder>\BepInEx\plugins\InRaidRepair\
<game folder>\SPT_Runtime\user\mods\InRaidRepair\
```

The mod adds no custom fields to `items.json` or player saves, so there is no data cleanup.

## Usage

1. In a raid, open the inventory/equipment UI and find a repairable item you own (armor, helmet, face cover, plate, firearm). If any part of the group is below max durability, right-clicking the armor/helmet/face cover repairs the group; each plate can still be right-clicked and repaired on its own.
2. Left-click **Repair**: this mod opens its own repair dialog. The tabs at the top choose the settlement method (enabled methods only):
   - **Free repair** — no roubles or kit needed; subject to cooldown and per-raid uses; no XP; 2.0× max-durability loss multiplier.
   - **Rouble repair** — priced from actual restored durability and the item's base price; disabled when you cannot afford it.
   - **Repair kit** — lists carried repair kits that are compatible with the target and still have resource; pick one to see its consumption (no max-durability loss).
3. In the slider window, drag the slider (defaults to full affordable repair). It shows in real time:
   - current durability/max → resulting durability/max;
   - actual restored amount, max-durability loss, price (roubles or kit resource) and XP;
   - current method restrictions (cooldown, remaining free uses, insufficient money or kit resource).
4. Click **Confirm repair** to apply instantly. **Cancel**, `Esc` or clicking outside the window closes it without spending anything.
5. Alternatively, drag a repair kit from your backpack onto a compatible item: armor, helmets and face covers include their repairable attached parts as one group; enough resource for a full repair applies immediately with a toast; partial resource opens the slider capped to what is affordable.

### Tips / common observations

- Entries only appear **in a raid**; not in the hideout, stash or main menu.
- A full-durability item shows no entry.
- If no **Repair** entry appears when you right-click your own repairable item: make sure you are in a raid, the item is not at full durability and it is still in your carried inventory. You can also set `General.DebugLog` to `true`, right-click once and send the `[Repair]` lines from `BepInEx\LogOutput.log` to the author (`Native Repair menu entry activated` should appear when it works).
- If the UI language is wrong, set `General.Language` to `zh` or `en` (`auto` follows the game language); it applies after the next refresh.
- Reset configuration: close the game and delete `BepInEx\plugins\InRaidRepair\config.json`; defaults are regenerated on next launch.

## Rules and formulas

Every value below can be changed in the config. Defaults are shown.

### Max-durability loss (Free and Roubles only)

Let:

- `B` = relevant skill level (firearm → Weapon Maintenance; armor/helmet/plate → Light or Heavy Vests according to the item's armor type); `I` = Intellect level;
- `S = 1 − min(MaxSkillReduction, B × SkillReductionPerLevel + I × IntellectReductionPerLevel)`, default `S = 1 − min(50%, 0.01×B + 0.0025×I)`;
- `T` = original template max durability (`RepairableComponent.TemplateDurability`; a template value that never degrades);
- `M0` = current max durability, `D0` = current durability; the slider's requested restore amount is `R ∈ [0, M0 − D0]`;
- `k` = loss rate for this repair: Free `BaseMaxLossRate × Free.DurabilityLossMultiplier × S`, Roubles `BaseMaxLossRate × S`, Repair kit `0`;
- `Lmax` = how much max durability may still be lost = `max(0, M0 − max(MinFloorPoints, T × MinRemainingMaxRatio))`.

The loss is charged on the **actual durability restored `A`**. Solve the equilibrium of "repair up to the new max" first:

- `A = min(R, (M0 − D0) ÷ (1 + k))`
- `L = k × A`
- If `L > Lmax` (durability floor binds): `L = Lmax`, `A = min(R, (M0 − D0) − L)`

Finally `M1 = M0 − L`, `D1 = min(D0 + A, M1)`, and the **actual restored amount `A = D1 − D0`**. So when a Free or Roubles repair is dragged to the maximum and the max drops from this loss, current durability stops at the new max; `A` is the durability actually restored. For repair kits `k = 0`, so `A = R` and `L = 0`. Pricing, XP and kit consumption all use this `A`; the rouble price denominator is always the original template max `T`.

> Defaults: base loss 3%, free ×2, minimum retained 10% of original template max (at least 1 point). Only Free and Roubles repairs lower max durability; kits and skills never raise it, they only reduce future loss.

### Group repairs (multiple parts)

- Armor with plates, helmets with attachments, and face covers are repaired as one whole target: the candidates are the item itself plus every repairable child component returned by `GetItemComponentsInChildren<RepairableComponent>()`. Firearms only repair the gun itself, never weapon attachments.
- Every part keeps its own `M0`, `D0` and `T` and goes through the formula above independently, so the 10% floor protects each part separately instead of being computed from the group's total durability. Prices, kit consumption and XP are then summed. Rouble price uses `part.Template.CreditsPrice ÷ that part's T × that part's actual restored amount` for each part.
- The slider value `R` is the group's requested restore amount. It is split across parts in proportion to their current missing durability (the last part absorbs rounding) before each part's actual restore is computed. If one part hits its max-durability floor, its remaining quota is available to the other parts.
- Repair kits filter parts with `RepairKit.CanRepair(child)` and the kit's strategy types; parts the kit cannot repair stay untouched. Group kit repairs still never reduce any part's max durability.
- Price, XP caps, free cooldown/uses and the XP-cap key are based on the Id of the item you clicked or dragged onto (for example the whole armor item).

### Rouble price

- With a template base price: `ceil(Template.CreditsPrice ÷ T × A × Roubles.PriceFactor × S)`.
- If `CreditsPrice` is missing or non-positive: `ceil(A × Roubles.FallbackPricePerPoint × S)`.
- Defaults: `PriceFactor = 0.30`, `FallbackPricePerPoint = 150`.
- Payment order: spends every carried rouble stack first (equipment, pockets, rig, backpack, secure container), then stash roubles if still short. Stacks are split and emptied stacks are removed from their container. Confirmation is disabled when the total is insufficient.

### Repair-kit consumption

- `kit consumption = A × Kit.ConsumptionPerDurability × S`, written directly to `RepairKitComponent.Resource` (never below 0).
- Default `ConsumptionPerDurability = 1.0`: restoring 1 durability consumes 1 kit resource; skills can reduce consumption.
- For drag-to-fully-repair, the kit must afford the full consumption; otherwise a slider dialog capped to the affordable amount opens.

### XP

- Free: `0` XP.
- Roubles / Repair kit: `base XP = A × Xp.PerDurability` (default 1:1).
- Capped by `Xp.PerItemPerRaidCap` (per item per raid, default 10) and `Xp.PerRaidCap` (total per raid, default 30); only available budget is granted.
- The relevant skill receives the base XP; Intellect additionally receives `base XP × Xp.IntellectShare` (default 20%). By default the Intellect portion is not counted against the two base caps above.
- XP is granted through the game's own `Skill.OnTrigger(SkillManager.SkillProgress, …)` pipeline, so normal skill progression, multipliers and logging apply.

### Free repair limits

- Cooldown is tracked per item instance in memory (default 180 s, starting when a free repair completes).
- Up to 3 free repairs per raid across all items.
- No XP from free repairs.
- Cooldown and counters reset when leaving and entering a new raid.

## Configuration

File: `BepInEx\plugins\InRaidRepair\config.json` (created automatically on first load). You can also edit settings in game with **F12 ConfigurationManager**.

- Every JSON field corresponds to a ConfigurationManager setting; changing either writes back to the other.
- External JSON edits apply immediately (the plugin polls the file's modification time every 0.5 s). No restart or raid restart is needed; the next preview/confirm uses the new values.
- If the JSON cannot be parsed, the plugin keeps the previous settings and logs an error to the BepInEx log; the next save will overwrite the broken file.
- `General.DebugLog` writes preview/apply details to `BepInEx\LogOutput.log` for troubleshooting.
- `General.Language`: `auto` (follow the game) | `zh` | `en`.

Default JSON:

```json
{
  "General": { "Enable": true, "Language": "auto", "DebugLog": false },
  "Free": {
    "Enabled": true,
    "DurabilityLossMultiplier": 2.0,
    "CooldownSeconds": 180.0,
    "MaxPerRaid": 3
  },
  "Roubles": {
    "Enabled": true,
    "PriceFactor": 0.3,
    "FallbackPricePerPoint": 150.0
  },
  "Durability": {
    "BaseMaxLossRate": 0.03,
    "MinRemainingMaxRatio": 0.1,
    "MinFloorPoints": 1.0,
    "SkillReductionPerLevel": 0.01,
    "IntellectReductionPerLevel": 0.0025,
    "MaxSkillReduction": 0.5
  },
  "Kit": { "Enabled": true, "ConsumptionPerDurability": 1.0 },
  "Xp": {
    "Enabled": true,
    "PerDurability": 1.0,
    "IntellectShare": 0.2,
    "PerItemPerRaidCap": 10.0,
    "PerRaidCap": 30.0
  }
}
```

| Field | Default | Meaning |
|---|---:|---|
| `General.Enable` | `true` | Master switch; when off, the native Repair right-click entry is not taken over, drag handling is off and no dialog opens |
| `General.Language` | `auto` | `auto` / `zh` / `en` |
| `General.DebugLog` | `false` | Verbose logging |
| `Free.Enabled` | `true` | Enable free repair |
| `Free.DurabilityLossMultiplier` | `2.0` | Max-durability loss multiplier for free repair |
| `Free.CooldownSeconds` | `180` | Per-item free cooldown in seconds |
| `Free.MaxPerRaid` | `3` | Total free repairs per raid |
| `Roubles.Enabled` | `true` | Enable rouble repair |
| `Roubles.PriceFactor` | `0.3` | Rouble price factor |
| `Roubles.FallbackPricePerPoint` | `150` | Fallback price per durability when no template price exists |
| `Durability.BaseMaxLossRate` | `0.03` | Base max-loss per durability point actually restored |
| `Durability.MinRemainingMaxRatio` | `0.1` | Minimum fraction of original template max to retain (floor) |
| `Durability.MinFloorPoints` | `1` | Floor lower bound in points |
| `Durability.SkillReductionPerLevel` | `0.01` | Reduction in loss/price/kit consumption per relevant skill level |
| `Durability.IntellectReductionPerLevel` | `0.0025` | Same reduction per Intellect level |
| `Durability.MaxSkillReduction` | `0.5` | Combined skill reduction cap (50%) |
| `Kit.Enabled` | `true` | Enable repair-kit repair (right-click and drag) |
| `Kit.ConsumptionPerDurability` | `1.0` | Kit resource consumed per durability restored |
| `Xp.Enabled` | `true` | Allow XP from Rouble/kit repairs |
| `Xp.PerDurability` | `1.0` | Base XP per durability restored |
| `Xp.IntellectShare` | `0.2` | Share of base XP given to Intellect |
| `Xp.PerItemPerRaidCap` | `10` | Per-item base XP cap per raid |
| `Xp.PerRaidCap` | `30` | Total base XP cap per raid |

> Config values are range-guarded before use (negative/NaN values cannot increase durability or cause negative charges); if you choose extreme values, verify the result yourself.

## Building from source

Prerequisites: .NET SDK (developed with `11.0.100-preview.7`), SPT 4.1.6 runtime and a BepInEx 5 game folder. The projects **never copy SPT or game assemblies to their output directories**.

```powershell
# Server (root project, net10.0)
dotnet build .\InRaidRepair.csproj -c Release -p:SptDir="<SPT_Runtime path>"

# Client (netstandard2.1, BepInEx 5)
dotnet build .\client\InRaidRepair.Client\InRaidRepair.Client.csproj -c Release -p:GameDir="<game folder>"
```

- `SptDir` defaults to `..\SPT_Runtime`; `GameDir` defaults to four levels above the client project. Override them for a different layout.
- The client references `BepInEx\core\BepInEx.dll`, `0Harmony.dll` and `EscapeFromTarkov_Data\Managed\` assemblies (`Assembly-CSharp.dll`, `Comfort.dll`, `Newtonsoft.Json.dll`, `UnityEngine*.dll`) with `Private=false`; the game supplies them at runtime.
- Server output goes to `bin\Release\` at the repository root (`InRaidRepair.dll`, `package.json`, `config.json`, docs, `LICENSE`). Client output is `client\InRaidRepair.Client\bin\Release\InRaidRepair.Client.dll`.
- SPT 4.1.6 discovers the server mod through the `IModMetadata` implementation inside the assembly; `package.json` is used for listing/packaging metadata.

## Project layout

```text
InRaidRepair.csproj               server project (net10.0, excludes client sources)
Mod.cs                            server IOnLoad + IModMetadata (metadata/log only)
package.json, config.json         release metadata; server config.json is a placeholder
LICENSE, README.md, README.en.md, Contribution.md
client/InRaidRepair.Client/
  InRaidRepair.Client.csproj      client project (netstandard2.1, BepInEx 5)
  Plugin.cs                       BepInPlugin entry: Harmony lifecycle, config polling, UI drawing
  Patches.cs                      Harmony patches enabling/intercepting the native Repair entry, drag target resolution and kit repair, drag highlight
  RepairService.cs                eligibility, kit matching, quotes, rouble/kit/durability/max application, XP, free state
  RepairDialog.cs                 IMGUI slider dialog, method tabs, kit list, toast and dynamic font
  ModConfig.cs                    bidirectional BepInEx ConfigEntry ↔ JSON sync
  Localization.cs                 zh/en strings, language selection, item/skill/method display names
```

### Client internals (for maintainers)

- Right-click entry: Harmony postfixes on `ItemContextInteractionsSwitcher.IsActive` / `IsInteractive` make the native `EItemInfoButton.Repair` available when in a raid, the mod is enabled, the player's own supported item group has a damaged part and the context is not `RepairItemContext`. Examination and inventory-screen kind are no longer required. A prefix on `BaseItemContextInteractions.ExecuteInteractionInternal` intercepts a click on that button and opens our own `RepairDialog`. The native menu builds, labels and redraws the entry; no `DynamicContextInteraction` is added and no custom UGUI button is created. The entry approach and its three Harmony hook points were informed by how the old In-Raid Repair enabled and intercepted the native Repair button; the patch code here was implemented for this project. For attribution, see [License, references and special thanks](#license-references-and-special-thanks).
- The native drag context `RepairItemContext` is deliberately excluded from this entry; dragging still uses our own `ItemView.ProcessItem` path.
- Dragging: a Harmony prefix on `ItemView.ProcessItem` handles a carried `RepairKit` before the native accept/cancel flow. The target item view is resolved from `pointerEnter`, `pointerCurrentRaycast` and `EventSystem.RaycastAll` at the pointer position; the first compatible repairable target wins, fixing occasional lost targets while dragging. `CanInteract` returns `true` for compatible targets to show the highlight; `dragItemContext.DragCancelled()` cancels the native drag.
- Supported types: `Armor`, `Headwear`, `ArmorPlate` and `FaceCover` all derive from `ArmoredEquipment`; firearms must be `Weapon` (`Knife` does not derive from `Weapon`, so melee is excluded). Durability comes from `RepairableComponent.Durability` / `MaxDurability`. `RepairService.GetRepairParts` / `CollectRepairComponents` collect and deduplicate the group for armor, helmets and face covers; `RepairPartQuote` stores each part's own max-durability floor, price, restore and loss; `ComputeQuote` aggregates them into the group `RepairQuote`, and `ApplyQuote` writes each part back. Firearms only use their own `RepairableComponent`.
- Skill XP: `Skill.OnTrigger(profile.Skills.SkillProgress, amount)`; no direct file writes. Runtime state is memory-only; `ResetRaidState()` is called on raid transitions.
- **Never reads or writes `.env`, tokens, player profile files or `items.json`.**

## Limitations and unverified items

- **Single-player (offline) only.** Fika is neither installed nor tested; there is no dedicated multiplayer sync, so local client-side changes might desync under Fika. Do not expect it to work there.
- **Compatibility with SAIN, SVM, NoInsureFilter, KmyTarkovApi, ConfigurationManager, etc.:** in a setup with these mods installed, startup loaded without plugin errors, but no per-mod interaction regression was done. If a conflict appears, include `BepInEx\LogOutput.log` and reproduction steps.

### Verified

- Server Release build passes; client Release build passes with 0 errors and 9 CS0618 obsolescence warnings from `InGameStatus.InRaid`.
- Server loads in SPT 4.1.6 ModValidator and writes its load log; client loads in BepInEx, applies Harmony patches and generates default config.
- In an actual raid with an earlier build, ballistic plates could be repaired through the right-click menu, and dragging a repair kit onto a firearm could repair it.

### Not yet verified

- Manual in-raid regression of the current multi-part group-repair build has not been completed: the firearm right-click entry, repairing armor with plates as a whole, helmet/face-cover repairs and the multi-part slider preview are untested.
- The slider window is drawn at runtime with Unity IMGUI (not a native UI prefab) using OS dynamic fonts (Microsoft YaHei / SimHei / Arial). Exact appearance at 4K or non-standard HUD scaling was not widely tested.
- Free cooldown uses `Time.time` and is memory-only (not across raids/processes); a reconnect or abnormal exit can reset the current raid's free counters. This is deliberate to avoid writing custom fields into player saves.
- In an extreme rouble case (the container refuses to remove an emptied stack) the code tries to keep the stack at 0 and refresh. Very rarely a zero-count stack might remain instead of being removed; the save format is unaffected, but please report it.
- Only Simplified Chinese Windows + SPT 4.1.6 was tested; Linux/Wine, other game versions and future EFT updates are untested. `InGameStatus.InRaid` produces 9 CS0618 obsolescence warnings; it still works for now, but should be replaced if a stricter SPT API appears.

## Backup and rollback

- Before deployment, if target folders already exist, back them up to a safe location outside the game folder. This repository contains and modifies no original game DLLs or security/signature checks; Harmony patches are used only for the mod's own feature entry points.
- Rollback: delete the two mod folders listed under Installation and restart the game. If you made backups, restore them to their original locations.
- No `items.json` or player-save edit is needed to roll back.

## AI Agent development statement and disclaimer

### How this project was developed

- AI agents (AI coding assistants running in the DeepSeek Harness environment) took part in requirements analysis, investigation of local APIs and reference source code, comparison of designs, drafting and editing code and documentation, static review, and some Git commit, push and pull-request assistance.
- The maintainer, WS-CatGirl (路边一只萝莉控芙芙), set the goals and constraints, authorised and bounded use of reference material, chose the requirements, ran actual in-raid checks, reviewed the results, and made the merge and release decisions.
- Attribution, acknowledgement and licence notes for the upstream In-Raid Repair project appear in the next section and in [Contribution.md](Contribution.md). AI assistance does not change that attribution, and the upstream authors do not endorse this project.

### About the code and content

- AI-generated or AI-edited code, prose and suggestions can contain errors, omissions, outdated API use, edge-case bugs or incompatibilities with your setup. The maintainer reviews and tests them as far as practical but does not guarantee that anything is complete, accurate or suitable for every game or mod version.
- This project is released under the [MIT License](LICENSE), provided "as is", without warranty of any kind, express or implied, including merchantability, fitness for a particular purpose and non-infringement. AI tools or models do not become authors, copyright holders or warrantors of this project; third-party material remains with its respective owners.
- The mod does not call AI services, run model inference or send raid data to AI services while the game is running; AI was used during development only. The mod does not provide any way to bypass anti-cheat, licence checks or game rules.

### Risk and responsibility

- You use the mod at your own risk. Save corruption, abnormal item/rouble/skill data, crashes, multiplayer desync, ban risk, data loss or other direct or indirect damage arising from installing, using or modifying this project are your responsibility; the maintainer and contributors disclaim liability to the extent permitted by law.
- Back up your saves and mods first, obtain release files from trustable sources, and follow the Escape from Tarkov EULA, the SPT and BepInEx terms, and local law. This project is not affiliated with or endorsed by Battlestate Games, SPT, BepInEx or any referenced project; their trademarks belong to their owners.
- This project targets single-player/offline SPT only. Problems seen with multiplayer, modified clients or unofficial servers are outside support.
- Review the code and permissions yourself before use: the mod changes in-process behaviour with Harmony, reads your own inventory and skill data, and lets durability changes be saved through the game's normal raid save flow. See the sections above for details and unverified items.

### Contributing

- Issues and pull requests are welcome. AI-assisted contributions are welcome too, but you must have the right to submit the content, disclose relevant AI assistance and take responsibility for the final change.
- Do not paste passwords, tokens, API keys, private keys or logs containing personal information into Issues or PRs; attach only the necessary redacted logs and reproduction steps when requesting support.

## License, references and special thanks

This project is released under the [MIT License](LICENSE), Copyright © 2026 WS-CatGirl (路边一只萝莉控芙芙).

### Reference project

- Repository: [WYYQWQ-1 / InRaidRepair](https://github.com/WYYQWQ-1/InRaidRepair)
- Earlier name and author: In-Raid Repair v1.1.1 by **Kirisame dish**
- Upstream license: **MIT License**, Copyright © 2026 Kirisame dish

### What was borrowed

After reading the upstream source, this project referenced the following behavior designs and wrote its own implementation:

- **Right-click entry:** making the game's native `EItemInfoButton.Repair` available in raids again, then intercepting the click to open our own repair window. The three Harmony hook points are `ItemContextInteractionsSwitcher.IsActive`, `ItemContextInteractionsSwitcher.IsInteractive` and `BaseItemContextInteractions.ExecuteInteractionInternal`.
- **Scope of group repair:** firearms handle only themselves; armor, helmets and face protection are handled together with their attached repairable parts (such as ballistic plates and face shields).

### What was independently implemented

The repair slider with live preview, multi-part quotes with a per-part max-durability floor, skill reductions for max-durability loss, price and kit consumption, Intellect XP share, free-repair cooldown/use limits and higher loss, the carried-then-stash rouble payment order, multi-source drag target resolution, bilingual IMGUI and bidirectional config hot-reload were all designed and implemented here. Based on this review, this project's source code was written here; no upstream source files, whole functions, standalone modules, binaries or assets were found to be copied, and it does not include the old portable repair-kit/trader item module. A few literal short statements match upstream because they are standard ways to make the same engine API calls (for example setting `SuccessfulResult.New`, iterating `RepairableComponent` or refreshing an item view). If you find any overlooked substantially similar passage, please point it out via an Issue; I will review it and add attribution or license information as appropriate.

`Reference: logic inspired by WYYQWQ-1 / InRaidRepair (In-Raid Repair by Kirisame dish)`

### Special thanks

Special thanks to **Kirisame dish** for writing and open-sourcing the old In-Raid Repair. That public sharing was an important reference for this project's right-click entry and group-repair design. Thanks also to all authors and contributors in the SPT, BepInEx and open-source communities.

> If you would like to reference this project in your own work, please first read the attribution, acknowledgement and license notes in [Contribution.md](Contribution.md). Project conventions and layout also referenced SPT-NoInsureFilter and SPT-NoMagDebuff, both repositories of the author. Game and SPT rights belong to their respective owners.
