# QA — SPIRITDEPTHS-009 (P07 던전 생성·런 준비·출현 덱·재출현)

**RESULT: PASS (cloud) → AWAITING_UNITY** (unity-compile, unity-editmode는 CI 대기)

- branch: worktree-agent-a07fab4a27199a447 · QA 기준 커밋: 1b647f1 (review APPROVED_WITH_WARNINGS, 재리뷰)
- 확인한 문서: AGENTS.md, 작업 파일, Reports/review/SPIRITDEPTHS-009.md, GAME_RULES R-001/R-002/R-019/R-020/R-021/R-023/R-024/R-025,
  FEATURE_SPECS F-001/F-002/F-010/F-011/F-012/F-014/F-015, CONTENT_SPECS §5.4·§6·§7·§7.1·§7.2·§8·§9·§10, INTERFACE_CONTRACTS IC-12,
  ARCHITECTURE §11·§14.2 P07, DECISIONS(R-021 재출현: 닿을 수 없는 칸도 후보 — 리뷰 W5대로 메인 브랜치 1a5f6fb에 있음)
- 프로덕션 코드는 고치지 않았다. 시험만 추가했다(`Tests/EditMode/Core/Qa/`).
- QA 시험은 개발자 도우미(GenFixtures/GenChecks/FloorConstraints)를 쓰지 않는다. 자체 서명, 자체 BFS, CONTENT §7 표를 코드에 옮겨 적은 사본,
  CONTENT §10 좌표 목록(그림이 아니라 본문 좌표)을 쓴다. 규칙 세트는 `CreateSessionOnly` + `DungeonGenerator` + `RespawnPhase`다(IC-08: 설치 결과는 단언하지 않음).

## 실행한 검증

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` (QA 전) | PASS 1299/1299 |
| `bash studio/scripts/verify_core.sh SpiritDepths` (QA 시험 추가 후) | PASS 1339/1339 (새 시험 40건, QA 파일 경고 0) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | PASS 15/15 (개발자 13 + QA 2), 29 s |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-009 --role qa` | OK |
| 변이 시험(스크래치 복사본, 프로덕션 1줄 변경 → QA 시험만 실행) | 아래 표 |

### QA Sim 출력 (시드 1..2000 × 층 1..10, 스타터 = 시드 mod 3)

```
[Sim QA] 2000 seeds × 10 floors (each run generated 3×: QA check, FloorConstraints, R-024) in 25283 ms
[Sim QA] room-graph loops histogram 0..7: 0,8468,7532,0,0,0,0,0
[Sim QA] regenerated normal floors: 653 of 16000, max attempts 4
[Sim QA] guarantee means sturdy/temper/ribbon floor 1: 0.524 0.767 0.509 | floor 2: 0.496 0.745 0.513 | floor 3: 0.475 0.754 0.486 | floor 4: 0.506 0.735 0.494 | floor 6: 0.475 0.717 0.483 | floor 7: 0.501 0.781 0.510 | floor 8: 0.505 0.734 0.497 | floor 9: 0.520 0.769 0.511 |
[Sim QA] lamp floors 2=16.4% 3=16.2% 4=17.9% 6=16.6% 7=15.9% 8=17.2%
[Sim QA] (kind, name) pair counts over 2000 seeds: min 215 max 285 (uniform 250); distinct full assignments 2000
```

- 예외 0건(20,000층 × 3회 생성). `FloorConstraints.Check` 위반 0, QA 독립 검사기 위반 0, 보스 층 서명은 모든 시드에서 같음.
- 방 그래프 고리 수는 항상 1 또는 2다. 생성기 설명("스패닝 트리 + 추가 연결 1..2")과 정확히 맞는다. 이는 QA 검사기의 그래프 모델이 맞다는 근거이기도 하다.
- 보장 자원의 층별 평균은 이론값(각 개체가 묶음의 4개 층에 균등 → 0.5 / 0.75 / 0.5)과 ±0.04 안에서 맞는다. 묶음 합계 2/3/2는 2000개 시드 모두에서 정확하다.

### 개발자 Sim 출력 (재실행, 참고)

