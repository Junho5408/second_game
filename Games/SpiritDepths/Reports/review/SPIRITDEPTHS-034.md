# Review — SPIRITDEPTHS-034 (기획 보완 2: P09 구현 중 기획서가 침묵한 항목 결정)

- Reviewer: code-reviewer
- Base commit: a136a98 · Reviewed HEAD: 27170a5 (branch worktree-agent-a6a2f3ae0c50d53b6)
- Changed: `Docs/design/GAME_RULES.md`, `Docs/design/FEATURE_SPECS.md`, `Docs/design/CONTENT_SPECS.md`, task file
- **Result: APPROVED_WITH_WARNINGS**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-034` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2245/2245) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Independent checker: probe tests for every new AC against P09 HEAD d74f2e6 (`git archive` scratch copy, no worktree changed) | 19/19 pass; probes tell the alternatives apart |
| Independent checker: sim seeds 1–200 × floors 1–9 (R-020 escape guarantee, CONTENT §8 spring) | 496 floors with a secret room, 0 violations; 0 traps and 0 items on springs |
| Reviewer spot-check of P09 code (`ShrineListener.cs`, `SurvivalRules.cs`, `ScenarioBuilder.cs`, `Tiles.IsFloorLike` users) | matches R-010 shrine order, R-011 LightChanged rules (decay only when the value changes, fruit always reports) |

## Acceptance criteria
1. **(a)–(g) each have a decision and a reason in an R-xxx rule or a FEATURE_SPECS AC.** Met.
   - (a) R-022 "비행 판정" and "첫 칸부터 막힘", with a reason → F-013 AC-26(a)–(f), F-026 throw cursor preview.
   - (b) R-010 "샘터 빛샘": trigger, order, reason → F-016 AC-11, CONTENT §8.
   - (c) CONTENT §5.3 charm_dread uses creation order, plus R-030 log order → F-013 AC-27.
   - (d) R-011 "판정 시점" → F-016 AC-12.
   - (e) R-025 "순간이동 도착 칸" and "갇힘 없음", plus R-020 "비밀 방 탈출 보장" → F-017 AC-10, F-013 AC-28, F-011 AC-10.
   - (f) R-015 failure and the R-017 flee table row → F-008 AC-12.
   - (g) R-011 "표시" → F-016 AC-13, F-024 HUD and AC-08.
2. **Decisions that differ from the code are reported.** All 7 decisions keep the current code (task note). The checker's probes confirm that each new AC holds on P09 as it is now. Warning W-1 below is a side effect of the new glossary term, not one of the 7 items. It is outside these decisions, so it is reported here as a warning.

## Checklist
- Spec/AC fit: yes. Consistent with R-002 ① (b) before (c) (RuleOrder Regen 200 < Light 300), R-009, R-015, R-017, R-019 (allies follow on descend) and AD-26. New AC numbers do not clash with existing ones.
- Test notation: `Door`, `SecretDoor`, `Spring` and `Light=n` are defined in the common notation. `Put` on a cell does not count as "entering".
- Doc task, "testable without guessing": every new AC gives exact input and output values. The gaps below are wording issues: a test still has one correct reading.
- IP: no franchise names.
- Regression: docs only; Core tests pass.

## Findings

### W-1 (low) Glossary "바닥 칸" vs generator wild placement
- Location: `GAME_RULES.md` glossary row "바닥 칸" ("배치·출현·… 의 '바닥 칸'은 모두 이 뜻이다", includes 빛샘); `CONTENT_SPECS.md` §8 room_shrine ("이 칸에 함정·아이템을 놓지 않음").
- Problem: in P09, `FloorAttempt.cs:633` (`RoomCells`) skips `Tile.Spring`. Initial, nest and vault wilds are therefore never placed on the spring. Respawn, wander targets and warp candidates do use `IsFloorLike`, which includes the spring. Read literally, the docs allow generation-time wild placement on the spring, so the docs and the code disagree. This gap was not listed in the completion report.
- Impact: low. No AC observes it, and the spring is one cell per shrine floor. A later reviewer could still flag the generator as non-conforming, or a refactor could "fix" it the wrong way.
- Fix: in a later design pass, change §8 to "함정·아이템·생성 야생(초기·둥지·보물방)을 놓지 않음" so the docs match the code. The other option is to narrow the glossary's "배치".

### W-2 (low) F-008 AC-12(a) wording and setup notation
- Location: `FEATURE_SPECS.md` F-008 AC-12(a).
- Problem: 찌릿솜 is a fast species (cost 0.5). Before the hero's next command at t=2 it acts at t = 0, 0.5, 1 and 1.5, not only at "시각 0·1". The setup "특성 도망 사용함, 도망 끝 시각 8" also has no common-notation form. Tests must set `Creature.TraitFleeUsed` and `FleeUntil` directly.
- Impact: the result (쫓음, stays at (2,1), flag kept) holds on all four turns, so a test is not misled. The wording is incomplete.
- Fix: write "그 야생의 시각 0·0.5·1·1.5 차례". Add a notation such as `AI=도망(특성, 끝 t)`, or state that the setup is set directly.

### W-3 (low) F-016 AC-11(a) "처리·로그 순서" includes the drying
- Location: `FEATURE_SPECS.md` F-016 AC-11(a) vs `GAME_RULES.md` R-030 ("샘이 마르는 것은 칸 그림으로 보인다").
- Problem: R-030 suggests the drying has no log line; it is only a TileChanged event, as `ShrineListener` emits it. AC-11 lists it as the first item of the "처리·로그 순서".
- Impact: minimal. A test should check the event order (TileChanged, then heal/remove per member) and the log order of heal/remove lines only.
- Fix: write "사건 순서 = 샘이 마름(TileChanged) → …, 로그는 회복·해제 줄만 이 순서".

### F-1 (follow-up, not a defect of this task) Test infrastructure for the new notation
- P09's `ScenarioBuilder` has `Door`, `SecretDoor` and `Light` but no `Spring` setter; existing ShrineTests set the tile after `Build`. `INTERFACE_CONTRACTS.md` IC-13 does not list the new notations yet.
- Fix: when the test task for the new ACs is planned, put `ScenarioBuilder.Spring` and the IC-13 update in its scope (architect for IC-13).

### F-2 (follow-up) Escape guarantee has no generation-time guard
- `FloorConstraints` does not check the R-020 "비밀 방 탈출 보장" rule. It holds because of how the generator builds the room (`PlainRoomPainter` for room_secret, `CarveLink` never puts the door on a corner). Only F-011 AC-10 [Sim] would catch a regression.
- Fix: in the test task for the new ACs, implement F-011 AC-10. Optionally add the check to `FloorConstraints`.

## Status
APPROVED_WITH_WARNINGS → verification is `review` only → **COMPLETED**.
