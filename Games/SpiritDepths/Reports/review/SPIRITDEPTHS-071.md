# Review: SPIRITDEPTHS-071 (design tidy 3)

- Reviewer: code-reviewer
- Base: 4adaeb8 → HEAD e45f971 (branch worktree-agent-ae047ca328be45325)
- Scope: the items listed in the task description only (056 round-2 N-1..N-13 and M-13, PRESENTATION_SPECS §14.2 follow-ups, 055 NEW-1/NEW-2, 054 W-1). Docs/tech is out of scope (057 updates it in parallel).

## Result: CHANGES_REQUESTED

Most items are resolved correctly. The two priority items are sound: the N-1 maths is right and every frame layout fits the safe band, and N-2 matches F-027 2 and F-029 AC-07. The NEW-2 claim holds in Core.

Two medium gaps remain, and both force an implementer or QA to guess:
- **R-1:** 071 added a log-wrap rule to CONTENT that contradicts P-60. This breaks task AC 1, "no new contradiction between the five design docs".
- **R-2:** the new N-2 music rule leaves the 5th-floor reservation without a base time in one path, and no AC covers the music or boss-bar part of N-2.

Seven low items should be fixed in the same round, because they are cheap.

## Commands
- `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-071` → OK (only `Docs/design/` and the task file changed)
- `bash studio/scripts/verify_core.sh SpiritDepths` → PASS (3322 passed, 0 failed; docs-only change)
- `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK

## Verified independently (no finding)
- **N-1 U formula:** I recomputed all 13 rows of the P-50 table: U = max(1, min(floor(W/480), floor(H/344))), virtual size floor(W/U)×floor(H/U), and the §1.1 origin. Every row is correct. Examples: 1366×697 → U 2, 683×348, (101, −6); 1920×1017 → U 2, 960×508, (240, 74); 2560×1440 → U 4; 900×1080 → U 1, (210, 360). The 687/688 boundary in AC-05 is correct (floor(687/344) = 1).
- **Frame safe band y 8–352:** every text, button and picture block in every frame layout is inside it.

  | Screen | Blocks (y) |
  |---|---|
  | P-20 card | picture 32–248 / 8–224, title 264, progress 282 / 252, sub-line 300, story box 262–322, "계속" 336 (7 up) |
  | P-23 defeat | big line 84 (16 up), result card 140–324, buttons 294–314 |
  | P-25 victory | spring 28–92, party 100–132, title 144–160, record panel 214–310, buttons 318–338 |
  | P-63 title | seed 30–50, logo 56–112, menu 160–266 (5 × 18 + 4 × 4), floating spirits 270–310, tip 344 (7 up) |
  | P-64 starter select | title 18, "뒤로" 8–24, display 88–152, info panel 36–176, "출발" 186–206, choose row 272–320, guide line 340 |

  Only decorations go beyond the band (halo, rings, particles, background), as §1.1 allows. P-67 (360×300) fits in H ≥ 344. AC-04 bounds check: origin −5 puts frame y 8 → 3 and y 352 → 347 ≤ 350.
- **N-2:** P-22 "창을 여는 입력과 보스 배너" steps 1–3 match F-027 2 ("선택 대기가 뒤따를 때 … 보스 배너 포함 … 그 선택 창만", "창을 여는 입력 … 버퍼 비움") and F-029 5 / AC-07. AC-06(a) is I → only the choice window, no bag; (b) is D discarded; (c) is I before the banner. The bellcrab stage banner is excluded correctly (§1.5 run-end step, F-029 7). If the FinishAll frame emits both awakening and phase-2 requests, P-26 AC-07 settles the result (last request wins).
- **NEW-2:** `Core/Map/Fov.cs` `Row(q, 1, −1/1, 1/1)` gives minCol = floor(−1/2) = −1 and maxCol = ceil(1/2) = 1. Every col in −1..1 satisfies the symmetry test, so `Reveal` runs whether the cell blocks or not. The four quadrants together cover all 8 neighbours. DistSq ≤ 2 ≤ `sightRadiusSq` (72, from balance and constant). `World.PartyVisibility` always includes the hero. So "바로 옆 8칸은 늘 보인다" is true for any terrain, door or creature. The R-004, R-010 (나) and F-023 2 edits are therefore correct.
- **N-4:** I recomputed the P-24 AC-05 numbers with linear curves: 0.40 s → 0.80; 0.70 s → 0.80 × 0.5 = 0.40; finale starts at 0.80 s; 1.00 s → 0.33 and the old song is at 0; 1.40 s → 1.0. P-26 AC-04 is consistent.
- **N-13 / P-34 AC-02:** with a delay of 0.05 × distance, distance 2 gives 0.10–0.70 and distance 3 gives 0.15. Correct.
- **M-13:** the item counts add up to 1 + 4 + 2 + 1 + 1 + 1 + 1 + 3 + 5 = 19.
- **NEW-1:** the new text has 27 characters. The longest Core reject text in Texts.cs has 19.
- **W-1:** the §13.4 sentence is narrowed correctly.
- **Other items, all applied and consistent:** N-3 (§1.5 plus P-03 AC-06), N-5 (P-24 AC-06 reservation cancel), N-6, N-7, N-9, N-10, N-11, N-12 (P-60 AC-07, CONTENT §16.7), F-026 outside click (F-026 AC-10 = P-51 AC-01/02; the learn window's Esc guide line matches F-026), and the GAME_DESIGN settings, which match §1.8.

## Findings

### R-1 (medium, required): the new log-wrap rule contradicts P-60
- **Location:** CONTENT_SPECS §16 "길이" (line ~671) vs PRESENTATION_SPECS P-60. The P-60 log row is `(4, H − 102 − 9n, 220, 9n)`, n = 5, and the body says "최근 5줄". AC-04 says "로그 줄 6개 → HUD에 5줄".
- **Problem:** 071 added "로그 줄은 길이 제한이 없고 넘치면 로그 자리에서 줄바꿈한다". P-60 still fixes the log at 5 rows of 9 up and has no wrap rule. AC-04 counts entries, not rows. Neither document says what a wrapped entry does:
  - take 2 of the 5 rows, so fewer entries show;
  - grow upward into the guide column (sized ≤ H − 134 − 9n);
  - or get clipped.

  Wrapping is common. At 7 up a row holds about 31 characters, and at U = 1 only 27 (see R-3). Combat lines with two names, or §16.7 "깨어 있는 야생 정령이 보여서 일어났다.", are near or over that limit.
- **Impact:** this is a new cross-document contradiction, so it fails task AC 1. The log implementer (WP6) and the QA author of P-60 AC-04 both have to guess.
- **Fix:** put one rule in P-60 and have CONTENT point to it. Example: "a wrapped entry uses as many 9 up rows as it needs; the log shows the newest rows that fit in 9n up and cuts the oldest entry at the top". Alternatively: "an entry is one row, cut with '…'". Restate P-60 AC-04 in rows, or add a case with one wrapped entry.

### R-2 (medium, required): the N-2 music and boss-bar path has an undefined time and no AC
- **Location:** PRESENTATION_SPECS P-22 "창을 여는 입력과 보스 배너", music bullet (line ~700). Related: P-24 5th-floor bullet and AC-03, the P-26 table row "5층 격파 뒤", and P-26 "예약 요청".
- **Problem (a):** if FinishAll skips the playback before the banner, its music requests are issued in the FinishAll frame. That includes "격파의 페이드아웃과 5층 예약". But the reservation and the fade-out are both defined from the defeat clip start (+4.30 s and 3.0 s). §1.5 allows a window key during the hero's killing attack clip. In that case the defeat clip never starts, so the reservation has no defined base time: FinishAll + 4.30, or something else?
- **Problem (b):** no AC covers the FinishAll-frame music requests or the "보스 바는 그 프레임에 끝 상태" rule:
  - AC-06(c) presses I after the defeat clip has already started.
  - AC-07 presses I after the awakening clip has played.
- **Impact:** the implementer of the reservation timer has to guess. The new N-2 sub-rule is untested, although task AC 2 asks for testable ACs for N-2.
- **Fix:** state the base time explicitly, for example: "when FinishAll skips a clip that carries a music request, the FinishAll frame counts as that clip's start (fade-out 3.0 s from it, `bgm_moss_a` at +4.30 s)". Then add a [Play] AC, e.g. P-22 AC-08:
  - (a) 5th-floor awakening step, I during the hero's attack clip before the awakening clip → in that frame the `bgm_boss` fade-in 0.50 starts, the boss bar is fully down, there is no banner, and the bag opens;
  - (b) 5th-floor defeat step, I during the attack clip before the defeat clip → the fade-out starts in that frame (f 0.50 at +1.50 s), and `bgm_moss_a` starts at FinishAll + 4.30 s.

### R-3 (low): the 30-character reject limit is justified with the wrong glyph size
- **Location:** CONTENT_SPECS §16 "길이" vs PRESENTATION_SPECS P-52 "읽기 하한".
- **Problem:** the limit is justified by 30 × 7 up = 210 ≤ 220. But P-52 draws small text at 8 up when U = 1 and measures layout at that size. The P-50 table has U = 1 at 800×600, 960×540, 1280×687 and 900×1080, where 30 × 8 = 240 > 220.
- **Impact:** the stated "fits one row" guarantee is false at supported sizes. No current text exceeds 27 characters, so nothing breaks today.
- **Fix:** use a limit of 27 (27 × 8 = 216 ≤ 220), or say that at U = 1 a reject line may wrap under the R-1 rule.

### R-4 (low): F-022 still places the cursor hint "보드 밖"
- **Location:** FEATURE_SPECS F-022 기대 동작, last sentence (line 499).
- **Problem:** it still reads "보드 밖 왼쪽 HUD 열 … (F-021 알림 위치 — 보드 입력을 막지 않음)". The 071 rewrite of F-021 (line 483) and P-60 put this column over the left edge of the board, passing clicks, hover and wheel through to the board. The 071 grep for old wording did not include "보드 밖".
- **Impact:** stale wording. F-021 and P-60 are authoritative and the behaviour is the same, so this is low.
- **Fix:** "… 왼쪽 위 가이드 알림·커서 안내 열(P-60), 가이드 알림 자리 아래에 나온다. 이 열은 클릭을 받지 않고 보드로 넘긴다(F-021)."

### R-5 (low): F-028 "카메라" paraphrases the safe area wrongly
- **Location:** FEATURE_SPECS F-028 "카메라" (line ~786) and the decision-table row `input-auto-target-indicators` (line ~885).
- **Problem:** both describe the safe area as "HUD에 가리지 않는 보드 영역" and "HUD 뒤". P-60 defines it as the single rectangle (0, 28, W − 34, H − 60) and says the log and party panel overlap it. The guide column is inside it too. A target under the party panel is "behind the HUD" but inside the safe area, and P-57 says the camera does not move for it.
- **Impact:** the description is misleading. F-028 names P-60, and P-57 AC-02 is exact, so a careful implementer gets it right.
- **Fix:** "P-60의 안전 영역 사각형(보스 바 줄·태그 열·기술/도구 줄을 뺀 영역 — 로그·파티 패널·가이드 열은 겹칠 수 있음)". Drop "HUD 뒤" / "HUD에 가리지 않는".

### R-6 (low): §1.1 says top and bottom are cut "by the same amount"
- **Location:** PRESENTATION_SPECS §1.1 "틀 안전 띠" (line 82).
- **Problem:** "틀의 위아래가 같은 만큼 … 잘린다" is wrong when 360 − H is odd. For example, H = 345 gives origin floor(−7.5) = −8, so 8 up is cut at the top and 7 up at the bottom. The 8–352 band and "많아야 8 up" still hold.
- **Impact:** wording only, but a test written from the prose would fail.
- **Fix:** "위는 −원점 y, 아래는 360 + 원점 y − H만큼(둘 다 ≤ 8 up; 360 − H가 홀수면 위가 1 up 더)".

### R-7 (low): P-60 still refers to F-024 "지역명"
- **Location:** PRESENTATION_SPECS P-60 "층 표지 툴팁" (line 1407).
- **Problem:** the bullet quotes F-024 HUD "지역명". The 071 rewrite of F-024 now says "층 표지(지역 아이콘·층 번호; 지역 이름은 그 툴팁 …)". A grep for "지역명" now matches only this line.
- **Impact:** stale cross-reference; the meaning is still clear.
- **Fix:** "F-024 HUD의 층 표지(지역 이름은 이 툴팁)", or drop the sentence.

### R-8 (low): the second fixture of F-003 AC-12 is ambiguous
- **Location:** FEATURE_SPECS F-003 AC-12 (line 92), last sentence.
- **Problem:** "둘레 8칸을 `Wall`·`Grass`로 바꾼 구성" could mean one mixed layout or two layouts (all Wall, all Grass). It also leaves open what happens to the wilds at (4,3)/(4,4), which cannot stand on Wall.
- **Impact:** the QA or test author has to pick the fixture.
- **Fix:** write it as two explicit fixtures without wilds: (b) all 8 neighbours `Wall`, (c) all 8 `Grass` → all 8 are party-visible. Optionally add a sleeping wild on a `Grass` neighbour → visible, and `Rest` is rejected with EnemyInSight.

### R-9 (low): NEW-1 has no AC
- **Location:** CONTENT_SPECS §16.7 EnemyInSight row and the §16 "≤ 30자" rule. Related: F-016 / F-024 ACs.
- **Problem:** no AC asserts the new text or the reject-line limit. `Core/Texts.cs:42` still returns "적이 보여서 쉴 수 없다." Only a note in the task file hands this off.
- **Impact:** no test would fail if the text or the limit were never applied.
- **Fix:** add a [Core] AC. Example: `Rest` next to a sleeping wild → EnemyInSight with exactly "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다.", and every RejectReason text is within the limit fixed in R-3. Or record explicitly which implementation task owns the change.

## Pre-review findings: what I did with each
- consistency-1 → R-1. Confirmed. It is a new contradiction introduced by 071, so I kept it at medium.
- consistency-4 and testability-1 → merged into R-2 (same gap). Confirmed, medium.
- consistency-3 → R-3. consistency-2 → R-5 (agree with the downgrade to low). consistency-5 → R-6. consistency-6 → R-7.
- testability-2 and coverage-1 → merged into R-4 (duplicates). testability-3 → R-8. testability-4 → R-9.
- None dropped. Nothing new added beyond the merges; I found no further gaps in the listed items.

## Checklist
1. Spec and AC: almost all items are resolved. AC 1 fails because of R-1 (new contradiction). AC 2 is partly met: N-1 and N-2 have ACs, but the N-2 music and boss-bar sub-rule has none (R-2).
2. Conventions and ownership: only `Docs/design/` and the task file changed. Docs/tech is untouched. No balance numbers changed.
3. Module boundaries: respected (presentation stays in PRESENTATION_SPECS, rules stay in GAME_RULES and FEATURE).
4. Invalid states: see R-1 and R-2.
5. Performance: not applicable.
6. Duplication: none.
7. Regression risk: R-4, R-5 and R-7 are stale wording, all low.
8. Tests: see R-2, R-8 and R-9.
9. Doc gate: R-1 and R-2 force guessing, so the result is CHANGES_REQUESTED.
