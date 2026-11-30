IMGUI(OnGUI) 기반 UI 코드 (A-2, C-194, ORIGAMI-014).

- `OrigamiGui` — 유일한 `OnGUI`: HUD(동전 + 돈)·가운데 점·안내·토스트·앉음 버튼·책(`BookPanel.Draw`)·덮개(판매대·잠자기 확인·정산·결과·일시정지·새로 시작 확인)
- `WorkshopSkin` — 코드로 만든 `GUISkin`(ORIGAMI-029): 호두색 패널 `#2E170A` 92 %, 놋쇠 1px 테두리 `#EFDDA1`, 글 `#E9E7E1`, 제목 금색 `#F9CA20`, 책 쪽 종이색 `#E9E2D0`, 한글 `KoreanFont`
- `GuiLayout` — 화면 크기 규칙·위치·줄바꿈(ORIGAMI-034, 순수 함수, PlayMode `World/GuiLayoutTests`)
- `WorkshopTexts` — F-003/F-013 고정 대화상자·버튼 문구(명세 그대로) + 걷기 안내 둘째 줄 "마우스: 둘러보기"(리뷰 027 W-1)
- `KoreanFont` — v1 그대로(수정 금지)

## v3 덮개 (C-394, ORIGAMI-051 = T10 최소 — T11이 모양을 완성)

- 이야기(`Overlay.Story`): 종이 카드(`WorkshopSkin.Paper` 상자 + 잉크 글자) = `StoryCatalog.Find(CurrentBeatId).Text`(S10이면 제목
  `LastPageTitle`) + 닫기 안내 `WorkshopTexts.StoryCloseHint` "E / Esc: 닫기" + "닫기" 버튼(`AcknowledgeStory`). E·Esc는 Core 키 표(C-371).
  시험 훅 `StoryCardShown`, `StoryText`.
- 편지(`Overlay.Letters`, 문 E): 제목 "편지", `LetterIds`마다 버튼(S1 "첫 편지", 영수증 "영수증 n") → `SelectLetter`, 고른 글 표시, "닫기".
- 결과: 버튼 = `GameTexts.ResultButtons`(첫 버튼 = Enter, A3-17: `CanRestore`면 `RestoreChapter`, 아니면 `ConfirmNewRun`; "처음부터" = `ConfirmNewRun`).
- 안내 = `GameTexts.InteractPrompt(후보, Day)`(문 "E: 편지 보기", 13일 테이블 "E: 마지막 밤", 13일 침대 없음).

## v3 덮개 완성 (C-394, ORIGAMI-052 = T11)

- 이야기 카드 제목·표시: S1 "편지" + 붉은 밀랍 점(`#661710`), 영수증 S3·S5·S7·S8 "영수증 · Q원" + 동전, S9·S11 "밤손님", S10
  `LastPageTitle`(`OrigamiGui.StoryTitle`, `StoryCardMark`). 문 편지 목록에서 고른 편지도 같은 카드 모양.
- 정산: 할당량 줄("빚 Q원 냄 → …" / "빚 Q원 — 모자람 …", F-011 AC-09)을 금색 굵게(`EmphasizedLines`, 줄바꿈 뒤에도
  `WrappedText.LineSources`로 원래 줄을 안다).
- 결과: 엔딩 이름 = 패널 제목, 나머지 `ResultLines`는 본문(F-012 AC-09).
- 판매대: 할당량을 낸 아침이면 `CounterLines` 뒤에 "영수증 · Q원" + 영수증 문장(CONTENT §6.8). 13일 ∧ 기름 없음이면 버튼
  "기름 사기 (100)" → `ScreenFlow.BuyLampOil`(거부 문구는 Core 토스트, F-016 AC-08).
- 안내: 13일 걷기 `BossEveHintVisible`이면 `GameTexts.BossEveHint` "테이블에서 E: 마지막 밤".

## HUD (ORIGAMI-029, F-013 AC-03)

- 걷기·앉음 ∧ 덮개 없음: 왼쪽 아래 동전 아이콘(코드 텍스처 64 px, 화면 34 px) + 돈 숫자(금색, 30 px, 그림자 (2, 2) 검정 75 %). `HudMoneyText`.
  책이 왼쪽에 펴져 있으면 책 오른쪽(x = 화면 폭 45 % + 16)으로 옮긴다.
