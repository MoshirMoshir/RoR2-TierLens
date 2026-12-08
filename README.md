# TierLens

Letter grades (**S**, **A**, **B**, **C**, **D**) for Risk of Rain 2 items, shown where you decide what to take:

- **Command and other picker menus**: a grade letter in the corner of every option and a border in the grade's color.
- **Inspect panel**: the same badge when you press Tab on a ground item, multishop terminal or printer.
- **Pickup popup**: the badge on the icon of the item you just picked up.
- **LookingGlass tooltips**: a `TierLens: S` line at the top of [LookingGlass](https://thunderstore.io/package/DropPod/LookingGlass/) item tooltips (inventory, scoreboard, Command hover, pings).

Client-side: the host and other players don't need the mod.

> **0.1.0 note:** the built-in grades are rough placeholders. Curated general and per-survivor lists come in a later version.

## Grade lists

There is a general list and optional per-survivor lists. With **Per-survivor lists** on, an item's grade comes from the first of these that has it:

1. your section for the survivor you're playing, in `grades.txt`
2. the built-in section for that survivor
3. your `[General]` section
4. the built-in `[General]` section

### Editing grades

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

Names are the game's internal names (`Bear` is Tougher Times, `CritGlasses` is Lens-Maker's Glasses). Survivor sections use body names such as `CommandoBody`, `HuntressBody` or `EngiBody`. Unknown names are reported in `BepInEx/LogOutput.log`.

## Settings

In `BepInEx/config/com.Moshir.TierLens.cfg`, or in game under **Settings > Mod Options** with [Risk Of Options](https://thunderstore.io/package/Rune580/Risk_Of_Options/) installed:

| Setting | Default | |
|---|---|---|
| Enabled | on | All grades on or off |
| Per-survivor lists | on | Off: everyone uses the `[General]` list |
| Grade letter | on | Letter in the corner of item icons |
| Grade border | on | Colored border around item icons |
| Command and picker menus | on | |
| Inspect panel | on | |
| Pickup popup | on | |
| LookingGlass tooltips | on | Needs LookingGlass |

## Building

`.\build.ps1` compiles against the installed game and an r2modman profile (no NuGet), then writes `Moshir-TierLens-<version>.zip`. Override paths with `-Game` and `-ModProfile`.

Source: https://github.com/MoshirMoshir/RoR2-TierLens
