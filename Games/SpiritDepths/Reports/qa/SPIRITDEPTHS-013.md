# QA: SPIRITDEPTHS-013 (P11 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬)

## 재시험 (2026-12-06, 수정 2차) — 결과: PASS → COMPLETED (`qa=pass`)

- 대상:
  - 커밋 `c86a05f`(리뷰 3차 APPROVED_WITH_WARNINGS).
  - 수정은 `5e0471b` 한 커밋이고, `Core/Query/Targeting.cs`만 바꿨다.
    - `ForMove`는 `KnownHit`으로 판정한다. 파티가 보는 생물만 막고, 문은 보이는 생물이 서 있을 때만 열린 것으로 본다.
    - `ThrowPath`는 본 적 없는 칸을 열린 칸으로 본다.
- 프로덕션 코드는 고치지 않았다. 1차 QA 시험 파일은 `1619258` 이후 개발자·리뷰어가 바꾸지 않았다(`git diff 1619258 HEAD -- …/Qa/` 비어 있음). 이번에 QA가 퍼즈를 확장했다.

### 1. 결함 재현 시험 — 수정 없이 모두 통과

| 결함 | 판정 | 근거 |
|---|---|---|
| BUG-SPIRITDEPTHS-013-1 (Medium) | 수정됨 | `BUG1_Bolt_…`, `BUG1_Beam_…`, `Qa013LeakFuzzTests.BUG1_ForMove_RevealsNoHiddenState`, Sim `Qa013LeakFuzzSimTests.BUG1_ForMove`(300런) 통과 |
| BUG-SPIRITDEPTHS-013-2 (Low) | 수정됨 | `BUG2_ThePreviewDoesNotRevealTheTerrainOfUnexploredCells` 통과. `ThrowPath` 퍼즈(13,273시점)도 계속 깨끗하다 |

### 2. 확장 퍼즈 — `ForMove`와 보이지 않는 생물(직선 위·문 위)

새 `Qa013.AimFuzz`는 기존 누출 퍼즈의 모든 시점에서 실행된다. 세션 월드는 건드리지 않는다.
- 저장 코덱 복사본의 주인공 1번 슬롯에 탄·광선 탐침 기술 5개를 차례로 넣는다. 모든 사거리를 덮는다: `spark_flick` 탄 4, `zap_shot` 탄 5, `bonfire_lance` 광선 5, `bolt_line` 광선 6, `molten_rain` 광선 7.
- 그 결과 `ForMove`가 네 월드에서 같아야 한다.
  - 기본 복사본
  - 안 보이는 야생을 없앤 복사본
  - 주인공 9칸 안의 안 보이는 빈 칸마다 야생을 둔 복사본(탄·광선 직선 위)
  - 안 보이는 문 칸마다 야생을 세워 문을 연 복사본(광선이 열린 문을 지나는 경우)
- 지형은 바꾸지 않는다(W-7은 Orchestrator가 수용).

