# QA ORIGAMI-032: Delete legacy art (Kenney furniture, Crafter character, old surfaces)

**Result: PASS → COMPLETED**

The CI evidence is in `Reports/build/ORIGAMI-032.md`. That run is 46258216949 with head `21e21b1`, which contains the merge `38a5297`.

## Checks run

| Command | Result |
|---|---|
| `git merge-base --is-ancestor 38a5297 21e21b1` | true |
| Unity CI run 46258216949, job `unity (Origami)` | success. EditMode 798/798. PlayMode 397 total: 395 passed, 0 failed, 2 known inconclusive. Windows build ok |
| `python3 studio/scripts/check_shots.py --strict <12 player shots>` | exit 0, all ok, 0.0 % magenta |
| Per-shot brightness compared with run 46255570051 (031) | all 12 within ±0.01, worst is bed at -0.0043 (table in the build report) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 |
| Independent grep of `Games/Origami/Unity/Assets` (see below) | no remaining load of a deleted file |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | The task explicitly permits deleting Art/Workshop (Kenney), Art/Characters (Crafter) and the unused old Surfaces textures | PASS | The task title and criterion 1 give the permission. The deletions in `78cf801` are all under `Art/` (scope OK in review). `find Assets -type d -name Workshop/Characters` under Art finds nothing |
| 2 | No remaining Resources key references a deleted file (ArtKeys grep + Unity CI PlayMode) | PASS | Script: all 28 `const` keys in `ArtKeys.cs` resolve to a file under a `Resources/` folder. Of the 47 path-like strings in `ArtKeys.cs`, the only ones that do not resolve are `Surfaces/WoodFloor` and `Surfaces/PlasterWall`, and both are in the `RemovedSetPrefixes` denylist (line 87). The literal `Resources.Load*` keys in code are `_PipelineSample` and `Audio/`, and both exist. Other matches are negative assertions or path-string tests: `WorkshopRoomTests:419`, `WorkshopAssetsTests:61,76`, `ArtImportRulesTests:61,88`, and doc comments. CI: `WorkshopAssetsTests` 47/47, `WorkshopRoomTests` 11/11, `ArtImportRulesTests` 49/49, PlayMode 0 failed. player.log has no missing-resource, null-load or magenta warnings |
| 3 | CREDITS/ASSETS cleaned up, check_meta OK, working-tree size reported | PASS (with W-1) | check_meta OK. The task result records `art_size_before` 8.7M and `art_size_after` 6.4M. Tracked `Art/` is 6,056,684 B today (`git ls-files … \| du -cb`), which confirms review W-1: the CREDITS figure of 6,071,340 B is stale. This is cosmetic and deferred in DECISIONS. `du -sb` gives 6,082,587 B only because it also counts the ignored `Tools~/__pycache__/` |
| 4 | Screenshots match 031 (mean brightness ±0.01) | PASS | All 12 player shots are within ±0.01, worst delta -0.0043 on bed. The bed difference is only the toast panel's fade alpha (bounding box 172,558–852,604). The scene pixels are identical, and 9 shots are bit-identical or have a max diff of 1 or less |

## Bugs

None.

## Notes / untested

- W-1 (CREDITS whole-folder byte figure): reconfirmed, and it is still deferred. It does not block.
- Review item I-1 (`ArtImportRules.LegacySets` still lists `Workshop`/`Characters`) is harmless dead data and belongs to an architect task.
- The Windows build was exercised only by the automated shot tour on WARP. Nobody played it by hand.
- Downloaded evidence is in `/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci22/`: `tr/` holds the test results and logs, `shots/player/` the new player shots, `shots/player.log` the player log, and `base/player/` the 031 shots.
