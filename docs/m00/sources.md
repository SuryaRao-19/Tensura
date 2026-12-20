# Source and dependency audit · 2026-12-20 UTC

[Exact URL checks](links.csv) · [Candidate pins, license links and SHA-256](candidates.lock.json) · [Original file inventory](kit.csv) · [Test evidence](evidence.txt)

The supplied V3 ZIP has SHA-256 `df88c59d376353248f24a638bd1092ab5b5f7d5b5e1e9a7ad48535f26b50a792`. All 45 entries were read, including 13 design documents, five JSON files, both CSVs, all three images, prompts M00–M14, project rules, logs and validator. The original checkout had only a heading in README. The four appended records preserve the original prefixes. The kit's claims about upstream sites remain distinguishable from this run's findings.

## Recommended review set

Every entry is **unapproved**. No installation in the checkout. Prefer standard Godot with typed GDScript, native TileMapLayer, AnimationPlayer and an explicit component FSM. Add one isolated dialogue adapter and one development-only test runner if accepted. The following table accounts for all 19 manifest entries. The lock also identifies the two audio projects by upstream repository. Links in the lock point to the reviewed revisions.

| Source | Observed version and terms | Compatibility evidence and disposition |
|---|---|---|
| godotengine/godot | 4.7.2-stable, MIT, retain engine and bundled third-party notices | Installed version matches upstream commit and Linux binary. Standard export templates and Windows editor checked. 4.8-stable also listed, outside this baseline. |
| nathanhoad/godot_dialogue_manager | v4.3.0 MIT | README says 4.6+, upstream demo declares 4.8/C#. Tested only GDScript add-on on 4.7.2. Branching text compiled. Prefer stateless authoring with story flags outside the plugin. Disable editor check_for_updates, enabled by default. Check exported build offline. |
| bitwes/Gut | v9.7.1 MIT via addons/gut/LICENSE.md | Upstream table maps 9.7.1 to 4.7.x. The latest-release API returned 9.6.1 for 4.6.x. Ran matching tests on 4.7.2. Exclude GUT and fixtures from exports. |
| dialogic-godot/dialogic | 2.0-alpha-20 MIT | README minimum 4.3, plugin.cfg 4.5+. Imported twice, ObjectDB leak warnings. Timeline alternative only. Exclude example fonts and CC BY-SA 4.0 typing audio. |
| derkork/godot-statecharts | v0.22.5 MIT | Isolated GDScript add-on imported twice. Hierarchy is useful for complex state charts but an extra owner for attack transitions risks conflicting cancel rules. Defer. Demo icons have separate attribution. |
| limbonaut/limboai | v1.8.1 MIT text, GDExtension 4.6 build | 1.8.x supports 4.6+ extension and 4.7 module. 1.9.0 targets 4.8. Linux extension registered and reimported. Windows DLLs present, unrun. Defer native binary until AI complexity warrants it. Demo art CC BY 4.0 excluded. |
| AbsolutionAI/godot-rpg-template | 7c48359e48 MIT, no latest release | Godot 4.7. Booted menu and TestLevel separately for 120 iterations. PlayerController uses 200 px/s and immediate facing attack, SaveManager directly overwrites one JSON. Study actor separation. Reject as base given 90/130 movement, timed combos and five atomic slots. |
| theantihero/godot-2d-rpg | 072a7b9c94 MIT with multiple notices, no latest release | 4.4+ typed dictionaries. Transfer states, hit/hurt boxes and player persistence worth studying. ResourceSaver/Loader conflicts with data-only saves. Import crashed twice. Bundled TileBitTools 1.1.0 alone reproduced signal 11. Bundled Dialogue Manager 3.5.0 separately produced SVG and theme errors. Empty default locale fails at start_screen.gd:17. Reject. |
| pixel-boy/NinjaAdventure | 6ac78232d5, no latest release or explicit license found in tree or license API | project.godot declares 4.3 Forward Plus. Tree suggests controller, weapons, damage and teleportation. No established save contract. Metadata only. No code or art reuse, no execution. |
| GDQuest | Organization page, HTTP 200 | No project specified. Reference only. Require per-project pin, license and version review before use. |
| Pixelorama | v1.2.4 MIT | Preferred external pixel editor. Source README specifies Godot 4.7.1. Use free upstream standalone build, exchange PNGs, test pivots and alpha. Check source format interoperability before adopting. |
| LibreSprite | v1.3 GPL v2 | Alternative external editor. Test layered source round-trip and palette before choosing. No editor redistribution. |
| Tiled | v1.12.2 GPL editor and plugins, BSD libtiled and other components | Optional external editor. Prefer native layers to avoid a second import pipeline. Verify terrain, Y-sort, collision and object IDs before considering an importer. |
| Audacity | Audacity-4.0.2 GPL v3 | Upstream GitHub license checked. External original SFX editing only. Test WAV import. |
| LMMS | v1.2.2 GPL v2 text | Upstream GitHub license checked. External composition only. Validate loop points and Ogg playback. Samples, presets and plugins require separate review. |
| Godot docs | [4.7 docs license](https://github.com/godotengine/godot-docs/blob/9adca4c1c72917bfe1b7be3108abed5ce26696a6/LICENSE.txt), CC BY 3.0 | GitHub license text checked. Reference only. Match API checks to 4.7. |
| Ninja Adventure assets | Itch listing described as CC0 in kit, inaccessible here | Quarantine until exact pack, author, version, free price, included terms and per-file exceptions are checked. Never extend pack terms to GitHub code. |
| Kenney | Catalog, no pack selected | Require a named free pack, actual terms, hash and visual match. |
| OpenGameArt | Catalog, mixed terms | Check each file, author, attribution and modification terms. Prefer documented CC0 or original work. |

No external art or audio editor was installed or run. File exchange checks are prospective. MIT reuse requires preserving copyright and permission notices. Tool licenses do not clear bundled examples, fonts, sounds, music or franchise rights. Record author, exact source, revision, download digest, terms, changes, approval and credit line before import. Reject unclear provenance, paid requirements and extracted anime, manga, game or soundtrack assets. Maintain private use pending rights review even with original artwork.

## Evidence limits

All 12 GitHub repositories and the GDQuest profile returned HTTP 200. Inspected GitHub API repository, release, commit, tree, license and available README records. For each tested GitHub source ZIP, matched the commit stamp and every extracted file's Git blob ID against the pinned recursive tree. Export-ignored upstream files are absent from some archives. Archive hashes are local observations, not published signatures. GUT fixtures fetched separately were checked against the same tree. LimboAI binary matched release SHA-256. Godot archives matched release SHA-256 and SHA512-SUMS.txt, whose digest matched the release API. The installed executable matched the extracted Linux file byte for byte.

The other 29 URLs failed at proxy CONNECT with 403. Site availability, content and terms remain unresolved. Recheck the exact URLs in links.csv after allowing the following research hosts, preserving existing access. These are development sources only.

- Asset and tool sites — pixel-boy.itch.io, kenney.nl, opengameart.org, www.audacityteam.org, lmms.io, docs.godotengine.org.
- Story and visual sites — www.ten-sura.com (19 character paths), www.primevideo.com, kodansha.us, yenpress.com.

Record the resolved title, identity, season, region, date and terms for each. Two Rimuru forms share a URL. Both Geld entries also share one, so a 200 alone cannot distinguish the designs. A profile can depict a later evolution. No frame, dialogue, episode timestamp, volume page, license grant or canon accuracy was inferred from an inaccessible page.
