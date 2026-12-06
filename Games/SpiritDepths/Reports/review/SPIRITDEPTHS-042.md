# Review: SPIRITDEPTHS-042 (contract sync 8, docs only) — round 2 (re-review)

**Result: APPROVED**

- Base: a8dfdbf · Commits reviewed this round: 70d1331 (docs fix pass 1), a1791d2 (status)
- Files: Docs/tech/ARCHITECTURE.md, DATA_STRUCTURE.md, INTERFACE_CONTRACTS.md, Tasks/SPIRITDEPTHS-042.json

## Verification
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-042` | OK |
| `verify_core.sh SpiritDepths` | PASS (3195/3195, 0 skipped) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test … --filter "TestCategory=Sim&(FullyQualifiedName~AiPerfSimTests\|FullyQualifiedName~DropSimTests)"` (the ARCH §11 example) | 8/8 passed — the "042에서 확인" claim is now reproducible |
| Stale-wording grep in Docs/tech (`디코드할 수 없는`, `디코드 오류로`, `디코드 성공 시`, unconditional `옛 런을 포기로 기록`) | Only the true AD-54 ④ statement in §8 remains (decode failure → no record). It is immediately extended by ⑤ ("NewRun은 이 검사를 통과하는 저장만 포기로 기록"), so there is no contradiction |
| Name grep: `CheckCandidateSet` (private, WorldDecoder.cs:305), the 7 QA Sim classes in §11, `AiPerfSimTests`, `DropSimTests` | all present. The documented check order matches WorldDecoder.cs:316-335 |

## Round 1 items
| ID | Round 1 finding | Status | Evidence |
|---|---|---|---|
| R-1 | Stale NewRun/ContinueFailed rule in IC-18 + ARCH §9/AD-45/AD-55 | Resolved | IC-18 `StartRun`/`ConfirmNewRun` now say "ContinueRun이 재개할 저장 — 디코드 Ok + TryResume 통과, AD-57 — 일 때만" and "이어할 수 없는 저장 — 디코드 실패 또는 TryResume 거부". ARCH §9 (abandon is conditional, the ContinueFailed case includes TryResume refusal), AD-45 ① and the AD-55 body and rationale are aligned. An optional second AD-55 test input (edited finished-run save) was added. IC-14a SaveStatus note extended |
| W-1 | DS-20 principle 3 vs `perm` row | Resolved | DS-20 adds a `perm` exception bullet. IC-14b principle (3) adds the same exception with the same reason (R-8c) |
| W-2 | §2.1 Query lists `Ai` | Resolved | `Ai` removed. `Events(WildAiState)` is made explicit, consistent with IC-15 |
| W-3 | `CharmEffect.Choose` / `Recorder` / `VisibleWilds` precision | Resolved | "추상 클래스 CharmEffect의 protected static Choose", "private sealed class Recorder", "HP > 0 야생" |
| W-4 | ReferenceBot.Decide validity claim | Resolved | Narrowed to rules 2–9. Exceptions listed: rules 0/1 answer the pending choice without Validate, no floor → Wait, Search rejected → Wait (matches ReferenceBot.cs:100-140) |
| W-5 | `BalanceMetric.Samples` meaning | Resolved | "런·층·사망 수(death_share:* = 사망 수), floor1_death_gap = 스타터 수" |
| W-6 | Matchup comment order | Resolved | "배율 > 보통 / 같음 / < 보통" |
| W-7 | §11 QA Sim row class names | Resolved | All seven classes are listed (the first three Sim-category only), with a warning against the loose `~Qa0` filter. The filter-syntax claim was reproduced (8/8) |
| acc-save-3 (nit) | pending.item check order | Done (optional) | IC-14b step 3 and DS-20:413 now follow the code order (kind count, then per-candidate duplicate → party → bag) |

Independent checker findings for this round: none submitted.

## Warnings
None.

## 계약 갱신 필요 (follow-ups outside this task's scope — for the Orchestrator)
- `Docs/design/GAME_RULES.md:482` ("확인 → 포기 기록·저장 삭제") still states the design-level rule without the AD-57 condition. In context ("이어할 수 있는 저장이 있을 때") it is acceptable for a design doc. Tech docs (IC-14a/IC-18/AD-45/AD-55/AD-57) are now the single precise source. Optionally add "(코어가 재개할 수 있는 저장일 때만, AD-57)" in the next game-designer sync. Not blocking.
- AD-55 (`ScreenFlow.ContinueFailed` → no modal) is still marked "아직 구현 안 됨", owner P15 = SPIRITDEPTHS-017. The new optional second test input (edited finished-run save) should be picked up there.
- Known limits listed for 041 (nextCreatureId / deck counters / perm / hp) remain open, owner SPIRITDEPTHS-041.

## Checklist
1. Spec/AC: met. Every 040 contract change and the P11 surface are reflected, and the §11/§14 rows are present. Names were grep-checked.
2–3. Conventions/boundaries: docs only, in scope (check_scope OK).
4–8. N/A (no code). verify_core still passes.
9. Doc completeness: no remaining contradiction between IC-14a/IC-18/ARCH §8/§9/AD-45/AD-55/AD-57 on the abandon rule. The next tasks (017, 041) can implement without guessing.

---

## History
### Round 1 — CHANGES_REQUESTED (commit e2ebf3a)
- R-1 (medium): IC-18 `ConfirmNewRun`/`StartRun`, ARCH §9, AD-45 ① and AD-55 still described the pre-040 rule ("NewRun records every decodable save" / "디코드할 수 없는 저장만 기록 없이"). This contradicted IC-14a/AD-57 (the abandon is recorded only when the save decodes **and** passes `TryResume`).
- W-1..W-7 (low): perm vs DS-20 principle 3; Query→Ai in §2.1; CharmEffect.Choose/Recorder/VisibleWilds precision; ReferenceBot validity claim; BalanceMetric.Samples meaning; Matchup comment order; §11 QA Sim class names.
- Dropped to nit: acc-save-3 (pending.item check order within step 3).
