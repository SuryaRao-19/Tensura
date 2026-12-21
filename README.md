# TENSURA · Tempest Origins

Surya Rao · LucidForge Studios · Unofficial fan project · Rights review pending

![Ifrit prepares a flame attack in the Ember Ring](docs/m09/ifrit.png)

**M09 · Chapters 2–7 and epilogue.** Continue a Chapter 1 slot and choose **Enter Jura** at the forest exit. Follow the green marker and press Enter at objectives or the village square. Use I for the field diary, M for the map and B for a quick item. Bring Ifrit and the Orc Disaster under control, then press G at the gold seal. The campaign saves at each new stop.

[Campaign guide and playtest](docs/m09/README.md) · [Evidence](docs/m09/evidence.txt) · [Open canon and licensing checks](docs/m09/canon.csv) · [Village festival](docs/m08/festival.png)

**M08 · Settlement and economy.** Choose **Practice → Settlement**. Open the ledger with M, preview the wolf pact and repair the first shelters. Hire households, gather supplies, try the smithy and follow the village through five stages. Use T to locate a highlighted building. The exercise previews later story events in a separate profile.

[Village guide and screenshots](docs/m08/README.md) · [Test and build evidence](docs/m08/evidence.txt) · [Canon and rights checks](docs/m08/canon.csv)

**M07 · Companions and customization.** Choose **Practice → Companions**. Recruit an ally, try a bond task and use V after a hit to link support. P opens the party menu outside combat. Use H for orders, C for human form and N to ride Ranga in slime form. Chapter 1 keeps its own unlocks and save slots. P opens slime styling there.

[Play guide and screenshots](docs/m07/README.md) · [Build evidence](docs/m07/evidence.txt) · [Companion canon checks](docs/m07/canon.csv)

**M06 · Second Life and Storm Dragon Cave.** Choose **New game**, pick an empty slot and follow the station platform east. Use **Continue** for the latest checkpoint or **Save slots** to choose another story. **Practice** keeps the cave survey and serpent trial separate. The character gallery includes later story spoilers.

[Chapter 1 review and controls](docs/m06/README.md) · [Canon and rights checks](docs/m06/canon.csv) · [Character lineup](docs/m05/lineup.png) · [Art pipeline](docs/m05/README.md)

Walk with WASD, run with Shift and interact with Enter. Tap J to chain strikes, hold and release K to charge, press Space to dodge and hold L to guard. Tab locks onto an enemy. Use G for Predator, T for Great Sage and Q, E, R and F to cast. M opens the map. Read the green objective marker and use aqua crystals to save. All 304 planned features remain tracked.

[M04 controls and review](docs/m04/README.md) · [Combat](docs/m03/README.md) · [Cave survey](docs/m02/README.md) · [Foundation](docs/m01/README.md) · [Board and open clearances](spec/v3/TASKS.md) · [Original specification](spec/v3/README.md) · [M00 research](docs/m00/README.md)

## Run in this cloud workspace

Use Python 3.11+ and standard Godot 4.7.2. The art tools and CI also use [Pillow 13.0.0](tools/art/requirements.txt), already installed here. The verified archives are cached locally. From the repository root run

```sh
python3 tools/prepare.py
godot --headless --path game --import
godot --path game
```

The last command requires a graphical display. For headless validation use `python3 tools/ci.py`. For a checked Windows package on Linux use `python3 tools/ci.py --export`. Outputs and logs stay under ignored `builds/`.

On a new machine, the approved add-ons and templates can be cached with `python3 tools/prepare.py --fetch --templates` after download authorization. Omit `--templates` for development without export. Alternatively supply the three matching archives offline as `.cache/dialogue_manager.zip`, `.cache/gut.zip` and `.cache/templates.tpz`. [The active lock](dependencies.lock.json) identifies exact sources, hashes and terms. Run preparation again after changing the V3 data. Never edit the generated catalog or add-ons by hand.

Read [MASTER_PROMPT](spec/v3/MASTER_PROMPT.md), [AGENTS](spec/v3/AGENTS.md), the PRD and the current milestone before development. The owner authorized uploading the project, including the supplied kit and art, to the public work branch. Public visibility grants no franchise or asset license. Character review, distribution rights and release approval remain open.
