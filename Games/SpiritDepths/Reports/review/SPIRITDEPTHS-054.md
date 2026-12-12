# Review: SPIRITDEPTHS-054 — 기획 정리 2 (049 문구 경고·F-019 AC-12·R-004·045 AC 기록)

- Reviewer: code-reviewer
- Commits: aca9ac8, 8ae41f5 (base 8bbb682)
- Result: **APPROVED_WITH_WARNINGS**

## Checks
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-054` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3307/3307, no-regression; doc-only task) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Changed files: `Docs/design/CONTENT_SPECS.md`, `Docs/design/FEATURE_SPECS.md`, `Docs/design/GAME_RULES.md`,
task file (status/notes/base_commit only).

## Item-by-item (checked against code on this branch)
- **049 W-1** — boss-floor and no-door paragraphs of CONTENT §13.2 rule 9 now say "(k ≥ 2일 때)" and explain k = 1 / k = 0.
  Matches `ReferenceBot.SealedSearch` (on the goal spot or with no spots it returns `SearchOrWait`, nothing breaks the streak).
- **049 W-2** — frozen-ally swap exemption added to 보장, 연속 `Search` ≤ 5, 구간 ≤ 52턴 and F-025 AC-08 (a)(b).
  Matches code: `MovementRules` rejects moving into an icebound ally (`Blocked`), so `StepOrSearch` falls to `SearchOrWait`.
  The exemption is justified: a frozen ally blocking the first step after a phase change can extend a `Search` streak past ⌈P/2⌉
  (up to 5 on the goal plus ~2 during the 3-turn `frost_snare` freeze), which the bound argument does not cover.
- **049 W-3** — values match the §13.4 049 table: per-floor time 276→277 (900 seeds), 277 unchanged (300 seeds);
  boss-2 entry light 207→204.5 (300) / 207→206.5 (900); total time, Lv, ally count unchanged.
- **F-019 AC-12** — "모르는 생물·아이템 ID" matches `WorldDecoder` (Bad on unknown species and unknown item).
- **GAME_RULES R-004** — remembered cells use current terrain (DECISIONS 2026-12-06); unseen cells open only for aim preview
  (`KnownLine` with `unseenOpen`, `ThrowPath`), while `KnownHit`/`ForMove` use real terrain. Consistent with `Targeting.WalkLine`,
  AD-63 and review 013 W-7.
- **F-025 AC-05 case roles** — correct: without the rule (a) and (d) give `Rest`; (b)(c)(e)(f) give the same command either way.
- No other rule or number changed.

Independent probe (scratch copy, not committed): instrumented `Qa013Fixtures` and ran
`Qa013BotPolicySimTests.EveryDecisionOf900RunsFollowsTheRuleOrder` → pass; 66 rule-9 `Search` decisions over 900 runs
(39 sealed-search on goal spot, 27 hero icebound, 0 frozen-ally swap rejections).

## Findings

### W-1 (low) — §13.4 049 summary sentence overclaims "비율이 아닌 지표"
- Location: `Games/SpiritDepths/Docs/design/CONTENT_SPECS.md` line 611, sentence beginning "비율이 아닌 지표는 일반 층당 시각 … 만 움직였고".
- Problem: the sentence says only per-floor time and boss-2 entry light moved among non-ratio metrics, but the same table
  (line 609) has the non-ratio row "최장 연속 `Search`" which moved 508 / 562 → 3 / 5. The new wording is broader than the old
  "시각·Lv·동료 수" wording and is false as written.
- Impact: low — a reader cross-checking the table sees a contradiction; no rule or test depends on it.
- Fix: narrow to "시각·빛·Lv·동료 수 지표는 …", or append "(최장 연속 `Search` 제외 — 9번 변경의 목적)".

### Notes (non-blocking)
- N-1: `Qa013Fixtures` (`SearchIcebound`, `SegmentExemptStatuses`, `Ac08Decide`) exempts only the hero's own statuses, so it is
  stricter than the spec's new frozen-ally exemption. Consistent today (deterministic 900 runs, 0 such decisions), but a future
  balance/data change could make the oracle flag a spec-allowed case. QA should add the exemption next time it touches the file.
- N-2: IC-16's short list of exemptions does not mention the frozen ally. IC-16 defers to F-025 AC-08 as the authority, so this is
  fine; the architect can add it at the next contract sync.

## Status
Verification items: `review` only → COMPLETED (review=pass).
