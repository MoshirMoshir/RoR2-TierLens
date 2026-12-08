# TierLens

Letter grades (**S**, **A**, **B**, **C**, **D**) for Risk of Rain 2 items, shown where you decide what to take:

- **Command and other picker menus**: a grade letter in the corner of every option and a border in the grade's color. In adaptive mode the best choice gets a star.
- **Inspect panel**: the same badge when you press Tab on a ground item, multishop terminal or printer.
- **Pickup popup**: the badge on the icon of the item you just picked up.
- **LookingGlass tooltips**: a `TierLens: S` line at the top of [LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) item tooltips (inventory, scoreboard, Command hover, pings).

Client-side: the host and other players don't need the mod.

## Adaptive and static mode

**Adaptive** (default): each copy you already hold lowers an item's grade, so a fresh good item beats a fifth copy of one you have. How fast depends on how the item stacks:

| Stacking | Effect per copy held | Examples |
|---|---|---|
| strong | barely drops | Soldier's Syringe, ATG Missile, pearls |
| normal | drops about a grade every few copies | most items |
| weak | drops quickly | Tougher Times, Old Guillotine, Hopoo Feather |
| once | D after the first copy | |
| crit | normal, D once you have 100% crit chance | Lens-Maker's Glasses |

The score is `grade value / (1 + falloff × copies held)`, with S = 5 down to D = 1 and falloff 0.05 (strong), 0.1 (normal) or 0.25 (weak). Equipment always shows its list grade. LookingGlass tooltips show the list grade next to the adjusted one when they differ.

**Static**: always the list grade.

## Grade lists

There is a general list and optional per-survivor lists. With **Per-survivor lists** on, an item's grade comes from the first of these that has it:

1. your section for the survivor you're playing, in `grades.txt`
2. the built-in section for that survivor
3. your `[General]` section
4. the built-in `[General]` section

### Editing grades and stacking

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

A `[Stacking]` section sets an item's stacking for adaptive mode:

```
[Stacking]
Feather = once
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
| Best pick star | on | Adaptive mode: star on the best choice in picker menus |
| Command and picker menus | on | |
| Inspect panel | on | |
| Pickup popup | on | |
| LookingGlass tooltips | on | Only listed when LookingGlass is installed |

## Building

`.\build.ps1` compiles against the installed game and an r2modman profile (no NuGet), then writes `Moshir-TierLens-<version>.zip`. Override paths with `-Game` and `-ModProfile`.

Source: https://github.com/MoshirMoshir/RoR2-TierLens
