# TierLens

Letter grades (**S**, **A**, **B**, **C**, **D**) for Risk of Rain 2 items, shown where you decide what to take:

- **Command and other picker menus**: a grade letter in the corner of every option. In adaptive mode the best choice is marked.
- **Inspect panel**: the same badge when you press Tab on a ground item, multishop terminal or printer.
- **Pickup popup**: the badge on the icon of the item you just picked up.
- **LookingGlass tooltips**: a `TierLens: S` line at the top of [LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) item tooltips (inventory, scoreboard, Command hover, pings).

Client-side: the host and other players don't need the mod.

## Adaptive and static mode

**Adaptive** (default): an item keeps its list grade unless what you already hold changes what it would add. Stacking alone never lowers a grade: ten Soldier's Syringes leave Syringe at its list grade.

- **Hard caps**: crit, bleed (Tri-Tip Dagger) and collapse (Needletick) chance stop at 100%, and Focused Convergence does nothing past 3 stacks. Crit chance: Lens-Maker's Glasses drops only as your permanent crit nears 100%, counted the way the game's stat code adds it: survivor base, 10% per Glasses or Irradiant Pearl, 5% from Predatory Instincts, Harvester's Scythe and Shatterspleen. Temporary crit (Hiker's Boots, buffs) doesn't count. Railgunner turns crit into weak-point damage, so for her it never caps.
- **Enough is enough**: some roles stop paying off past a point: movement speed (+100%), extra jumps (3), block chance, armor, healing, barrier and cooldown reduction (about 9 Alien Heads, where skills hit the 0.5 s floor). 
- **Extra copies are worth what they add**: many items bring their whole effect with the first copy and only a part with more. Ukulele's chance and damage are fixed and copies add 2 targets, so a second Ukulele counts 35% of the first. Every item's value per extra copy comes from its first-copy and per-stack numbers (`[Copies]`). Items that scale linearly keep their grade; Hiker's Boots even gains, since its crit chance and crit damage grow together.
- **Stacking vs. something new**: copies of one item add to each other, while different items multiply (Crowbar x Delicate Watch x Focus Crystal). So the 5th Soldier's Syringe adds +15% attack speed to the +60% you already have, and a second Crowbar adds +75% to +75%, while a new item multiplies with everything. The best-pick marker accounts for that: the next copy of an item counts 1 / (1 + step x copies held), where step is what one copy adds (0.75 for Crowbar, 0.2 for Watch and Focus Crystal, 0.15 by default, 0 for Shaped Glass and Alien Head, which multiply per copy; `[Stacking]`). It spreads across good items before piling onto one. The grade letters don't include it. Ties go to items the survivor's own list rates higher, then the built-in rank order.
- **Stacking math**: grades follow each item's real formula (wiki stack data, checked against the game's code where it matters), not its description. Hyperbolic and exponential items aren't penalized for the label alone: Old Guillotine's hyperbolic threshold still multiplies damage against elites by 1 + 0.13 per copy, and each Alien Head makes skills 1.33x as frequent.
- **Synergy**: items that multiply something else are weaker without it and rise with it. Laser Scope needs crit, Ignition Tank needs burns, Death Mark and Noxious Thorn need debuff types, Rejuvenation Rack needs healing. Mild synergy lifts an item at most one grade; items that do nothing without their partner (Laser Scope, Ignition Tank, Death Mark) go as far as the score says.
- **No balancing**: lacking a stat never raises an item, so the grades never steer you toward health.

Equipment always shows its list grade. LookingGlass tooltips show the list grade and the reason when they differ, e.g. `TierLens: C (list S: crit 96 of 100 cap)`.

**Static**: always the list grade.

### Best pick marker

In adaptive mode the best choice in Command and other picker menus is marked. **Best pick marker** picks the style: a pulsing gold outline (default), a BEST tag, dimming the other options, a star, or off.

In the scrapper, which lists items you hold, it works the other way round: each item is rated by what its last copy is worth to you, and the marker turns red (a SCRAP tag in tag style) on the one worth least. It moves to the next item after each one you scrap.

## Grade lists

There is a general list and optional per-survivor lists. With **Per-survivor lists** on, an item's grade comes from the first of these that has it:

1. your section for the survivor you're playing, in `grades.txt`
2. the built-in section for that survivor
3. your `[General]` section
4. the built-in `[General]` section

### Editing grades and adaptive roles

The files are in `BepInEx/config/TierLens/` (in r2modman: **Settings > Browse profile folder**):

- `grades.default.txt`: every built-in grade, for reference. Rewritten each launch, so don't edit it.
- `grades.txt`: your own grades. Copy lines from the default file and change them. Edits apply while the game runs.

```
[General]
Syringe = A
Mushroom = -        # '-' removes the grade

[EngiBody]
Mushroom = S
```

Adaptive mode reads `[Roles]` (what an item gives and needs), `[Copies]` (what each extra copy adds), `[Stacking]` (what one copy adds relative to none, for the best pick) and `[Rules]` (how each role holds up). Survivor rules also cover low proc coefficients: MUL-T's nailgun (0.6), REX's Inject (0.5), Bandit's Burst (0.5) and Captain's shotgun (0.75) need more Tri-Tip Daggers to reach a 100% bleed. A survivor rule replaces the general one, so override it in your own `[Rules:<Body>]` section. The built-in ones are at the end of `grades.default.txt`, and `grades.txt` explains the format:

```
[Roles]
Feather = jumps
CritDamage = critdamage, scales crit

[Rules]
jumps = enough 2
crit = cap 100, full 40

[Rules:RailgunnerBody]
crit = uncapped, base 100
```

Names are the game's internal names (`Bear` is Tougher Times, `CritGlasses` is Lens-Maker's Glasses). Survivor sections use body names such as `CommandoBody`, `HuntressBody` or `EngiBody`. Unknown names are reported in `BepInEx/LogOutput.log`.

## Settings

In `BepInEx/config/com.Moshir.TierLens.cfg`, or in game under **Settings > Mod Options** with [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) installed:

| Setting | Default | |
|---|---|---|
| Enabled | on | All grades on or off |
| Mode | Adaptive | Adaptive or Static, see above |
| Per-survivor lists | on | Off: everyone uses the `[General]` list |
| Grade letter | on | Letter in the corner of item icons |
| Grade border | off | Colored border around item icons |
| High visibility | off | Thicker border and a larger letter |
| Best pick marker | Pulsing outline | Adaptive mode: Pulsing outline, BEST tag, Dim others, Star or Off |
| Command and picker menus | on | |
| Inspect panel | on | |
| Pickup popup | on | |
| LookingGlass tooltips | on | Only listed when LookingGlass is installed |

## Building

`.\build.ps1` compiles against the installed game and an r2modman profile (no NuGet), then writes `Moshir-TierLens-<version>.zip`. Override paths with `-Game` and `-ModProfile`.

Source: https://github.com/MoshirMoshir/RoR2-TierLens
