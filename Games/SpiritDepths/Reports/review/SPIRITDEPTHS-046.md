# Review — SPIRITDEPTHS-046 (계약 동기화 9: P15 표면·041 포화·043 기술 파급) — round 2 (re-review)

- Reviewer: code-reviewer
- Base: 69d3209 · Head: 8caed6b (fix commits 10f7810, 8caed6b; round-1 head a16dde3)
- Branch: worktree-agent-a08992fb36c1909a2

## Result: APPROVED_WITH_WARNINGS

All four required items from round 1 (R-1..R-4) are fixed and match the code. All six warnings (W-1..W-6) are applied.
The independent checker found one remaining inaccuracy (X-1). I confirmed it. It is low severity: the recommended way
to end any aim is still correct, and no 047 acceptance criterion or test depends on the wrong sentence. It is recorded
as warning W2-1.

## Checks run (round 2)

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-046` | OK |
| `verify_core.sh SpiritDepths` | PASS (3227/3227) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| GFM table cell count over the 4 tech docs | only the older breaks remain (ARCHITECTURE:414 AD-33, IC:2176); the AD-63 row is fixed |

## Round-1 items

| Item | Status | Evidence |
|---|---|---|
| R-1 KnownLine leak / 047 "byte-identical" conflict | Resolved | IC:2530-2535 and ARCH AD-63 now give the `CursorWindow.KnownLine`/`KnownBlocker` rule. Unseen cells count as open, a remembered/visible cell uses the current terrain, and a door counts as open only when a party-visible creature stands in it (`CursorWindow.cs:368-396`). The private `KnownHit` is unchanged. Equivalence ① is limited to lines whose cells are all known. Test ③ is flipped to "an unseen wall does not shorten the line". The accepted mismatch is recorded. This now agrees with 047 item (4). |
| R-2 IC-14b AD-55 wording | Resolved | IC:2334 now says it is implemented and that `ShowTitle` keeps `ContinueFailed`. The places that clear it (`OnHostAttached`, a successful `ContinueRun`, `DeleteSave`) match `ScreenFlow.cs:93/186/195`. |
| R-3 `Close(WindowId.Cursor)` semantics | Resolved, one leftover (W2-1) | IC:2900-2904, :3337-3339, :3437 ②, and ARCH AD-60 ① now name `Cancel()`/`CloseAll()` as the way to end any choice. ItemChoice/LearnChoice `Close()` does nothing (`CanOpen => false`, confirmed). The leftover: "a key/Begin… aim is not Opened, so Close() leaves it" ignores that `Opened` stays set (W2-1). |
| R-4 AI hp% overflow claim | Resolved | DS:461 limits the long-hp% claim to 영입·`Targeting.HpPct` and names `AiActions.HpPct` (unclamped, `AiActions.cs:117`) as open until 047. The known-limits `hp` row now shows it as remaining. |
| W-1 `SetLevel` in HpLimit lists | Resolved | IC:796, DS:461/488, ARCH:518 now point to IC-10d (1..new max HP). |
| W-2 DS-2 starter stats | Resolved | DS-2 example is hp 24 / def 5, and the header lists DS-2. |
| W-3 AD-63 row broken | Resolved | The row was rewritten without `||`. The cell count is correct. |
| W-4 present tense for HUD → Cursor | Resolved | ARCH:82 now reads "(AD-64, SPIRITDEPTHS-047에서 추가 — 지금 `HudLayer`는 `UseMove`만 보냄)". |
| W-5 decision (f) without AD row | Resolved | AD-67 is added, with signature, clamp, initial value 80 and the MenuTests expectation. IC references were updated. |
| W-6 `??` on UnityEngine.Object | Resolved | AD-62 and IC:2980 now use the `!=` comparison. CODING_CONVENTION has a new line banning `??`/`?.`/`is null` on Unity objects. |

## Findings (round 2)

### W2-1 (low, warning) — `Close(WindowId.Cursor)` depends on history, not on how the aim started (checker X-1, confirmed)
- Location: INTERFACE_CONTRACTS.md:2903 (WindowHost comment, "CursorWindow는 Open으로 연 정보 커서 … 만 취소"),
  :3337-3339 (CursorWindow comment, "Opened가 아니므로 Close()로 끝나지 않는다"), :3437 ② ("그대로 남는다");
  ARCHITECTURE.md:441 AD-60 ① ("키·`Begin…`으로 시작한 조준은 `Opened`가 아님").
- Problem: in `WindowBase.cs:42-61`, `Opened` is set only by `Open` and cleared only by `Close`.
  `CursorWindow.Cancel()` (`:203-215`) does not clear it, and the Esc, confirm and end paths call `Cancel()`, not `Close()`.
  So after X (Open) → Esc (Cancel), `Opened` is still true. A later key-1 aim is then ended by
  `Windows.Close(WindowId.Cursor)`. That contradicts the docs, which say it is left active. `CloseAll()` clears `Opened` on every window, so the state does reset there.
- Impact: low. Every place gives the correct way to end any aim (`Cancel()`/`CloseAll()`). No 047 item or test asserts
  what `Close(Cursor)` does to a key aim. A future test that did assert it would depend on test order.
- Fix (next tech-doc touch, or the 047 developer's doc note): reword all four places. `Close()` acts only while
  `Opened`. `Opened` is set by `Open` (X key) and cleared only by `Close()`/`CloseAll()`, not by `Cancel()`. So whether
  `Close(WindowId.Cursor)` ends the current choice depends on input history, and callers and tests must not rely on it
  either way. Use `Cancel()`/`CloseAll()`. Alternative: make `Cancel()` also clear `Opened`, which needs a protected reset in
  `WindowBase` and is a Runtime change, then keep the current wording.

## Findings dropped
None. X-1 was reproduced from the code and kept, lowered to a warning (W2-1).

## 계약 갱신 필요 (for SPIRITDEPTHS-047 / the next contract sync)
1. W2-1: fix the `Close(WindowId.Cursor)` wording at IC:2903, :3337-3339, :3437 ② and ARCH AD-60 ①, or change `Cancel()` so it also clears `Opened`.
2. After 047, drop the "047에서 추가" marks for the parts it implements: `Targeting.KnownLine` (AD-63), `UiItem.Sprite`/`UiRoot.IconOf` (AD-62),
   HUD aim (AD-64), modal gating (AD-65), and `SoundBoard.BgmVolume`/`SfxVolume` (AD-67). Close the DS-20 `hp` row and the ARCH:518 open item
   once `AiActions.HpPct` is clamped.

## Checklist (round 2)
1. Spec/acceptance: decisions (a)-(f) have exact signatures and test expectations. Every source item is applied (R-2 is closed).
2-3. Conventions/boundaries: fine. `MoveShapes.Hostile`/`IsParty` stay internal, the Core helper is engine-free, and the Unity-object null rule was added.
4-7. Not applicable (docs only).
8. Test expectations: `KnownLine` tests ①-⑤ are consistent with the current cursor behaviour and with `ForMove`.
9. Can 047 proceed without guessing? Yes. W2-1 is a wrong side remark, and the rule it sits next to is correct.

## History
- Round 1 (head a16dde3): CHANGES_REQUESTED. R-1 KnownLine on real terrain leaked unseen walls and conflicted with the 047 "byte-identical" text.
  R-2 IC-14b still said AD-55 was not implemented. R-3 the `Close(WindowId.Cursor)` text contradicted the code. R-4 DS-20 said the AI hp% does not overflow.
  W-1..W-6 covered the SetLevel/HpLimit lists, DS-2 starter stats, the broken AD-63 table row, present tense for the planned HUD→Cursor reference,
  the missing AD row for decision (f), and `??` on a UnityEngine.Object.
- Round 2 (head 8caed6b): APPROVED_WITH_WARNINGS. All round-1 items are resolved; one low warning remains (W2-1).
