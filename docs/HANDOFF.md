# Tensura · Surya Rao / LucidForge Studios

Repository SuryaRao-19/Tensura, branch **work**. Latest remote SHA is the first field of `git ls-remote origin refs/heads/work`. Compare with `git rev-parse HEAD` before resuming. Each entry records the confirmed remote tip immediately before its own commit so it never predicts its own hash.

Last verified push before this update: c3bb936fcfc158d49d911a41c288ccb59de7c51b
Rollback **75fd91d3513e8ec7c2961f9e1a757ba135ce1422** (M08). Use a separate worktree and separate saves. M09 approved at c3bb936, [120/120 tests, combat at 30/60 FPS, Windows x64 export](m09/evidence.txt). Native Windows, physical controller, pacing, art approvals, canon and distribution rights remain open.

## M10 in progress

- 0 · M08 and M09 pushed and verified. [Environment](HANDOFF_ENV.md) and [plan](m10/PLAN.md) written. Tool versions checked. No M10 runtime changes yet.

Next step: Slice 1, author and validate the 20 quest definitions.
Pending: Remaining ordered slices in PLAN. No known failing checks. Only fast targeted headless tests for now. Manual playtests, screenshots, full regression and exports deferred.

## Resume prompt

> Continue SuryaRao-19/Tensura on work. Verify git status and git ls-remote origin, read docs/HANDOFF.md, docs/HANDOFF_ENV.md, docs/m10/PLAN.md and spec/v3/AGENTS.md. Resume M10 at the listed next step. Preserve all 304 features and story gates, use only free offline tools and assets, track canon and rights. Run fast targeted headless tests only, skip graphical playtests and exports. Update HANDOFF, commit and push origin/work after every small slice, verify the SHA, never force push or stage caches, builds, secrets or logs. Stop with headroom before M11.
