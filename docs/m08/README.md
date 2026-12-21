# M08 · Settlement and economy

Surya Rao · LucidForge Studios · Godot 4.7.2 · Owner review

![The council hall and tavern during the founding festival](festival.png)

[Build and test evidence](evidence.txt) · [Canon and licensing ledger](canon.csv) · [Task board](../../spec/v3/TASKS.md) · [Feature backlog](../../spec/v3/data/feature_backlog.csv)

## Visit the village

Choose **Practice → Settlement**. The exercise previews later story events and contains spoilers. A separate local save keeps the village independent of Chapter 1, trial research and companion practice. No event here advances the campaign.

1. Open the ledger with **M**. Select *Wolf pact*, confirm and dismiss the short scene. Spend [pledged supplies](first.png) on the residence, wolf pens and farm in any order.
2. Under **Work**, welcome a household for two barley. Assign a grower, then visit the [cedar grove](work.png). A grower adds one barley to every outing. Reassign that household to the watch for hides and stronger defenses.
3. Return to **Village** for the Dwargon milestone. Build the workshop before the smithy. Complete the market to trade. Highlight a building and press **T** to [locate it](locator.png) on foot.
4. Try an [iron bar](forge.png) under Craft. The starter bag has exactly two ore and one charcoal. A second attempt needs more materials. Try the ridge or [market](buy.png). Compare the cost with the resale value before spending.
5. After Shizu, gear affects practice drills. After naming the survivors, build the training yard, research hall and storehouse. A drill tests defense and equipment. Use the quick salve to recover. Try a [storage transfer](store.png) in each direction.
6. Preview the marsh alliance and postwar reconciliation. Finish the tavern and infirmary before the council. Confirm the [founding](founding.png) to see the festival, the new name and visiting caravans.

| Action | Keyboard | Controller |
|---|---|---|
| Walk and run | WASD and Shift | Left stick and RB |
| Talk, visit or gather nearby | Enter | A |
| Ledger | M | Back or Start |
| Tabs and selection | Left/right and up/down | D-pad |
| Accept or confirm | Enter or Space | A |
| Locate highlighted building | T | Y |
| Cycle trade or transfer quantity 1, 5, 10 | X | X |
| Sort bag or recipes by name, type or default order | X | X |
| Switch deposit and withdrawal | Z | Y |
| Use quick provision in the village | Q | Y |
| Cancel or close, open Profile from the field | Esc | B |

The mouse selects tabs and rows. Scroll to browse, click a selected row to act and click the footer to close or cancel. Use the keyboard or a controller for movement and secondary actions. To leave, open **Profile → Save and return** and confirm. Successful changes save immediately. Reentry starts in the square.

## What changes

| Stage | Story requirement | Construction budget, wood / stone / ore | Services |
|---|---|---|---|
| [0 · Tents](tents.png) | Arrival | 0 / 0 / 0 | Grove and spring outings, resident conversations |
| [1 · Shelters](shelters.png) | Wolf pact | 18 / 8 / 0 | Housing, [wolf pens](pens.png), barley and watch duties |
| [2 · Trade](trade.png) | Craftsmen return | 18 / 16 / 6 | Workshop, smithy, market, mining and weaving |
| [3 · Training](training.png) | Named survivors | 20 / 16 / 6 | Drills, enchantments, medicines and storage |
| [4 · Festival](packed.png) | Postwar construction, then federation | 24 / 19 / 7 | Infirmary, cooking, council and caravan choice |

Construction uses protected grants totaling **80 wood, 59 stone and 19 ore**. Each grant equals that phase's bill. Sales, crafting and full bags cannot consume it. Progress through Shizu and the marsh alliance also gates equipment and regional supplies. The council building alone cannot trigger the name change.

## Economy and balance

