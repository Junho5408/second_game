# Review: SPIRITDEPTHS-067: 연출 WP6 (픽셀 UI 개편: P-50..P-62, P-67, F-027/F-028 태그·키 재설정)

- Reviewer: code-reviewer (round 1)
- Base: bc94d3b → HEAD 8f4f4ae (3068a52 코드, ac4d9f3 시험, 8f4f4ae task)
- **Result: CHANGES_REQUESTED**. 구조와 방향은 맞다. 하지만 높은 심각도 문제가 있다. 동작 버그 1개(F-1: 픽셀 숫자 캐시가 화면에 쓰는 스프라이트를 지움), 명세 누락 1개(F-2: 기술 정보 패널 항목), 이 작업에 배정된 AC의 시험 누락(F-4 P-60 AC-03·06, F-5 F-027 AC-27), 범위 안에서 고칠 수 있는 입력 이중 처리(F-3)가 있다. 그 밖에 시험이 실패할 수 없거나 무력해진 경우와 중간 심각도 명세·성능 항목은 아래와 같다.
- 사전 다중 렌즈 검토의 결과를 모두 다시 확인했다. 받아들인 것과 뺀 것은 §"뺀 항목"에 적었다.

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-067` | OK |
| `verify_core.sh SpiritDepths` | PASS 3557/3557 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff bc94d3b --stat` | 75개 파일. 모두 file_scope 안(Scripts/UI, Scripts/Systems, Tests/PlayMode/{Windows,Systems,Screens}) + task 파일 |
| 지운 공개 멤버의 호출자(`UiRoot.Scale/FontSizeFor/BaseFontSize/RefWidth`, `UiLayout.Scale/RefWidth/MinScale/BarButtonWidth/SafeAreaGap`, `override bool HandleInput`) | Assets 전체(Gameplay·Tests·Editor 포함) grep 결과 0건 |
| BossBarLayer | 바뀌지 않음(diff 없음). AD-86 HP 규칙은 그대로 |
| 시험 API(W-03) | 새 시험은 AreEqual/AreSame/AreNotSame/Is*/Greater*/Less*/CollectionAssert/StringAssert.Contains만 씀(AreNotSame은 이미 CI를 통과한 선례가 있음) |
| UnityEngine 이름 충돌 | `CursorMode`는 `SpiritDepths.Runtime.UI.CursorMode`(같은 namespace라 using보다 우선)이고, Unity 쪽은 `UnityEngine.CursorMode.Auto`로 완전한 이름을 쓴다. `Object.Destroy`는 `UnityEngine.Object.`로 씀. UnityEngine.Object에 `?.`/`??`를 쓴 곳 없음(`PixelCursor?.`은 일반 클래스) |
| Unity | 여기서는 실행할 수 없다. 개발자 stub 하니스 662/0/4는 참고용이며, 판정은 unity-* CI가 한다 |

## 필수 수정 (CHANGES_REQUESTED)

### F-1 (high) PixelTextCache가 FIFO로 지워서 HUD가 그리는 중인 스프라이트를 파괴함
- 위치: `Scripts/Systems/PixelTextCache.cs:41`(캐시 적중은 큐 위치를 갱신하지 않음), `:55-58`(만든 순서대로 퇴출). 사용처는 `UI/Hud/HudLayer.cs:272,277`(정적 항목 LV·HP)과 HudLayer.Dynamic의 시각·빛 숫자.
- 문제: "LV1"과 "24/24"처럼 처음에 만들어지고 계속 쓰이는 문자열은 캐시가 차면 항상 가장 오래된 항목이 된다. 시각 문자열은 스텝마다 새로 생기므로, 정적 HUD(키가 바뀔 때만 다시 만듦)가 들고 있는 스프라이트가 `Object.Destroy`된다. 클래스 주석의 "an Icon item is rebuilt long before that"는 틀렸다. 퇴출을 결정하는 것은 마지막 사용 시점이 아니라 만든 시점이다. 사전 검토의 probe(300번 Space, 89번째 스텝에 `hud-member-0-lv` 파괴, 4회)와 코드 읽기로 확인했다.
- 영향: 약 180스텝 뒤부터 주인공 Lv/HP 픽셀 숫자가 다음 스텝까지 사라진다(P-52 AC-01, P-54). 화면에서 바로 보이는 회귀다.
- 수정: 적중할 때 최신 위치로 옮기는 LRU로 바꾼다(LinkedList 노드를 딕셔너리에 함께 둠). 또는 마지막 `Ui.Refresh` 이후 받아 간 키는 퇴출하지 않는다. 시험 추가: 캐시를 MaxEntries까지 채우고 한 스텝 진행한 뒤 `hud-member-0-lv`·`hud-hp-0`의 Sprite가 살아 있는지(`it.Sprite != null`) 단언하고, 300번 Wait 뒤 화면에 파괴된 스프라이트가 0개인지 단언한다.

