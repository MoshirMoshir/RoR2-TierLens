# Changelog

## 0.2.0

- Adaptive mode, now the default: grades drop for items you already hold, by how well each item stacks (`[Stacking]` section in the grade files). Static mode keeps the list grades.
- Best pick star: in adaptive mode the best choice in Command and other picker menus gets a star.
- Slimmer default badge: thinner border and a smaller letter. The old look is the **High visibility** setting. The grade border is now off by default.
- Curated general and per-survivor grade lists replace the placeholders.
- Fixed: the LookingGlass tooltip line never appeared. The setting now only exists when LookingGlass is installed.

## 0.1.0

- First version: S to D grades with colored borders in Command and other picker menus, the Tab inspect panel, pickup popups and LookingGlass tooltips.
- General and per-survivor grade lists; your own overrides in `BepInEx/config/TierLens/grades.txt`, reloaded while the game runs.
- Every display can be turned off in the config file or in Risk Of Options.
- Built-in grades are placeholders until the curated lists are done.
