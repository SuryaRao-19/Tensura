# Recreate the Tensura workspace

Observed Debian GNU/Linux 13 (trixie), x86_64, kernel 6.18.64, Python 3.12.14, Pillow 13.0.0 and standard Godot 4.7.2.stable.official.ed1daf0bf at /usr/local/bin/godot. GUT 9.7.1 is test only. Dialogue Manager 4.3.0 and the export template are pinned in dependencies.lock.json. No paid or network runtime service is needed.

Start a clean checkout on the other account. If already provisioned, check the remote and status first and preserve any edits. Use the new account's GitHub connector with repository write access. Never copy credentials or settings files.

```sh
git clone --branch work https://github.com/SuryaRao-19/Tensura.git
cd Tensura
git status -sb
git ls-remote origin refs/heads/work
python3 --version
godot --version
python3 -c 'import PIL; print(PIL.__version__)'
```

For a bare machine use a Python 3.12.14 installation. After download authorization or using locally supplied verified files, provision the free tools. The engine archive hash comes from docs/m00/candidates.lock.json.

```sh
set -e
mkdir -p .cache "$HOME/.local/bin"
python3 -m venv .cache/venv
. .cache/venv/bin/activate
python3 -m pip install -r tools/art/requirements.txt
curl -fL https://github.com/godotengine/godot/releases/download/4.7.2-stable/Godot_v4.7.2-stable_linux.x86_64.zip -o .cache/engine.zip
echo 'cadd3204e728a35d3f13adb7fd0d7902636b79f6b95c40c265eb73b6c35329e4  .cache/engine.zip' | sha256sum -c -
unzip -p .cache/engine.zip Godot_v4.7.2-stable_linux.x86_64 > "$HOME/.local/bin/godot"
chmod +x "$HOME/.local/bin/godot"
export PATH="$HOME/.local/bin:$PATH"
godot --version
python3 tools/prepare.py --fetch
```

For offline setup provide .cache/dialogue_manager.zip and .cache/gut.zip from the locked archive URLs. Only export needs .cache/templates.tpz (about 1.2 GiB, optional authorized fetch with `python3 tools/prepare.py --fetch --templates`). The preparation script verifies archive hashes. Run these from the checkout root after setup or a catalog change.

```sh
export GODOT="$(command -v godot)"
export XDG_DATA_HOME="$PWD/.cache/test-data"
python3 tools/prepare.py
"$GODOT" --headless --path game --import
python3 spec/v3/tools/validate.py
python3 docs/m00/check.py
"$GODOT" --headless --path game -s addons/gut/gut_cmdln.gd -gexit -gtest=res://tests/test_journey.gd
```

PATH suffices for normal use. GODOT is an optional CI override and XDG_DATA_HOME isolates test saves. No DISPLAY, API key or custom secret is needed for headless checks. Keep .cache, builds, generated catalog/add-ons, temporary logs, user data and credentials out of Git. Skip exports and graphical checks under the current M10 instructions.