### F-2 (high) 기술 정보 패널에 F-027 6이 요구하는 항목이 없음
- 위치: `Scripts/UI/Hud/HudTexts.cs:138-145`(MoveInfo), `HudLayer.Dynamic.cs:~297`(고정 120×34 up 패널), 시험 `Tests/PlayMode/Windows/PixelWindowTests.cs:~404`(F027_AC13).
- 문제: F-027 6은 "이름·속성·위력·사거리·재사용·효과 — 기술 배우기 창(F-026)과 같은 항목"을 요구하고, P-53은 재사용과 효과를 이 패널로 옮긴다. 지금 패널은 이름·위력·거리만 보이고, 식는 중일 때만 "재사용까지 n턴"을 덧붙인다. 속성, 기본 재사용 턴, 효과 줄이 없다. AC-13 시험은 `Contains("위력")`만 단언한다.
- 영향: 명세가 정한 정보가 빠져 있고, 시험도 이를 잡지 못한다.
- 수정: `LearnChoiceWindow.MoveLine`의 열(속성, 위력, 거리, "재사용 n턴", 효과 문구)을 재사용해 줄마다 하나씩 넣고, 식는 중이면 "재사용까지 n턴" 줄을 덧붙인다. 패널 높이는 줄 수로 정하고 화면 안에 들어오게 한다. AC-13 시험은 효과가 있는 기술로 속성 이름, "재사용 {Cooldown}턴", 효과 문구 1개를 단언하도록 늘린다.

### F-3 (medium) 기술 정보 패널을 닫는 키가 그 키의 명령도 실행함(Esc → 메뉴까지 열림)
- 위치: `Scripts/UI/Hud/HudLayer.Dynamic.cs:268`. `GameApp.ProcessFrame`은 Router.Process(3단계)를 부른 뒤 Ui.Refresh(6단계)를 부른다.
- 문제: 패널은 창이 아니라 HUD 항목이다. 그래서 라우터가 먼저 키를 처리한다. Esc는 패널을 닫고 Esc 메뉴도 연다(probe: `info slot after esc 0 escMenuOpen=True`). Space는 패널을 닫고 Wait을 내고, 기술 키는 패널을 닫고 조준을 연다. 개발자의 미해결 항목 (4)이다. 셀 정보 패널(InfoPanel)은 Esc를 먹는다.
- 영향: 키 한 번에 의도하지 않은 두 동작이 일어난다. 원인이 Scripts/UI·Systems에 있으므로 067 범위 안에서 고칠 수 있다.
- 수정: 기술 정보를 비모달 WindowBase(새 WindowId, WindowsInstall에 등록, InfoPanel처럼 order 300)로 만든다. 이 창의 HandleWindowInput은 Esc를 받으면 창을 닫고 true를 반환하고, 다른 누름에서도 닫힌다(라우터의 3d/3e가 3f보다 먼저 막는다). 또는 InfoPanel에 기술 인자를 넘겨 재사용한다. 시험 추가: 정보를 연 뒤 Esc를 누르면 패널이 닫히고, EscMenu는 열리지 않고, 명령은 0개다.

