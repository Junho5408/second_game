# Review SPIRITDEPTHS-093 — P-54 hover outline centred on the lifted picture (re-review)

**Result: APPROVED_WITH_WARNINGS**

Base `c74d317`. Round 1 commits: `022b206`, `7ee62c0`. Fix round commits: `429947b` (fix), `faf70db` (status). Reviewer: code-reviewer.

## History
- **Round 1: CHANGES_REQUESTED.** F-1 (blocking): `LiftOf` recomputed `PictureLift` at the board clock after `TickTerrainFx` had advanced it, and it overwrote `a.LiftNow` as a side effect. On bob-flip frames the outline sat 1 ap (2 px) off the drawn picture, so the stormjelly test could not pass. F-2 (warning): the outline does not follow hop, lunge or bump offsets, and nothing recorded this.
- **Round 2 (this report).** Re-review after fix 1.

## Checks run
- `check_scope.py SpiritDepths SPIRITDEPTHS-093` → OK. `BoardView.Ambience.cs` is now in `file_scope`.
- `verify_core.sh SpiritDepths` → PASS (3618/3618)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- Unity PlayMode is not runnable here. It is covered by the task's `unity-playmode` item in CI.

## Round-1 items
| Item | Status | Evidence |
|---|---|---|
| F-1: the outline uses the lift drawn this frame, and the read has no side effect | Resolved | `BoardView.Ambience.cs:180`: `LiftOf` now returns `a.LiftNow * CellPixels` and no longer calls `PictureLift`, so it does not write state. `BoardView.Tick` runs `ApplyTransform` (which calls `PictureLift` and sets `LiftNow`) for every actor before `TickTerrainFx` advances the clock. The HUD read therefore sees the same lift the transform used. The outline is `SpriteCenter + LiftNow`, which is the same centre as `TargetMarkerCenter` (`BoardView.cs:588`). `LiftNow` = whole ap / 16 is exact in float, so the "whole ap" and `3f ± 1e-4` asserts in the other callers still hold. |
| F-1: correct the mutation table | Resolved | The `429947b` commit message has a new table. R1 (the round-1 recompute) is killed by stormjelly, and M1–M6 are tabled. The commit says which R1 cells are derived rather than run. |
| F-1: scope extension | Resolved | The Orchestrator added `BoardView.Ambience.cs` to `file_scope` (`e7d0998`). The scope check is OK. |
| F-2: record the offsets the outline does not follow | Resolved | The Orchestrator ruled on this in DECISIONS (2026-12-19): the outline follows `Pos` + the drawn lift only, like P-57. The test summary in `HudHoverOutlineTests.cs` records it. |

## Other `LiftOf` callers (semantics changed from "recompute" to "drawn")
These callers compare `LiftOf` with the drawn transform or marker, or with the literal 3 ap: AmbienceTests :392/:490/:500, ClipTests, CreatureClipTests, HpBarFaintTests, ImpactTests, InputRuleRuntimeTests, FxArtTests, TerrainFxTests and BoardLayerTests. "Drawn" is the meaning they need. AmbienceTests :500 still sees both 5 and 6 over 80 frames, because `LiftNow` is refreshed on every `Tick`. No production caller other than the HUD outline reads `LiftOf`.

## Warnings
- **W-1 (docs lag, non-blocking).** `INTERFACE_CONTRACTS.md:4675` lists `LiftOf(id)` without its meaning. It should state "the cached drawn lift in ap, read-only". The P-54 wording "Pos + drawn lift, no hop/lunge offsets" is still in DECISIONS only. Neither change is in 093 scope, so both go to the next contract sync and design pass (see below).

## 계약 갱신 필요 (다음 계약 동기화 / 기획 정리)
- IC (`INTERFACE_CONTRACTS.md` BoardView.Ambience 행): `LiftOf(id)`는 마지막으로 그려진 P-49 들어올림(캐시 `LiftNow` × 16, ap)을 돌려주는 읽기 전용 값으로, 다시 계산하지 않는다. 보이지 않는 생물은 0을 돌려준다.
- IC (HudLayer 행) / PRESENTATION_SPECS P-54: 마우스 올림 테두리 중심 = `SpriteCenter + LiftOf/16`이며, P-57 표식과 같은 중심이다. 뛰기·찌르기·부딪힘·효과·변신·떨림 오프셋은 따르지 않는다(DECISIONS 2026-12-19 판정).

## Checked and OK
- No per-frame allocation is added. The Runtime/Core boundary is unchanged, and Core is unaffected.
- Tests set `Ui.ScreenSize`, use only W-03 asserts and end with the fingerprint check. The `.meta` file is present.
