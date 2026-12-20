# TENSURA · Tempest Origins

Surya Rao · LucidForge Studios · Private, unofficial fan project

![Great Sage scanning a web spider in the cave](docs/m04/sage.png)

**M04 · Predator, Great Sage and skills.** Choose **Explore the cave**, weaken an amber beetle and press G near its violet mark to absorb it. Press T for offline analysis, skills and builds. Choose **Serpent trial** for synthesis practice and a hidden finisher. Training recipes persist separately from campaign slots. All 304 planned features remain tracked.

Move with WASD, run with Shift and interact with Enter. Tap J to chain strikes, hold and release K to charge, press Space to dodge, and hold L to guard. Tab locks onto an enemy. Cast with Q, E, R and F. M opens the map. The HUD shows alternate keys when an existing remap takes priority.

[M04 controls and review](docs/m04/README.md) · [Combat](docs/m03/README.md) · [Cave survey](docs/m02/README.md) · [Foundation](docs/m01/README.md) · [Board and open clearances](spec/v3/TASKS.md) · [Original specification](spec/v3/README.md) · [M00 research](docs/m00/README.md)

## Run in this cloud workspace

Use Python 3.11+ and standard Godot 4.7.2. The verified archives are cached locally. From the repository root run

```sh
python3 tools/prepare.py
godot --headless --path game --import
godot --path game
```

The last command requires a graphical display. For headless validation use `python3 tools/ci.py`. For a checked Windows package on Linux use `python3 tools/ci.py --export`. Outputs and logs stay under ignored `builds/`.

On a new machine, the approved add-ons and templates can be cached with `python3 tools/prepare.py --fetch --templates` after download authorization. Omit `--templates` for development without export. Alternatively supply the three matching archives offline as `.cache/dialogue_manager.zip`, `.cache/gut.zip` and `.cache/templates.tpz`. [The active lock](dependencies.lock.json) identifies exact sources, hashes and terms. Run preparation again after changing the V3 data. Never edit the generated catalog or add-ons by hand.

Read [MASTER_PROMPT](spec/v3/MASTER_PROMPT.md), [AGENTS](spec/v3/AGENTS.md), the PRD and the current milestone before development. Retain the existing checkout. No remote publication or public release.
