IMGUI 코드 구성 UI (P14·P15, ARCHITECTURE §9, IC-18, AD-11 개정 — UI Toolkit·UXML/USS는 쓰지 않는다). 네임스페이스 `SpiritDepths.Runtime.UI`.

- 그리기는 `Systems/UiRoot`의 유일한 `OnGUI`가 한다. 이 폴더의 층(`IUiLayer`)은 `OnGUI` 밖(`Build`)에서 항목 모델(`UiItem`)만 만든다.
  글꼴은 OS 한글 글꼴(`Systems/KoreanFont`), 입력은 `Systems/InputReader`(레거시 Input Manager).
- `Kit/` — `UiNames`(IC-18 항목 이름 — PlayMode 시험이 이 이름으로 찾음), `UiLayout`(화면 크기 → 이름별 사각형, 순수 함수),
  `UiItems`(항목 팩토리), `UiStyles`·`UiSkin`·`UiPalette`(코드로 만든 IMGUI 스킨, AD-32), `IconResolver`(그림 또는 대체 그림).
- `Screens/` — `ScreenFlow`(제목 → 시작 몬스터 → 게임 → 결과), `TitleScreen`·`StarterScreen`·`GameScreen`·`ResultScreen`,
  `ScreenTexts`, `ScreenPoses`(ShotTour 장면), `ScreensInstall`(설치 partial, 표시 `screens`).
- `Hud/` — `HudLayer`(게임 화면 HUD), `HudTexts`, `LogWindow`(전체 기록 창).
