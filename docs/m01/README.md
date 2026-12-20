# M01 · Project foundation and CI

**Review build 0.1.0 · 2026-12-20 · Surya Rao / LucidForge Studios**

[Run instructions](../../README.md) · [Evidence](evidence.txt) · [Dependency pins](../../dependencies.lock.json) · [Open checks](../../spec/v3/TASKS.md)

![Title screen at twice the internal resolution](title.png)

The M00 recommendations were approved. This private shell provides a way to inspect five slots, adjust master volume, reduce motion, read credits and notices, and exit. No campaign or map is available. The cave illustration is original procedural scenery for the title, with no claim about canonical geography. The lettering, illustration and motes are logged for art review. No external art, audio, model sheet, paid tool or gameplay template was used.

## Engineering scope

| Backlog IDs | Implementation and boundary |
|---|---|
| 14-01–07, 14-25 | Typed GDScript, Compatibility renderer, 480×270 integer viewport and Godot's default 60 physics ticks. Seven project autoloads separate state, events, settings, audio, data, routes and storage. The actor command contains IDs, tick and aim. Future simulation, enemy definitions, quest definitions and actor state machines have reserved module locations. No networking. |
| 14-03, 14-15, 14-21–22 | Preparation projects the approved structure of chapters, characters, maps and skill seeds into local JSON. Registry stages all indexes before swapping immutable definitions. Presence never grants a skill or form. The one dialogue adapter reads a compiled, project-authored branch in development tests only. |
| 14-11–13 | Five-slot checkpoint service validates a temporary file, rotates a verified backup, then renames the primary. Orphaned temps are ignored. Invalid and future primary files block overwrite. Explicit backup load restores memory only. No automatic repair. Schema 1 to 2 is a synthetic migration adding playtime. Only initial prologue state is accepted at M01. Settings are separate. |
| 14-16–22 | Offline clean-copy import, headless boot, GUT tests, deliberate failure check, separate release staging, Windows x64 export, package-content checks and headless PCK launch. Preserve the same disposable Godot profile across import and export. No public CI or upload. |
| 12-01–03 | Title and slot status only. The menu does not present unavailable gameplay actions. Later milestones own saving from encounters, continue flow and full accessibility. |

All 304 original backlog rows remain byte-identical. Engineering IDs describe work touched, not a declaration that every listed feature is finished. M00 checks now allow milestone checkbox changes and validate the new asset rows in addition to the original snapshot.

## Development and CI

- Source commit `fbe9bd3`. For the pre-M01 baseline use `81a63c2`. To roll back, revert the M01 review and implementation commits in reverse order. Preserve player files and unrelated changes.
- [prepare.py](../../tools/prepare.py) verifies pinned archive SHA-256 and Git revision stamps before extracting the two add-ons into ignored directories. The installer disables the Dialogue Manager editor update request locally. GUT runs via CLI without its editor plugin. The M00 candidate snapshot remains historical. The active lock pins only the approved tools. The Godot digest there is for the standard template pack. The editor is checked by official version and commit, with archive checks documented in M00.
- [ci.py](../../tools/ci.py) uses temporary project copies and an isolated Linux user profile. A clean run requires the cached archives. Release staging omits tests and GUT before import. The script rejects engine errors, warnings, orphans, incomplete tests, incorrect executable architecture and missing package entries. The single failing M01_SENTINEL assertion occurs only in a temporary negative-control run. Its nonzero exit is required. Logs are under `builds/logs/`. Use only artifacts from a successful run.
- [Local pre-push hook](../../.githooks/pre-push) runs the offline gate for outgoing branch commits from Git archives. Optional activation is `git config --local core.hooksPath .githooks` after checking existing hook configuration. No hook was installed, no remote workflow or paid runner configured, and nothing pushed. The hook does not perform a push itself.
- The export command stages `builds/TempestOrigins-M01-Windows.zip` with EXE, separate PCK and notices. Keep all three together. The Windows resource editor is disabled, so executable metadata and custom icon verification remain release tasks.

## Verification and limitations

[Title](title.png) · [Settings](settings.png) · [Licenses](licenses.png). These are Linux window captures at 960×540 under Xorg and Mesa software rendering. Keyboard checks exercised slot inspection, volume adjustment, motion toggle, credits, license viewer, back navigation and confirmed exit. The virtual driver reported unsupported V-Sync. No hardware performance conclusion follows.

The first migration test exposed a numeric type mismatch. Additional corruption cases exposed invalid JSON logging and a schema comparison error. Final checks cover all three. The suite also covers duplicate and dangling IDs, invalid chapter entries, checkpoint safety, wrong slots, cut-off writes, backup selection, locked forms, both dialogue choices and nonoverlapping menu controls.

**Remaining Windows playtest checklist**

- [ ] Extract the ZIP on a clean Windows x64 machine. Launch offline with the PCK beside the EXE and confirm no network request or missing dependency.
- [ ] Check sharp 2× and 4× rendering, resizing, keyboard and physical controller focus, slot status, mouse volume adjustment, motion reduction, notices, cancel and exit.
- [ ] Restart and confirm settings persist separately from slots. Check filesystem replacement semantics with the checkpoint tests on Windows.
- [ ] Record hardware and driver details. Review the title art. Preserve all 29 unresolved URL checks, per-stage canon and third-party licensing gates in the board before content intake.

Next milestone after owner review is M02 movement and maps. No M02 implementation is included.
