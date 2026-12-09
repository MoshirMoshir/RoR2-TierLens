# Changelog

## 0.4.0

- Best pick uses each item's own stacking size (`[Stacking]`): copies add while different items multiply, so a second Crowbar (+75% on +75%) counts 57% of the first, a second Watch 83%, and Shaped Glass and Alien Head (which multiply per copy) never lose value.
- Chance caps follow the survivor's main attack proc coefficient: Tri-Tip, Stickybomb and Needletick cap at 167 for MUL-T, 200 for REX and Bandit (Burst) and 133 for Captain.
- Chance items heading for their 100% cap (Lens-Maker's, Tri-Tip, Stickybomb, Needletick) stay worth stacking in the best pick until the cap; damage multipliers still spread.
- Gasoline and Will-o'-the-wisp count as linear: each copy adds damage and blast radius.
- Scrapper: the marker now points at the item to scrap (red, lowest value of its last copy) instead of the best item to keep, and moves on after each scrap.
- Fixed: a failed read of grades.txt (file locked mid-save) dropped your own grades until you saved again; it now keeps them and retries.
- Mode setting text describes adaptive mode as it works now.
- New icon: Lens-Maker's Glasses with an S grade tag, on Thunderstore and in the Risk Of Options menu.
- Tougher Times holds its grade up to 10 copies (about 60% block). Backup Magazine drops past 5. Extra Beads of Fealty do nothing.
## 0.3.0

- Adaptive roles and caps rebuilt from every item's real stacking formula rather than its description: bleed and collapse chance caps, Focused Convergence's 3-stack limit, movement speed in percent, cooldowns in Alien Head equivalents, Death Mark's 4-debuff threshold. Hyperbolic items such as Old Guillotine no longer drop just for the label.
- Extra copies count for what they really add (`[Copies]`): a second Ukulele only adds targets, so it rates at 35% of the first. Linear items keep their grade.
- Best pick weighs stacking against something new: each copy you hold shrinks what the next adds relative to your build, so the marker spreads across good items instead of piling onto one. Ties go to the survivor's own key items, then the built-in rank order.
- Death Mark counts debuff kinds the way the game does: Gasoline and Kjaro's Band are one burn.

## 0.2.0

- Adaptive mode, now the default: grades follow what you already hold. Crit items stop at your real 100% permanent crit, roles that stop paying off (jumps, block chance, healing...) drop once you have enough, and synergy items (Laser Scope, Ignition Tank, Death Mark) rise or fall with what they need. Roles and rules are editable (`[Roles]`, `[Rules]`). Static mode keeps the list grades.
- Best pick marker: in adaptive mode the best choice in Command and other picker menus is marked with a pulsing gold outline, a BEST tag, dimming the rest, or a star (setting).
- Slimmer default badge: thinner border and a smaller letter. The old look is the **High visibility** setting. The grade border is now off by default.
- Curated general and per-survivor grade lists replace the placeholders.
- Fixed: the LookingGlass tooltip line never appeared. The setting now only exists when LookingGlass is installed.

## 0.1.0

- First version: S to D grades with colored borders in Command and other picker menus, the Tab inspect panel, pickup popups and LookingGlass tooltips.
- General and per-survivor grade lists; your own overrides in `BepInEx/config/TierLens/grades.txt`, reloaded while the game runs.
- Every display can be turned off in the config file or in Risk Of Options.
- Built-in grades are placeholders until the curated lists are done.
