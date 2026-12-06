# 리뷰 SPIRITDEPTHS-010 (P08 성장·영입·가방 명령·식별)

- 결과: **APPROVED_WITH_WARNINGS**
- 기준 커밋: 76db9aa → 검토 대상: 77faee3, fe31c6c (브랜치 worktree-agent-a653a17ce88f0ba16)
- 다음 상태: QA (verification에 `qa` 있음)

## 검증 실행
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-010` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 2081/2081 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 76db9aa --stat` | 43개 파일, 모두 file_scope 안 (+ 본인 task 파일 status/result/notes/base_commit) |

## 손으로 계산한 AC (CONTENT §11: need(L)=5(L+1), 처치 경험치 floor((2+Lv)×감쇠/100))
- F-007 AC-02: 야생 Lv2, 차이 −1 → 100% → 4. AC-03: Lv6−2=4 → 50% → 2, Lv7 → 차이 5 → 0, Lv4 → 4. 코드 `KillExp` 일치.
- AC-04: Lv1 +25 → need(1)=10 → Lv2·15 → need(2)=15 → Lv3·0. AC-07: Lv5 +65 → 30 → Lv6·35 → 35 → Lv7·0, 진화 1회(`evolved` 플래그 + 2단계 종이라 재진화 불가).
- AC-12: 주인공 15+7=22 ≥ 20 → Lv4·2; 동료 22, 상한 비교 동료 3 < 주인공 4 → Lv4·2. AC-13: 주인공 7, 동료 22 ≥ 20이지만 3 ≥ 3 → 19 (=need(3)−1). AC-09 동일 계산 19.
- C-07(AC-11/14): 화롯다람쥐 Lv8 경험치 40 + 10 = 50 ≥ 45 → 둘 다 Lv9·5, 동료는 주인공 갱신값 9로 상한 통과 → 둘 다 ash_wave 대기, 주인공 먼저. 누적 135(Lv7)도 need 합과 일치.
- F-008 AC-01: 20 / 20+floor(75×6/10)=65 / +15=80 / 20+30−20=30 / 20−50 → clamp 5. AC-09: hp% floor(6×100/23)=26 → 20+44−20=44, 성공 시 HP floor(22×26/100)=5. 코드 `Chance`·`Succeed` 일치(hp%는 SetSide 전 야생 보정 값).

## 구현자 편차 판단
| 편차 | 판단 |
|---|---|
| Recruit → `Ai.Perception.BecomeHunting` (실패 경로) | **수용**. LastSeen 설정·AiStateChanged 발행을 중복 구현하지 않는 올바른 선택, 순환 없음(Ai=P06). 단 §2.1 의존 열 갱신 필요(W-1) |
| Recruit가 Status 내부(`StatusIds`, `w.Rules.Status`) 사용 | **수용**. Rules/Status는 §2.1 의존 열에 있음 |
| 빈/범위 밖 가방 칸 → InvalidItemTarget | **수용**(R-029에 전용 코드 없음, Bag 인덱서는 예외). 계약 기록 필요(W-3) |
| Release가 생물을 층에서 제거(`RemovalReason.Released`, AllyReleased → CreatureRemoved → VisionChanged → [ItemPlaced BagOverflow]) | **수용**. R-015 "층에서 사라짐(되돌릴 수 없음)", IC-05 표·IC-09c 로그 규칙(`Released`는 AllyReleased 줄이 기록)과 일치 |
| 이벤트 순서: 성공 = RecruitAttempted → HpChanged(Recruit) → StatusRemoved → VisionChanged; 성장 = ExpGained → LeveledUp/HpChanged… → Evolved → (큐) MoveLearned | **수용**. R-015 단계 순서, AD-16("진화 이벤트가 배우기보다 먼저")과 일치 |
| 영입 시 야생 AI 필드 초기화(`ResetWildAi`) | **수용**, 단 `TraitFleeUsed` 누락(W-5) |
| UseItem 비용을 효과 뒤에 지불 | **정답**. design 029 R-002 "배율을 정하는 때"(효과 처리 뒤 상태) 및 IC-10f "1개 소비 → 식별 → Apply → 시각 1.0"과 일치, R002 시험 있음 |

## 발견 사항

### W-1 (medium) 의존 열 밖 using 두 건 — 사전 리뷰 contract-01 확인
- 위치: `Core/Rules/Recruit/RecruitRules.cs` `using SpiritDepths.Core.Ai;`·`Fail()`의 `Perception.BecomeHunting`; `Core/Rules/Inventory/InventoryRules.cs` `using SpiritDepths.Core.Rules.Movement;`·`ActionClock.Spend`(PickUp/Drop/Use).
- 문제: ARCHITECTURE §2.1은 Recruit = "State, Rules/Stats, Rules/Status", Inventory = "State, Rules/Recruit"만 허용, CODING_CONVENTION §1.2가 이를 구속력 있게 정함. Movement 사용은 task 노트에도 미보고.
- 영향: 동작 영향 없음(순환 없음, 빌드 통과). 기록 없는 규칙 위반은 P09~P11의 기준을 약하게 함.
- 수정: 코드 유지. architect가 §2.1을 Recruit "State, Rules/Stats, Rules/Status, Ai", Inventory "State, Rules/Movement, Rules/Recruit"로 갱신하고 DECISIONS에 기록(병합 전 또는 후속 계약 동기화 작업).

