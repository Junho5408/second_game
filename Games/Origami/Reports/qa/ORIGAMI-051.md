# QA ORIGAMI-051 (v3 T10 Runtime) — round 1

**Result: PASS (local) → AWAITING_UNITY** (unity-compile / unity-editmode / unity-playmode are judged by CI)

Branch worktree-wf_6b061817-9ae-4, commits 78a237d, 632192d (review fd86c1b), base 06af5b8.

## Commands
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS — 966/966 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-051` | OK |
| Runtime (Core + Scripts) built with `dotnet build --no-incremental` against the CI player UnityEngine DLLs (netstandard2.1, C# 9) | 0 errors, 0 warnings (so no CS0618 = no `[Obsolete]` shim use in Runtime) |
| PlayMode tests (all but Render/) built against that Runtime + NUnit + TestTools stub | 0 errors, 0 warnings (no CS0618) |
| `grep -rnE "BookLayout\.\|PopularModelId\|TotalDays\|BuyPage\|\.PagePrice\|OpenBook\(\)\|Pricing\.SalePrice\(" Scripts Tests/PlayMode` | 0 hits |
| Out-of-scope consumers of removed/changed Runtime members (`Editor/`, `Tests/EditMode/Render`, `Tests/PlayMode/{Render,FoldTable,ArtSet,AssetPipeline,AudioSet}`, `BootstrapTests`) | none (Editor uses only `SoundBoard.ResourcesFolder`, unchanged) |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-392/C-395/C-394/C-397 + F-007 AC-08/09, F-008 AC-06, F-010 AC-07, F-011 AC-08, F-013 AC-03, F-014 AC-04 (buy), F-015 AC-06 (S1, E closes); shim refs 0; PlayMode green | PASS locally (tests exist and compile; values recomputed), PlayMode green **pending CI** | See recomputation below; shim grep 0 + 0 CS0618 |
| 2 | SoundBoardTests / DiagramRasterTests off shims (BUG-042-3) | PASS | 0 CS0618 in the PlayMode build; grep 0 |
| 3 | check_scope OK, verify_core PASS, check_meta OK | PASS | table above |
| 4 | BookPanelTests (`BookLayout.PageCount`) / FakeBookHost (`ClampToSpread`) off shims (BUG-043-1) | PASS | grep `BookLayout.` 0 hits |
| 5 | ORIGAMI-046 PlayMode red fixed: `SheetYaw` ≥ DailySheets entries; Book tests migrated | PASS locally, green **pending CI** | `PaperStackView.SheetYaw` has 11 entries = `MaxSheets` (BossSheets 9 + LampOil 2) ≥ DailySheets 6; regression assert `WorldPropsTests.cs:275` |

### Recomputed expected values (GAME_RULES / CONTENT_SPECS)
- Price tags F-010 AC-06/07, day 1 (popular B1), house base 8 (CONTENT §1), formula R-015 `floor(floor(base×GRADE×DEMAND/10000)×SAT/100)`:
  ★2 k1: floor(8·100·150/10⁴)=12 → 12; ★3 k2: 18 → floor(18·0.6)=10; ★1 k3: 7 → floor(7·0.3)=2 → **[12, 10, 2]**, faded [F, T, T], total 24.
  Day 2 (popular B2) ★3 house: 8·150·100/10⁴ = **12**, ink, not faded. Test `F010_AC07_PriceTags_AC06Example_...` asserts exactly these.
- Money: 20 − 2 + 2 sheet cost (first free) = 16 before the night, 16 + 24 = 40 after → matches test.
- Quotas (GAME_RULES QUOTA): 3/30, 6/100, 9/260, 12/610 → calendar test amounts; F-007 AC-09 day 1 "3 · 30", day 4 "6 · 100" → test `F007_AC09_...` (text `다음 빚: 3일 밤 30원` per C-392 wording; the AC's "3 · 30" is the (night, amount) pair — not a defect, see review W-4).
- B2 price 30 (CONTENT §1 `B2 (30)`), 4 silhouettes (4 models per book) → test asserts.
- Chalkboard days 1–12 = R-015 table B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6, day 13 empty → test `F011_AC08_Chalkboard_...` uses exactly this array.
- Price-tag slots: 6 (`SlotCount`), faded alpha 128 = opacity 0.5.

## Tests added
None. Every criterion item already has a named PlayMode test (BookPanelTests, WorldPropsTests, WorkshopStoryBookTests, SoundBoardTests); the shim criterion is a static check verified above.

## Bugs
None found.

## Untested / pending
- Unity compile, EditMode and PlayMode run only in the `unity` CI workflow — not yet run for this commit. Expected PlayMode exceptions per §15.10: EditorShotTour counter pose (T12) and the known OnGUI inconclusive.
- Visual placement of shelf spines (review W-3, fixed constants) — check in CI screenshots.
- `BossPageAvailable` is hard-wired `false` (review W-1) — BOSS spine untestable until T6/T11 wire the boss state.
- `Scripts/Audio/README.md` stale (W-2, out of scope).
