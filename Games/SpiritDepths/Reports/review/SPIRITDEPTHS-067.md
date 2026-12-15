# Review: SPIRITDEPTHS-067: 연출 WP6 (픽셀 UI 개편: P-50..P-62, P-67, F-027/F-028 태그·키 재설정)

- Reviewer: code-reviewer (round 3, CI 수정 재리뷰; round 2 내용은 아래에 그대로 둠)
- Base: bc94d3b → HEAD c4ea9c3 (수정 커밋: cf6f362, c290fb5, 344033b, fe71f21, c4ea9c3)
- **Result: APPROVED_WITH_WARNINGS**. round 1의 필수 수정 F-1~F-16과 경고 W-3~W-5는 모두 해결되었다. 독립 검사자의 두 항목(X-1, X-2)은 코드에서 확인했지만 경고로 낮췄다. 실제 Unity 입력 경로에서는 X-1이 일어나지 않고, X-2는 남은 할당 비용이다. 근거는 아래에 적었다.

## 이력

- **round 1 (3e8a81f): CHANGES_REQUESTED.** F-1~F-16을 요구했다. high: 픽셀 숫자 FIFO 캐시가 화면에 있는 스프라이트를 지움, 기술 정보 항목 누락, P-60 AC-03·06 시험 누락, F-027 AC-27 시험 누락. medium: 정보 패널 키 이중 처리, 공허해진 MenuTests.W1, 실패할 수 없는 P62 시험, P-57 AC-04 괄호, P-50 AC-04, game/keybind 장면, HP 숫자 위치, 프레임마다 할당, 합성 시험의 출처, AC 일부만 단언, LogLayout 연결, P-54/55/53/50 세부. 경고는 W-1~W-6이었다.
- **round 2: APPROVED_WITH_WARNINGS.** 이후 Unity CI run 49441798302에서 PlayMode `P60_AC06_TheFaderCoversTheHudDuringTheFloorCard` 실패(BUG-SPIRITDEPTHS-067-1) → FIX_REQUIRED.
- **round 3 (맨 아래 절): APPROVED_WITH_WARNINGS.** 시험만 고친 수정(92ce940)을 확인했다.

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-067` | OK |
| `verify_core.sh SpiritDepths` | PASS 3557/3557 |
| `check_meta.py Games/SpiritDepths/Unity` | OK (새 `SkillInfoWindow.cs.meta` 포함) |
| `git diff 3e8a81f --stat` | 31개 파일. 모두 file_scope(Scripts/UI, Scripts/Systems, Tests/PlayMode/{Windows,Screens,Systems}) 안의 파일과 task 파일 |
| Unity | 여기서는 실행할 수 없다. 개발자 stub 하니스 708/0/4는 참고용이다. 판정은 unity-* CI가 한다 |

## round 1 필수 항목 확인

| 항목 | 상태 | 근거 |
|---|---|---|
| F-1 FIFO 퇴출 | 해결 | `PixelTextCache`는 LinkedList 노드를 쓰는 LRU다. 적중하면 노드를 최신 위치로 옮긴다. `UiRoot.Refresh`가 만든 항목의 스프라이트를 모두 `Touch`한다. 시험: `PixelHudTests.F1_ShownPixelNumbersSurviveAFullCache`(캐시를 가득 채운 뒤 250스텝과 유휴 4라운드), `PixelKitTests.F1_PixelTextCacheEvictsTheLeastRecentlyUsed` |
| F-2 기술 정보 항목 | 해결 | `HudTexts.MoveInfoLines`가 이름, 속성, 위력, 거리, 재사용 n턴, 효과, 재사용까지 n턴을 낸다. 패널 높이는 줄 수로 정한다. `F027_AC13_TheSkillInfoHasTheLearnWindowColumns`가 이를 단언하고, LearnChoiceWindow.MoveLine과 같은 열인지도 확인한다 |
| F-3 키 이중 처리 | 해결 | 비모달 `SkillInfoWindow`(WindowId.SkillInfo, order 360)를 추가했다. 키를 누르면 패널만 닫는다. `F3_TheKeyThatClosesTheSkillInfoDoesNothingElse`(Esc/Space/1/D)가 메뉴, 조준, 명령, 이동이 0임을 단언한다. 새 부작용은 X-1(경고)에 적었다 |
| F-4 P-60 AC-03·06 | 해결 | `P60_AC03_NoBoxBehindTheLog`, `P60_AC06_NewHudItemsFollowTheHudAlpha`, `P60_AC06_TheFaderCoversTheHudDuringTheFloorCard` |
| F-5 F-027 AC-27 | 해결 | `KeyBindWindowTests.F027_AC27_ARebindSurvivesARestartAndDefaultsRestoreTheTable` |
| F-6 MenuTests.W1 | 해결 | `SettingsWindow.RowGuidesReset/RowClose` 상수를 쓰고 FullscreenApplier는 목록 싱크로 바꿨다. `F6_HoldWalkScreenFxAndGridRowsSaveAndApply`를 추가했다 |
| F-7 P62 미리 듣기 | 해결 | `P62_TheSfxRowKeysPreviewOnceAtTheNewVolume`: ←/→를 ProcessFrame으로 누르고, 1회씩 울리는지와 새 볼륨의 이득비를 단언한다 |
| F-8 P-57 AC-04 괄호 | 해결 | `P57_AC04_TheMarkerGapPulsesBetweenOneAndTwo` |
| F-9 P-50 AC-04 | 해결 | `P50_AC04_TheStoryCardFitsTheVirtualScreen`, `…TheDefeatButtonsWorkInPlace`, `…TheVictoryButtonsWorkInPlace` |
| F-10 game/keybind 장면 | 해결 | `ScreenPoses.PrepareGame`: 카드 → 1.0 s → 안내 1개 순서이고 GameSeed는 3이다. `ScreenFlowTests.F10_TheGameSceneIsTheHudWithOneGuideAfterTheCard`, `KeyBindWindowTests.F10_TheKeybindSceneCapturesTheRestKey` |
| F-11 HP 숫자 위치 | 해결 | 숫자를 막대 위에 그린다. `F11_TheHpNumberSitsOnTheBar` |
| F-12 프레임마다 할당 | 부분 해결 → 경고(X-2) | 레이아웃 캐시, 구조체 키, 숫자 문자열 캐시, 상태 툴팁 캐시를 넣었고 `F12_IdleFramesMakeNoNewNumbersOrLayouts`가 이를 확인한다. 그래도 남는 할당이 있다(X-2) |
| F-13 합성 출처 | 해결 | 시험이 `style.normal.background.GetPixels32()`를 FlipRows한 뒤 Compose한다. `UiChrome.Piece(string)`/`DrawnPixels`를 추가했다(그림을 먼저 찾음). `F13_ChromeIsDrawnFromTheArtWhenPresent` |
| F-14 P-58 AC-01 / P-60 AC-07 | 해결 | `P58_AC01_TheRowsWithoutAVisibleWild`/`…WithAVisibleWild`, `P60_AC07_TheFloorSevenTooltip`, 그리고 P60_AC07에 같은 명령이 나가는지와 지문 검사를 넣었다 |
| F-15 LogLayout 연결 | 해결 | `P60_AC04_TheHudLogWrapsAt220UpAndFadesOlderRows` |
| F-16 a~d 세부 | 해결 | (a) `F16_TheLostHpPartFlashesForAMoment`, `F16_TheLevelNumberPopsAfterALevelUp`, `F16_EvolutionCrossFadesThePortrait` (b)(c) `F16_TooltipColoursForStatusNamesAndKeyNames`, 상태 툴팁의 효과 줄 (d) `InfoPanel.OnGrid`, `F16_TheClickLineIsOnTheUGrid` |
| W-3 / W-4 / W-5 | 해결 | `W3_ReplacingACoolingMoveIsNotReady`, `W4_AnUnseenCellUsesTheRememberedItem`, 지문 검사(P60_AC07, P51_AC02)와 줍기 태그가 빠져나가는지 단언 |
| W-1 / W-2 / W-6 | 계약 동기화 대상(그대로) | 아래 "계약 갱신 필요"에 적었다 |

## 검사자 항목 판정

### X-1 → 경고 W-7 (medium → low): HudLayer.Open(WindowId)가 기술 정보 창을 닫지 않음
- 위치: `Scripts/UI/Hud/HudLayer.cs:130-135`(`Open`에 `CloseInfo()`가 없음; `SubmitButton`과 `SubmitAction`은 `CloseInfo()`를 부름). `SkillInfoWindow.cs`(Order 360 > Bag/Party 300).
- 확인한 것: 코드 경로는 사실이다. `Router.RequestWindow` → `OpenWindowPath` → `Windows.Open`은 비모달 창을 닫지 않는다. 그래서 `Ui.Click(hud-btn-bag)`를 직접 부르면 모달 가방이 패널 아래에 열린다. 이때 `CoveredAbove(bag)`가 true라 가방 버튼이 모두 비활성이 되고, 첫 Esc는 패널만 닫는다. 검사자의 probe 출력(`clicked=True bagOpen=True infoSlot=1`, `enabled=0 disabled=16`, `after Esc: bagOpen=True infoSlot=0`)을 /tmp/claude-0/rr-SPIRITDEPTHS-067/out.txt에서 확인했다.
- 낮춘 이유: 실제 마우스 클릭에서는 일어나지 않는다. `GUI.Button`은 마우스를 뗄 때 `Press`만 기록하고, 다음 `ProcessFrame`의 1단계 `RunPendingPress`에서야 `Open`이 실행된다(UiRoot.cs:11-14, :350). 그런데 같은 프레임 N의 Update → `Ui.Refresh` → `HudLayer.LongPress`가 `f.LeftUp && over == null && InfoSlot != 0`(HudLayer.Dynamic.cs:330-334)이면 패널 바깥에서 뗀 것으로 보고 `CloseInfo()`를 부른다. 가방 버튼과 초상은 `over`(기다리기/기술 칸)에 들지 않는다. 따라서 패널은 가방이 열리기 한 프레임 전에 닫힌다. 키보드 창 키는 패널이 먼저 먹는다. 문제는 시험·모델 경로(`Ui.Click`)뿐이다. 이 경로는 UiRoot가 "실제 클릭과 같은 길"이라고 약속하므로 불변식이 깨진 것이다. 또 순서에 의존해 깨지기 쉽다.
- 수정 권고(다음 기회에): `HudLayer.Open(WindowId)` 처음에 `CloseInfo()`를 부른다. PlayMode 시험을 추가한다. 기술 정보를 연 뒤 `Ui.Click(hud-btn-bag)`(그리고 초상)을 누르면 InfoSlot == 0, `hud-move-info`가 없고, 가방 칸 버튼이 Enabled이고, Esc 한 번에 가방이 닫힌다.

### X-2 → 경고 W-8 (low): 남은 프레임당 할당
- 위치: `HudLayer.cs:102-105`와 `HudLayer.Dynamic.cs`(동적 UiItem을 매 프레임 새로 만듦), `HudTags.cs:186`(태그 버튼마다 람다), `SkillInfoWindow.cs:83`(`AlwaysRebuild => true`; `Visible`/`Lines`/`Make`가 매번 `HudTexts.MoveInfoLines`로 새 List와 문자열을 만들고, Make마다 `UiLayout.Hud(w,h)`(UiLayout.cs:98-104, 새 Dictionary와 ReadOnlyDictionary)를 부름), `TooltipLayer.cs:99`(`Shown = Plain(text)`를 매 프레임 실행; 색 표시가 있으면 Split+Join).
- 확인한 것: 코드 읽기로 모두 사실임을 확인했다. 검사자의 측정값은 유휴 7.2 KB/프레임, 패널을 열면 13.9 KB, 상태 툴팁 hover 중 14.6 KB다. round 1 HEAD의 18 KB보다 줄었지만 base의 2.2 KB보다 크다.
- 낮춘 이유: round 1 F-12가 요구한 원인(레이아웃, 캐시 키, 숫자 문자열)은 고쳤고 구조 시험도 있다. 남은 것 가운데 동적 HUD의 UiItem 생성은 이 작업의 프레임 모델(동적 부분을 매 프레임 다시 만듦)에서 나온 비용이다. 동작이 틀린 것은 아니다. 패널과 툴팁의 할당은 열려 있거나 hover하는 동안만 생긴다.
- 수정 권고: SkillInfoWindow에서 `AlwaysRebuild`를 지운다(WindowBase 키가 step, 크기, 버전을 이미 포함함). 줄은 OnOpen에서 캐시하고, `UiLayout.Hud` 대신 `HudLayer.Layout`처럼 크기별 캐시를 쓴다. TooltipLayer는 `_builtText`가 바뀔 때만 `Plain`을 계산한다. 동적 HUD UiItem과 태그 delegate는 재사용하거나 풀로 돌린다. 그게 어려우면 남은 비용을 DECISIONS에 허용 예외로 적고 후속 작업으로 추적한다(Orchestrator).

## 남은 경고 (차단하지 않음)

- **W-7** = X-1(위). **W-8** = X-2(위).
- **W-1, W-2, W-6**: round 1과 같다. 계약을 동기화해야 한다(아래).
- 참고: SkillInfoWindow(360)가 열려 있는 동안 `CoveredAbove`로 셀 InfoPanel(300)의 버튼도 비활성이 된다. 패널은 다음 입력에서 닫히므로 영향은 일시적이다. 따로 고칠 필요는 없다.

## 계약 갱신 필요 (Orchestrator → architect, IC-21h/IC-21n 동기화)

- `UiItem.Tooltip`, `UiItem.Tint`(새 공개 필드; AD-80 "066/067은 바꾸지 않음" 목록과 충돌한다). `UiRoot.TintOf`가 Tint를 곱하는 것은 계약의 "GUI alpha × Alpha"와 다르다.
- `UiRoot.Now`, `ShowPressed`, `ShowsPressed`, `PressedLookSeconds`, **`UiRoot.PixelText`(round 2: Refresh가 Touch함)**. `AppServices.PixelText`, `Frame`(internal set), `PixelCursor`.
- `WindowBase.HandleInput`(non-virtual), `protected abstract HandleWindowInput`, `protected virtual OutsideClickIsEsc`/`DimsBehind`, `public Rect? FrameRect`. 이후 모든 창(068 포함)은 HandleWindowInput을 override해야 한다.
- **round 2: `WindowId.SkillInfo`와 `SkillInfoWindow`(비모달, order 360, 키를 누르면 닫기만 함, 스텝이 지나거나 런이 바뀌면 스스로 닫힘)**. `HudLayer.InfoSlot`은 이제 창의 Slot이다. 이 창 때문에 개발자 미해결 항목 (3)(Esc가 메뉴도 염)은 없어졌다.
- `CursorSprites`(Choose, Grabbing, Sets, UsesOsCursor, HotspotOf, Release, Update). 068(P-65 드래그)이 `Grabbing`을 설정해야 한다.
- `TooltipLayer`(round 2: `TextName`/`KeyName` 줄 단위 run, `Plain`, `StripMarker`, `[#RRGGBB]` 줄 색 표시), `ModalChrome`, `ClickLine`, `PixelTextCache`(round 2: LRU, `Touch`, `Owns`, `Evicted`), `HudTags`, `LogLayout`(W-6 형태), `KeyBindWindow`, `WindowId.KeyBind`, `InfoPanel.OnGrid`.
- Chrome: `NineSlice.Draw`가 없다(GUIStyle.border로 그림). `NineSlice.Compose(Color32[] piece, int n, int border, int scale, int w, int h)`는 정사각형만 받고 인자 순서가 다르다. `UiChrome.Border/Size/Pixels(ChromePiece)`는 enum을 받는다. **round 2: `UiChrome.Piece(string chromeId, SpriteBank art)`(그림 우선 조회), `DrawnPixels`, `TryPiece`, `Id`, `Border(string)`, `FlipRows`를 추가했다. 070의 장식 그림 경로가 생겼으므로 계약에 이 형태를 적는다.**
- 길게 누르기 Rest의 날 입력 이름(W-2). GameApp의 맨 손 떼기 전달(W-1).
- SettingsWindow 줄 순서가 11줄로 바뀌었다(RowGrid 5 … RowClose 10). 이후 줄 번호를 쓰는 시험은 상수를 쓴다.
- `ScreenPoses.GameSeed = 3`, `AfterCardSeconds`, `ToastInSeconds`(game 장면, IC-21j).

## 다음 상태

AWAITING_UNITY (review=pass). verification에 qa가 없고 unity-compile/editmode/playmode/build가 있다. 남은 판정은 Unity CI가 한다.

---

## round 3: BUG-SPIRITDEPTHS-067-1 수정 재리뷰 (3fb8b55 → 07f7f3d)

- **Result: APPROVED_WITH_WARNINGS** (새 지적 없음. 경고 W-1, W-2, W-6, W-7, W-8과 계약 동기화 목록은 round 2 그대로 남는다).
- 대상 커밋: 92ce940 (`PixelHudTests.cs`만 +3줄), 07f7f3d (task 파일 상태만).

### 확인한 것

| 항목 | 결과 | 근거 |
|---|---|---|
| 원인 | 맞음 | CI batch mode의 Screen은 640×480이다. `UiRoot.ScreenSize`는 값을 넣지 않으면 `Screen.width/height`를 쓴다(UiRoot.cs:57-62). P60_AC06 두 시험은 크기를 넣지 않고 `new Rect(0, 0, W, H)`(1280×720)를 단언했다 |
| 수정 | 맞음 | 두 시험 모두 `Wp3Rig.Start` 직후, 첫 `rig.Frame()` 전에 `rig.S.Ui.ScreenSize = new Vector2Int(W, H)`를 넣었다. 같은 파일 232/258/282행과 같은 방식이다. `Scripts/`의 어떤 코드도 `ScreenSize`에 값을 넣지 않으므로(grep) 넣은 값이 시험 동안 유지된다 |
| 단언 약화 없음 | 맞음 | `Assert.AreEqual(new Rect(0, 0, W, H), items[fader].Rect, ...)`과 다른 단언은 그대로다. 크기 전제 단언 하나만 추가했다(`Assert.AreEqual(Vector2Int, Vector2Int, string)`) |
| 다른 크기 의존 시험 | 없음 | 독립 검사자가 067 PlayMode 시험에서 크기를 넣지 않고 1280/720 또는 W/H를 쓰는 곳을 훑었다. 두 곳은 문제없다(`P50_AC04_AC05_…`는 w, h를 UiLayout에 직접 넘김. `KeyBindWindowTests.Open()`은 1280×720을 넣음) |
| 실패를 고치는지 | 확인 | 검사자 stand-in 하니스(Screen 640×480): 수정 전 3fb8b55는 CI와 같은 메시지로 실패, 수정 후 PlayMode 774/0/4, ScreenSize 줄만 지우면 새 전제 단언이 먼저 실패. 하니스는 참고용이며 최종 판정은 unity-playmode CI가 한다 |

### 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-067` | OK |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `verify_core.sh SpiritDepths` | PASS 3593/3593 |
| `git diff 3fb8b55 HEAD --stat` | PixelHudTests.cs(file_scope 안 Tests/PlayMode/Screens/) +3, task 파일 |

### 참고 (차단하지 않음)

- 첫 시험(`P60_AC06_NewHudItemsFollowTheHudAlpha`)에는 크기 전제 단언이 없다. 이 시험은 Rect를 단언하지 않으므로 필요 없다.

### 다음 상태

AWAITING_UNITY (review=pass). unity-playmode가 fail로 기록되어 있으므로 Orchestrator는 이 커밋을 포함한 `unity (SpiritDepths)` run으로 unity-compile/editmode/playmode/build를 다시 판정한다.