### W-2 (medium) 영입 상태 보너스의 멍함·꽁꽁 분기 시험 없음 — 사전 리뷰 tests-unity-01 확인
- 위치: `RecruitRules.HasSleepLikeState`; 시험 `RecruitTests.F008_AC01_RecruitChance`.
- 문제: R-015 상태 보너스(꾸벅잠·멍함·꽁꽁·AI 자는 중) 중 멍함·꽁꽁으로 `Chance`를 확인하는 시험이 없음(grep 확인: Recruit 시험의 dazed는 Roll(1) 성공 경로뿐, icebound 없음). 코드 자체는 맞음.
- 영향: 두 분기가 빠져도 전체 시험 통과(사전 리뷰 변이 시험).
- 수정: TestCase 추가 — clodpup Lv1 만피 + dazed 2 → 35, + icebound 3 → 35, asleep+dazed → 35(보너스 1회). QA 단계에서 추가 가능.

### W-3 (low) 빈 가방 칸 거부 코드가 계약에 없음 — contract-02 확인
- 위치: `InventoryRules.ValidateUse`·`ValidateDrop`.
- 문제: 규칙은 클래스 주석에만 있음. P09(Throw/Equip)·P11(거부 문구)이 다른 코드를 고를 수 있음.
- 수정: IC-10f(및 IC-10g 참조)에 "bagSlot이 0..15 밖이거나 빈 칸 → InvalidItemTarget (UseItem/Drop/Throw/Equip)" 추가. 코드 변경 없음.

### W-4 (low) 중복 규칙 구현 — contract-03 확인
- (a) `GrowthRules.SetLevel`(IC-10d "영입·깨달음 이슬 보조")은 운영 코드 호출자가 없고 `RecruitRules.Succeed`가 R-015 3단계 HP 비율을 직접 다시 계산. 검증자 지적대로 hp%는 SetSide 전에 잡아야 하므로 그대로 SetLevel 호출은 불가 — 수정: hp%를 인자로 받는 형태로 맞추거나 IC-10d 주석에서 "영입"을 빼기(architect).
- (b) `Identification.DisplayName`(실명 마지막 단어)과 `Session/Texts.ItemName`(하드코딩 "이슬"/"부적")이 같은 R-023 이름을 두 방식으로 만듦. 현재 13종 모두 일치. 수정: 한 출처로 통일하거나 모든 미확인 id에 대해 두 값 동일 시험(QA 또는 후속).

### W-5 (low) `ResetWildAi`가 `TraitFleeUsed`를 지우지 않음 — contract-04 확인
- 위치: `RecruitRules.ResetWildAi`.
- 문제: 주석("영입 동료 = 처음부터 동료로 만든 것과 같다")과 달리 특성 도망을 쓴 야생은 동료가 된 뒤에도 `traitFleeUsed: true`가 지문·저장에 남음(Creature.cs:155, WorldJson 직렬화, WildBrain.cs:13이 야생 AI 필드로 분류).
- 영향: 동작 없음(AI 리스너는 야생만), 결정성 유지. 지문 차이만.
- 수정: `c.TraitFleeUsed = false;` 한 줄 + 시험(다음 수정 기회 또는 후속 작업).

### W-6 (low) 시험이 고정하지 않는 단계 — tests-unity-02·03 확인
- `ClearCooldown`(R-013 "새 기술 재사용 대기 없음"): AC-05의 ash_wave는 원래 대기가 없어 단언이 항상 참. 잊은 기술을 대기 중에 다시 배우는 경우의 시험 필요.
- `ResetWildAi`·영입 성공 시 `w.UpdateMemory()`: 제거해도 통과. 쫓음 야생 영입 후 AI 필드 기본값 단언, 벽 너머 칸을 새 동료가 보는 구성에서 기억 갱신 단언 필요.
- 수정: QA 단계에서 시험 추가(QA 범위 `Tests/`).

### W-7 (low) AC 하나 = 시험 하나 위반·중복 — tests-unity-04 확인
- `InventoryTests.F006_AC03_AnIceHeroIsImmuneToIcebound`는 P05 `StatusEffectTests.cs:94` 같은 이름 시험의 거의 복사본; P05 `_Part` 시험과 오래된 "no task yet" 주석이 남아 F006_AC03 시험이 3개. `F008_AC06`도 두 시험으로 나뉨(CONV §2).
- 수정: 면역 절을 전체 F006_AC03 시험에 합치거나 중복 삭제, F008_AC06은 `[TestCase(bool fullBag)]`로 합침. StatusEffectTests의 `_Part`·주석 정리는 범위 밖 → Orchestrator가 해당 소유 작업으로 배정.

