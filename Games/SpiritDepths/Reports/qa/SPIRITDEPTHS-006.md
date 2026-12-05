# QA — SPIRITDEPTHS-006 (P04 턴 엔진·세션·이동·자동 행동·호스트 골격·시험 구성)

**RESULT: PASS (cloud) → AWAITING_UNITY** (unity-compile, unity-editmode는 CI 대기)

- branch: worktree-agent-ab4fc1d298af92a24 · QA 기준 커밋: 649f5e2 (review APPROVED_WITH_WARNINGS 2차)
- 확인한 문서: AGENTS.md, task 파일, Reports/review/SPIRITDEPTHS-006.md, GAME_RULES R-002/R-003/R-010/R-017/R-019/R-027/R-029,
  FEATURE_SPECS F-002/F-003/F-023/F-024, ARCHITECTURE §4.1–4.5·§14.2 P04, INTERFACE_CONTRACTS IC-09b/IC-09c/IC-13/IC-14a, CODING_CONVENTION §2
- 프로덕션 코드는 고치지 않았다. 시험만 추가했다(`Tests/EditMode/Core/Qa/`, CODING_CONVENTION §2 "QA `GT/Qa/`").

## 실행한 검증

| 명령 | 결과 |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` (QA 전) | PASS 1133/1133 |
| `bash studio/scripts/verify_core.sh SpiritDepths` (QA 시험 추가 후) | PASS 1180/1180 (새 시험 47건, 경고 0) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-006 --role qa` | OK |
| 변이 시험(스크래치 복사본, 프로덕션 코드 1줄씩 변경 후 `dotnet test`) | 아래 표. 5개 모두 새 시험이 잡음. 그중 2개(M3, M4)는 개발자 시험 1133개가 **못 잡던** 것 |

### 변이 시험 (스크래치 `…/scratchpad/mut`, 저장소 밖)

| # | 변경 | 잡은 시험 |
|---|---|---|
| M0 (W1) | `GameSession.AutoPickUp`의 `if (!w.Run.Ended)` 가드 제거 | `QaAutomationEdgeTests.R027_W1_NoQueueProcessingAfterAnAutoPickUpEndedTheRun` (기대 4줄, 실제 5줄 — `"process@2"` 추가). 리뷰 때는 1133/1133 통과였음 |
| M1 | `TurnEngine`: `tEvt <= tAct` → `<` (같은 시각에 행동자가 사건보다 먼저) | 개발자 시험 10개 이상 + QA 시험 |
| M2 | `RunTimeEvents`의 `if (w.Run.Ended) break;` 제거 | `R002_ARunEndedDuringTimeEventsSkipsTheLaterPhasesAndEveryActorOfThatTime` + 개발자 시험 1개 |
| M3 | `Automation.CheckStop`: 조건 2(인접)를 조건 1(새 야생)보다 먼저 검사 | **QA 시험만**: `F023_Condition1BeatsCondition2_ANewWildThatIsAlsoAdjacent` |
| M4 | `Automation.CheckStop`: 이벤트 조건을 "가장 작은 번호" 대신 "첫 이벤트"로 | **QA 시험만**: `F023_AmongStepEventsTheLowestConditionWinsWhateverTheEventOrder` 3건 |
| M5 | `ApplyHooksAt(t)`을 시각 사건 뒤로 이동 | `C06_ApplyAtHooksAtOneTimeKeepInsertionOrder_…` + 개발자 시험 1개 |

## 수용 기준별 판정

