# Risks and decisions
High: art consistency (owner review each character), scope (vertical slice first), canon conflicts (episode/page log), copyright (private only, no ripped assets), dependency incompatibility (pin and isolate), AI regressions (small commits/tests), save corruption (backup/migration), performance (profile actual hardware). Proposed decisions: 480×270, Godot, early Season 1, 24 maps, 180 minutes, LucidForge Studios branding, original supplementary quests. All require owner review. Several months or longer is plausible; no guaranteed timeline. Multiplayer deferred.
## Decision log template
Date | decision | alternatives | reason | owner approval | affected files.

## M00 proposals · 2026-12-20

| Decision | Alternative | Reason | Owner approval | Affected files |
|---|---|---|---|---|
| Godot 4.7.2 standard, Compatibility, native actor FSM | 4.8 upgrade or full template | Verified installed editor, fewer native dependencies, own combat and save boundaries | Pending | docs/m00/candidates.lock.json, future game/project.godot |
| Dialogue Manager 4.3.0 behind adapter, GUT 9.7.1 for tests only | Dialogic alpha or native branching | Successful combined import and fixture, no competing plugin | Pending | future game/addons, narrative, tests |
| Separate introductory absorption and Sage guidance from expanded c2 loadout | Use seed unlocks literally | Preserve cave objectives and avoid assumed canon timing | Pending episode check and owner | data/skills.json, data/chapters.json |
| Keep priorities, implement prerequisite tests, accessibility and telegraphs early | Schedule strictly by CSV priority | PRD acceptance and safe combat take precedence | Pending | data/feature_backlog.csv, prompts/M01–M13 |
| Private, original art, review each stage before animation | Reuse mockups or external sprites | Mockups lack identifying details and release rights | Pending | data/asset_registry.csv, data/characters.json |

## 2026-12-20 · M01

Surya approved the M00 recommendations. Use the existing checkout, Godot 4.7.2, Dialogue Manager 4.3.0, GUT 9.7.1 and native simulation boundaries. Active tool pins live in dependencies.lock.json. Original V3 candidates and M00 observations remain historical snapshots. This approval does not clear third-party art, canon references or release rights. Track those separately in TASKS.md.

M01 engineering choices for review — isolate the GUT CLI and sample dialogue from release files, use a generated local catalog, and make checkpoint safety opt-in. M01 accepts only the initial prologue state. Future milestones must extend validation and migration before adding unlocks. The initial title vista is noncanonical and pending art review.

## 2026-12-20 · M02

Surya authorized movement and maps. Use a separate cave survey scene to exercise c1 without skipping the eventual campaign prologue or granting skills. Use the approved one-way prologue link and preserve the Veldora pact gate. Session anchors and noncanon echo stones remain distinct from campaign progression. The four original atlases and the V3-based slime study are private prototypes pending review. Keep the remaining 20 map definitions and all later unlocks gated. See docs/m02 for traversal evidence and limitations.

## 2026-12-20 · M03

Keep the serpent in a replayable training arena accessed through the title. This lets the owner judge timing and difficulty before deciding on chapter placement. Keep the Sealed Chamber peaceful. Retain survey discoveries on defeat and reset transient foes and hazards on room entry. Never grant campaign skills, loot or quest flags in a trial. Proposed tuning and art remain subject to review.

Use one physics timeline per strike to drive the active window, drawn arc and victim set. Keep cooldowns running during the local 40 ms visual hold. Prototype enemies and sounds are original, offline and registered for replacement or approval. Keep the existing dependency lock. See docs/m03 for test coverage and balance concerns.

## 2026-12-20 · M04

Surya approved M03. Keep cave absorption and guidance introductory, with five available cave effects and no campaign writes. The C2 seed for unique skills remains a balance reference pending licensed verification. Use the existing optional serpent trial as a noncanonical research space. The five synthesis names and the Tempest Burst practice sequence confer no campaign unlocks. A separate versioned training file records recipe IDs and reconstructs spent ingredients. All other practice state lasts for the session.

For review, use a 25% absorption threshold, a 48 px approach, a 4 MP cost floor including Body Slam, 3 mastery gains per skill per room and 12 total, and passive expansion at 5 and 10 spent points. Slime remains the only live form. Test the post-Shizu clearance and sword rules with isolated fixtures. Keep wolf, extra forms and unresolved resistance timing sealed. Preserve all earlier licensing and canon questions. See docs/m04 for controls and evidence.

## 2026-12-20 · M05

Surya approved M04. Keep the private gallery outside progression. Use separate revisions for elder and named Rigurd, ogres before and after naming, Orc Lord and Disaster, and the distinct successor. The large successor uses 64 × 64 for shield clearance. Use independent gear overlays on tested poses. Validate attack indices 2 and 3 against the existing physics phases. Cast, hurt and defeat preview rates remain provisional.

