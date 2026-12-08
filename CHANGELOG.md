# Changelog

## 0.2.0

- Adaptive mode, now the default: grades follow what you already hold. Crit items stop at your real 100% permanent crit, roles that stop paying off (jumps, block chance, healing...) drop once you have enough, and synergy items (Laser Scope, Ignition Tank, Death Mark) rise or fall with what they need. Plain stacking never lowers a grade. Extra copies count for what they really add (a second Ukulele only adds targets), and best pick favors a new item over another copy on a near tie. Built from every item's real stacking formula rather than its description. Roles and rules are editable (`[Roles]`, `[Rules]`). Static mode keeps the list grades.
- Best pick marker: in adaptive mode the best choice in Command and other picker menus is marked with a pulsing gold outline, a BEST tag, dimming the rest, or a star (setting).
- Slimmer default badge: thinner border and a smaller letter. The old look is the **High visibility** setting. The grade border is now off by default.
- Curated general and per-survivor grade lists replace the placeholders.
- Fixed: the LookingGlass tooltip line never appeared. The setting now only exists when LookingGlass is installed.

## 0.1.0

- First version: S to D grades with colored borders in Command and other picker menus, the Tab inspect panel, pickup popups and LookingGlass tooltips.
- General and per-survivor grade lists; your own overrides in `BepInEx/config/TierLens/grades.txt`, reloaded while the game runs.
- Every display can be turned off in the config file or in Risk Of Options.
- Built-in grades are placeholders until the curated lists are done.