```
[Sim] F-001 AC-04: distinct floor-1 maps 100 / 100
[Sim] F-010 AC-10: asleep floor 1 70.45 %, floors 2–4·6–9 59.58 %
[Sim] F-011 AC-01: 1600 floors, FloorConstraints violations 0, independent checker violations 0, regenerated floors 66
[Sim] F-011 AC-04: secret rooms on floors 2–9 34.96 % (target 30–40), floor 1: 0
[Sim] F-011 AC-05: hidden traps 59.77 % of 24000
[Sim] F-011 AC-09: regenerated floors 66 of 1600 (max attempts 3), problems 0
[Sim] F-015 AC-02: floor-1 guaranteed sturdy dew mean 0.543
[Sim] §11 floor generation: 1600 floors, avg 1.533 ms, max 4.10 ms; all 9000 floors in 5828 ms
```

§11 예산(평균 ≤ 5 ms, 최대 ≤ 50 ms) 안이다.

### 변이 시험 (스크래치 `…/scratchpad/mut`, 저장소 밖, 끝난 뒤 삭제)

| # | 변경 | QA 시험 결과 |
|---|---|---|
| Q1 | `RespawnPhase`: a = 도착 시각 **올림** → 내림 | 4건 실패 (`R021_RealFloorScheduleIsEverySixtyFromTheCeiledArrival` 분수 도착 사례) |
| Q2 | `DungeonGenerator`: 층 생성 시드에 `w.Now` 섞기 | 4건 실패 (`R001_FloorNIsTheSameWhateverHappenedOnEarlierFloors`) |
| Q3 | 보장 자원 확률 1/(남은 층) → 1/(남은 층 + 1) | 가벼운 시험은 통과(묶음 마지막 층이 합계를 맞춤). **QA Sim이 잡음**: 층별 평균 24건 벗어남 |
| Q4 | 미확인 이름 배정이 남은 풀의 앞 2개만 고름 | 1건 실패 (`R023_NamesArePoolPermutationsThatCoverEveryPair`) |
| Q5 | 재출현 시야 필터 삭제 | QA 시험은 통과. 실제 층에서는 걸음 거리 ≥ 10이면 시야(d² ≤ 72) 밖인 경우가 대부분이라 드러나지 않는다. 개발자 전용 시험(리뷰 M1)이 이 필터를 잡는다 |
| Q6 | 재출현 상한 `>=` → `>` | 6건 실패 |
| Q7 | 다시 생성 롤백용 `start.Clone()` 제거 | 1건 실패 |

## 수용 기준별 판정

