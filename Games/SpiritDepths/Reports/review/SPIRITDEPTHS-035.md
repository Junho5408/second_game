# Review: SPIRITDEPTHS-035 — 기획 보완 3 (QA 011 미정 항목·034 문구·Travel 샘터)

- Reviewer: code-reviewer
- Base commit: 80501ca · Reviewed: d36cb3a, 9781652
- Result: **CHANGES_REQUESTED**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-035` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 2449/2449 (docs-only change) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Independent checker probe suite (scratch copy, not committed) | all "keep code" ACs pass on current code; the two "change" ACs fail on current code and pass with a minimal patch; only the 2 listed Qa011 tests break |

## Summary
The decisions themselves are sound and consistent with the existing rules:
- Code kept: (1) trap under a recruited ally / hero swap triggers (R-003, F-008 AC-13), (2) floor arrival is not entering, so no rolls (R-019, F-017 AC-12), (3) teleport charm arrival works like the teleport trap (R-025, F-017 AC-11), (4) throwing at a wall is valid (R-022, F-013 AC-30), (6) light 1→0 at a multiple of 10 heals first (R-011 note). Probes confirm each of these ACs against the current code.
- Changed: same-kind `Equip` is rejected with InvalidItemTarget (R-022, F-013 AC-29, F-026 AC-09). Travel avoids an unused spring unless it is the destination (R-019, F-023 AC-14), and the bot uses "쉬기 대신 샘" (§13.2, F-025 AC-04). Both are consistent with condition 7, start NoPath, R-003, R-010 and R-025. `Move`, swaps and teleports are unaffected.
- Wording: W-1 (CONTENT §8 / 용어 바닥 칸), W-2 (F-008 AC-12(a): the designer correctly rejects "0·0.5·1·1.5". Fast applies to movement only, so the wild acts at 0 and 1, which the probe confirms), W-3 (F-016 AC-11 사건 순서) are done.
- No franchise IP in the diff.

Each finding below is small, but findings 1 to 3 leave a later task guessing, or leave an acceptance criterion of this task unmet.

## Findings

### F1 (major, AC "코드와 다른 결정은 영향 AC·파일과 함께 보고" not met) — Tasks/SPIRITDEPTHS-035.json notes
- Problem: the description asks for "영향 AC·코드 위치" for changed decisions. The note lists the ACs and the two breaking tests but no production code locations. The count is also wrong: "코드 유지 7, 변경 2, 문구 3" sums to 12, but there are 10 items. The correct split is keep 5 ((1),(2),(3),(4),(6)), change 2, wording 3.
- Impact: the Orchestrator plans the developer follow-up from this note, and it is incomplete and miscounted.
- Fix: correct the counts and add the locations:
  - `Core/Rules/Items/ItemRules.cs` `ValidateEquip`: add the same-kind check after the member check and before BagFull.
  - `Core/Session/SessionCommandHandlers.cs` `AutoRules` (`Validate` start-NoPath and `Plan`) and `Core/Rules/Movement/MovePolicy.cs` `ForTravel`: block an undried spring unless it is the destination.
  - The F-026 knot picker UI (`Scripts/UI/…`, F-026 AC-09).
  - The P11 bot (§13.2, F-025 AC-04), which is not implemented yet.
  - Tests to update: `Tests/EditMode/Core/Qa/Qa011RuleTests.cs`, namely `Knots_FullBag_SameKindSwapAndUnequipIntoAStackWithRoom` and `Shrine_ATravelStepOverTheSpringUsesIt`.

### F2 (major, structure defect in normative text) — GAME_RULES.md R-022, `Throw(item, cell)` bullet (around line 414-415)
- Problem: the new "근거(겨냥 칸 지형으로 거부하지 않음)" sub-bullet was inserted mid-rule. The original rule sentence "직선(공통 약속)으로 날아가 처음 만난 생물의 칸(파티원 포함), 벽·숨은 비밀 문·닫힌 문에 막히면 그 바로 앞 칸, 아니면 cell에 떨어짐. 한 번에 1개." now sits at the end of the rationale sub-bullet.
- Impact: normative rule text is now labelled as rationale. "한 번에 1개" appears nowhere else in R-022. A reader who skips 근거 bullets loses it.
- Fix: put the sentence back at the end of the `Throw` bullet line, before the 근거 sub-bullet. Alternatively, move the 근거 sub-bullet after that sentence.

### F3 (minor, test setup gap) — FEATURE_SPECS.md F-013 AC-29
- Problem: "같은 구성에서 날쌘 매듭 `Equip`은 AC-10대로 바꿔 끼기에 성공한다". In this setup the bag holds only 단단 매듭 1, so there is no nimble knot to equip.
- Impact: the test writer must invent the setup (add a nimble knot to the bag, and say which bag state).
- Fix: e.g. "가방에 날쌘 매듭 1을 더하면 `Equip(날쌘 매듭, 주인공)`은 AC-10대로 바꿔 끼기에 성공한다(단단 매듭은 가방으로)". Also state whether this applies to the full-bag variant (it would be BagFull only if no stack has room).

### F4 (minor, undefined expected result) — FEATURE_SPECS.md F-025 AC-04, `HP=15` case
- Problem: `Room*(9,3)` has no stairs and everything is remembered. §13.2 step 8 then says "go to the stairs and Descend", which has no defined result here. The AC only asserts "샘 쪽으로 Travel하지 않는다".
- Impact: in P11 the bot's command is undefined, possibly an exception or an unknown fallback. The test can only be negative.
- Fix: add a down-stairs cell (e.g. (9,2)) and name the expected command (`Travel` to the stairs). Or state the bot's fallback when step 8 has no target.

### F5 (trivial) — FEATURE_SPECS.md F-008 AC-12(b)
- Problem: it still uses plain "AI 도망" for the scared wild. The new notation defined in this task is `AI=도망` (plus 겁먹음 as a status).
- Fix: write `AI=도망`, 겁먹음 3(시각 0 적용).

## Checklist
1. Spec/AC: the decisions are documented with rationale. AC 2 (report affected code locations) is not met (F1).
2-3. Conventions/boundaries: docs only, in scope.
7. Breakage: the two changes intentionally break 2 Qa011 tests. A developer task is needed (F1).
9. Implementable without guessing: F3 and F4 need guessing. Everything else is fully specified (AC-13, AC-30, F-017 AC-11/12 and F-023 AC-14 (a)-(e) verified by probe).

---

## Re-review (fix pass 1: f90cd71, 06872f6) — Result: **APPROVED**

### Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-035` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 2449/2449 (docs-only change) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