### F-4 (high) P-60 AC-03·AC-06 시험 없음(IC-21m "067 = P-60 AC-01~07", AD-78 Ignore/"못 다룸" 금지)
- 위치: `Tests/PlayMode/Screens/PixelHudTests.cs`(P60_AC01·02만 있음, AC07은 PixelWindowTests). 코드는 `Scripts/UI/Kit/UiSkin.cs:245`(UiStyles.Log 배경 null)과 `HudLayer.cs:105`(_dyn에 HudAlpha 적용).
- 문제: (a) AC-03(로그 뒤에 상자 없음)은 CPU 형태로도 단언하지 않는다. 사전 검토의 mutant(Log 스타일에 Window 배경을 넣음)로 662개가 모두 통과했다. (b) AC-06은 062의 `StageTests.P23_AC01`이 정적 `hud-party`의 1.15 s와 1.90 s만 본다. 067이 새로 만든 동적 요소(태그, 바쁨, 상태 아이콘, 로그 줄, 픽셀 숫자, 도구 막대)의 Alpha, 4.20 s에 사라짐, 2→3층 카드 동안 페이더가 HUD 위에 있음은 단언하지 않는다. mutant `AddAllFaded(into, _dyn, 1f)`로 662개가 모두 통과했다. ARCHITECTURE §14.5와 IC-21h는 "새 HUD 요소의 HudAlpha"를 067의 일로 정한다.
- 영향: 배정된 AC가 검증되지 않았다.
- 수정: GP/Screens에 다음을 추가한다. `P60_AC03`: 1280×720, 로그 5줄. Log 스타일의 normal/hover/active/focused 배경이 null이고, hud-log 사각형과 겹치는 항목은 지우기 버튼이나 ClickThrough Label(그림자 포함)뿐이며 Panel/Icon은 없다. `P60_AC06`: Wp3Rig 패배 무대, 보이는 야생, 상태 1개, 바쁨 줄. 1.15 s에 `hud-tag-danger`·그 숫자·`hud-hp-0`·상태 아이콘·로그 줄·`hud-btn-wait`의 Alpha가 0.50±0.02이고, 1.90 s와 4.20 s에 모두 Find == null이다. 2→3층 카드 0.30~1.20 s에는 페이더 alpha가 1이고 페이더 층이 모든 HUD 항목 뒤에 그려진다(CPU 형태).

### F-5 (high) F-027 AC-27 시험 없음(IC-21h는 키 설정 화면에 AC-25·27을 배정)
- 위치: `Tests/PlayMode/Windows/KeyBindWindowTests.cs`(F027_AC25는 기본값으로를 누른 뒤 Approach 0번 칸만 확인).
- 문제: 재설정이 앱을 다시 시작해도 남는지(V = 쉬기, Z = 없음), "기본값으로"가 F-024 표 전체를 되돌리는지 확인하는 시험이 없다. 프로필을 Boot에서 다시 읽지 않거나 건드린 줄만 되돌리는 구현도 지금 시험을 모두 통과한다.
- 수정: `F027_AC27`을 추가한다. 창을 통해 쉬기 1 = V로 바꾸고, 같은 MemorySaveStore로 Shutdown한 뒤 다시 Boot하고 이어 하기를 한다. V → Rest, Z → 명령 없음을 단언한다. 기본값으로를 누른 뒤 `Keys.ToSettings()`가 `KeyMap.Default().ToSettings()`와 같은지, 바뀐 칸에 P-67 반짝임 항목이 있는지 단언한다.