| 범위 | 결과 |
|---|---|
| 경량 `Aim_UnseenWildsOnLinesAndDoorsChangeNoCandidate` (puddlit#2, 모든 결정) | 차이 0. 전제: 후보 있음, 안 보이는 칸을 지나는 직선 있음 |
| Sim `Aim_UnseenWildsOnLinesAndDoors` (300런, 결정 2번에 1번, 13,273시점) | 차이 0. 후보 29,421개, 사거리 안 보이는 야생으로 가는 직선 중 안 보이는 칸을 지나는 것 266개, 문 위에 둔 안 보이는 야생 197,283마리 |
| 같은 Sim·경량 시험을 **수정 전 코드**(`1619258`의 `Targeting.cs`, 스크래치 복사본)로 | **실패**. 경량에서 puddlit#2 1층 t13·t14 `spark_flick`, Sim에서 "lines" 변형으로 여러 런. 확장 퍼즈가 BUG-1을 잡는다는 확인 |

- 실제 층에서는 "문을 연 숨은 야생 너머의 광선 대상"이 수정 전 코드에서도 나오지 않았다. 드문 배치이기 때문이다. 이 경우는 구성 시험 `BUG1_Beam_…`이 맡는다.
- 파티 시야가 달라 비교를 건너뛴 시점이 34개다(1차 17 + 문 위 야생 변형 17). 원인은 관찰 O-1(문 칸 시야, 범위 밖)이다.

### 3. 회귀

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **PASS 3195/3195** (1차 3194 + 새 경량 시험 1) |
| `dotnet test … --filter "FullyQualifiedName~Qa013"` (경량) | **PASS 30/30** |
| `dotnet test … --filter TestCategory=Sim` (전체) | **PASS 50/50**, 10분 58초. QA 013 Sim 전부 포함: 누출 퍼즈 9, 봇 정책 2, 가이드 1. 봇 정책·Recorder·가이드 수치는 1차와 같다. 결정 65,670개, 위반 0, Wait 연속 최대 11, Search 최대 1, 9번 규칙 최대 28걸음. 가이드 발동 수도 같다. 수정이 `ForMove`/`ThrowPath`만 바꾸고 봇은 이를 쓰지 않으므로 예상대로다 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-013 --role qa` | OK |

### 4. 남은 것

- W-7(본 적 없는 칸의 실제 지형으로 `ForMove` 판정)은 Orchestrator가 수용했다. 이번 퍼즈는 지형을 바꾸지 않으므로 이 경우는 시험하지 않았다.
- 관찰 O-1, O-2는 1차와 같다(범위 밖).

---

## 1차 QA (커밋 `d6d5365`) — 결과: FAIL → FIX_REQUIRED


- 대상: 브랜치 `worktree-agent-a1659c68da032370f`, 커밋 `d6d5365`(리뷰 2차 APPROVED_WITH_WARNINGS). 프로덕션 코드는 고치지 않았다.
- 판정 이유: QA 기준 4(R-004·R-023 정보 누출 금지)가 실패한다. `Targeting.ForMove`가 파티가 못 보는 야생에 따라 후보를 바꾼다(BUG-SPIRITDEPTHS-013-1, Medium). 실제 생성 층에서도 재현된다(300런 중 8런). 리뷰 013 R-1(던지기 미리보기 누출)과 같은 종류의 결함이며, R-1은 필수 수정이었다.
- 나머지 기준(커버리지, 리뷰 W-5·W-6, 봇의 §13.2 충실도, 가이드)은 통과다. 밸런스 수치가 §13.1 목표를 벗어난 것은 SPIRITDEPTHS-043으로 넘기는 항목이며 이 태스크의 결함이 아니다.

## 검증 명령

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | **FAIL 3190/3194**. 실패 4건은 모두 이번 QA의 결함 재현 시험이다(BUG-1 3건, BUG-2 1건). 그 밖의 3190건은 통과(개발자 3165 + QA 신규 25) |
| `dotnet test Core.Tests --filter TestCategory=Sim` (전체) | **48/49**, 10분 18초. 실패 1건은 `Qa013LeakFuzzSimTests.BUG1_ForMove`(BUG-1). 개발자 Sim 38건은 모두 통과(F-025 AC-01: 900런 + 집계 4스레드 18.3초, 한 런 평균 43.5 ms) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-013 --role qa` | OK |
| 변이 시험 9종(스크래치 복사본, `--filter FullyQualifiedName~Qa013`) | 9/9 제거됨(아래 §3) |

## 1. 수용 기준별 판정

| 기준 | 판정 | 근거 |
|---|---|---|
| F-001 AC-03 (봇 명령 300개 재현) | PASS | 개발자 `BotRunTests.F001_AC03_*`. QA `Qa013RecorderTests.AssertSameAsQa`가 QA의 독립 루프(`Qa013.Play`)와 `BotRunner.Run`의 최종 월드 지문이 같음을 5개 런에서 확인. Sim에서는 900런 전부 확인 |
| F-020 AC-01 (조회 전후 불변) | PASS | `Qa013LeakFuzzTests.F020_AC01_QueryingEveryDecisionChangesNothing`: 모든 봇 결정 직전에 전체 칸 Inspect·커서·미리보기·가이드 조건을 불렀다. 그래도 런은 plain runner와 같은 최종 지문으로 끝난다 |
| F-020 AC-02~04 | PASS | 개발자 `InfoQueryTests`. AC-04(기억 칸 생물 없음)는 퍼즈(§4)로 실제 층 13,273개 시점에서 재확인 |
| F-021 AC-01~05 | PASS | 개발자 `GuideTests` + QA `Qa013GuideTests`(실제 런, 호스트 경유) + `Qa013GuideSimTests`(900런, 프로필 새로) — §6 |
| F-022 AC-01~05 | PASS (문자 그대로) / **누출 결함** | AC 사례는 개발자 `TargetingTests`가 통과한다. 그러나 R-004 "자동 조준은 파티 시야/기억을 쓴다"를 어긴다. BUG-1 |
| F-025 AC-01·02 [Sim] | PASS | `BotSimTests`(900런 모두 15,000 안에 끝남, 반복 동일). QA Sim도 900런 모두 끝나고 거부 0 |
| F-025 AC-03 [Sim] | 측정·보고만 | 수치 조정은 043 |
| F-025 AC-04 | PASS | 개발자 `ReferenceBotTests.F025_AC04_*` 4건 |
| 완전성(CommandKind·행동 ID·InstalledModules 13·호스트 2) | PASS | 개발자 `CompletenessTests` |
| 리뷰 W-5 | **해결(QA 시험 추가)** | §3 |
| 리뷰 W-6 | **해결(QA 시험 추가)** | §3 |

## 2. 결함

### BUG-SPIRITDEPTHS-013-1 — 기술 조준 후보가 보이지 않는 야생을 드러낸다 (Medium)

- 기능: F-022 자동 조준, `Query/Targeting.cs` `ForMove`(탄·광선). 규칙: R-004, DECISIONS 2026-12-06 "던지기 미리보기는 파티가 보는 칸의 생물·문만 반영".
- 원인: `ForMove`는 `MoveUse.Targets`(실제 생물 위치로 직선을 걷는 규칙 함수)로 후보를 정한다. 그래서 파티가 못 보는 칸에 선 야생이 결과를 바꾼다.
  - 탄: 그 야생이 직선에서 먼저 맞으므로, 보이는 대상이 후보에서 빠진다. 커서는 빨간 대체 칸으로 바뀐다.
  - 광선: 그 야생이 문을 열어 두면 닫힌 것으로 보이는 문 너머의 대상이 후보가 된다.
- 전제: 직선이 파티 시야 밖의 칸을 지나 보이는 야생에 닿는 경우. 키 큰 풀은 시야는 막지만 직선은 막지 않는다(R-003). 동료만 대상을 보는 경우도 있다.
- 재현 1 (탄, 구성):
  1. `Room(9,7)`, 키 큰 풀 (2,3), 벽 (4,4).
  2. 주인공 sparknut Lv5 (1,3), 기술 `spark_flick`. 동료 clodpup (5,5). 대상 야생 clodpup (5,3), 자는 중.
  3. (3,3)에 자는 야생을 하나 둔다. 주인공에게는 풀 뒤, 동료에게는 벽 뒤라서 파티 시야 밖이다(시험의 전제 단언).
  4. `Targeting.ForMove(w, 1)`을 부른다.
- 기대: (3,3)에 야생이 있든 없든 결과가 같다(파티는 그 칸을 모른다).
- 실제: 없으면 후보 `#3`. 있으면 후보 없음, 대체 칸 `(5,3)`.
- 재현 2 (광선): 재현 1과 같고 (3,3)을 문으로, 기술을 `bonfire_lance`로 바꾼다. 야생이 없으면 문이 닫혀 후보가 없다. 문 위에 보이지 않는 야생이 있으면 후보 `#3`이 생긴다.
- 재현 3 (실제 층): 시드 2 puddlit와 시드 2 sparknut의 봇 런. 1층 t13, 주인공 (27,8), 대상 #2 (23,9), 거리 4. 보이지 않는 칸에 야생을 더한 복사본에서 slot 1 후보 `#2` → 후보 없음(대체 칸 (23,9)).
  - Sim 퍼즈(300런, 결정 두 번에 한 번, 13,273개 시점): 8런에서 발생. sparknut#2·#50, puddlit#2 외. 실패 메시지에 전체 목록이 있다.
- 증거:
  - `Qa013TargetingLeakTests.BUG1_Bolt_…`: `Expected: "#3 fallback " But was: "fallback (5,3)"`
  - `BUG1_Beam_…`: `Expected: "fallback (5,3)" But was: "#3 fallback "`
  - `Qa013LeakFuzzTests.BUG1_ForMove_RevealsNoHiddenState`
  - `Qa013LeakFuzzSimTests.BUG1_ForMove`
- 재현성: 항상(결정적).
- 수정 방향(참고): 던지기 미리보기(R-1)와 같은 원칙이다. 후보를 고를 때 직선은 파티가 보는 칸의 생물만 막고, 문은 파티가 보는 상태로 판단한다. 실제 사용(`UseMove`)은 지금처럼 실제 위치로 맞는다. 미리보기와 실제가 다를 수 있다는 점은 R-1 결정과 같이 DECISIONS에 기록한다.

### BUG-SPIRITDEPTHS-013-2 — 던지기 미리보기가 가 보지 않은 칸의 지형을 드러낸다 (Low)

- 기능: `Targeting.ThrowPath`(F-022/F-026 던지기 커서 미리보기).
- 원인: 미리보기는 직선 위 모든 칸의 **실제** 지형으로 벽·문에서 멈춘다. 키 큰 풀 뒤처럼 직선은 지나가지만 본 적이 없는(Unknown) 칸도 마찬가지다. 커서는 아무 칸에나 둘 수 있다.
- 재현:
  1. `Room(9,3)`, 기억 없음. 키 큰 풀 (2,2), 주인공 (1,2). (3,2)·(4,2)는 Unknown이다(전제 단언).
  2. `ThrowPath(w, (6,2))`를 부른다.
  3. (4,2)를 벽으로 바꾸고 다시 부른다.
- 기대: 두 경우 같은 미리보기(파티는 (4,2)를 모른다).
- 실제: 벽이 없으면 `(2,2)(3,2)(4,2)(5,2)(6,2) → (6,2)`, 벽이 있으면 `(2,2)(3,2) → (3,2)`. 미리보기로 미탐험 벽의 위치를 알 수 있다.
- 증거: `Qa013TargetingLeakTests.BUG2_ThePreviewDoesNotRevealTheTerrainOfUnexploredCells`.
- 재현성: 항상.
- 비고: 던지기 자체는 보이는 칸만 대상으로 허용된다(`ValidateThrow`). 따라서 이 문제는 미리보기 표시에만 해당한다. 기억 칸의 현재 지형 표시는 W-3으로 수용되었지만, Unknown 칸은 그 결정 밖이다. Orchestrator가 수용하기로 하면 이 시험을 지운다.

## 3. 리뷰 W-5·W-6 — QA 시험으로 해결, 변이 제거 확인

`Qa013RecorderTests`는 실제 런의 고정 시드에서 Recorder 값을 정확히 고정한다. 모든 필드는 QA의 독립 측정과도 비교한다. 독립 측정은 매 걸음 월드의 빛을 읽고, 보스 입장을 FloorEntered 이벤트가 아니라 층 번호로 판단한다.

| 런 | 고정 값 |
|---|---|
| sparknut#11 승리 t3597 | LightHitZero **true**, DimWithoutFruit **true**, 보스1 Lv8·동료 2, 보스2 Lv **15**(> 8)·동료 **2**, 보스2 빛 109 |
| puddlit#1 승리 t3704 | LightHitZero false, DimWithoutFruit false, 보스1 8/2, 보스2 15/**1**, 빛 117, 층 시간 8개 |
| frostbun#14 2층 패배 | LightHitZero true, DimWithoutFruit true |
| frostbun#38 1층 패배 | DimWithoutFruit true, LightHitZero false |
| puddlit#124 9층 패배 | 보스1 도달·승리, Lv8, 동료 0, 보스2 없음, 층 시간 7개 |

W-6: `Qa013TargetingLeakTests.W6_*`는 두 경우를 확인한다.
- 키 큰 풀 뒤 기억된 문에 파티가 못 보는 야생이 서 있다. 전제: `IsPartyVisible(door) == false`. 미리보기는 문 앞 (2,1)에서 멈춘다. 야생이 있든 없든 미리보기는 같다.
- 대조: 보이는 야생이 문 위에 있으면 문 칸에서 멈춘다.

변이 시험(스크래치 복사본 프로덕션 코드 변경, `FullyQualifiedName~Qa013`, 기준선 = BUG 시험 3건 실패):

| 변이 | 잡은 시험 |
|---|---|
| M1 `_lightZero = true` → 없음 | W5 sparknut#11, frostbun#14 |
| M2 `_dimNoFruit = true` → 없음 | W5 sparknut#11, frostbun#14, frostbun#38 |
| M3 `_boss1Allies = …` 삭제 | W5 sparknut#11, puddlit#1 |
| M4 `_boss2Allies = …` 삭제 | W5 sparknut#11, puddlit#1 |
| M5 `_boss2Level = level` → `_boss1Level` | W5 sparknut#11, puddlit#1 |
| M6 (W-6) `BlocksFlight`를 `w.CreatureAt(p) == null`로 | W6 두 시험 |
| M7 `GuideTracker` 런 종료 가드 제거 | `F021_FreshProfiles_TheRunEndingStepUsesNoGuideUp` |
| M8 `GuideTracker`가 프로필을 저장하지 않음 | `Qa013GuideTests` 두 시험(즉시 저장 확인) |
| M9 매듭 선호 순서 반대 | 봇 정책 시험 3건 + W5 2건 |

## 4. 정보 누출 퍼즈 (R-004·R-023)

방법(`Qa013.LeakFuzz`): 실제 봇 런의 결정 시점마다 파티 시점의 전체 화면 정보를 한 번 만든다.
- 모든 칸의 `Inspect`
- 기술 슬롯마다 `ForMove`, 그리고 `ForThrow`·`ForRibbon`
- 사거리+1 안 모든 칸으로의 `ThrowPath`
- 월드 상태 가이드 조건

이것을 세 월드에서 비교한다.
- (a) 실제 월드
- (b) 숨은 것을 모두 없앤 저장 코덱 복사본: 안 보이는 야생, 숨은 함정, 숨은 비밀 문 → 벽
- (c) 숨은 것을 잔뜩 더한 복사본:
  - 주인공 9칸 안의 안 보이는 빈 칸마다 야생
  - 빈 칸마다 숨은 함정
  - 통로에 닿은 벽마다 비밀 문

모든 `ItemInfo`에서 미확인 아이템도 검사한다: 실제 이름·설명·다른 종류 이름이 없어야 하고, Identified 플래그가 맞아야 한다.

| 범위 | 표본 | Inspect | 미확인 아이템 | ForThrow | ForRibbon | ThrowPath | 가이드 조건 | ForMove |
|---|---|---|---|---|---|---|---|---|
| 경량 puddlit#2, 모든 결정 | 30+ | 0 | 0 | 0 | 0 | 0 | 0 | **2시점 (BUG-1)** |
| Sim 300런, 결정 2번에 1번 | 13,273 (미확인 아이템 정보 3,308, 시야 안 숨은 함정 1,700) | 0 | 0 | 0 | 0 | 0 | 0 | **8런 (BUG-1)** |

파티 시야 자체가 복사본 사이에서 달라 비교하지 않은 시점이 17개 있다. 아래 관찰 O-1이다.

## 5. 기준 봇의 §13.2 충실도 (+ DECISIONS 매듭 순서·9번 규칙)

`Qa013.Play`는 `BotRunner.Run`과 같은 루프로 봇을 돌린다. 결정마다 QA가 따로 읽은 규칙 순서와 비교한다.
- `Expected`: 상태에서 처음 해당하는 규칙
- `Actual`: 명령이 속하는 규칙

세부 규칙도 확인한다.
- 0번 첫 후보
- 1번 봇 점수: 명세 수식을 직접 계산(같은 속성 125)
- 3번 작은 빛열매 먼저
- 6번 가방 순서 첫 미확인
- 매듭 선호 순서: DECISIONS에 적힌 순서를 문자열로 고정
- 5번: 공격·부딪힘은 가장 가까운 야생(거리→hp%→Id)에게. 걸음은 그 야생까지 아는 걸음 거리를 줄여야 함
- 8번 500턴 규칙: 늦었는데 기억된 계단으로 갈 수 있는 상황에서 탐험 Travel을 하면 위반

오라클이 공허하지 않음도 시험한다(`Oracle_*`).

| 범위 | 결정 수 | 위반 | 500턴 위반 | 거부 | 9번 규칙 되돌아옴(루프) |
|---|---|---|---|---|---|
| 경량 3런 (sparknut#11 승리, frostbun#75, puddlit#18) | 1,900+ | 0 | 0 | 0 | 0 |
| Sim 900런 | 65,670 | **0** | **0** | **0** | **0** |

규칙별 결정 수(900런): R5 25,766 · R7–9 30,600 · REST(쉬기·샘) 3,646 · R6 미확인 사용 2,045 · R5 리본 1,045 · R3 829 · R4 512 · MODE 373 · R1 342 · R2 회복 이슬 180 · KNOT 178 · R9 116 · R0 38.

멈춤·루프(900런):
- Wait 175회. 가장 긴 연속 11번(puddlit#18 2층): 보이지만 다가갈 수 없는 야생을 5번 규칙으로 기다렸고, 스스로 풀렸다.
- Search 4회(연속 최대 1).
- 9번 규칙 걸음 112회. 가장 긴 걸음 28번(frostbun#75 8층, 드러난 함정을 지나 계단까지 진행)이고, 되돌아온 칸은 없다.
- 시간이 흐르지 않은 연속 결정은 최대 3번.
- Recorder 값은 900런 모두 QA의 독립 측정과 같다(`TheRecorderEqualsQasMeasurementOnAll900Runs`).

## 6. 가이드 (F-021)

`Qa013GuideTests`(실제 런 6개를 `GameHost`로 진행) / `Qa013GuideSimTests`(900런, 런마다 새 프로필)에서 확인한 것:
- 프로필당 한 번: 반복 0.
- 기록이 새 호스트·새 런을 넘어 유지된다. 발동한 그 걸음에 이미 저장소의 프로필에 기록된다(M8).
- 한 걸음의 여러 가이드는 ID 순.
- 런을 끝내는 걸음에는 발동이 없다. Sim에서는 그 걸음에 아직 안 본 가이드 조건이 참이던 경우가 있어 이 확인이 실제로 시험되었다.
- 월드 상태 가이드(G01·G02·G06·G11·G12)는 조건이 처음 참인 걸음에 발동하고, 조건이 거짓이면 발동하지 않는다.
- 이벤트형 가이드는 해당 이벤트가 있는 걸음에만 발동한다.
- 꺼짐이면 런 전체에서 발동·기록 없음.
- 호스트로 진행한 런의 최종 월드 = plain runner(AC-05, 런 규모).
- 900런에서 G01~G12가 모두 발동했다. 발동 횟수: G01 900, G02 859, G03 654, G04 784, G05 408, G06 176, G07 56, G08 61, G09 141, G10 679, G11 61, G12 707.
- 런을 끝내는 걸음에 아직 안 본 가이드 조건이 참이던 경우는 257런이었다.

## 7. 관찰 (이 태스크 범위 밖 / 결정 필요)

- **O-1 (R-004 시야, Map/State 소유)**: 열린 문 칸의 시야가 숨은 생물에 따라 달라진다.
  - 닫힌 문 칸은 불투명 칸이라 "보임"으로 계산된다. 보이지 않는 야생이 서서 연 문 칸은 투명 칸이 되어 "안 보임"으로 바뀐다.
  - 그래서 화면에서 그 문 칸이 어둡게(기억 칸으로) 바뀌는 것으로 숨은 생물이 있다는 것을 알 수 있다.
  - 재현: puddlit#37 7층 t2605. (27,28) 문 위에 야생 #77이 있다. 실제 월드와 숨은 것을 없앤 복사본에서 그 칸의 시야가 False → True로 다르다.
  - 퍼즈에서 17개 시점. 시야 모듈(P03/P05) 문제이므로 architect 판단에 맡긴다.
- **O-2 (계약, P15 UI 참고)**: IC-15 `ItemInfo.ItemId`는 미확인 아이템에도 실제 종류 ID(`dew_heal` 등)를 담는다. 계약대로이고 가방 상태도 같은 ID를 공개하므로 결함은 아니다. P15 UI는 이 값을 화면에 내보내면 안 된다. 아이콘은 R-023대로 배정 색·무늬로만 정한다.
- 5번 규칙은 보이지만 다가갈 수 없는 야생이 있으면 기다린다. 그동안 8번의 500턴 하강이 실행되지 않는다. 900런에서 최대 11턴이라 문제는 없지만, F-025 엣지 문구 "갇힘 → 500턴 규칙으로 하강"과 다르다. 밸런스 작업에서 game-designer가 §13.2를 고칠 때 참고.

## 8. 추가한 시험

| 파일 | 내용 |
|---|---|
| `Qa/Qa013Fixtures.cs` | 봇 루프 복제 + 독립 §13.1 측정 + §13.2 오라클 + 멈춤 추적, 파티 시점 서명·숨김 제거/추가 복사본·누출 퍼즈 |
| `Qa/Qa013RecorderTests.cs` | W-5 (5) |
| `Qa/Qa013TargetingLeakTests.cs` | W-6 (3), BUG-1 (2), BUG-2 (1), 커서 대조 (1) |
| `Qa/Qa013LeakFuzzTests.cs` | 누출 퍼즈 경량 (9, BUG-1 1건 실패) |
| `Qa/Qa013LeakFuzzSimTests.cs` | `#if !UNITY_5_3_OR_NEWER`, Sim·Explicit (8, BUG-1 1건 실패) |
| `Qa/Qa013BotPolicyTests.cs` | 봇 충실도 경량 (5) |
| `Qa/Qa013BotPolicySimTests.cs` | `#if`, Sim·Explicit (2) |
| `Qa/Qa013GuideTests.cs` | 가이드 (3) |
| `Qa/Qa013GuideSimTests.cs` | `#if`, Sim·Explicit (1) |

## 9. 시험하지 않은 것

- Unity 쪽(F-020 AC-05, F-021 AC-06, F-022 AC-06, P15 UI 바인딩). 이 태스크에는 `unity-*` 항목이 없다.
- §11 성능 예산의 엄밀한 판정. Sim 출력의 측정값만 있다.
- G04의 독립 조건 교차 확인은 실제 런에서 하지 않았다. 개발자의 구성 시험(AC-04 경계 50/51, 리본 0, 보스·소환물)에 기댄다.
- 봇 5번 규칙에서 R-018로 고른 기술이 최선인지. `ActionScoring` 자체는 P06 범위이고 QA 008에서 시험했다.