### Findings status
- F1 resolved: a new note (append-only; it explicitly replaces the earlier count) gives 10 = keep 5 ((1)(2)(3)(4)(6)) + change 2 + wording 3. All the code locations it names exist and match:
  - `ItemRules.ValidateEquip` checks slot/knot, then member, then BagFull (lines 80-90), so the same-kind check goes after the member check and before BagFull.
  - In `SessionCommandHandlers`, the validate/can-step/step paths all call `Plan` (lines 86/94/101). `Plan` uses `MovePolicy.ForTravel` (line 106-107; MovePolicy.cs:44).
  - The F-026 AC-09 UI (P15) and the P11 bot are both named.
  - `Qa011RuleTests` `Shrine_ATravelStepOverTheSpringUsesIt` (L244) and `Knots_FullBag_SameKindSwapAndUnequipIntoAStackWithRoom` (L557) exist.
- F2 resolved: in R-022, the sentence "직선… 한 번에 1개." is back on the `Throw` rule line. The 근거 sub-bullet now holds only the rationale.
- F3 resolved: F-013 AC-29 now adds a nimble knot to the default bag. Checked against items.json (sturdy def 3, nimble agi 3) and sparknut Lv1 (DEF 4, AGI 6): the result is AGI 9, DEF 4, bag sturdy knot 2, time +1 (Equip 1.0). The nimble slot empties, so BagFull cannot happen.
- F4 resolved: F-025 AC-04 now has stairs at (9,2), light 500, no floor items, and fewer than 500 turns since arrival. Checked against the CONTENT §13.2 steps (hero max HP 20):
  - HP 10: step 6 rests, and the spring rule turns that into `Travel((7,2))`.
  - Dry spring: `Rest`.
  - HP 6: step 2 rests (no heal dew, no enemy visible), and the spring rule turns that into `Travel((7,2))`.
  - HP 15: steps 6 and 7 do not apply, and step 8 has no exploration target, so the bot goes to the stairs: `Travel((9,2))`. That path goes around the spring via y=1 or y=3 (R-019).
- F5 resolved: AC-12(b) now reads `AI=도망`, 겁먹음 3(시각 0 적용).

### New issues
None. The fix diff (cfd08f2..06872f6) touches only `Docs/design/` and the task file, which are in scope. It adds no contradictions, and every AC it changes has a fully defined expected result.

### Follow-up (for the Orchestrator, not a finding)
The two "change" decisions need a developer task. The scope is listed in the F1 note: ValidateEquip same-kind rejection, Travel spring avoidance, and updates to the 2 Qa011 tests. The P15 UI and the P11 bot pick these up when they are implemented.