### F-6 (medium) 기존 시험 MenuTests.W1이 줄 순서가 바뀌어 아무것도 검사하지 않게 됨(시험 약화)
- 위치: `Tests/PlayMode/Windows/MenuTests.cs:419-434`(범위 안 폴더). `SettingsWindow.cs:39-41`은 RowGrid=5, RowFullscreen=6, RowGuidesReset=8, RowClose=10.
- 문제: 시험은 여전히 5줄과 6줄을 가이드 다시 보기와 닫기로 여기고 내려간다. 실제로는 Grid와 Fullscreen에서 ←/→를 누른다. 그래서 단언이 공허하게 통과하고, 리뷰 017 W-1 규칙은 더 이상 검사되지 않는다. 또 진짜 `Screen.fullScreen`을 두 번 뒤집는다. 새 줄(걸음 유지, 화면 효과, 격자)이 AppSettings.Apply까지 가는지 확인하는 시험도 없다.
- 수정: `SettingsWindow.RowGuidesReset`/`RowClose` 상수로 이동하고, FullscreenApplier를 목록 싱크로 바꾼다. 새 줄 3개를 각각 토글해 프로필과 적용 결과(Board.ShowGrid 등)를 단언하는 시험을 추가한다.

### F-7 (medium) P62_TheSfxVolumeButtonsPreviewOnce는 실패할 수 없음(개발자 항목 8)
- 위치: `Tests/PlayMode/Windows/PixelWindowTests.cs:373-384`, `Scripts/UI/Menus/SettingsWindow.cs:~107,~217`.
- 문제: 예전 코드(버튼 자체의 Soft 누름 소리, 미리 듣기 없음)도 `UiRoot.Click`이 OnClick 뒤에 소리를 내므로 sfx_ui_soft를 정확히 1번 낸다. 실제로 동작이 바뀐 곳은 키보드 ←/→ 경로뿐인데, 그 경로는 시험하지 않는다.
- 수정: 효과음 줄을 고르고 ←/→를 ProcessFrame으로 눌러 sfx_ui_soft 1회를 단언한다. 소리를 요청할 때 SoundBoard의 sfx 볼륨이 이미 새 값인지 단언하고, 버튼 항목의 Sound가 비어 있는지도 단언한다.

### F-8 (medium) P-57 AC-04 괄호 절반의 시험 없음(task AC 4: "P-57 AC-01..05 … asserted here")
- 위치: `Tests/PlayMode/Screens/HudTagTests.cs`(AC01·02·03·05만 있음).
- 문제: 숨김/복귀 절반은 059의 `InputRuleRuntimeTests.F028_AC21_f`(:300)가 이미 단언한다. 남은 절반, 즉 대상 표시가 A 바깥 1~2 ap(`BoardView.TargetMarkerGap`, `MarkerGapMin/Max`)에 있고 0.4 s마다 g가 바뀌는 것은 어디에서도 단언하지 않는다. task 노트의 "059가 함"은 절반만 맞다.
- 수정: GP/Screens에 `P57_AC04`를 추가한다. `TargetMarkerGap`이 [1,2] 안에 있고, 0.4 s 간격의 두 프레임에서 값이 다르고, 중심이 A의 그림 위에 있음을 단언한다. 숨김/복귀는 059 시험을 참조한다고 주석에 적는다.

### F-9 (medium) P-50 AC-04 일부 미검증(이야기 카드, 결과·승리 버튼 클릭)
- 위치: `Tests/PlayMode/Screens/PixelHudTests.cs:155-171`(정적 `UiLayout.Result/Victory`만 확인).
- 문제: P-20 지역 이야기 카드(페이드 시작 + 2.00 s)와 1280×700에서 패배 결과 버튼 2개·승리 버튼 2개를 실제로 누르는 부분을 시험하지 않는다. 068은 P-63·P-64(타이틀·스타터)만 맡으므로 이 부분은 067의 몫이다(TransitionDirector는 Scripts/UI/Screens에 있음).
- 수정: 1280×700, 688, 687에서 카드를 2.00 s까지 진행해 Card* 항목이 모두 가상 화면 안에 있는지 단언한다. 패배는 4.20 s, 승리는 6.80 s까지 그린 뒤 버튼 2개를 각각 Ui.Click하고 효과를 단언한다(P-23 AC-03, P-25 AC-04 방식).

