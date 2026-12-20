# TENSURA · Tempest Origins — M00 review

**Surya Rao · LucidForge Studios | 2026-12-20 UTC | Private, unofficial fan project**

**Recommendation for approval.** Use Godot 4.7.2 standard with typed GDScript, Compatibility rendering and native movement, combat, AI states and saves. Use Dialogue Manager 4.3.0 for authored conversations behind a narrow adapter and GUT 9.7.1 only during development. This combination compiled a branching resource and ran the selected upstream tests. Avoid a template merge. Preserve all 304 planned features and the early Season 1 campaign.

**Status.** Research and testing on accessible sources are complete. M00 remains open for the blocked source checks and owner decisions below. No game implementation, dependency adoption, canon approval or release clearance. M01 has not started.

| Review item | Evidence |
|---|---|
| Inputs | [45 original file hashes](kit.csv), [V3 brief](../../spec/v3/MASTER_PROMPT.md), [project constraints](../../spec/v3/AGENTS.md), [M00 scope](../../spec/v3/prompts/M00.md) |
| Sources | [19-entry decision matrix and rights review](sources.md), [42 URLs](links.csv), [exact candidate pins](candidates.lock.json) |
| Implementation | [Architecture, campaign, image findings, milestone tests and Windows checklist](implementation.md) |
| Checks | [Headless output and diagnostics](evidence.txt), [offline snapshot tests](check.py) |
| Tracking | [Tasks](../../spec/v3/TASKS.md), [changes](../../spec/v3/CHANGELOG.md), [proposed decisions](../../spec/v3/docs/13_Risks_Decisions.md), [asset registry](../../spec/v3/data/asset_registry.csv) |

## Reproduction and limits

The cloud checkout began on branch work at `8df79de4364cc042950ada8b5fb7f4b253248b7b`, matching origin/main. This is the pre-M00 rollback point. Revert the local audit commit if needed, preserving later user work. No remote write. Files affected are the root index and Git rules for preserving original line endings, the spec/v3 kit with four appended records, and docs/m00. The registry now separates three supplied briefs from 87 missing production requests. No original feature, unlock, priority or art approval changed.

Debian 13 Linux x86-64, 4 CPU quota, 32 GiB memory limit, about 60 GiB free at start. Git 2.56.1, Python 3.12.14, Godot 4.7.2 official ed1daf0bf. Standard Linux editor already present. Windows editor and matching templates were checksum-verified in temporary storage only. No global template installation. No Windows host, owner hardware, game scene, playtest or gameplay screenshot available.

1. At repository root run `python3 spec/v3/tools/validate.py` then `python3 docs/m00/check.py`. These validate the planning snapshot. The topology check models destination chapter availability, not collision geometry, quest completion or actual game reachability.
2. To repeat compatibility checks after download approval, use independent temporary project directories outside the checkout. Verify hashes and Git tree entries from the candidate lock before loading code. Use a clean home per candidate and block networking. Only mount the editor and system dependencies read-only plus the individual writable probe. M00 used Bubblewrap with isolated namespaces and environment. Never load a template into the game.
3. Use a config version 5 Compatibility probe. Copy only the named add-on into addons and enable its plugin.cfg where present. Run `godot --headless --import` twice. For the combined probe register DialogueManager as an autoload pointing to addons/dialogue_manager/dialogue_manager.gd. Import a start cue with a question and two response branches. Check the generated DialogueResource for both choices and a valid cue.
4. Use GUT's pinned test/unit files test_comparator.gd, test_input_factory.gd and test_one_to_many.gd in test/. Include test/resources/tools/gut_internal_tester.gd and test/resources/doubler_test_objects/ from the same revision. Run `godot --headless -s addons/gut/gut_cmdln.gd -gdir=res://test -gexit`. Require 61 passing tests, 159 assertions and no engine errors. An earlier run reported success despite a missing fixture base class. Check logs and counts as well as exit codes.
5. For export, use a separate project with a bare Node main scene, the dialogue fixture, and no GUT files. Make the verified windows_release_x86_64.exe template available under the probe home's Godot export_templates/4.7.2.stable. Set Windows Desktop to x86_64, all resources, separate PCK and resource modification off. Preserve the same isolated editor home between import and export. An initial disposable-home run logged an importer error despite writing files. Two subsequent clean release-probe cycles produced identical hashes. Verify the packed dialogue and scene, then run `godot --headless --main-pack probe1.pck --quit-after 20` on Linux. This smoke test runs the empty scene. It does not validate Windows execution, dialogue playback, controls, visuals or gameplay.

## Risk register and decisions

| Severity and owner | Finding | Required response or exit condition |
|---|---|---|
| High · owner and research | 13 GitHub URLs reachable. The proxy denied 29 requests across ten other hosts. No independent canon or asset-pack confirmation. | Recheck [blocked sources](sources.md#evidence-limits) with permitted access or supplied legal source notes. Log exact episode/time or page. Keep uncleared material out. |
| High · narrative | Chapter 1 teaches absorption. Both Predator and Great Sage are marked c2 in skills.json. Five synthesis examples carry generic canon-verification labels. | Review early references before changing data. Propose introductory absorption and guidance in the cave, expanding controls in c2. Mark invented recipes as such in a future approved revision. Test Shizu farewell and naming flags independently of chapter number. |
| High · content | 21 character records include two Rimuru forms. 28 active, two unique and zero passive definitions. No full recipe, enemy, item or quest datasets. | Preserve targets of 20+ named characters, 30 actives, 20 passives, 15 recipes, 25 enemy variants, 8–10 bosses, 8 companions, 50 items, 10 outfits, 20 side quests, 12 buildings and 30 achievements. Seven boss concepts are named. Author remaining definitions and validate distinct IDs as each milestone opens. |
| High · art and rights | Three schematics lack approved model sheets. Registry misses future audio, fonts, UI, effects, enemy variants and stage-specific revisions. | Extend provenance records before production, review in-engine at native size, require owner sign-off per stage. No release assets from unverified sources. Keep private pending IP permission. |
| High · engineering | One candidate crashes, another overwrites saves. Editor update checks and false-green exits can hide problems. | Adopt no templates. Verify pinned versions, offline operation, logs, package contents and test counts in CI. Use backup/migration failure injection and idempotent transactions. |
| High · world | The first connection is one-way despite generic return text. Chapter-only destination gates cannot enforce epilogue credits or scripted locks. | Approve explicit exceptions. Require per-edge flags and safe spawn validation. Test early hub shortcuts, arena retries and free-roam return. |
| High · production | Placeholder art, repeated acceptance text and unprofiled content can obscure release quality. | Keep the 20-minute cave as a quality gate before scaling to 24 maps. Track actual playtime, art review, controller latency and owner laptop profiling. No schedule guarantee. |

**Owner review requested.** Confirm the baseline and proposed decisions, including the cave progression interpretation, prologue return exception and priority handling. Keep unresolved references gated. On M00 clearance the next authorized milestone is [M01 foundation and CI](../../spec/v3/prompts/M01.md), using the existing private workspace.
