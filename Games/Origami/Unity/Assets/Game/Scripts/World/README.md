방 안 정보 물건 (월드 UI, `Origami.Runtime.World`, C-195, CONTENT §6.7, ORIGAMI-029).

기존 Core 읽기 API만 쓴다(`ScreenFlow.Snapshot`, `Pricing.SalePrice`, `BookPages`/`BookLayout`, `RuleConstants`) — Core 변경 없음.
내는 명령은 책상 책 클릭의 `ScreenFlow.ToggleBook` 하나. World는 Gameplay를 모른다(ARCHITECTURE §2).

- `WorldProps` — 다섯 보기의 부모. `Bind(flow, table)`, `Show(snapshot)`, `Refresh(pointer, camera, dt)`(겹침 피하기·책 클릭·가격표 튀어나옴)
- `CalendarView` — 동쪽 벽 달력: 위 빨간 띠(종이학), 칸 1~7, 지난 날 X, 오늘 동그라미, 7칸 별
- `PaperStackView` — 책상 오른쪽 종이 더미(남은 종이 장 + 숫자 꼬리표)
- `DeskBookView` — 책상 왼쪽 닫힌 책(빨간 천·종이 단면·놋쇠 모서리), `HitTest(Ray)`
- `PriceTagsView` — 판매대 칸마다 가격표(동전 + 값, 인기면 주홍 `#C0301C` + 2 px 밑줄(`WorldPalette.PopularRed`, ORIGAMI-034), 별 1~3)
- `BoardView` — 칠판의 분필 그림(오늘의 인기 실루엣 + "×1.5")
- `PropSlide`/`PropPlacement` — 겹침 피하기 순수 규칙(Home / Slid / Hidden)
- `WorldCanvas`·`WorldGlyphs`·`WorldPalette` — 카드 텍스처 그리기(5×7 숫자·×·., 별·동전·종이학), 색

## 연결 (ORIGAMI-029 범위 결정)

| 항목 | 결정 | 이유 |
|---|---|---|
| 소유 | `WorkshopView`가 자식 `WorldProps`를 만들고, 앱을 찾으면(`GetComponentInParent<OrigamiApp>`) `Bind(app.Flow, app.Table)` | 029 범위에 `OrigamiApp.cs`가 없음. `OrigamiApp.WorldProps`는 없고 `app.Workshop.WorldProps`(C-193·C-195에 반영, ORIGAMI-036) |
| 프레임 | `WorkshopView.Refresh(snapshot)` → `Show`, `WorkshopView.Tick(dt)`(= C-193 7단계, 테이블 다음) → `Refresh(table.LastPointer, rig.Camera, dt)` | 순서는 계약과 같음(테이블 → 소품) |
| 책 클릭 광선 | 카메라 위치 → `FoldTable.PaperToWorld(pointer.PaperPoint, TopLayer)` | 029 범위에 `PointerFrame.cs`·`InputReader.cs`가 없어 `ScreenPosition`을 못 더함(C-191에 "만들지 않음"으로 반영). `PaperPoint`는 같은 마우스 광선과 종이 평면의 교점이라 같은 광선이 된다 |
| 종이 잡기 우선 | `LeftDown` 프레임에 테이블이 끌기를 시작했으면(`IsDragging`) 책 누름 아님. `LeftUp`에 다시 책 위일 때만 `ToggleBook` | C-191·C-195 |

## 값 (설계 문서에 없는 것)

| 항목 | 값 | 메모 |
|---|---|---|
| 카드 재질 | 숫자·아이콘 카드는 Unlit(`Sprites/Default`) × 밝기 | 어두운 방에서도 읽힘. 1이면 빛나 보여서 낮춤 |
| 카드 밝기 | 달력 0.38(리뷰 029 W-4, 0.45에서), 가격표 0.5, 종이 더미 꼬리표 0.6, 분필 0.55 | `WorldPalette`. 빛 번짐 문턱(1.5) 아래 |
| 달력 위치 | (3.99, 1.50, 0.0) — §6.7 (3.95)에서 허용 ±0.05 안 | 벽(4.0)에서 1 cm 떨어져 걸림. 놋쇠 못 r 0.004 |
| 달력 텍스처 | 448 × 352(2배 슈퍼샘플, 밉맵), 띠 51 px, X 굵기 8 px, 칸 숫자 칸 크기 6 px(30 × 42, W-4), 동그라미 반지름 = 칸 짧은 변 × 0.37 | |
| 종이 더미 | 장마다 0.20 × 0.0036 × 0.20(4 mm 간격), 고정 요 0/1.6/−1.2/2.3/−0.7°, 재질 `PaperSheet` (0.90, 0.89, 0.86) | 주인공 종이보다 조금 어둡게 |
| 꼬리표·가격표 | 60° 기댄 카드, 꼬리표 80 × 56 px(숫자 칸 6 px), 가격표 112 × 72 px(숫자 칸 4 px, 동전 r 11, 별 r 10) | |
| 가격표 튀어나옴 | 새 가격표 크기 0.6 → 1.0, 0.2 초, smoothstep | "판매" 연출 |
| 책상 책 | 천 `BookClothRed` × (0.78, 0.62, 0.60), 종이 단면 `BookPages` × (0.88, 0.85, 0.78), 놋쇠 모서리 2개 0.022(맵 없는 Plain 놋쇠 (0.94, 0.87, 0.63)·금속 0.8·매끄러움 0.55, W-4) | |
| 칠판 그림 | 0.74 × 0.49 카드, 칠판 앞면에서 2 mm, 384 × 256 px. 책 그림의 선(어두운 픽셀) = 분필 불투명, 종이 면 = 분필 45 % | |

밀기 속도 3 m/s, 여유 0.01 m, 끝 1.875 / 3.1은 C-195 그대로.