### F-10 (medium) `game` 장면을 바꾸지 않았고 `keybind` 장면 시험이 없음
- 위치: `Scripts/UI/Screens/ScreenPoses.cs:48-54`(PrepareGame이 그대로), `Scripts/UI/Windows/WindowPoses.cs:~68`.
- 문제: IC-21j(INTERFACE_CONTRACTS:4499)는 `game` 장면을 "카드 뒤 1.0초 + 알림 1개"로 바꾸는 일을 067에 배정하고 ScreenPoses.cs를 범위에 넣었다. 바뀌지 않았다(probe: 안내 토스트 없음). 새 `keybind` 장면에는 CODING_CONVENTION §4가 요구하는 PreparePose 시험이 없다.
- 수정: PrepareGame이 1층 도착 카드를 끝까지 진행하고, 끝난 뒤 1.0 s를 기다리고, 안내 하나를 띄우게 한다(필요하면 KeepsStage/HoldsClips 규칙을 따른다). `ShotTour.PreparePose`로 `game`(토스트가 있고 HUD가 보임)과 `keybind`(KeyBind가 열려 있고, Capturing = (Rest,0), 칸 글자 = CaptureText)를 시험한다.

### F-11 (medium) 카드의 HP 숫자가 막대 위가 아니라 오른쪽에 있어 카드 밖으로 넘침
- 위치: `Scripts/UI/Hud/HudLayer.cs:277`(`card.x + 92 * u`).
- 문제: P-54는 "HP 막대 64×4 up … 위에 hp/max"라고 정한다. 지금은 막대 오른쪽 x+92에 그린다. 카드는 112 up 폭에 테두리가 5 up이다. "24/24"(20 up)도 이미 오른쪽 장식을 덮고, "100/100"(28 up, hearthtail은 Lv 18에 HP 100, 최대 Lv 20)은 카드 밖으로 8 up 나간다.
- 수정: 숫자를 64 up 막대 안(x+26..90)에 오른쪽 정렬이나 가운데 정렬로 채움 위에 그린다. "999/999"도 카드 안쪽 사각형 안에 있다는 배치 단언을 추가한다.

### F-12 (medium) 프레임마다 할당하는 회귀(CODING_CONVENTION §3 "프레임마다 할당하지 않는다")
- 위치: `HudLayer.cs:102-105`(MakeDynamic를 매 프레임 실행), `HudLayer.Dynamic.cs:152`(`UiLayout.Hud(w,h)`는 매 프레임 Dictionary와 ReadOnlyDictionary를 만듦, `UiLayout.cs:98-104`), `PixelTextCache.cs:40`(적중해도 키 문자열과 `ToString("X8")`을 만듦), 동적 Num() 문자열.
- 문제: 사전 검토의 probe 기준 HudLayer.Build는 base에서 11 B/프레임, HEAD에서 15,747 B/프레임이고, ProcessFrame은 2,165에서 18,085 B/프레임이 되었다. 코드에서 원인을 확인했다.
- 수정: `UiLayout.Hud`와 HudUp을 (w,h)별로 캐시한다. PixelTextCache 키를 구조체(cell, 묶은 색, text)로 바꿔 적중할 때 할당이 없게 한다. 동적 숫자 문자열은 값이 바뀔 때만 만든다. 구조 시험을 추가한다: 유휴 300프레임 동안 `PixelText.Made`가 늘지 않고 동적 문자열을 다시 만들지 않는다.

### F-13 (medium) P-51 AC-03 합성 시험이 실제로 그리는 텍스처가 아니라 색 표를 합성함(리뷰 057 W-7)
- 위치: `Tests/PlayMode/Windows/PixelWindowTests.cs:~150`, `Tests/PlayMode/Systems/PixelKitTests.cs:~57`, `Scripts/UI/Kit/UiSkin.cs:~352`.
- 문제: 두 시험 모두 `UiChrome.Pixels(ChromePiece.Window)`를 합성하고, 스타일 배경은 이름이 "window@2"인지만 확인한다. mutant(UiSkin.Piece에서 Window 색에 회색 tint)로 모든 P51 시험이 통과했다.
- 수정: `style.normal.background.GetPixels32()`를 위쪽 행부터 오도록 뒤집은 뒤 `NineSlice.Compose(..., style.border.left, 1, w, h)`로 합성하고, 채움 #1F1B2A와 씨앗 #FFF4C8을 단언한다. 아래 "계약 갱신 필요"에 적은 `UiChrome.Piece(string)` 그림 조회는 이번에 넣거나, 070 전에 architect가 계약을 맞추게 한다.