- **Income.** Four routes produce different goods. Every third outing adds regional loot. Visiting a gathering sign in person guarantees the local bonus. Up to four households can work as grower, miner, weaver or watch. Each contributes one unit per outing. The watch also adds four defense.
- **Trade.** Prices are fixed. A cedar log costs five coins and sells for two. Each resale rounds down per unit before multiplication. Every recipe's output price is at most the total retail value of its inputs, so repeating purchases, transformations and sales cannot generate coins. Gathering and household production create new resources.
- **Choice.** Market deliveries consume two barley, then two fish, two boards and two flatbreads. At two deliveries the [welcome and stock](reputation.png) change. Reputation never gates a building or alters prices. Choose [river trade](treaty.png) for cord, cloth and tea or forge trade for bars, steel and swords. Only one delegation supplies stock at a time.
- **Capacity.** Fifty goods share forty bag slots. Each item stacks to 99. Storage adds one stack per good. A final consumed stack can free space for the product. Failed transactions leave inventory, coins and equipped items unchanged. Story keepsakes remain outside trade and storage.
- **Gear.** Equip blades, armor and charms from Bag. Remove equipped gear through Profile before using it in a recipe. Upgrade a sword with steel, then etch it with quartz and ink. The residence displays one crafted decoration. Drill damage decreases with armor, power and village defense. The infirmary offers free rest.
- **Balance still to test.** Outings resolve immediately and can be repeated. The tests cover access, price bounds and no-grind construction. Playtest spending pace, late-game surpluses, household choices and readability before setting campaign rewards. Population and construction costs are game values.

## Coverage and boundaries

| IDs | M08 behavior |
|---|---|
| 07-01–05, 07-17, 07-19, 07-23–25 | Stage IDs, residents, household recruitment, jobs, protected building grants, production, population and visual progression |
| 07-06–13, 07-16, 07-18, 07-20 | Twelve sites, field visits, recipes, training and defense, decorations and founding festival |
| 07-14–15, 07-21–22 | Market deliveries, standing, route unlocks and caravan diplomacy |
| 08-01–03, 08-08, 08-12–15, 08-17, 08-19–20 | Stacks, categories, rarity, sorting, regional gathering and loot, trade, storage and protected keepsakes |
| 08-04–07, 08-09–11, 08-16, 08-18 | Thirty recipes, comparison, equipment, upgrades, enchantment, provisions and quick use |

The walkable 64 × 48 hub uses the specified map ID and 16-pixel tiles. The ledger represents services. Interiors, later campaign maps and story-driven recruitment remain for M09. The combat drill here is a damage calculation. Village gear and healing affect practice only. M09 should invoke the ordered story events from actual checkpoints, connect gear, skills and supplies to the campaign, and retain isolation from the practice profile.

[Inventory](../../game/inventory/goods.gd) and [settlement](../../game/settlement) contain the economy, save model, ledger and original village art. The [hub scene](../../game/world/maps/goblin_village.tscn) is registered through SceneRouter and the title menu. [Tests](../../game/tests/test_village.gd), the [build gate](../../tools/ci.py), the asset registry, M00 checks and project version were updated. No new tools, libraries, external assets or network services were added.

The profile is `user://village_practice.json`. Writes validate a temporary file and rotate a verified backup before replacement. If recovery is offered, confirm it to keep the damaged file and restore the backup. With no readable backup, the game protects the original and blocks edits. Preserve all profiles before moving or resetting them.

## Windows x64 checklist

Extract the three files from `builds/TempestOrigins-M08-Windows.zip` together. Launch `TempestOrigins.exe` offline. Linux ran the packaged game data. Native Windows execution and physical controller checks are pending.

- [ ] Check integer scaling, focus, controls, audio and frame pacing at the owner's normal resolution.
- [ ] Play the route above with keyboard and controller. Check confirmation, cancel, building location, tree collisions and the bridge exit.
- [ ] Close and reopen at each stage. Check job output, trade quantities, failed crafts, full storage, quick slots and backup restoration on a disposable profile.
- [ ] Verify other save slots, companion presets and trial research remain separate. Record time and spending before and after the festival.

For rollback, use M07 commit `c1607590423db13d772701895a44a7417b7f1905` in a separate worktree and preserve local user data. M09 awaits owner approval.
