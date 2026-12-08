# Grade sources

Sources for the built-in grades in `data/grades.default.txt` (curated December 2026, after the Hallowed Concepts DLC).

## Main reference: EchoTM item rankings (YouTube; needs some adjustments)

Meal, red, void, green and white rankings. The rank order is cut into S to D. There is no boss, lunar or Hallowed video yet.

- https://youtu.be/Tr_peORcc_U (meal)
- https://youtu.be/9F18I4XaZnc (red)
- https://youtu.be/EUxt9IVzemE (void)
- https://youtu.be/y-r2v8JF3RQ (green)
- https://youtu.be/vL2G6mV-3Bs (white)

## Tier lists and builds

- https://rogueranker.com/risk-of-rain-2-characters/ (per-survivor builds)
- https://justgameguides.com/game/risk-of-rain-2/items/tier-list?board=common (also has builds)
- https://riskofrain2.wiki.fextralife.com/Item_Tier_List (boss and lunar tiers)
- https://www.gamebrief.net/blog/risk-of-rain-2-item-tier-list-2026 (Hallowed tiers; Enforcer and Acolyte builds)
- https://gamerant.com (Enforcer and Acolyte guides)
- https://riskofrain2.wiki.gg (item tiers, effects and patch notes)
- https://deltiasgaming.com/risk-of-rain-2-ror2-all-items-tier-list/ (refuses automated fetches; not used)

## Adaptive roles and rules

- Stacking formulas for every item: https://riskofrain2.wiki.gg/wiki/Module:Items/Data (raw: append `?action=raw`).
- Checked against the game's code (`RoR2.dll` IL): permanent crit sources in `CharacterBody.RecalculateStats`,
  Death Mark's 4-debuff threshold in `GlobalEventManager.ProcDeathMark`, Focused Convergence's cap of 3 in
  `HoldoutZoneController.FocusConvergenceController`.
  Bleed rolls `procCoefficient x bleedChance` (`GlobalEventManager.ProcessHitEnemy`).
- Item stacking types and diminishing relative returns: https://riskofrain2.wiki.gg/wiki/Item_Stacking and
  https://deltiasgaming.com/risk-of-rain-2-ror2-formulas-guide-how-item-stacking-actually-works/
  (same-source bonuses add, different sources multiply; Tougher Times 8-12 sweet spot).
- Damage sources multiply: https://youtu.be/7MTKPm1f8WM. When to stop stacking (Lens-Maker 10, Focused
  Convergence 3, Beads 1, Backup Magazine 4-5, Crowbar 1-3): https://youtu.be/QM9lRiImr58.
- Community consensus (r/riskofrain "I have two friends who are giving me different pieces of advice",
  screenshot): variety for damage multipliers and proc chains; stack chance items to their cap (Lens-Maker's,
  Tri-Tip), Gasoline/Wisp/AtG/bands scale well per copy; Slug, Medkit, Feather, Quail need only a few.
- Survivor proc coefficients: riskofrain2.wiki.gg survivor pages (skill infoboxes).