| 기준 | 판정 | 근거 |
|---|---|---|
| IC-12 표면, `GenPreview` 생성 야생 포함 | PASS | QA 시험이 `IFloorBuilder.SetupRun/Build`, `DungeonGenerator`, `RespawnPhase`, `GenPreview` 결과와 같은 `World` 경로를 직접 사용. 개발자 `R001_PreviewEqualsANewRunWalkedDown` 통과 |
| 방 페인터 9종 등록, 설치 표시 `gen` | PASS | 개발자 `GenInstallTests` 3건 통과(QA는 IC-08에 따라 설치 결과를 따로 단언하지 않음) |
| 다시 생성(AD-03) 진단(시도 수) | PASS | QA Sim: 16,000 일반 층 중 653층이 다시 생성됨, 최대 4회, 예외 0. `R001_FloorNIsTheSame…` 서명에 `Diagnostics.Attempts`를 넣었고 플레이 경로와 무관하게 같음. 변이 Q7(롤백 clone 제거)을 잡음 |
| F-001 AC-01 (_Part), AC-02 | PASS | 개발자 시험 통과. QA 결정성 시험의 모든 경로에서 층 1 도착이 같음 |
| F-001 AC-04 | PASS | 개발자 Sim 100/100 |
| F-002 AC-05 | PASS | 개발자 시험 + QA `R019_AlliesArriveOnTheSpecCells…`(분수 시각 x.5에 내려가면 보스 다음 행동 시각 = 도착 + 1.0), QA 결정성 시험(모든 경로에서 생성 야생 다음 행동 = 도착 + 1.0) |
| F-010 AC-10 | PASS | 개발자 Sim: 1층 70.45 %(67–73), 그 밖 59.58 %(57–63) |
| F-011 AC-01 | PASS | QA 독립 검사기 `QaR020`: 시드 1..2000 × 일반 층 8개, 위반 0. 검사 항목: 40×30·가장자리 벽, 방 수·역할·내부 크기(입구·출구 4–6, 그 밖 4–8), 방 내부끼리 닿지 않음, 입구/계단 칸과 방, 계단 타일 개수, 8방향 연결(비밀 방 제외 모든 통행 칸 도달, 비밀 문을 열면 전부 도달, 비밀 방은 비밀 문 없이 도달 불가), 입구→계단 걸음 ≥ 20, 비밀 방 고리의 유일한 틈 = 비밀 문 1개, 다른 방 고리는 벽·문만, 입구 방과 특수 방을 잇는 복도 덩어리 없음, 방 그래프 고리 ≥ 1·연결, 함정 수·위치(계단·문에서 체비쇼프 > 2), 아이템 1칸 1개·계단/함정 위 없음, 보장 전용 아이템 비밀 방 없음, 야생 걸음 ≥ 8·수·레벨, 복도에 풀·물 없음. 검사기가 헛돌지 않음은 `R020_IndependentCheckerCatchesTampering`(계단 봉쇄, 비밀 방 두 번째 틈, 입구 옆 야생)으로 확인 |
| F-011 AC-02 (_Part) | PASS | 개발자 시험 + QA `R001_FloorNIsTheSameWhateverHappenedOnEarlierFloors` 4사례(3·4·7·9층; 7·9층은 보스 층 5를 지남). 세 경로(조용히 / 기다리기 130·모든 야생 제거·재출현·드롭 덱 뽑기·진행 흐름 굴림·가방·빛·식별·동료 합류 / 다른 조합)에서 N층 서명(타일, 계단, 함정, 더미, 야생, 출현 덱, 방, 배치, 시도 수)과 그 뒤의 런 생성 상태가 플레이 없는 미리보기와 같음. `R001_FloorDependsOnlyOnSeedStarterAndGenerationState`: 생성 상태만 같고 시각·진행 흐름·드롭 덱·가방·식별·빛·생물 Id 카운터가 다른 두 월드에서 3·6·8층이 같음. 대조군: 방 덱 카드 1장만 더 뽑아도 층이 달라짐(서명이 민감함). 처치·드롭·아이템 사용의 **실제 규칙 경로**는 P09 범위라 여기서는 그 상태 변화를 직접 흉내 냈다 |
| F-011 AC-03 | PASS | 개발자 Sim(8000층, 문제 0) + QA 검사기(일반 방 수, 초기 야생 수, 함정 수, 무작위 3–4, 레벨 범위: CONTENT §7 표를 QA가 옮겨 적은 값과 비교) |
| F-011 AC-04, AC-05, AC-06 | PASS | 개발자 Sim: 비밀 방 34.96 %, 1층 0; 숨은 함정 59.77 %; 풀·물 방 문제 0. QA 검사기: 특수 방 정확히 1, 복도에 풀·물 없음 |
| F-011 AC-07 | PASS | QA `F011_AC07_MoundMother…`, `F011_AC07_BellCrab…`: CONTENT §10 **본문 좌표**(기둥 (6,6)(14,6)(6,14)(14,14) / (7,7)(13,7)(7,13)(13,13), 물 4개 2×2 정사각형, 도착 (10,19), 보스 (10,7)/(10,8), 계단 칸 (10,4)/없음)로 21×21 전체를 맞춤. 보스 Lv 8/15, 자는 중, 함정·아이템·출현 덱 없음, 재출현 꺼짐. `R020_BossFloorsUseNoRolls…`: 시드 12개·스타터 3종에서 같은 층, 보스 층은 생성 상태를 바꾸지 않음. `R019_AlliesArrive…`: 동료 도착 칸 (10,18), (10,17) |
| F-011 AC-08, AC-09 | PASS | 개발자 시험·Sim(문제 0). QA Sim·결정성 시험이 덱 상태 전체를 서명으로 비교 |
| F-012 AC-01~03 | PASS | 개발자 시험 통과. QA `R021_SpawnDeckIsContinuedAcrossManyRespawns`의 카드 역매핑(진화형 → 1단계 카드)이 6·9층에서 모두 성립 |
| F-012 AC-04, AC-05 | PASS | 개발자 시험(`ScenarioBuilder.Spawning`) + QA `R021_RealFloorScheduleIsEverySixtyFromTheCeiledArrival` 6사례: 실제 생성된 2층에 도착 시각 37.25 / 37.5 / 37.75 / 90 / 0 / 119.5로 내려가 야생을 모두 없앤 뒤, 매 0.25마다(정수 제외) 시각 사건을 요청하는 잡음 단계를 넣고 a+400까지 기다림 → 재출현은 정확히 a+60, …, a+300의 5번(각 1마리), a+360에는 없음(5마리 = 초기 수). a = 38 / 38 / 38 / 90 / 0 / 120. 첫 재출현 야생의 다음 행동 = a+61, 돌아다님, 레벨 2–3, 바닥 계열 칸, 함정 없음, QA 자체 BFS로 걸음 거리 ≥ 10(또는 닿을 수 없음), 파티 시야 밖. `R021_OneWildPerCheckEvenWhenManyAreMissing`: 4층에서 6마리가 모두 없어도 60에 1마리 |
| F-012 AC-06 | PASS | 개발자 시험 + QA: 보스 층 `SpawnDeck` null, `RespawnEnabled` false |
| F-012 AC-07 | PASS | 개발자 시험 + QA `R021_SpawnDeckIsContinuedAcrossManyRespawns`(1층 47번, 6층 41번, 9층 33번 재출현): "생성 야생(Id 순) + 재출현" 열을 덱 크기 단위로 자르면 완전한 덩어리는 모두 덱 구성과 정확히 같고, 마지막 덩어리는 그 일부. `DrawCount`·`RefillCount`·`Remaining`이 열 길이와 맞음. 두 레벨이 모두 나옴. `R021_RespawnsOnFloorOneDoNotLeakIntoFloorTwo`: 1층 재출현 뒤 2층 덱은 새것(생성 뽑기 수만, 재충전 0) |
| F-014 AC-01 | PASS | QA `R023_NamesArePoolPermutations…`(시드 1..300) + Sim(시드 1..2000): 모든 시드에서 이슬 7종 색이 모두 다르고 풀 8색 안, 부적 6종 무늬가 모두 다르고 풀 8무늬 안, 시작 시 미식별. 모든 (종류, 이름) 104쌍이 나오고 쌍별 횟수 215–285(균등 250), 2000개 배정 모두 다름. `R001_SetupDependsOnlyOnTheSeed`: 같은 시드면 세 스타터의 이름·생성 상태·등잔 층이 같고, 런 준비는 진행 흐름을 쓰지 않음 |
| F-014 AC-02 | PASS | 개발자 Sim: 회복 이슬 색 8가지 |
| F-015 AC-01 | PASS | QA `R024_GuaranteeBundlesAreExactOverSeeds1To40` + Sim(시드 1..2000): 튼튼 이슬·단련 부적은 **바닥 더미에서 직접** 셈(덱에 없는 아이템이므로 진단과 무관한 근거), 리본은 보장 배치로 셈. 묶음마다 정확히 2/3/2, 비밀 방 0, 남은 수 감소 = 그 층 배치 수, 묶음 끝(4·9층)에서 남은 수 0 |
| F-015 AC-02 | PASS | 개발자 Sim 0.543 / QA Sim 0.524 (0.44–0.56) |
| F-015 AC-03 | PASS | QA: 모든 일반 층에 층 빛열매 배치 정확히 1, 비밀 방 밖 빛열매 ≥ 1 |
| F-015 AC-04 | PASS | QA Sim: 등잔은 런마다 정확히 1개, 등잔 층에만, 비밀 방 밖. 층 비율 15.9–17.9 %(12–22). `R024_LampFloorIsUniformOverTheSixFloors`(시드 600개) |
| F-015 AC-05, AC-06 | PASS | 개발자 시험·Sim 통과 |
| 생성 Sim 시간(§11)·Sim 결과 보고(AD-22) | PASS | 위 Sim 출력(평균 1.533 ms, 최대 4.10 ms) |

