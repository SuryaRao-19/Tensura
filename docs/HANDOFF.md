# Tensura · Surya Rao / LucidForge Studios

Repository SuryaRao-19/Tensura, branch **work**. Latest remote SHA is the first field of `git ls-remote origin refs/heads/work`. Compare with `git rev-parse HEAD` before resuming. Each entry records the confirmed remote tip immediately before its own commit so it never predicts its own hash.

Last verified push before this update: 7b0e09d1dbe09871d7e7533ef52c9531066e85b6
Rollback **75fd91d3513e8ec7c2961f9e1a757ba135ce1422** (M08). Use a separate worktree and separate saves. M09 approved at c3bb936, [120/120 tests, combat at 30/60 FPS, Windows x64 export](m09/evidence.txt). Native Windows, physical controller, pacing, art approvals, canon and distribution rights remain open.

## M10 in progress

- 0 · M08 and M09 pushed and verified. [Environment](HANDOFF_ENV.md) and [plan](m10/PLAN.md) written. Tool versions checked. No M10 runtime changes yet.
- 1 · Catalog and Registry done. Preparation, quest tests 2/2 and foundation 13/13 passed. The grove request now comes from Souei after naming. Run python3 tools/prepare.py on checkout.
- 2 · Requests state, branching, bond counts and capacity checks done. Headless import and 4/4 quest tests passed, including both answers for every row and full bag retries.
- 3 · Chronicle carries decisions and bond counts. M09 slots retain their original shape until acceptance. Quest suite 6/6 passed with reload and simulated save failure.
- 4 · O or LT + L3 opens Requests from the village or peaceful fields. Pink markers accept Enter. Quest tests 7/7 passed including village to free-roam choice and claim. Combat locations currently need free roam. Grove not open yet.
- 5a · Reopen active requests at the village to visit known roads. Return east with the same story checkpoint. Quest tests 8/8 passed including locked destinations and an unfinished village phase.
- 5b · Cedar Hollow added. An active Under the roots letter points to Jura before discovery. Gold marker after naming, mint steps for slime, east to return. Headless quest checks 9/9 passed including grid path and durable discovery.
- 6a · Four puzzles and a three-step fishing encounter now precede story choices. Quest suite 10/10 passed including stepping away without progress loss. Fishing uses readable cues, no timed casting.
- 6b · Fourteen two-stop trails, form and active companion lines, claim-derived bonds and rollback done. Quest 10/10 and party 13/13 passed. Clues reset on leaving, letters and final decisions persist.
- 6c · Village Y or LT + Start opens discovered roads. Seventeen one-time landmark rewards and diary entries. Quest suite 12/12 passed, including all 20 routes and 17 sites on the navigation grid. Schedule and merchant split into 6d.
- 6d · Three watch periods and regional weather on excursions. Inspect a discovered market, marsh gate or grove chest again for fixed-price trade, including the off-shift box. Quest 13/13 passed, including purchase rollback. Visual and timing checks deferred.

Next step: Slice 6e, add optional noncanon rare encounters with safe escape, scoped rewards and no story flags.
Pending: Remaining ordered slices in PLAN. No known failing checks. Only fast targeted headless tests for now. Manual playtests, screenshots, full regression and exports deferred.

## Resume prompt

> Continue SuryaRao-19/Tensura on work. Verify git status and git ls-remote origin, read docs/HANDOFF.md, docs/HANDOFF_ENV.md, docs/m10/PLAN.md and spec/v3/AGENTS.md. Resume M10 at the listed next step. Preserve all 304 features and story gates, use only free offline tools and assets, track canon and rights. Run fast targeted headless tests only, skip graphical playtests and exports. Update HANDOFF, commit and push origin/work after every small slice, verify the SHA, never force push or stage caches, builds, secrets or logs. Stop with headroom before M11.
