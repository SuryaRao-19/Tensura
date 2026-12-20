# TENSURA · Tempest Origins

Surya Rao · LucidForge Studios · Private, unofficial fan project

![Rimuru after Shizu in the private art gallery](docs/m05/human.png)

**M05 · Character art pipeline.** Open **Character art** on the title screen. Browse 29 stage studies with Left and Right. Use Up and Down to turn, Enter to change expression, G to toggle gear, S to check the silhouette and Z to check actual scale. A previews an aura and W changes supported weapon finishes. Esc returns to the title.

[Full lineup](docs/m05/lineup.png) · [Review guide and export instructions](docs/m05/README.md) · [Design checks](docs/m05/reviews.csv)

The studies adapt the supplied private briefs and silhouette sheet. They include story spoilers. All 29 need owner review before animation and licensed Season 1 comparisons for accuracy. Gallery choices never unlock campaign forms or skills. All 304 feature rows remain tracked.

For combat choose **Explore the cave** or **Serpent trial**. Move with WASD, run with Shift and interact with Enter. Tap J to chain strikes, hold and release K to charge, press Space to dodge and hold L to guard. Tab locks onto an enemy. Use G for Predator, T for Great Sage and Q, E, R and F to cast. M opens the map.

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

Read [MASTER_PROMPT](spec/v3/MASTER_PROMPT.md), [AGENTS](spec/v3/AGENTS.md), the PRD and the current milestone before development. Retain the existing checkout. No remote publication or public release.