## 추가한 시험 (`Games/SpiritDepths/Unity/Assets/Game/Tests/EditMode/Core/Qa/`, 각 `.meta` 포함)

| 파일 | 내용 |
|---|---|
| `QaGen.cs` | QA 도우미: 규칙 세트, 층 서명, 생성 상태 서명, 자체 8방향 BFS, CONTENT §7 표 사본, 미리보기 실행 |
| `QaR020.cs` | 독립 R-020 / CONTENT §7 검사기와 방 그래프 고리 수 |
| `QaGenDeterminismTests.cs` | R-001 플레이 경로 결정성 4사례, 생성 상태만으로 결정 3사례(+대조군), 1층 재출현이 2층에 새지 않음, 재출현 포함 지문 재현 |
| `QaBossFloorTests.cs` | 보스 층 좌표 목록 2건, 굴림 없음·생성 상태 불변, 동료 도착 칸·분수 시각 도착 2사례 |
| `QaRespawnTests.cs` | 실제 층 재출현 일정 6사례(잡음 단계 포함), 한 번에 1마리, 출현 덱 이어 쓰기 3사례, 재현성, 칸 분산 |
| `QaGenItemsAndSetupTests.cs` | R-024 묶음(시드 40개), 설정 수량, 미확인 이름 순열(시드 300개), 스타터 무관 설정 3사례, 등잔 층 분포, 독립 R-020 6시드, 검사기 변조 시험 |
| `QaGenSimTests.cs` | `[Category("Sim"), Explicit]`, dotnet 전용(`#if !UNITY_5_3_OR_NEWER`): 시드 1..2000 × 층 1..10, 이름 순열 2000시드 |

