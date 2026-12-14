# Review — SPIRITDEPTHS-058 (연출 WP1: 턴 리듬과 연출 기반)

- 리뷰어: code-reviewer · 기준 커밋 578122f → HEAD 7e6b4f9 (수정 커밋 67c7362)
- **결과 (2차 재리뷰): APPROVED_WITH_WARNINGS**

## 이력

- **1차 (818e452, HEAD 50465a0): CHANGES_REQUESTED.** 필수 6건이 나왔다. R-1 [high]는 뗀 프레임의 클릭이 자동 행동을 멈춘 뒤 명령을 내거나 버퍼에 넣는 058 회귀였다. R-2는 P-02 AC-03/05와 P-03 AC-02/04에 시험이 없었다. R-3은 CameraRigTests가 UiLayout을 참조했다. R-4는 F027_AC24 Esc 절반이 약하고 Inconclusive를 썼다. R-5는 결과→스타터와 게임→타이틀 페이드가 검사되지 않았다. R-6은 처치 공격의 방향, 돌진, 숫자 칸이 틀렸다. 경고는 W-1~W-4였다.
- **2차 (이번)**: 수정 커밋 67c7362를 다시 리뷰했다.

## 확인한 것

| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-058` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3353 통과, 0 실패 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Unity 컴파일/PlayMode | 여기서는 돌릴 수 없다. 개발자는 저장소 밖 스텁 하네스에서 324/0/4를 보고했다. 실제 판정은 CI(unity-*)에서 한다 |

수정 커밋에서 Core는 바뀌지 않았다. 바뀐 production 파일은 Runtime의 InputRouter, EventPlayer, BoardView, InputFrame 네 개뿐이다.

## 1차 필수 항목 처리

| id | 처리 | 근거 |
|---|---|---|
| R-1 | 해결 | `InputRouter.Process`가 `ProcessCore`를 감싸고, 왼쪽 누름이 무엇에 쓰였는지를 `PressUse`(Free/Window/Consumed)로 기억한다. 3a/3b/3c/3d/3f에서 쓰인 누름은 Consumed가 되어, 뗀 프레임에서 `WithoutLeftRelease()`로 LeftUp과 ClickCell이 지워진다. 3e(창)에 쓰인 누름은 뗌을 창에만 넘기고, 3i의 CommandInput에는 뗌을 뺀 프레임이 간다. 뗀 프레임이 오면 상태는 늘 Free로 돌아가고, `GameApp.ProcessFrame`은 매 프레임 Router.Process를 부른다(GameApp.cs:106). 그래서 묵은 상태가 남지 않는다. `AfterPlayback`은 프레임에서 AnyPress만 보므로 뗌을 지워도 영향이 없다. 시험 `R1_AClickDuringTravelOnlyStopsIt(false/true)`(멈춤 재생 중/재생 뒤)와 `R1_APressUnderTheFaderIsNoClickWhenReleasedLater`(알파 0.64에서 누르고 0.36에서 뗌)는 수정 전 코드에서 실패한다. KeyDriver.Click과 AppRig.ClickCell은 두 프레임 순서로 바뀌었다(W-4). |
| R-2 | 해결 | 시험 네 개를 더했다. `P02_AC03_ASecondMoveOfTheSameCreatureIsANewClip`: 신속 야생이 두 번 움직였다는 전제를 단언하고, 이동 클립 2개가 각 0.10초이며 10~11프레임 간격임을 본다. `P02_AC05_ABurnTickIsAZeroSecondOverlay`: Busy가 0초이고, 숫자가 0.98초에는 있고 1.02초에는 없다(NumberSeconds 0.7→1.0, P-13 수명과 맞음). `P03_AC02_TheNumberWaitsForTheImpact`: 0.09초에는 숫자가 없고 0.10초에 대상 칸에 나온다. `P03_AC04_TheBagKeyDuringAnAttackFinishesItAndTheBoardIsTheState`: Busy 거짓, 가방이 열림, 그려진 칸 = 규칙 칸, 숫자가 나옴, Fingerprint 대조. |
| R-3 | 해결 | CameraRigTests의 UiLayout 줄을 지웠다. 위임 확인은 `Systems/UiZoomTests.IC21h_UiLayoutSafeAreaForwardsToUiZoom`으로 옮겼다(067 범위). |
| R-4 | 해결 | Space 프레임 → 0.05초에 I → HUD 가방 → 0.10초에 Esc 순서다. 각 시점에 `Kind == "melee"`와 `ClipTime`을 단언하고, Esc 뒤 `IsPlaying`과 `StepsFinished`가 그대로인지 본다. 0.19초/0.20초에 클립 경계도 본다. Inconclusive는 `Assert.AreEqual(RunEnded)`로 바뀌었다. |
| R-5 | 해결 | `P01_AC03_ResultToStarterChangesOnBlack`(0.29초에는 Result, 0.30초에 Starter, 알파 1, 들어오는 페이드 0.40초)와 `P01_AC03_GameToTitleChangesOnBlack`(0.30초에 Title, 알파 1, 0.10초 검정 유지)를 더했다. |
| R-6 | 해결 | `EventPlayer.DrawnCell`이 칸을 고른다. 보이는 스프라이트가 있으면 그 칸, 없으면 그 걸음의 CreatureFainted 칸, 그것도 없으면 World 칸이다. 대상 칸은 melee 클립을 시작할 때 `_targetCells`에 잡아 두고, FaceTowards, Lunge, ShowAttackNumber가 같은 칸을 쓴다. 시험 `R6_AKillingBlowFacesLungesAndNumbersAtTheTarget`은 서쪽 처치 뒤 왼쪽을 보는지, 서쪽으로 돌진하는지, 숫자가 (3,2)에 뜨는지를 단언한다. 수정 전 코드에서 실패한다. |
| W-1 | 해결 | P05_AC02가 첫 프레임(ClipTime 0)에 IsFacingLeft와 IsFlipped를 단언하고, `\|\|`를 없앴다. |
| W-2 | 해결 | 움직이는 생물 4마리(각 한 번), 각각 보임을 단언한다. |
| W-3 | 일부 | 아래 W-1r을 보라. |
| W-4 | 해결 | 클릭 헬퍼가 두 프레임으로 바뀌었다(R-1 참고). |

## 검사기 지적 처리

| id | 판정 |
|---|---|
| X-1 | 맞음 → W-1r (low). ClipTests 15개 중 8개에만 AssertRulesUnchanged가 있다. P02_AC04, P03_AC02, P04_AC03, P05_AC03, P05_AC04, P06_AC01_AC02, P06_AC03에는 없다. ScreenFadeTests와 FxKit 시험에는 Fingerprint 대조가 없다(`grep -c Fingerprint` = 0). W-3은 1차에서 경고(권장)였으므로 필수로 올리지 않는다. |

## 경고 (Warnings)

- **W-1r [low] "연출이 규칙을 바꾸지 않음" 단언이 일부 시험에만 있다 (1차 W-3의 남은 부분)**
  - 위치: `Tests/PlayMode/Board/ClipTests.cs`. 빠진 시험은 P02_AC04_ClipsFollowTheEventOrder, P03_AC02_TheNumberWaitsForTheImpact, P04_AC03_ACooldownSkillSoundsAndDoesNotBump, P05_AC03_ABossIsNeverFlipped, P05_AC04_WildsStartFacingByIdParity, P06_AC01_AC02_IdleClocksAreOutOfPhase, P06_AC03_NoFourChangeTogether다. `Tests/PlayMode/Screens/ScreenFadeTests.cs`와 FxKit 연출 시험에도 없다.
  - 영향: 연출 코드가 규칙 상태를 바꾸는 회귀가 생겨도 이 시험들은 잡지 못한다. 다른 8개 시험과 Core 결정성 시험이 대부분을 덮으므로 위험은 낮다.
  - 고칠 방법: 명령을 내는 시험은 끝에 `AssertRulesUnchanged(s, Scenario, db, <같은 명령들>)`를 더한다. 명령이 없는 시험과 페이드 시험은 연출 전후의 `s.Fingerprint()`가 같은지 단언한다. 다음에 이 파일을 다루는 작업(059/060)에서 함께 해도 된다.

## 계약 갱신 필요 (architect → INTERFACE_CONTRACTS)

1. **IC-21d 클릭 소비 규칙**(R-1에서 구현됨): 3d와 P-01의 "그 누름"은 누른 프레임을 기준으로 한다. 3a/3b/3c/3d/3f에서 쓰인 누름은 뗀 프레임의 LeftUp과 ClickCell까지 무시한다. 3e(창)에 쓰인 누름은 뗌을 창에만 넘기고, 명령(3i)으로는 만들지 않는다. 이 규칙을 계약에 적어야 한다.
2. 계약에 없는 public 추가(IC-21 시그니처는 바뀌지 않았다. 정리만 하면 된다):
   - `InputRouter`: `RequestWindow(WindowId, object)`(R-4r), `OnStepFinished`, `AfterPlayback`, `OnScreenChange`, `CommandsIssued`, `LastIssued`, `LastSilentReject`
   - `EventPlayer`: `ClipTime`, `ClipLength`, `ClipsStarted`, `BlockingSeconds`
   - `BoardView`: `IsFacingLeft`, `IsFlipped`, `BumpsStarted`, `IdleFrame`/`IdleTime`/`IdlePhaseFactor`/`FrameChanges`, `Bump*` 상수, 그리고 이번 라운드에서 추가된 `LastNumberCell`, `NumbersShown`, `NumberSeconds` = 1.0
   - `UiRoot`: `Zoom`, `TintOf`, `FontPxOf`, `DrawsOutline`, `NeedsOwnStyle`, `OutlineColor`, `OutlineOffsets`
   - `ScreenFader.Transition(…, float holdSeconds = 0f)`와 `SetBlack`. `ScreenFlow`의 전환 시간 상수(`TitleStarterOut/In`, `ResultStarterOut/In`, `ToGame*`, `ToTitle*`, `Boot*`)
   - `HoldWalker` 도우미(`ActionOf`, `TryDirOf`, `IsDirectionKey`, `TryTakeFirst`, `TryRepeat`), `InputMapper`(`TryButtonAction`, `WindowOf`, `IsSilent…`), `InputReader.CodeOf`, `RawInput.OfAction/OfClick/OfButton`, `KeySet` 연산(`Union`, `Except`, `Without`, `Contains`), 이번 라운드에서 추가된 `InputFrame.LeftPress/LeftRelease`(public)와 `WithoutLeftRelease`(internal)

## 결론

1차의 필수 항목 R-1~R-6과 W-1, W-2, W-4가 모두 해결되었다. 수정마다 수정 전 코드에서 실패하는 시험이 있다. Core, 결정성, 메타, 범위 검사는 깨끗하다. 남은 것은 low 경고 W-1r 하나이므로 **APPROVED_WITH_WARNINGS**로 판정한다. 검증 항목에 qa가 없고 unity-*가 있으므로 다음 상태는 AWAITING_UNITY다. PlayMode 동작은 CI에서 확인해야 한다.
