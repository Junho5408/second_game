# Review — SPIRITDEPTHS-046 (계약 동기화 9: P15 표면·041 포화·043 기술 파급)

- Reviewer: code-reviewer
- Base: 69d3209 · Head: a16dde3 (commits 6d76dbd, a16dde3)
- Branch: worktree-agent-a08992fb36c1909a2
- 043 data checked on branch worktree-agent-a6a6301254508b85f (`git show`)

## Result: CHANGES_REQUESTED

The sync is broad and mostly accurate. Decisions (b), (d) and (e) can be implemented without guessing. Three things block approval:
- Decision (c) (AD-63 `KnownLine`) adds an information leak, but the text says there is none. It also contradicts the "byte-identical" wording in SPIRITDEPTHS-047.
- One source item the task names explicitly ("IC-2313 AD-55 implemented") is still unapplied in IC-14b.
- The new `Close(WindowId.Cursor)` text contradicts the code.

## Checks run

| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-046` | OK |
| `verify_core.sh SpiritDepths` | PASS (3227/3227) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| GFM table pipe count over the 4 tech docs | AD-63 row is broken (new). AD-33 and IC:2176 are older breaks |

## Findings (pre-review findings merged; duplicates combined)

### R-1 (high, required) — AD-63 `KnownLine` on real terrain leaks unseen walls; the "no new leak" claim is wrong (design-1, acc-2, complete-06)
- Location: INTERFACE_CONTRACTS.md:2530-2534 (KnownLine rule, "바뀌는 화면 동작 하나", test ③ "본 적 없는 칸의 벽 앞에서 멈춤"); ARCHITECTURE.md:444 (AD-63 rule and rationale).
- Problem: `ForMove`/`KnownHit` answer only yes/no, and only for a wild the party can see. The aim cursor can be put on any map cell (`CursorWindow.MoveTo` only clamps to the grid). `CursorMarks.Show` draws every path cell with no visibility check, and beams always run to their full range (5-7). If the preview line is cut at unseen real walls, sweeping the cursor maps walls in unexplored areas. This is the leak that review 013 R-1 / QA 013 BUG-2 closed for `ThrowPath`. Today's `CursorWindow.KnownBlocker` checks `if (!(w.IsPartyVisible(p) || w.IsRemembered(p))) return false;` on purpose ("Unseen creatures and unseen walls never shorten it"). The SPIRITDEPTHS-047 description item (4) also requires "behaviour byte-identical, existing CursorTests stay green". The 047 developer would get two specs that contradict each other.
- Impact: a player-visible information leak, locked in by a test, plus an unclear spec for 047.
- Fix (recommended): define public `Targeting.KnownLine` with the party-known rule. An unseen cell (neither visible nor remembered) is open, as in `ThrowPath`. Remembered and visible cells use the current terrain. Doors and seen creatures stay as specified. Keep the private `KnownHit` as it is (real terrain), so `ForMove` stays byte-identical. Restate equivalence ① as "equal to the `KnownHit` decision when every cell of the line up to the target is visible or remembered". Change test ③ to "an unseen wall does not shorten the line". Remove the "새 누출 없음" and "`KnownHit`은 정확히 이 식" claims. Record the accepted mismatch (the cursor can be red while the line is drawn through an unseen wall), as in the throw-preview principle. Alternative: keep real terrain, record the leak as an accepted trade-off with its reason, and ask the Orchestrator to reword 047 item (4). Either way, the docs and 047 must agree.

### R-2 (medium, required) — source item "IC-2313 AD-55 implemented" not applied in IC-14b (complete-01)
- Location: INTERFACE_CONTRACTS.md:2334 (`SaveStatus` bullet): "`ScreenFlow.StartRun` 의도한 계약, AD-55, 아직 구현 안 됨".
- Problem: the task description names this item. 046 fixed the IC-18 StartRun comment and AD-55, but not this line, so IC-14b and IC-18/AD-55 now disagree. In the code, `ScreenFlow.cs:142` already implements it. This fails acceptance criterion 1 ("every item ... applied or explicitly deferred").
- Fix: change it to "`ScreenFlow.StartRun`, AD-55 — SPIRITDEPTHS-017이 구현, `ShowTitle`은 `ContinueFailed`를 지우지 않음".

### R-3 (medium, required) — `Close(WindowId.Cursor)` / `Close()` semantics contradict code (acc-1)
- Location: INTERFACE_CONTRACTS.md:3333 ("Close()(= Close(WindowId.Cursor)) = Cancel() — 조준만 취소"), :3431 point ②, :2900 ("Close()는 그런 창에서 '지금 하던 선택 취소'"); ARCHITECTURE.md:441 AD-60 ① ("`Close(WindowId.Cursor)`·`CloseAll`은 조준 취소일 뿐"). All of this text is new in 046.
- Problem: `WindowBase.Close()` returns at once unless `Opened`, and only `Open()` sets `Opened`. An aim, throw, ribbon or focus started by a key or by `BeginAim`/`BeginThrow`/... is not Opened. So `Close(WindowId.Cursor)` cancels only an Info cursor opened with `Open` (the X key). `WindowContext.CloseAll` calls `Cursor?.Cancel()` separately for exactly this reason, and IC:3279 already says so. `ItemChoiceWindow`/`LearnChoiceWindow` have `CanOpen => false`, so their `Close()` does nothing. It does not cancel the choice.
- Impact: a caller (047 HUD or another task) that trusts the contract and uses `Close(WindowId.Cursor)` to end an aim leaves the modal cursor active.
- Fix: write "`Close(WindowId.Cursor)` cancels only a cursor opened with `Open` (Info mode). To end any aim, use `CursorWindow.Cancel()` or `WindowContext.CloseAll()`". For ItemChoice/LearnChoice, write "`Close()` does nothing (IsOpen follows the pending choice)". Make AD-60 ① match.

### R-4 (medium, required) — DS-20 says AI hp% does not overflow; it does until 047 (acc-3, complete-03)
- Location: DATA_STRUCTURE.md:461 ("hp% 계산(영입·AI·`Targeting`)은 long이라 상한의 HP도 넘치지 않는다") and :488 (hp row "(닫힘)").
- Problem: `Core/Ai/AiActions.cs:113-117` `HpPct` casts `(int)((long)c.Hp * 100 / max)` with no clamp. Hp = 2^30 with MaxHp = 20 gives about 5.4e9, which wraps. ARCHITECTURE.md:518 lists this as still open (→ 047), and 047 item (5) is that clamp. The docs contradict each other.
- Fix: limit the DS-20 claim to 영입·`Targeting`. Add "AI `AiActions.HpPct` gets the same clamp in SPIRITDEPTHS-047; until then an edited save can overflow". Do not mark the known-limits hp row fully closed, or add the open AI item there.

### W-1 (low) — `SetLevel` listed as saturating at `World.HpLimit` (acc-5)
- Location: INTERFACE_CONTRACTS.md:796 (`HpLimit` comment), DATA_STRUCTURE.md:461, :488, ARCHITECTURE.md:518 (041 row "hp 엔진 한계 2^30(회복·레벨업·진화·`SetLevel`)").
- Problem: `GrowthRules.SetLevel` (Growth/GrowthRules.cs:196-207) computes in long and clamps HP to 1..new max HP. It does not use `HpLimit`, and IC-10d (:1733) already says so. The docs contradict each other, but in the safe direction.
- Fix: remove `SetLevel` from the HpLimit lists and point to IC-10d.

### W-2 (low) — pre-043 starter stats left in DS-2 example (acc-4, complete-04)
- Location: DATA_STRUCTURE.md:55 (`"hp": 20 ... "def": 4`). The 043 data (branch worktree-agent-a6a6301254508b85f) has sparknut base hp 24 / def 5. The DS header says the 043 example values were synced.
- Fix: update the example to 24/5 (or label it illustrative) and add DS-2 to the header list. ARCHITECTURE.md:482 (the P07 phase-table row) is historical task text. I suggest a reference ("F-001 AC-01 값") instead of literals, but it is optional.

### W-3 (low) — AD-63 row breaks the AD table (complete-02)
- Location: ARCHITECTURE.md:444: "`KnownHit` = InRange && (근접 || KnownLine이 대상 칸을 담음)". GFM splits the row on the unescaped `||`, even inside code spans, so the row gets 6 cells against a 4-column header.
- Fix: write "근접이거나" (as IC:2531 does) or escape `\|\|`. This goes away anyway if R-1 rewrites the row.

### W-4 (low) — present tense for planned HUD → Cursor reference (acc-6)
- Location: ARCHITECTURE.md:82 (§2.2 P14 row). `HudLayer.cs:128` still submits `Command.UseMove(n)` and has no `CursorWindow` reference. Everywhere else, the docs mark 047 work as "047에서 추가".
- Fix: add "(AD-64, SPIRITDEPTHS-047에서 추가)".

### W-5 (low) — decision (f) has no AD row (complete-05)
- Location: INTERFACE_CONTRACTS.md:3028/3443; ARCHITECTURE.md:11/520.
- Note: (f) was not one of the required decisions (a)-(e). IC-18 gives the full signature, the 0..100 clamp, the initial value 80 and the MenuTests expectation, so 047 can implement it without guessing. Not blocking. Fold it into AD-62's row or add AD-67, so the proposed DECISIONS rows list it.

### W-6 (low) — `??` on a UnityEngine.Object in AD-62 (design-2)
- Location: ARCHITECTURE.md:443 ("Sprite ?? IconSource(SpriteKey)").
- Note: IC-18:2976 states the rule in words ("item.Sprite가 있으면"), so the binding contract is fine. But a literal `??` would skip Unity's fake-null check for a sprite that `SpriteBank.Destroy` has destroyed. The impact is small (a UiItem rarely lives longer than its app), but the AD text should not suggest the operator. Write `item.Sprite != null ? item.Sprite : …` in AD-62. Optionally add a CODING_CONVENTION line: no `??`/`?.` on UnityEngine.Object.

## Findings dropped
None. Every pre-review finding was reproduced. acc-2, complete-06 and design-1 are one issue (R-1). acc-3 and complete-03 are one issue (R-4). acc-4 and complete-04 are one issue (W-2). design-2 was lowered to a wording warning because IC-18 already states the null rule correctly.

## Checklist
1. Spec/acceptance: decisions (a), (b), (d), (e) are complete and exact. (c) needs R-1. Source coverage is missing one named item (R-2).
2-3. Conventions/boundaries: fine. `MoveShapes.Hostile`/`IsParty` stay internal, Core stays engine-free, P12 additions are marked as 047.
4-7. Not applicable (docs only). The risk is that 047 implements R-1 and R-3 as written.
8. Test expectations: given for every decision. Test ③ of `KnownLine` locks in the leak (R-1).
9. Can 047 proceed without guessing? Not for (c), because the docs and the 047 task contradict each other.