### F-14 (medium) P-58 AC-01과 P-60 AC-07 시험이 AC의 일부만 단언함
- 위치: `PixelWindowTests.cs:229`(P58_AC01), `:341`(P60_AC07).
- 문제: (a) F-028 AC-20의 줄 가운데 4개만 시험한다. 내 칸의 계단·아이템, 먼 계단(가서 내려가기), 이웃 동료(자리 바꾸기), 이웃 아이템(야생이 보일 때와 안 보일 때), 먼 아이템은 시험하지 않는다. `ClickLine.ActionOf`에는 이 경우마다 따로 갈래가 있다. (b) P60_AC07은 HitTest == false만 확인하고, "같은 명령이 나간다"(F-021 AC-07)와 7층 "가마 광맥 7층" 툴팁은 확인하지 않는다.
- 수정: (a) 남은 줄마다 시나리오를 하나씩 만들어 ClickLine 글자를 단언한다. (b) 토스트가 떠 있는 동안 열 아래 칸을 ClickCell하고, `Router.LastIssued`가 토스트가 없을 때와 같은지 단언한다. 7층 툴팁 사례를 추가하고, 마지막에 지문 검사를 한다(W-5 참고).

### F-15 (medium) P-60 AC-04의 실제 HUD 연결은 시험하지 않음
- 위치: `HudLayer.cs:227,233`. 순수 `LogLayout`만 `PixelKitTests`가 1 px/글자, 폭 10으로 시험한다.
- 문제: mutant 두 개(줄바꿈 폭 ×10, 오래된 줄도 `a = 1f`)가 662개 시험을 모두 통과한다.
- 수정: PlayMode `P60_AC04`를 1280×720에서 추가한다. 짧은 항목 6개, 220 up보다 긴 항목 1개, 두 줄짜리 항목 1개를 넣고 `hud-log-line-i`의 개수 5, 공백에서 나뉘는지, 가장 새 항목 두 줄의 Alpha 1.0, 나머지 0.85를 단언한다.

### F-16 (medium) AC가 없는 WP6 명세 세부를 구현하지 않았고 미룬다는 기록도 없음
- 위치: `HudLayer.Dynamic.cs:343-440`, `HudTexts.cs:163`(StatusTip), `UI/Kit/TooltipLayer.cs:127`, `UI/Info/InfoPanel.cs:198-201`.
- 문제: (a) P-54: HP가 줄어든 부분 0.15 s #F4F1E8, "Lv" 2× → 1× 튀기, 진화할 때 0.30 s 초상 교차가 없다. (b) P-55: 상태 이름 색(좋음 #8FE3FF, 나쁨 #FFA04A; StatusDef.IsBad가 있음)과 효과 한 줄이 없다. (c) P-53: 괄호 안 키를 #FFE9A8로 그리지 않는다(툴팁이 한 가지 색의 Panel 하나). (d) P-50: InfoPanel 클릭 줄의 prefix 폭과 action x가 화면 픽셀 `pw`라서 U 격자에 맞지 않는다. task는 "Implement WP6 HUD/windows per PRESENTATION_SPECS"이고, task 노트의 미룸 목록에 이 항목들은 없다.
- 수정: 구현한다. (d)는 `pw = ceil(pw/u)*u`. 또는 항목별로 미루는 대상 작업(068/070)을 task 노트에 적어 Orchestrator가 추적할 수 있게 한다. 둘 중 하나는 반드시 한다.

## 경고 (이번에 고치면 좋음, 차단하지 않음)

