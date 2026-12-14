# Review — SPIRITDEPTHS-058 (연출 WP1: 턴 리듬과 연출 기반)

- 리뷰어: code-reviewer · 기준 커밋 578122f → HEAD 50465a0 (커밋 380560b Core, 08cafbc Runtime, 0197dac tests)
- **결과: CHANGES_REQUESTED**

## 확인한 것

| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-058` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 3353 통과, 0 실패 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Unity 컴파일/PlayMode | 여기서는 돌릴 수 없음. 개발자가 저장소 밖 스텁 하네스로 312개 통과를 보고함. 실제 판정은 CI(unity-*)에서 한다 |

- **Core (AD-81 범위)**: 바뀐 것은 `Command.Pickup`, `Move(Dir,bool)`, ToString의 "Move(E,pickup)" 행, IC-19d(`Settings`, `Profile.RegionStoriesSeen`, `GameHost.MarkRegionStorySeen`/`ResetGuides`), DS-21 코덱뿐이다. `Move(d)`는 그대로 `Pickup == false`이고 세션 동작도 바뀌지 않았다. bot/Sim/런 저장 시험은 verify_core에서 모두 통과했다. 이 부분은 문제없다.
- **Unity API·C# 9**: 새 Runtime 파일에서 C# 10 이상 문법(record, init, raw string, list pattern 등)을 찾지 못했다. UiRoot의 GUIStyle 캐시, `Color32?`→`Color` 변환, IMGUI 호출도 맞다. asmdef는 바뀌지 않았다. `GameApp.LeftDownOverBoard`/`LeftDownAt`는 internal이지만 시험에서 쓰지 않는다. 컴파일을 막을 문제는 찾지 못했다.
- **바뀐/지워진 기존 시험**: `F024_AC04_KeyDuringPlaybackFinishesIt…`는 버퍼 규칙으로 바뀌었다(F-024 AC-04가 바뀐 대로). `F024_RejectedCommandKeepsTheTime`은 `F027_4_WallBumpIsQuiet_P04_AC01`로 옮겨졌고 같은 시각 단언에 조용한 거부와 밀기 단언이 더해졌다. T028의 옛 안전 영역 시험은 P-60/P-07 시험으로 바뀌었다(규칙이 바뀐 대로). `R6_RKey…`는 `R6_ZKey…`로, `F024_AC01_GreaterDescends`는 `PeriodAndEnterDescend`로 바뀌었다(055 키 표). 약해진 시험은 없다. 아래 R-4는 새로 만든 필수 시험이 약한 경우다.
- **오케스트레이터 판정 적용**: F4 = Focus(LastHeroTargetId), 059/062/067에 남긴 기능, 계약을 넘는 public 추가(아래 "계약 갱신 필요")는 지적하지 않았다.

## 꼭 고칠 것 (Required)

### R-1 [high] 실제 마우스 클릭이 자동 행동을 멈추고 명령까지 낸다 (회귀)
- 위치: `Scripts/Gameplay/InputRouter.cs:128`(3d), `:413`(CommandInput ClickCell → RawInput.OfClick), `Scripts/Systems/InputReader.cs:72-82`, `Scripts/Systems/InputFrame.cs:34`
- 문제: 058부터 `ClickCell`은 왼쪽 단추를 **뗀** 프레임에 나온다(IC-21d). 단추를 누른 프레임에는 `AnyPress`가 참이므로 3d가 Travel/Rest를 멈추고 그 프레임을 끝낸다. 그런데 뗀 프레임에서는 `AnyPress`가 거짓이라(`Input.anyKeyDown`, `leftDown` 모두 거짓) 3d를 건너뛰고, `CommandInput`이 `OfClick`을 돌려 `Submit`으로 간다. 멈춤 걸음이 재생 중이면 그 클릭은 `Buffer.Put`되고, 재생이 끝났다면 `AfterPlayback`이 이미 `AutoPhase`를 지웠으므로 곧바로 새 Travel/Move가 된다. 이것은 F-023 AC-09와 F-027 2("그 입력은 실행하지도 버퍼에 넣지도 않는다"), IC-21d 3d("실행·버퍼 모두 없음")를 어긴다. 같은 구멍이 P-01 AC-04에도 있다. 페이더 알파 ≥ 0.5일 때 누르고 0.5 아래에서 떼면 명령이 나간다. 기준 커밋은 클릭을 누른 프레임에 냈으므로 이것은 058이 만든 회귀다.
- 근거: 코드를 따라가 확인했다. 사전 리뷰 프로브(ProbeA: Travel 중 누름/뗌을 두 프레임으로 → hero (3,2)→(1,1), 명령 1→2, last=Travel((1,1)). ProbeC: 알파 0.64에서 누름, 0.36에서 뗌 → 명령 0→1)와도 일치한다. 기존 시험(`F023_AC09_AClickAlsoStopsTravel`, `F027_AC23b` 등)은 `InputFrame.Click`/`KeyDriver.Click`이 누름과 뗌을 한 프레임에 넣기 때문에 이 문제를 잡지 못한다.
- 영향: 보통 마우스 플레이에서 "클릭으로 멈추기"가 늘 "클릭한 곳으로 다시 가기"가 된다. 핵심 조작 규칙이 깨진다.
- 고칠 방법: 왼쪽 누름이 **소비되었음**을 기억한다(라우터 또는 GameApp의 `LeftDownOverBoard` 옆). 소비된 경우는 3a/3b/3c에서 버려진 누름, 3d에서 자동 행동을 멈춘 누름, 3e 창이나 3f 창 길에 쓰인 누름이다. 소비된 누름을 뗀 프레임의 `ClickCell`(과 `LeftUp`)은 무시한다. PlayMode 시험 두 개를 더한다. (a) Travel 중 누름 프레임과 뗌 프레임(`LeftUp`+`ClickCell`, `AnyPress` 거짓)을 따로 보낸다 → Travel이 멈추고, `CommandsIssued`가 그대로이고, 버퍼가 비어 있음을 멈춤 재생 중과 그 뒤 모두에서 단언한다. (b) 알파 ≥ 0.5에서 누르고 < 0.5에서 뗀다 → 명령이 0개다.

### R-2 [medium] WP1 AC 네 개에 시험이 없다 (task acceptance 1)
- 위치: `Tests/PlayMode/Board/ClipTests.cs`(및 TurnRhythmTests)
- 문제: 아래 AC는 구현되어 있지만, 틀렸을 때 실패하는 시험이 없다.
  - P-02 AC-03: 신속 야생이 한 스텝에 두 번 움직이면 이동 클립 2개(각 0.10초). `ClipPlanner`의 `moved.Contains` 분할 규칙을 다루는 시험이 없다.
  - P-02 AC-05: 그을음 틱 HpChanged만 있는 스텝은 Busy 0초이고, 숫자가 그 뒤 1.0초 보인다.
  - P-03 AC-02: 공격 클립 중 키를 눌러도 피해 숫자는 타격 순간(0.10초)에 나온다.
  - P-03 AC-04: 공격 클립 중 가방 키 → 같은 프레임에 Busy가 거짓이 되고 보드 = 규칙 상태. 지금 F027_AC05는 이동 클립만 다룬다.
- 영향: ClipPlanner나 EventPlayer가 회귀해도 CI가 통과한다.
- 고칠 방법: 위 네 개를 각 AC 문구 그대로 PlayMode 시험으로 더한다. 클립 수와 길이, `Player.Blocking`, 숫자 fx가 생기는 시각, Busy와 보드 위치·HP = 세션 상태를 단언한다.

### R-3 [medium] GP/Board/CameraRigTests가 아직 옛 UiLayout API를 쓴다 (review 057 R-22r)
- 위치: `Tests/PlayMode/Board/CameraRigTests.cs:58` `Assert.AreEqual(safe, UiLayout.BoardSafeArea(w, h), …)`
- 문제와 영향: acceptance가 명시적으로 금지한 참조다. 067이 UiLayout을 지우면 이 파일이 컴파일되지 않는데, GP/Board는 066의 범위라서 067이 고칠 수 없다.
- 고칠 방법: 이 줄을 지운다. UiZoom.BoardSafeArea와 rig.SafeArea 단언이 이미 있다. 위임을 계속 확인하고 싶으면 067이 가진 Systems/Screens 시험(UiZoomTests 등)으로 옮긴다.

### R-4 [medium] IC-21m 필수 시험 `F027_AC24_P03_AC06a`의 Esc 절반이 약하다
- 위치: `Tests/PlayMode/Board/TurnRhythmTests.cs:419-446`, `:431`
- 문제:
  - 0.05초짜리 KeyDriver 프레임과 `Tap(Space)` 때문에 I는 공격 클립 0.10~0.15초에 들어간다. Esc는 공격 클립(0.20초)이 끝난 뒤 faint 클립 안에 들어간다. P-03 AC-06(a)의 시점(I 0.05초, Esc 0.10초)과 다르다.
  - Esc 뒤에 `IsPlaying`과 `StepsFinished`를 단언하지 않는다. 사전 리뷰의 변이(RunEndLocked 갈래에 Esc → FinishAll)가 312개 전부 통과했다.
  - 전제가 틀리면 `Assert.Inconclusive`가 된다. CI에서는 실패로 세지 않으므로 필수 시험이 소리 없이 무력해진다. W-03 허용 API 목록에도 없다.
- 고칠 방법: Space 누름 프레임 → I(클립 0.05초) → Esc(0.10초) 순서로 몬다. 각 시점에 `Player.Current.Kind == "melee"`와 `ClipTime`을 단언한다. Esc 뒤 `IsPlaying`이 참이고 `StepsFinished`가 그대로임을 단언한다. Inconclusive는 `Assert.AreEqual(SessionState.RunEnded, s.State, …)`로 바꾼다.

### R-5 [medium] P-01 AC-03: "다시 하기"(결과→스타터) 전환이 검사되지 않는다
- 위치: `Tests/PlayMode/Screens/ScreenFadeTests.cs`, 코드 `Scripts/UI/Screens/ScreenFlow.cs:171`
- 문제: AC-03은 "표의 모든 전환"에서 화면이 알파 1.0에서 바뀌어야 한다고 한다. 결과→스타터(0.30/0/0.40)와 게임→타이틀("저장하고 타이틀로")은 단언하는 시험이 없다. `Change(0f,0f,0f,…)` 변이로 바꿔도 시험이 모두 통과한다.
- 고칠 방법: ShowResult → "다시 하기"를 누르고 `flow.Changed` 시점의 `Fader.Alpha == 1`과 0.30초 뒤에 바뀌는지를 단언한다. 게임→타이틀도 같은 식으로 단언한다.

### R-6 [medium] 마무리 일격(대상이 그 걸음에 쓰러짐)에서 방향·돌진·피해 숫자 칸이 틀린다 (P-05)
- 위치: `Scripts/Gameplay/EventPlayer.cs:242-248`(FaceTowards), `:279-283`/`:301-304`(Lunge), `:350-356`(TargetCell), `:358-361`(ShowAttackNumber)
- 문제: `TargetCell`은 걸음이 끝난 뒤의 World에서 대상을 찾는다. 쓰러진 야생은 같은 걸음에 `CombatRules`의 `RemoveCreature`로 지워지므로 공격자 자신의 칸으로 대체된다. 그 결과 방향이 바뀌지 않고, 돌진 방향이 0이고, 피해 숫자가 공격자 칸에 뜬다. 프로브 B로 확인했다: 서쪽 대상을 처치했는데 `facingLeft=False`였다. 처치 공격은 아주 흔하므로 P-05가 보통 플레이에서 틀린다(연출만의 문제이고 결정성과는 무관하다).
- 고칠 방법: 대상 칸을 걸음 뒤 World가 아니라 다른 곳에서 얻는다. 아직 보이는 보드 그림(`BoardView`의 대상 정지 칸 또는 SpriteCenter, 클립 시작 때 잡아 둠)이나, 같은 걸음의 `CreatureFaintedEvent.Cell`/`CreatureRemoved` 정보를 쓴다. FaceTowards, Lunge, ShowAttackNumber가 같은 칸을 쓰게 한다. "서쪽 대상 처치 → 왼쪽을 봄, 숫자는 대상 칸" P-05 시험을 더한다.

## 경고 (Warnings — 이번 수정에 함께 하면 좋음)

- **W-1 [low] P05_AC02의 단언이 "첫 프레임"을 고정하지 못한다** — `ClipTests.cs:165-187`. `BeginClip`이 `ClipStarted`를 `FaceTowards`보다 먼저 부르므로 `rightAtStart`는 늘 거짓이고, 단언은 0.01초 뒤의 방향만 본다. `ProcessFrame(Num9, 0f)` 바로 뒤에 `IsFacingLeft == false`와 `IsFlipped == false`를 단언하고 `||`를 없앤다. (사전 리뷰의 correctness-3과 tests-unity-6은 같은 지적이라 합쳤다. "전혀 검사 안 함"은 과장이다. 0.01초는 타격 전이므로 느슨하게나마 검사한다.)
- **W-2 [low] P02_AC01_AC02 시나리오가 AC의 "움직이는 생물 4"를 만들지 않는다** — `ClipTests.cs:38-75`. 실제로는 3마리만 움직이고(동료 하나가 따라오지 않음), `moved.Count >= 2`와 `continue`로 통과한다. 동료 둘이 다 따라오게 배치하고, 4마리와 각각 보임을 `Assert.IsTrue`로 단언한다.
- **W-3 [low] CODING_CONVENTION "연출이 규칙을 바꾸지 않음" 마지막 단언이 없다** — ClipTests, ScreenFadeTests, FxKitTests의 연출 시험에 `Fingerprint`(또는 시각·위치) 대조가 없다. 각 클립 시험 끝에 연출 없이 같은 명령을 낸 결과와 비교하는 단언을 하나 더한다.
- **W-4 [low] 클릭 시험 헬퍼가 실제 입력 순서를 흉내 내지 않는다** — `InputFrame.Click`(InputFrame.cs:103)과 `KeyDriver.Click`은 누름·뗌·ClickCell을 한 프레임에 넣는다. 실제 InputReader는 이런 프레임을 만들지 않는다. R-1의 원인이 그래서 숨었다. KeyDriver.Click을 두 프레임(누름 → 뗌+ClickCell)으로 바꾸거나 `ClickTwoFrame`를 더해 F-023/F-027 클릭 시험에 쓴다.

## 사전 리뷰 지적의 처리

| id | 처리 |
|---|---|
| contract-01, correctness-1 | 맞음 → R-1 (같은 지적이라 합침) |
| contract-02 | 맞음 → R-2 |
| contract-03, tests-unity-1 | 맞음 → R-3 (같은 지적이라 합침) |
| contract-04 | 맞음 → W-4 |
| correctness-2 | 맞음 → R-6 |
| correctness-3, tests-unity-6 | 맞음 (심각도 low) → W-1 (합침) |
| tests-unity-2, tests-unity-4 | 맞음 → R-4 (같은 시험이라 합침) |
| tests-unity-3 | 맞음 → R-5 |
| tests-unity-5 | 맞음 → W-2 |
| tests-unity-8 | 맞음 (low) → W-3 |

버린 지적은 없다.

## 계약 갱신 필요 (architect → INTERFACE_CONTRACTS)

1. **IC-21d 클릭 소비 규칙(R-1과 함께)**: ClickCell을 뗀 프레임에 내는 것은 계약 그대로다. 하지만 "누른 프레임에서 3a~3f가 소비한 누름의 뗌(ClickCell)은 무시한다"는 규칙이 계약에 없다. 이 빈칸 때문에 회귀가 생겼다. 3d와 P-01의 "그 누름"이 누름 프레임 기준임을 계약에 적어야 한다.
2. 계약에 없는 public 추가(오케스트레이터 판정 (2)에 따라 IC-21 시그니처는 바뀌지 않았음을 확인했다. 정리만 필요하다):
   - `InputRouter`: `RequestWindow(WindowId, object)`(R-4r), `OnStepFinished`, `AfterPlayback`, `OnScreenChange`, `CommandsIssued`, `LastIssued`, `LastSilentReject`
   - `EventPlayer`: `ClipTime`, `ClipLength`, `ClipsStarted`, `BlockingSeconds`
   - `BoardView`: `IsFacingLeft`, `IsFlipped`, `BumpsStarted`, `IdleFrame`/`IdleTime`/`IdlePhaseFactor`/`FrameChanges`, `Bump*` 상수
   - `UiRoot`: `Zoom`, `TintOf`, `FontPxOf`, `DrawsOutline`, `NeedsOwnStyle`, `OutlineColor`, `OutlineOffsets`
   - `ScreenFader.Transition(…, float holdSeconds = 0f)`와 `SetBlack`. `ScreenFlow`의 전환 시간 상수(`TitleStarterOut/In`, `ResultStarterOut/In`, `ToGame*`, `ToTitle*`, `Boot*`)
   - `HoldWalker` 도우미(`ActionOf`, `TryDirOf`, `IsDirectionKey`, `TryTakeFirst`, `TryRepeat`), `InputMapper`(`TryButtonAction`, `WindowOf`, `IsSilent…`), `InputReader.CodeOf`, `RawInput.OfAction/OfClick/OfButton`, `KeySet` 연산(`Union`, `Except`, `Without`, `Contains`)

## 결론

Core 범위, 결정성, 메타, 범위 검사는 모두 깨끗하고, 구현 대부분은 명세를 따른다. 그러나 R-1(실제 마우스에서 F-023 AC-09/F-027 2가 깨지는 058 회귀, high)과, 필수 acceptance(모든 WP1 AC 시험, R-22r, IC-21m 필수 시험)가 충족되지 않은 R-2~R-5, 보통 플레이에서 보이는 P-05 오류 R-6 때문에 **CHANGES_REQUESTED**로 판정한다.