Treat the supplied silhouette sheet and briefs as design input. The proxy refused 19 reference tunnels. No licensed Season 1 timing evidence was added. Track the precise study digest and owner decision per row in docs/m05/reviews.csv. Require approval before authoring motion and re-review changed pixels. Canon verification and distribution rights remain independent. Pillow 13.0.0 is an existing MIT-CMU build tool. Nothing new runs in the game process. See docs/m05 for the review route.

## 2026-12-21 · M06

Surya approved M05. Use the supplied private slime and dragon studies for static story art. Keep per-design animation approvals and distribution clearances independent. Treat the station, rival creatures, field challenges, echo melodies, conversation choices and rewards as original gameplay adaptations. Keep exact episode timing, skill terminology, perception order, art and rights review open in docs/m06/canon.csv.

Retain the approved one-way opening. Require herb gathering, beetle and spider learning, three successful field casts, the brood keeper and pact. Echoes and the serpent remain optional. Do not grant later forms, the forest chapter or training recipes. Safe saves restore full resources, cleared cooldowns and durable progress at a room entrance or aqua crystal. Return from the optional pit to the pool checkpoint. No encounter snapshots or executable save content. The fast run with scene skips cannot establish first-time duration. Measure reading, exploration, repeat deaths and optional paths independently.

## M07 · 2026-12-21

Surya approved M06. Practice assumes post-Shizu and post-naming progression in an isolated local profile. The Chapter 1 story permits only slime styling. Share one support clock across the active party, including swaps, rescues and room changes. Preserve original character studies and separate modifiers from appearance. Ten coordinated layer combinations reuse the same human study. Reserve later story integration, wolf and extra forms, and successor Geld for their documented gates. No new dependencies.

Surya explicitly authorized upload to the existing public repository including the supplied kit and art. Use the work branch and leave main unchanged. The asset registry's private prototype status describes intended use and pending review. It does not imply that the uploaded files are private. This decision grants no third-party rights or final distribution clearance. Continue tracking evidence in docs/m07/canon.csv, docs/m05/reviews.csv and TASKS.md.

## M08 · 2026-12-21

Surya approved M07. Exercise the canonical map ID and the planned sequence in Practice until M09 supplies campaign events. The practice profile cannot change story slots. Reserve a fixed construction grant per phase, derived from completed story events and building IDs. Household jobs, purchases, crafting and reputation remain optional. Sell at half retail rounded down per item. Bound every recipe's price by the combined input prices. Repeatable outings and regional bonuses require economy playtesting before campaign tuning.

Use original local pixel scenery and static M05 poses. Keep territory, household numbers, individual offers, gear effects, conversations and service timing provisional. Verify naming, the postwar sequence, costume approvals, exact licensed evidence and permissions independently. See docs/m08/canon.csv. M09 awaits owner approval.

## M09 · 2026-12-21

Surya approved M08. Use the existing five slots and schema 2, with a validated Chapter 1 origin and an ordered record of departures. Keep a stop's unfinished encounter and consumable changes in memory until departure. A defeat reloads the last checkpoint. Save village transactions individually. Preserve the construction budget so optional gathering cannot block the ending. Use the village square for story decisions and the separate Practice menu for previews. The epilogue opens travel to the 17 M09 locations without repeatable rewards.

Choose dialogue consequences that preserve the story outcome. Require deliberate Predator input for Ifrit and the Orc Disaster. Keep the successor locked and finish before Milim. Use original dialogue, regional terrain and combat indicators with the supplied studies. The scenes are condensed. Runtime, fight tuning, full character animation, source accuracy and rights remain open. See docs/m09/canon.csv for the evidence still needed. M10 awaits approval.

## Unified campaign foundation
Keep schema 2 and the four legacy Sage preset slots. Validate RPG inputs separately and derive combat values anew. Cave silver joins the settlement wallet once. Gluttony is a gameplay formula under Predator pending episode timing review. Early form gates, fan art permissions, Windows playtesting and rights clearance remain open. No distribution approval or new dependency is implied.

The campaign keeps its 16 px navigation grid and Y-sorted 2D actors. A projected terrain plane renders the same atlas in a separate 3D viewport. The existing laboratory scenes stay available to regression tests. Boss Rush uses a copy of the post-credits slot and writes exhibition records separately. Offline Godot tools were used on Linux because the listed desktop content tools were unavailable. The merchant service uses Great Sage before recruitment, with existing study images for Kaijin and Treyni pending painted replacements. The 11 additional painted portraits and permissions remain open.
