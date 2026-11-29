Unity 의존 게임플레이 코드 (v2, ORIGAMI-014, C-193). 규칙 자체는 Core에.

- `OrigamiApp` — 루트(`[Origami]`), `ScreenFlow` 단독 소유, 유일한 `Update` → `ProcessFrame(InputFrame, dt)`. 1인칭(ORIGAMI-027): 보이지 않는 몸의 위치·요·피치, `CursorLocked`, 가운데 점 상태(`CrosshairVisible`/`CrosshairOnTarget`)
- `InputReader`/`InputFrame` — 레거시 Input 읽기(유일한 입력 읽는 곳). `Move`는 시선 기준, `Look` = 마우스 축 × 2.0°(잠금일 때만), `Unfocused`
- `CursorPolicy` — 커서 잠금 순수 함수(걷기 ∧ 덮개 없음만 잠금) + `Apply`
- `CameraRig` — 눈 카메라(높이 1.55, FOV 60, 흔들림·지연 없음), 앉기·일어서기 0.6초 smoothstep(FOV 50), `CentreRay`, 카메라 지연 획득
- `WorkshopView`(방·가구 모델·소품·진열·쓰레기통·창문·조명, 대상 상자 `TryGetTargetBounds`·강조 상태 `SetHighlight`)
- `FoldHostAdapter`(`IFoldTableHost`), `BookHostAdapter`(`IBookHost`), `IAppView`(GUI 등록용 internal)

`CharacterView`·`CharacterClips`(Crafter 모델·Legacy 클립)와 문 가림(`UpdateCutaway`)은 ORIGAMI-027에서 삭제했다(1인칭, 몸 없음).

## 1인칭 (ORIGAMI-027, C-193)

| 항목 | 결정 |
|---|---|
| 프레임 순서 | (0) 포커스 없음 → 이동·시선 0 (1) 키 (2) 모드 동기화 → 그 뒤 같은 프레임에 `CursorLocked` 계산(리뷰 023 W-3) (3) 걷기 ∧ 덮개 없음 ∧ 전환 아님 ∧ 포커스: 시선(잠금일 때만) → 시선 기준 이동 → `RoomMotion.Step` (4) 테이블 (5) 카메라 (6) 강조·가운데 점 (7) 방 (9) 커서 적용(바뀐 때만)·GUI |
| 이동 | 요 ψ: 앞 = (sin ψ, cos ψ), 오른쪽 = (cos ψ, −sin ψ). 피치는 이동에 쓰지 않음. 길이 > 1은 Core가 정규화(대각선 같은 속도) |
| 전환 | 모드가 바뀐 프레임에 `CameraRig.SetSeated`가 전환을 시작하므로 그 프레임부터 `Blending` = 참(같은 프레임의 이동·시선도 무시). 새 날·새 런·디버그 상태는 `Snap`(전환 없음) |
| 가운데 점 | 후보(R-004, 시선과 무관)의 Core 상자(`table` = 테이블 ∪ 의자)와 `CentreRay`가 3.0m 안에서 만나면(또는 광선 시작이 상자 안) 금색. 물리 없음(`Bounds.IntersectRay`) |
| 강조 | 상태만(`Highlighted`). 따뜻한 빛 모양은 방 작업(028) |
| 남은 일 | 남쪽 벽 0.5m·천장 없음은 3인칭 시절 그대로 — 닫힌 방은 ORIGAMI-028 |

## 3D 에셋 배치·화면 결정 (ORIGAMI-019)

Core(`RoomLayout`)가 충돌·상호작용의 정본이다. 모델은 보이는 것만 바꾼다. 수치는 `Art/ASSETS.md`, 맞춤은 `Systems/ModelFit`.
모델을 못 불러오면(키 없음·렌더러 없음) 그 가구만 019 이전 코드 메시로 그린다(`WorkshopView.LoadModels` = false로 시험).

| 항목 | 결정 |
|---|---|
| 배율 규칙 (DECISIONS 2026-11-28) | 작업 높이가 중요한 가구는 `Box`(축별): 테이블 1.4×0.75×0.9(윗면 0.75 = FoldTable), 판매대 = `DisplayShelf` 2개(각 1.0×1.0×0.6, 중심 x 2.0/3.0, 윗면 1.0 = 진열 칸), 책장 1.6×2.0×0.4, 의자 0.5×0.92×0.5(등받이 포함, 쿠션 윗면 0.48, 180° 회전). 축 배율이 평균에서 ±40%를 넘으면 `ModelFit`이 균등(가장 작은 배율)으로 바꾸고 바닥 가운데를 맞춘다. 침대·휴지통·문은 균등 `Inside`(상자 안에 들어가는 최대 배율): 침대 1.0×0.66×1.97, 휴지통 0.36×0.73×0.40(키가 커서 공은 테두리 높이부터 쌓음), 문 폭 1.0 → 높이 2.08. 창문·소품도 균등(`Height`/`Scale`) |
| 바닥·벽 | 단색(바닥은 Kenney 나무색보다 어두운 갈색, 벽은 크림색). ambientCG 질감은 쓰지 않음(키는 테스트에서만 로드) |
| 창문 | 여닫이 모델 2개(높이 1.0, 아래 1.0 m, x −2.082/−1.518, 북쪽 벽 앞 0.03 m). 뒤에 무광(Unlit) 하늘 판을 두고 그 색과 모델 `glass` 슬롯의 `MaterialPropertyBlock` `_Color`(알파 0.55)를 낮→노을 색으로 함께 바꾼다. 유리가 불투명으로 가져와져도 색이 보이고, 반투명이면 하늘 판이 비친다 |
| 문 (2.08 m) vs 남쪽 벽 (0.5 m) | 문틀째 서 있는 문으로 둔다(남쪽 벽선 z = −3.0에 깊이 가운데). 1인칭에서는 가리지 않는다 |
| 소품 | 침대 옆 협탁+탁상 램프(따뜻한 점광원, 그림자 없음), 책장 옆 스탠드, 러그(0, 0.3), 북동 화분, 책장 위 작은 화분, 남동 구석 종이 상자, 서쪽 벽 옷걸이, 책장 칸마다 책 묶음(고정 패턴), 북·동·서 벽 나무 판넬(1.0 m 간격, 책장 뒤 제외). Core 충돌에 없으므로 구석·벽 쪽에만 둔다 |
| 조명 | ORIGAMI-025 밤 조명(`Systems/NightLights`) |
| 플레이테스트로 확인할 것 | 유리 투명도, 판넬 앞면 방향, 전체 색감, 1인칭 멀미 여부(F-002 AC-10) |