| 기준 | 판정 | 근거 |
|---|---|---|
| IC-09b·IC-09c·IC-13·IC-14a 골격, `LoadError`/`LoadResult`(AD-30) | PASS | 공개 표면이 계약과 일치(리뷰 확인), `GameHostTests` 통과. 계약과 다른 승인된 편차는 리뷰 "계약 갱신 1–7"에 있음(코드 결함 아님) |
| `GameHost.MarkInstalled` 중복 예외(AD-33), `RuleSetFactory.CreateSessionOnly` | PASS | `AD33_MarkInstalledTwiceThrows`, `IC08_CreateSessionOnlyInstallsTheSessionAndStaysOpen`. QA 시험 전부가 `CreateSessionOnly` + 가짜로 구성됨 |
| 배우기 큐·`GiveExp`는 `Rules.Growth`만 부름(가짜로 시점·순서) | PASS | 개발자 `GrowthDelegationTests` + QA `R027_W1_…`(자동 줍기 뒤 런 종료 시 큐 처리 없음), `IC13_ExpHookArgumentChecks`(야생·없는 Id → ArgumentException, 음수 → ArgumentOutOfRange, 지문 불변) |
| 시험이 설치 결과를 단언하지 않음(IC-08) | PASS | QA 시험은 `InstalledModules`·Null 슬롯을 단언하지 않음 |
| 턴 엔진 §4.2: 같은 시각 순서 | PASS | 개발자 `R002_SameTime_*` 2건 + QA `R002_NonIntegerTies_…`(0.25 < 0.5, 0.5에서 사건 → 동료 → 야생), `R002_TheHeroActsBeforeAWildWithALowerIdAtTheSameTime`(Id 1 야생보다 Id 2 주인공 먼저) |
| 생성 시각 + 1 | PASS | 개발자 `R002_ACreatureAddedAtTActsFirstAtTPlusOne` + QA `IC13_SpawnedAllyJoinsThePartyAtTheEndAndActsAtNowPlusOne` |
| 시작 시각 사건 없음(AD-19) | PASS | 개발자 2건 + QA `AD19_AFractionalStartTimeHasNoEventsAndTheNextEventIsTheNextWholeTurn`(시작 2.5 → 첫 사건 3) |
| `ApplyAt` 순서 | PASS | 개발자 1건 + QA `C06_…InsertionOrder_AFractionalHookIsItsOwnEventTime`(같은 시각 훅 3개 삽입 순서 → 단계, 1.5 훅 단독 사건 시각, 그 뒤 2도 처리), `C06_ApplyAtBeforeTheStartTimeAppliesAtTheStart` |
| 사건/행동 교차, 런 중간 종료 | PASS | QA `R002_ForcedHeroWaitsInterleaveWithTimeEventsAndOtherActors`, `R027_ARunEndedByAWildStopsTheLaterActorsAndTimeEventsAtOnce`(같은 시각 뒤 야생·다음 사건 안 돎, 이후 RunEnded 거부·지문 불변), `R002_ARunEndedDuringTimeEventsSkips…`(남은 단계와 그 시각 행동자 없음) |
| 거부 우선순위(R-029)·거부 시 지문 불변 | PASS | 개발자 `CommandRejectTests` + QA `R029_CommonRejectsForEveryCommandKindChangeNothing`(18개 명령 종류 전부 × RunEnded/LearnPending/ItemChoicePending: 사유, 지문, 시각, 저장 로그 줄 수, 남은 강제 굴림 수, `[CommandRejected, LogLine]`, 거부 문구), `R029_TheCommandListCoversEveryCommandKind`, `R029_ARejectedCommandDuringTravelChangesNoWorldState`, `R019_TravelStartChecksAreNoPathAndChangeNothing` 4건 |
| `RuleSetFactory` partial 설치 선언 + `"session"` | PASS | `IC08_CreateDefaultIsFrozenAndMarksSession` |
| `FallbackFloorBuilder` | PASS | 개발자 2건 + QA `R019_WalkingDownEveryFloorKeepsTimeAndRaisesTheMaxFloor`(1→10층, 매 층 시각 불변·최고 층 갱신·입구 (1,1), 10층에서 Descend 거부), `R019_TheLastFloorHasNoWayDown` |
| 도착 배치 R-019 | PASS | 개발자 2건 + QA `R019_TwoAlliesArriveInRecruitOrderIgnoringTheirOldFloorCoordinates`(영입 순 ≠ Id 순, 이전 층 좌표가 새 후보 칸과 겹침, Place 이벤트 순서 주인공→#3→#2, 떠난 야생 이벤트 없음, FocusChanged(null), VisionChanged → FloorEntered 마지막), `R019_ArrivalSkipsAHiddenTrapAndAFloorBuiltWild`(숨은 함정·층 생성 야생 제외, (3,1)/(1,3) 동률 → y 작은 쪽) |
| 들어섬 처리 순서·리스너 루프 중단(AD-26) | PASS | 개발자 `EnterSequenceTests` + QA `R027_ARunEndingStepDuringTravelEndsTheAutomation`(리스너가 런을 끝내면 Travel 종료, Continue 예외, 이후 Travel 거부·지문 불변) |
| `LogWriter`(한국어 줄, 100줄) | PASS | 개발자 `LogWriterTests`, QA 거부 문구 확인(`Texts.Reject`) |
| M1: F-002 AC-06 | PASS | `F002_AC06_MoveIntoAWallIsRejectedWithoutChange` |
| M1: F-003 AC-01·02·03·05·06·07·09·10 | PASS | `MovementRulesTests`의 같은 이름 시험 8건 통과 |
| M1: F-023 AC-01·02·06·07 | PASS | `AutomationTests`의 같은 이름 시험 4건 통과. QA가 AC-10(배정 밖이지만 P04 자동 행동 로직)도 시험: `F023_AC10_AWildSeenAtTheStartThatLeavesAndReturnsDoesNotStop`(보였다 사라졌다 다시 보임 → Arrived, 대조군: 처음 보이는 야생 → NewWildSeen) |
| 자동 행동 멈춤 조건 | PASS | 개발자 `AutomationTests` + QA 조건 우선순위 5건(1>2, 2>3, 3/4/5 > 6 — 이벤트 순서와 무관), `R010_RestStopsOnAPartyHurtTimeEvent`, `ARCH45_RunAutoWithAStepLimitLeavesTheTravelActive`(RunAuto(2)/(0)/(-1)), `ARCH45_StopAutoWithoutAutomationChangesNothing`, `R019_TravelOntoAnAllysCellSwapsAndArrives` |
| 리뷰 W1 (AutoPickUp R-027 가드 시험 없음) | 해결 | `R027_W1_NoQueueProcessingAfterAnAutoPickUpEndedTheRun` + 변이 M0로 시험이 가드를 잡음을 확인 |
| `ScenarioBuilder` IC-13 표기(각 1개 이상, `Respawn`·`Spawning` 기본값, `SetHp`·`Remove`, `Exp`) | PASS | 개발자 `ScenarioBuilderTests`·`SessionTestHooksTests` + QA 12건: R-017 ① 동률 → 파티 순서(주인공), Put 기본 NextTime = 시작 시각, 같은 칸 아이템 쌓임 순서, Respawn/Spawning 토글, Roll 큐 순서(빌더 → 진행 중), 가방 초과 → Build 오류, WaitUntil 과거 시각, 설명 오류(Room 0, Floor 0, Time −1, Light −1, 스타터 아님, 없는 Modify/FindFirst, 주인공 Remove, SetHp 0/최대+1), 집중 대상 Remove → 집중 해제 |
| 결정성(같은 시드 + 같은 명령 → 같은 지문) | PASS | QA `R001_SameSeedSameStarterSameCommands_SameFingerprintAndEventsAtEveryStep`(기본 규칙, 23단계 — 이동·거부·Travel+RunAuto·Descend·Rest — 매 단계 지문과 결과 이벤트 열이 두 세션에서 같음, 다른 시드는 다름), `R001_TwoIdenticalScenariosStayIdentical`(굴림을 쓰는 가짜 두뇌·단계, 풀·문·물, Travel·WaitUntil) |
| Unity EditMode에서 `InternalsVisibleTo("SpiritDepths.Tests.EditMode")` 동작 | **대기** | GitHub Actions `unity` 실행으로만 판정(unity-compile, unity-editmode = pending) |

## 추가한 시험 (47건, 모두 통과)

`Games/SpiritDepths/Unity/Assets/Game/Tests/EditMode/Core/Qa/` (네임스페이스 `SpiritDepths.Tests.Qa`, 각 파일과 폴더에 `.meta`)

| 파일 | 시험 수 | 내용 |
|---|---|---|
| `QaFixtures.cs` | — | QA 전용 가짜(개발자 가짜와 독립): 두뇌, 시각 단계, 상태 슬롯(강제 기다리기), 성장 슬롯, 런을 끝내는 PickUp 처리기, 들어섬 리스너, 함정+야생 층 생성기 |
| `QaTurnEngineEdgeTests.cs` | 7 | 비정수 동률, 주인공 우선, 야생/시각 사건에 의한 런 중간 종료, ApplyAt 순서·소수 시각, 소수 시작 시각, 강제 기다리기 교차 |
| `QaAutomationEdgeTests.cs` | 17 | W1, 멈춤 조건 우선순위, F-023 AC-10, Travel 중 런 종료, 동료 칸 목적지, RunAuto 단계 제한, StopAuto 무동작, Rest 피해 멈춤, Travel 시작 검사 4종 |
| `QaDescendArrivalTests.cs` | 4 | 동료 2 영입 순 도착, 숨은 함정·생성 야생 회피, 마지막 층, 1→10층 하강 |
| `QaRejectAndDeterminismTests.cs` | 7 | 명령 종류 전부 × 공통 거부 3종, 명령 목록 완전성, Travel 중 거부, 결정성 2종 |
| `QaScenarioBuilderTests.cs` | 12 | IC-13 표기 세부(위 표) |

## 버그

**확인된 버그 없음.** Critical/High/Medium/Low 모두 0건.

## 관찰(버그 아님 — 명세 확인 요청)

### OBS-1 목적지 아이템 칸에 도착한 걸음에서 다른 멈춤 조건이 같이 일어나면 자동 줍기를 하지 않음
- 근거(스크래치 탐색 시험, 저장소에 넣지 않음): `RoomKnown(15,3)`, 주인공 (1,2), 아이템 (5,2), 야생 서리갓 (13,2) `Next(100)`,
  가짜 PickUp 처리기 → `Travel((5,2))` + `RunAuto()` → 출력 `pos=(5,2) stop=NewWildSeen pickCalls=0 now=4`.
- 동작: 마지막 걸음에서 조건 1(새 야생)이 먼저 판정되어 `Arrived`가 아니므로 `AutoPickUp`을 부르지 않는다. 주인공은 목적지 위에 서 있다.
- 명세: R-019 "목적지가 아이템 칸이면 도착 후 `PickUp`", F-023 "각 걸음 뒤 … 하나라도 일어나면 멈춤". 둘이 겹칠 때의 순서를 명세가 정하지 않았다.
  현재 동작(위험이 보이면 줍기 전에 멈춤)도 합리적이라 결함으로 보지 않는다. game-designer가 F-023 엣지 케이스에 한 줄로 정하길 권한다.

### OBS-2 시각 단계(`ITimePhase.Run`)는 모든 사건 시각에 불린다
- ApplyAt 훅의 소수 시각(예 1.5)과 다른 단계의 비정수 틱 시각에도 모든 단계의 `Run(t)`이 불린다(ARCHITECTURE §4.2 의사코드와 일치 —
  `QaTurnEngineEdgeTests.C06_…`가 `"ph@1.5"`로 고정). P05·P06·P07·P09 단계 구현은 `t`가 정수가 아닐 때 정수 전용 처리(자연 회복·빛·재출현·집중 카운트)를
  건너뛰어야 한다. 계약(IC-08 `ITimePhase` 주석)에 한 줄 적어 두면 뒤 작업이 덜 틀린다. 코드 결함 아님.

### 리뷰 W2(IC-14a StepResult 문구)는 그대로 계약 갱신 7번 대상이다. QA는 코드 동작(중단 줄 위치·`AutoStop=Interrupted`+`AutoActive`)을 바꿀 필요를 찾지 못했다.

## 시험하지 않은 영역

- **Unity 컴파일·EditMode 실행**(unity-compile, unity-editmode): CI 대기. 새 QA 시험도 Unity 허용 API(CODING_CONVENTION §2)만 쓴다
  (`Assert.AreEqual/AreNotEqual/AreSame/IsTrue/IsFalse/IsNull/IsNotNull/Throws`, `CollectionAssert`, `StringAssert.Contains`, `[TestCase]`, C# 9).
- 실제 전투·상태·AI·생성·성장·아이템 모듈과의 결합(P05~P10): 가짜로만 확인. 예를 들어 실제 함정이 순간이동시키는 Travel, 실제 쓰러짐 처리의 `RunEnded` 이벤트와
  `GameHost` 기록 경로는 해당 작업 QA에서 다시 본다.
- `GameHost` 저장 경로의 실제 코덱(P10) — 가짜 영속성으로만 확인(개발자 시험).
- 성능 예산(ARCHITECTURE §11): `MovementRules.Approach`가 호출마다 W×H 버퍼를 할당(리뷰 계약 갱신 4번). 측정하지 않음.
- F-023 AC-03·04·05·08, F-002 AC-01~05·07·08 등 다른 작업에 배정된 AC.