## 발견한 결함

없음. 위 시험과 Sim에서 재현 가능한 결함을 찾지 못했다.

### 관찰 (결함 아님)

- **OBS-1 (정보)**: 재출현 시야 필터는 실제 생성 층에서는 거의 효과가 없다. 걸음 거리 ≥ 10인 칸은 대부분 이미 시야(d² ≤ 72) 밖이기 때문이다(변이 Q5가 QA 시험을 통과함). 필터 자체는 개발자 전용 시험이 고정한다(리뷰 M1). 동료가 멀리 떨어져 있을 때 의미가 생긴다.
- **OBS-2 (정보)**: DECISIONS 결정에 따라 닿을 수 없는 칸(예: 비밀 방 안)도 재출현 후보다. 그래서 야생이 숨은 비밀 문 뒤에 생길 수 있다. 결정대로이고 결함이 아니다. 밸런스 Sim(P11)에서 체감을 볼 만하다.
- 리뷰 W1(입구·출구 `RoomTypeId` = "room_empty", IC-07은 null)은 계약 문제로 남아 있다. QA 서명은 이 값을 그대로 비교만 한다.

## 시험하지 못한 부분

- Unity 컴파일·EditMode(unity-compile, unity-editmode): CI 대기. QA 시험 파일은 Unity에서도 컴파일되도록 작성했다(Sim 파일은 `#if !UNITY_5_3_OR_NEWER`).
- 처치·드롭·아이템 사용이 실제 규칙 경로(P09)로 일어날 때의 층 결정성: 이번에는 그 상태 변화(생물 제거, 드롭 덱 뽑기, 가방·식별·빛 변경, 진행 흐름 굴림)를 직접 만들어 확인했다. 전체 AC-02는 P09에서 다시 시험한다.
- 세이브 → 로드 뒤 다음 층 결정성: 세이브 복원(P10)이 아직 없다. 저장될 상태(생성 상태 전체)를 서명으로 비교하는 데까지만 했다.
- 보스 처치 뒤 계단 생성·보스 보상(P10)은 범위 밖이다.