### W-8 (low, 신규) `ExpGainedEvent.ExpAfter` 의미 미정
- 위치: `GrowthRules.GiveExp` — `ExpGained(amount, Exp right after the gain)`를 레벨업·동료 상한 적용 **전** 값으로 발행. 동료 상한 시 이벤트 값 22 → 실제 19, 상한 적용에는 별도 이벤트 없음.
- 영향: 현재 소비자 없음(grep). P11/Runtime이 이 값으로 경험치 막대를 그리면 상한 사례에서 틀림.
- 수정: IC-05 표에 "ExpAfter = 더한 직후(레벨업·상한 전)" 명시, 또는 최종 값으로 바꾸기로 architect가 결정.

## 계약 갱신 필요 (Orchestrator → architect)
공개 API 추가는 없음(새 공개 멤버는 모두 IC-10d/e/f 목록과 일치, 그 밖은 internal). 문서만 갱신:
1. ARCHITECTURE §2.1 의존 열: Rules/Recruit에 `Ai`, Rules/Inventory에 `Rules/Movement` (W-1) + DECISIONS 기록.
2. IC-10f/IC-10g: 빈·범위 밖 bagSlot → `InvalidItemTarget` 공통 규칙 (W-3).
3. IC-10d `SetLevel` 주석의 "영입" 용도 정리 또는 Recruit가 쓰도록 시그니처 조정 (W-4a).
4. IC-05 `ExpGainedEvent.ExpAfter` 의미 (W-8).

## 체크리스트 요약
1. 명세·AC: M2/M3 대상 AC 전부 시험 있음, 손 계산 일치. F-006 AC-03 전체 포함.
2. 규약: Core에 UnityEngine 없음, 설치 파일 규칙(첫 줄 MarkInstalled) 준수, AD-20 이름 준수. 의존 열 편차 W-1.
3. 경계: RuleSet 슬롯(AD-31)·KillRewards(Order 100)·ItemEffects 경유. 
4. null·무효 상태: 공개 메서드 null 검사, Validate 후 실행 패턴, 거부 시 상태 불변.
5. 성능: 처치당 파티 목록 복사 1회 등 미미.
6. 중복: W-4.
7. 회귀: 기존 2081 시험 통과, 범위 밖 파일 변경 없음.
8. 시험: AC는 충분, 규칙 절 일부 미고정(W-2, W-6).

## 수정 필요 (차단 아님)
QA 단계 또는 후속 작업에서: W-2·W-6 시험 추가, W-5 한 줄 수정, W-7 시험 정리. Orchestrator: "계약 갱신 필요" 4건을 architect 작업으로.

---

# 재리뷰 (QA 수정 패스, BUG-SPIRITDEPTHS-010-1) — 결과: APPROVED

- 범위: `git diff bba1362 HEAD` (d2a4430, 5af199e) — `RecruitRules.cs`, `RecruitTests.cs`, 작업 파일만.
- 수정: `RecruitRules.ResetWildAi`(RecruitRules.cs:184)에 `c.TraitFleeUsed = false;` 추가, 주석 갱신. 리뷰 W-5 / QA BUG-1 해소.
- 누락 필드 확인: `Ai/WildBrain.cs:13`이 정의한 야생 AI 필드 6개(Ai, AiGoal, LastSeen, InvestigateWaits, FleeUntil, TraitFleeUsed)를 모두 초기화. BossPhase·ForcedMoveId는 보스 전용(영입 불가), BrainId는 Side에서 파생, Cooldowns·NextTime은 R-015 5단계·R-002에 따라 유지. DazeImmuneFrom 유지는 R-015 5단계("멍함이 있었으면 R-009 멍함 면역 시작")와 일치(`Status.RemoveAll` 경유).
- 시험: QA 시험 `Qa010RecruitTests.W5_RecruitedTraitFleer_HasNoWildFleeFlag` 변경 없이 통과. 신규 회귀 `R015_ARecruitHasTheWildAiFieldsOfAPutAlly`가 영입 동료의 야생 AI 필드·BrainId를 처음부터 동료로 만든 개체와 비교. 독립 점검(수정 줄 제거한 임시 사본)에서 두 시험만 실패 → 버그를 실제로 잡음.
- 검증:
  - `bash studio/scripts/verify_core.sh SpiritDepths` → PASS 2200/2200
  - `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` → OK
  - `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-010` → OK
- 새 발견: 없음. 남은 경고 W-1·W-3·W-4·W-8(문서/계약 갱신)은 1차 리뷰대로 Orchestrator → architect 몫이며 이 수정과 무관.
- 다음 단계: verification에 `qa` 있음 → QA. `result.qa`(fail)는 QA 재검에서 갱신.