- "일차"·"남은 종이"·"인기" 줄은 화면에 없다 — 달력·종이 더미·칠판·가격표(`Scripts/World/`).
- 앉음 + 종이: "접은 횟수 N · 자국 N"(Core `GameTexts.Hud`의 그 줄)을 오른쪽 위 상자에. 버튼은 그 아래.

## 화면 크기 맞춤 (ORIGAMI-034, 리뷰 029 W-7)

- GUI 단위 = 화면 높이의 1/720(`GuiLayout.Scale` = 높이 / 720). 화면이 4:3보다 좁으면(GUI 폭 < 960) 폭 / 960. `GUI.matrix`로 적용.
  GUI 공간 = 화면 전체(높이 720 이상, 폭 960 이상: 1024×720 → 1024×720, 1920×1080 → 1280×720, 16:10 → 1152×720).
  옛 규칙 min(폭/1280, 높이/720) + 고정 1280×720 상자는 1024×720에서 아래 붙은 것들이 화면 높이 76 %에 떠 있었다.
- 붙는 곳: 동전 + 돈 = 왼쪽 아래(여백 16, 책이 왼쪽에 있으면 책 오른쪽), 걷기 안내 = 아래 가운데(폭 640 이상, 내용에 맞춰 넓어지되
  양쪽 돈 자리 166을 비움), 앉음 정보 = 오른쪽 위(폭 200~260, 내용에 맞춤), 버튼 = 그 아래 오른쪽, 앉은 안내 = 책과 오른쪽 열 사이
  (최소 220), 책 = 왼쪽 45 % 전체 높이 / 책장은 여백 안 전체, 토스트 = 아래 가운데(바닥에서 116 또는 걷기 안내 위), 덮개 = 가운데(폭 ≤ 640).
- 글: 어떤 상자도 글을 자르지 않는다. `GuiLayout.Wrap`이 상자 안 폭에 맞춰 띄어쓰기에서(너무 긴 낱말은 글자 사이에서) 줄을 바꾸고,
  줄 수가 같은 가장 좁은 폭으로 고르게 나눈다(마지막에 "E" 하나만 남지 않게). 폭 재기 = max(`GUIStyle.CalcSize`, 어림값: 한글·기호 1 em,
  빈칸 0.3 em, 그 밖 ASCII 0.62 em). 상자 높이는 줄 수를 따른다. 고르게 나눌 때도 상자 폭에 들어가는 낱말은 쪼개지 않는다
  (그 낱말 혼자 상자보다 넓을 때만 글자 사이에서, 리뷰 034 W-1). 상자마다 `WrappedText`가 잰 값·줄을 기억해 글·스타일·폭이
  바뀔 때만 다시 계산한다(OnGUI 이벤트마다 재지 않음, W-2). 오른쪽 버튼은 줄바꿈된 정보 상자 줄 수 아래에 놓인다(W-3). 책 쪽 제목·버튼도 줄바꿈 높이만큼 커진다(`BookPanel`).

## 연출 값 (설계 문서에 없는 것)

| 연출 | 값 |
|---|---|
| 돈 바뀜 | HUD가 보일 때 이전에 보여 준 돈과 다르면 0.35 초 동안 크기 1 + 0.25·sin(πk). 늘었으면 동전이 한 바퀴(가로 |cos 2πk|, 최소 0.08) |
| 판매 | 정산 덮개 동안에는 HUD가 없으므로, 아침에 HUD가 돌아온 프레임에 위의 돈 바뀜(늘어남)으로 보인다. 진열 가격표는 0.2 초 튀어나옴(`Scripts/World/README.md`) |
| 잠자기 | 정산 덮개 뒤 배경이 0.55 → 1.0(검정)으로 0.6 초(smoothstep) |
| 아침 | 정산을 닫은 프레임부터 1.0 초 동안 검정 1 → 0(smoothstep), 모든 글자 아래에 |
| 샷 보호 | 두 페이드는 프레임 갱신이 정산 덮개를 실제로 본 뒤에만 시작한다. `DebugApplyState`(CI 샷)는 한 호출 안에서 자고 정산을 닫으므로 샷이 어두워지지 않는다 |

## 커서 (리뷰 027 W-3)

매 프레임 갱신 끝에 `Cursor.lockState`가 앱의 `CursorLocked`와 다르면(유니티가 몰래 잠금을 풀었을 때) `CursorPolicy.Apply`로 다시 적용한다
(`OrigamiApp.ApplyCursor`는 값이 바뀔 때만 적용하므로). `OrigamiApp.cs`는 029 범위 밖이라 GUI 쪽에 둔다.