- **W-1 (개발자 항목 3) GameApp이 맨 손 떼기를 모달 창에 전달하는 우회**: `GameApp.cs` 3단계 뒤. `frame.LeftUp && !frame.AnyInput && !UiBlocked && AnyModalOpen`일 때만 전달한다. 라우터가 `!AnyInput` 프레임을 창에 넘기지 않으므로(`InputRouter.cs:542`) 이중 처리는 없다. `ModalChrome`은 누름과 뗌이 모두 바깥일 때만 Esc로 바꾸고 Open에서 Reset하므로, 창을 연 클릭의 뗌이나 안→밖 드래그는 Esc가 되지 않는다. 막힌 입력 동안에는 전달하지 않는다. 동작은 맞다. 다만 창에 입력을 넘기는 일은 라우터의 책임(IC-21d)이므로, Gameplay 후속 작업으로 `InputRouter.HandleWindows`가 LeftUp도 창에 넘기게 옮기고 이 우회를 지우기를 권한다. 계약 갱신 목록에도 넣는다.
- **W-2 (개발자 항목 2) `hud-btn-wait-hold`**: `HudLayer.cs:55`는 `HoldRestButton = UiNames.HudBtnRest`. 결과는 같다(SubmitRaw → Rest, 버퍼 규칙). 하지만 IC-21h:4460과 다르다. architect가 IC-21h를 `Button("hud-btn-rest")`로 고치는 것이 가장 단순하다. 아니면 InputMapper(Gameplay)에 매핑하는 후속 작업을 만든다. DECISIONS에 기록한다.
- **W-3 준비 신호가 칸의 기술이 바뀔 때도 울림**: `HudLayer.Dynamic.cs:~322`. `_cooldown`을 칸 번호로만 기억하므로, 식는 중인 기술이 배우기나 잊기로 바뀌면 sfx_ui_ready와 흰 번쩍임이 난다. 기술 id도 함께 기억해 같은 id가 >0에서 0이 될 때만 울리게 한다.
- **W-4 ClickLine이 보이지 않는 칸의 실제 더미를 읽음**: `ClickLine.cs:58-62`. 기억한 칸은 `RememberedTopItem`을 써야 보드·InfoPanel과 같은 지식이 되고 숨은 상태가 새지 않는다.
- **W-5 지문 검사가 빠진 스텝 시험**: `PixelWindowTests.cs:361`(P60_AC07, Space)과 `:117`(P51_AC02, GiveExp)은 CODING_CONVENTION §4의 규칙 불변 지문 검사로 끝나지 않는다. 줍기 태그 시험은 요약에 "태그가 빠져나감"이라고 적었지만 단언하지 않는다.
- **W-6 LogLayout 형태**: `Wrap(string, Func, int)`, `Visible(entries, n, Func, int)`, `List<…>`, `LogRow`는 IC-21h의 순서, `IReadOnlyList`, `LogLine`과 다르다. 의미는 같다. 계약을 동기화한다.

## 개발자가 올린 항목에 대한 판정

1. 시험하지 않은 AC: P-60 AC-03·AC-06, P-50 AC-04 이야기 카드, F-027 AC-27은 **067이 해야 한다**(F-4, F-9, F-5). P-57 AC-04는 숨김/복귀 절반만 059가 덮으므로 괄호 절반은 067이 한다(F-8). P-60 AC-05는 058의 `CameraRigTests.P60_AC05`(:106)가 이미 덮으므로 **이 작업에서 할 일이 없다**. P-51 AC-03은 CPU 합성 형태면 충분하지만, 실제로 그리는 텍스처를 합성해야 한다(F-13).
2. wait-hold: 받아들이고 계약을 갱신한다(W-2).
3. GameApp 우회: 동작은 맞다(W-1). Gameplay 후속 작업을 권한다.
4. 정보 패널이 Esc를 먹지 않는 문제: 버그이고 범위 안에서 고칠 수 있다. 필수 수정 F-3.
5. 지운 공개 멤버: 남은 호출자 0건(Gameplay·Tests·Editor 포함). HandleInput이 non-virtual이 되고 HandleWindowInput이 abstract가 된 것은 068 등 이후 창에 대한 제약이므로 계약 갱신에 넣는다.
6. 바뀐 기존 시험: HudReadability·HudTests·InfoTests·UiLayout·UiSkin·UiRoot·Bag·LightOut의 diff를 읽었다. 모두 명세 변경에 맞춘 재작성이고, 각 시험이 같은 성질을 새 표현(픽셀 숫자, Swatch 스프라이트, U 격자)으로 단언한다. 약해진 것은 없다. 다만 diff에 없는 **MenuTests.W1이 행 번호가 바뀌어 공허해졌다**(F-6).
7. BossBarLayer: diff 없음. AD-86 HP 규칙은 그대로이고 068 몫으로 남는다.
8. P62 미리 듣기 시험: 실패할 수 없다는 판단에 동의한다. F-7.

