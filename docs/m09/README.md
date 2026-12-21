# M09 · From Jura to the founding of Tempest

**Surya Rao · LucidForge Studios**

Private fan prototype for owner review. Contains ending spoilers.

![Ifrit telegraphs three flame lanes while Ranga follows Rimuru](ifrit.png)

## Start here

Choose **Continue** or **Save slots** and open a completed Chapter 1 slot. Choose **Enter Jura** at the [forest exit](crossing.png). A new game starts at Second Life. The Story route never reads Practice profiles.

Follow the green dot on the map. Press Enter near a green marker, talk to villagers at blue markers and inspect their surroundings. Head east after each objective. M pauses the encounter and opens the [map](map.png). I reads the [field diary](diary.png), including optional memories and the answers you gave. Esc then Enter skips dialogue. A choice still needs a selection.

| Field controls | Action |
| --- | --- |
| WASD, Shift, Enter | Walk, run, interact |
| J or left click, K or right click | Chain attacks, hold and release a heavy strike |
| Space, L, Tab | Dodge, guard, lock a target |
| Q E R F, T | Use skills, open [Great Sage](sage.png) to inspect a target or change the build |
| G | Use Predator in reach of the gold seal after Ifrit or the Orc Disaster |
| B | Use the quick item chosen in the village bag |
| P, V, H, N, C | Party and style, support or rescue, order, ride Ranga in slime form, switch form |

On a controller, A interacts, X attacks, Y charges, B dodges and LB guards. Use the left stick button for Sage, D-pad Down for Predator, LT + Down for the quick item and LT + Up for the diary. The map shows current bindings. Physical controller testing remains open.

**Village square.** Enter continues the story from the central path just below the checkpoint. M opens the ledger. Choose individual building projects or commission the remaining sites with pledged supplies. Trade, gathering and optional drops are never prerequisites. Humanoid equipment comes from the village. Party presets retain an ally, tactics, charms and appearance. Equipment stays in the ledger.

**Checkpoints.** The next stop saves automatically. Village transactions save individually. Combat rooms commit on departure. Defeat and manual reload restart that stop, including its enemies, dialogue, objectives, salves and uncommitted changes. Back up the whole saves folder before trying an older build.

## Route and decision checks

| Chapter | Story actions | Required resolution |
| --- | --- | --- |
| 2 · Forest Allies | Read [wolf tracks](jura.png), hear the elder, protect the barricade and evade the leader's charges | Resolve the pact before recruitment and the first repairs |
| 3 · Dwargon | Recover ore, help the injured miner and make a sword order with Kaijin | Give testimony in a peaceful trial. Return with craftsmen and raise the workshop |
| 4 · Flame and Mask | Share [two fires](camp.png), [choose a memory](choice.png), rescue the scouts and use water against Ifrit | Subdue the spirit and absorb it. Shizu's farewell precedes human form and Sword Slash |
| 5 · Ogre Survivors | Investigate the ruins, stop the guard before the chief in a nonlethal duel and hear each survivor | Name the six before evolved portraits, recruitment and the training yard |
| 6 · Gathering Storm | Hear Treyni, reach the envoy and open two escape routes | Secure the alliance before the general. Use a heavy strike to break his shield and clear reserves |
| 7 · Orc Disaster | Break two seals and witness Gelmud's downfall. Leave the [hunger ring](hunger.png) before its pulse | Interrupt recovery, subdue the Disaster, use Predator and hear the final request |
| Epilogue · Birth of Tempest | Hear three delegations, choose a priority, finish construction and [celebrate](founding.png) | After [credits](credits.png), [travel](travel.png) from the square to 17 campaign destinations including [Dwargon](dwargon.png) |

Each chapter offers two conversations and an environmental clue at the first contact area. For chapters 3 and 5 these are the gate and the training ground. A decision changes a later line and the diary while keeping the shared ending. Free roam is peaceful. The next arc and successor companion remain closed.

## Engineering and coverage

- `game/journey/road.gd` and `voices.gd` define the 22 departures, seven choices, task text, recaps and story grants. `journey.gd` handles interaction and transitions. The route uses approach roads into the two early chapter hubs.
- `game/journey/chronicle.gd` validates a completed cave origin, the sequence of decisions, grants, village stage, skill builds and party. The save service, title and Chapter 1 recap route existing slots into this controller. Practice profiles remain separate.
- `game/world/maps`, `trail.gd` and `road_art.gd` add 16 playable maps across six regional palettes. The existing hub supplies the seventeenth destination. `adversary.gd` uses the existing strike timeline, attack buffer and guard rules. Party, skill, combat, HUD and village scripts connect those systems to Story.
- Backlog 04-01 and 04-03 through 04-20 cover the main story, original dialogue, remembered choices, brief flashback, optional scenes, relationships, form reactions, journal, credits and expansion boundary. The companion field guide and Great Sage provide encounter information for 09-06 through 09-19. These are prototype contributions. A persistent full bestiary and broader adaptive behavior still need review. 04-02 side quests belong to M10. All 304 planned rows remain unchanged.
- [Nine campaign tests](../../game/tests/test_journey.gd) cover every stop and destination, reachability, malformed saves, grant order, choice convergence, credits, five retries, representative counters and save rollback. The full route test positions the player at objectives and uses active strikes with increased damage. It checks progression. Timing and difficulty require separate playtests.

## Evidence and remaining checks

[Build and test evidence](evidence.txt) · [Canon and licensing register](canon.csv) · [Asset registry](../../spec/v3/data/asset_registry.csv)

Godot 4.7.2 and GUT 9.7.1 passed 120 tests. The Windows x64 ZIP includes the executable, matching PCK and notices. Extract all three files together. CI booted the exported PCK with Linux Godot. The graphical checks used keyboard input, software rendering and isolated disposable slots. Selected scenes were played directly, including Chapter 1 into Jura in the exported pack, the camp decision into Ifrit, the Orc Disaster opening, the final village projects through credits and a postcredits trip. The V-Sync warning is specific to this display. Audio output was disabled.

- Check the Windows executable offline on target hardware, audio, frame pacing, remapped controls, controller reconnection, difficulty and close-range visibility with large poses.
- Time three first-time players from New game to credits. The project targets 180 minutes including the opening and Chapter 1. The current scenes and routes are condensed and likely shorter. No first-time median has been measured.
- Review original supplemental dialogue, power timing and scene order against legally available source material. The supplied character studies use static facings and portraits. Final animation, canon evidence, asset approvals and distribution permissions remain pending.
- To compare with M08 use a separate worktree at `75fd91d3513e8ec7c2961f9e1a757ba135ce1422` and separate user data. M08 cannot read later story slots. Preserve the M09 saves.

**Next milestone** is M10 Side quests and exploration, pending owner approval.
