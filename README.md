# TENSURA · Tempest Origins

Surya Rao · LucidForge Studios · Private, unofficial fan project

![Storm Dragon Cave crossing](docs/m02/bridge.png)

**M02 · Movement and maps.** Choose **Explore the cave** to survey four interconnected rooms. Find the four gold echo stones and set a return anchor at an aqua beacon. This private traversal preview keeps its discoveries in memory, separate from campaign slots. All 304 planned features remain tracked.

Use WASD to move, Shift to run, Enter to interact and M or Esc for the map. Use arrows and Enter on menus. Controller bindings are listed in the milestone review.

[Milestone review](docs/m02/README.md) · [Foundation](docs/m01/README.md) · [Board and open clearances](spec/v3/TASKS.md) · [Original specification](spec/v3/README.md) · [M00 research](docs/m00/README.md)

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