## 뺀 항목(사전 검토 중 동의하지 않은 부분)

- contract-01의 P-60 AC-05 부분: 058의 `CameraRigTests.P60_AC05_TheBossBarDoesNotMoveTheTarget`이 이미 덮는다.
- contract-02의 숨김/복귀 부분: 059의 `F028_AC21_f`가 덮는다. 괄호 절반만 F-8로 남겼다.
- 중복 항목(contract-03/correctness-skill-info, contract-07/correctness-esc, contract-09/correctness-wait-hold, contract-13/correctness-p54…, tests-unity-05/correctness-pixeltext, contract-11d/correctness-p62/tests-unity-10, contract-05/tests-unity-07, contract-12/tests-unity-08)은 하나로 합쳤다.
- contract-14(InfoPanel 격자)는 F-16(d)로 합쳤다. contract-08은 W-6으로 낮췄다(호출자 3곳, 의미 같음).

## 계약 갱신 필요 (Orchestrator → architect, IC-21h/IC-21n 동기화)

- `UiItem.Tooltip`, `UiItem.Tint`(새 공개 필드; AD-80 "066/067은 바꾸지 않음" 목록과 충돌한다). `UiRoot.TintOf`가 Tint를 곱하는 것은 계약의 "GUI alpha × Alpha"와 다르다.
- `UiRoot.Now`, `ShowPressed`, `ShowsPressed`, `PressedLookSeconds`. `AppServices.PixelText`, `Frame`(internal set), `PixelCursor`.
- `WindowBase.HandleInput`(non-virtual), `protected abstract HandleWindowInput`, `protected virtual OutsideClickIsEsc`/`DimsBehind`, `public Rect? FrameRect`. 이후 모든 창(068 포함)은 HandleWindowInput을 override해야 한다.
- `CursorSprites`(Choose, Grabbing, Sets, UsesOsCursor, HotspotOf, Release, Update). 068(P-65 드래그)이 `Grabbing`을 설정해야 한다.
- `TooltipLayer`, `ModalChrome`, `ClickLine`, `PixelTextCache`, `HudTags`, `LogLayout`(W-6 형태), `KeyBindWindow`, `WindowId.KeyBind`.
- Chrome: `NineSlice.Draw`가 없다(GUIStyle.border로 그림). `NineSlice.Compose(Color32[] piece, int n, int border, int scale, int w, int h)`는 정사각형만 받고 인자 순서가 다르다. `UiChrome.Border/Size/Pixels(ChromePiece)`는 enum을 받는다. **`UiChrome.Piece(string)`(그림 우선 조회)가 없어서 070의 장식 그림이 그려질 길이 없다.** 070을 시작하기 전에 결정해야 한다(F-13).
- 길게 누르기 Rest의 날 입력 이름(W-2). GameApp의 맨 손 떼기 전달(W-1).
- SettingsWindow 줄 순서가 11줄로 바뀌었다(RowGrid 5 … RowClose 10). 이후 줄 번호를 쓰는 시험은 상수를 쓴다.

## 다음 상태

FIX_REQUIRED (review=fail). F-1~F-16을 고친 뒤 재리뷰한다. 그 뒤 unity-compile/editmode/playmode/build CI.
