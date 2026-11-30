방 안 정보 물건 (월드 UI, `Origami.Runtime.World`, C-195 → v3 C-395, CONTENT §6.7, ORIGAMI-029 / ORIGAMI-051).

`ScreenFlow.Snapshot`(일차·낸 할당량 수·남은 종이·진열 `DisplayedPiece.Price/Popular/CopyIndex`·인기 책·보유 책·현재 책)과
카탈로그·달력 표(`BookCatalog`, `RunCalendar`)만 읽는다 — 가격 공식을 다시 구현하지 않는다(A3-7). §15.6 shim은 ORIGAMI-052에서 Core에서 지워졌다.
내는 명령은 책상 책 클릭의 `ScreenFlow.ToggleBook` 하나. World는 Gameplay를 모른다(ARCHITECTURE §2).

- `WorldProps` — 여섯 보기(+ T11 `StoryProps`)의 부모. `Bind(flow, table)`, `Show(snapshot)`, `Refresh(pointer, camera, dt)`(겹침 피하기·책 클릭·가격표 튀어나옴)
- `CalendarView` — 동쪽 벽 달력: 위 빨간 띠(종이학), **13칸**(윗줄 1~7, 아랫줄 8~13), 지난 날 X, 오늘 굵은 빨간 테두리,
  할당량 밤 3·6·9·12 날짜에 빨간 동그라미 + 칸 아래 동전·금액(30·100·260·610), 낸 할당량 금액 위 X, 13칸 = 달 아이콘(숫자 없음)
- `PaperStackView` — 책상 오른쪽 종이 더미(남은 종이 0~6장 + 숫자 꼬리표, 보스 종이 0~11장까지 그릴 수 있음 — `MaxSheets`)
- `DeskBookView` — 책상 왼쪽 닫힌 책: 표지 천 = **현재 책의 색**(`BookDefinition.ColorHex`), 종이 단면·놋쇠 모서리, `HitTest(Ray)`
- `PriceTagsView` — 판매대 **6칸**마다 가격표(동전 + `DisplayedPiece.Price`, 인기 책이면 주홍 `#C0301C` + 2 px 밑줄,
  같은 밤 같은 작품 2번째 이상(k ≥ 2)이면 숫자·밑줄 불투명도 0.5, 별 1~3은 그대로)
- `BoardView` — 칠판의 분필 그림(오늘의 인기 **책** 아이콘 = 책등 그림 + 책 번호 1~6, 오른쪽 "×1.5"; 13일은 빈 칠판)
- `ShelfView` — 책장 눈높이 선반의 책등 6개(B1 → B6 왼쪽부터, 번호 1~6 꼬리표), 보유 = 책 색, 미보유 = 어둡게
- `StoryPropsView` (T11, ORIGAMI-052, CONTENT §6.10) — 이야기 소품: 문 밑 편지(−3.0, 0.005, −2.75)(기록에 S1 → 늘, 종이 + 붉은 밀랍 점),
  판매대 영수증(1.75, 1.005, −2.1)(할당량을 낸 다음 날 = `ReceiptQuota(s)`: 어제가 할당량 밤 ∧ `QuotasPaidCount` ≥ 그 번호, 동전 + 낸 금액,
  다음 정산까지), 비늘 한 장(2.5, 1.005, −2.5)(기록에 S6 → 8일 아침부터 끝까지), 등불 기름(3.35, 1.0, −2.35)(13일, 기름병 + "100" 카드 —
  산 뒤에는 카드만 사라짐). `ReceiptBeatId(s)`(S3·S5·S7·S8)는 판매대 화면(`OrigamiGui`)이 영수증 문장을 보일 때도 쓴다
- `PropSlide`/`PropPlacement` — 겹침 피하기 순수 규칙(Home / Slid / Hidden)
- `WorldCanvas`·`WorldGlyphs`·`WorldPalette` — 카드 텍스처 그리기(5×7 숫자·×·., 별·동전·종이학·달·책등), 색
- 책 색은 `Book/BookColors`(Runtime 공용): 보유 = 색 그대로, 미보유 = × 0.35(`LockedFactor`)

## 연결 (ORIGAMI-029 범위 결정)

| 항목 | 결정 | 이유 |
|---|---|---|
| 소유 | `WorkshopView`가 자식 `WorldProps`를 만들고, 앱을 찾으면(`GetComponentInParent<OrigamiApp>`) `Bind(app.Flow, app.Table)` | 029 범위에 `OrigamiApp.cs`가 없음. `OrigamiApp.WorldProps`는 없고 `app.Workshop.WorldProps`(C-193·C-195에 반영, ORIGAMI-036) |
| 프레임 | `WorkshopView.Refresh(snapshot)` → `Show`, `WorkshopView.Tick(dt)`(= C-193 7단계, 테이블 다음) → `Refresh(table.LastPointer, rig.Camera, dt)` | 순서는 계약과 같음(테이블 → 소품) |
| 책 클릭 광선 | 카메라 위치 → `FoldTable.PaperToWorld(pointer.PaperPoint, TopLayer)` | 029 범위에 `PointerFrame.cs`·`InputReader.cs`가 없어 `ScreenPosition`을 못 더함(C-191에 "만들지 않음"으로 반영). `PaperPoint`는 같은 마우스 광선과 종이 평면의 교점이라 같은 광선이 된다 |
| 종이 잡기 우선 | `LeftDown` 프레임에 테이블이 끌기를 시작했으면(`IsDragging`) 책 누름 아님. `LeftUp`에 다시 책 위일 때만 `ToggleBook` | C-191·C-195 |
| 책장 책등 (v3) | `ShelfView`는 `WorldProps`의 자식. `WorkshopView.BuildBooks`는 5번째 선반(`ShelfView.ShelfIndex`)의 `RowMinX..RowMaxX`에 장식 책을 두지 않는다 | C-395 "신설 `ShelfView` 또는 `WorkshopView` 안" 중 World 쪽(같은 Show 경로) |

## 값 (설계 문서에 없는 것)

| 항목 | 값 | 메모 |
|---|---|---|
| 카드 재질 | 숫자·아이콘 카드는 Unlit(`Sprites/Default`) × 밝기 | 어두운 방에서도 읽힘. 1이면 빛나 보여서 낮춤 |
| 카드 밝기 | 달력 0.38(리뷰 029 W-4, 0.45에서), 가격표 0.5, 종이 더미 꼬리표 0.6, 책등 번호 꼬리표 0.6, 분필 0.55 | `WorldPalette`. 빛 번짐 문턱(1.5) 아래 |
| 달력 위치 | (3.99, 1.50, 0.0) — §6.7 (3.95)에서 허용 ±0.05 안 | 벽(4.0)에서 1 cm 떨어져 걸림. 놋쇠 못 r 0.004 |
| 달력 텍스처 (v3) | 700 × 550(2배 슈퍼샘플, 밉맵), 띠 80 px, 칸 96 × 224, 날짜 숫자 칸 5 px, 금액 숫자 칸 4 px, X 굵기 8 px, 오늘 테두리 9 px, 할당량 동그라미 반지름 30 px·굵기 5, 낸 금액 X 굵기 6, 달 반지름 26 | 13칸이라 7칸 판보다 칸이 좁음 |
| 종이 더미 | 장마다 0.20 × 0.0036 × 0.20(4 mm 간격), 고정 요 0/1.6/−1.2/2.3/−0.7/1.1/−1.9/0.6/−0.3/1.8/−1.4°(장마다 1개, ORIGAMI-046 결함: v2는 5개), 재질 `PaperSheet` (0.90, 0.89, 0.86) | 주인공 종이보다 조금 어둡게 |
| 꼬리표·가격표 | 60° 기댄 카드, 꼬리표 80 × 56 px(숫자 칸 6 px), 가격표 112 × 72 px(숫자 칸 4 px, 동전 r 11, 별 r 10), 흐림 = 알파 128 | |
| 진열 칸 (v3) | x = 1.75, 2.05, 2.35, 2.65, 2.95, 3.25(§6.7 가격표 x와 같음), z −2.3, 크기 0.1 | v2 5칸(1.7~3.3, 간격 0.4)에서 6칸 |
| 가격표 튀어나옴 | 새 가격표 크기 0.6 → 1.0, 0.2 초, smoothstep | "판매" 연출 |
| 책상 책 | 천 = 책 색(알베도 맵 없음, `BookCloth_NormalGL`만), 종이 단면 `BookPages` × (0.88, 0.85, 0.78), 놋쇠 모서리 2개 0.022(맵 없는 Plain 놋쇠 (0.94, 0.87, 0.63)·금속 0.8·매끄러움 0.55, W-4) | v3: 빨간 천 맵이면 다른 책 색이 탁해져서 뺌 |
| 칠판 그림 | 0.74 × 0.49 카드, 칠판 앞면에서 2 mm, 384 × 256 px. 책등 아이콘 84 × 210 px(선 8 px, 위·아래 띠, 번호 칸 9 px) + "×1.5"(칸 6 px) | |
| 책장 책등 | 선반 윗면 1.240(5번째 선반), 책등 0.04 × 0.25 × 0.17, 간격 0.055(가운데 x = 0), 앞면 z 2.565, 번호 꼬리표 0.03 × 0.03(높이 0.17), Plain 재질 매끄러움 0.15 | |

밀기 속도 3 m/s, 여유 0.01 m, 끝 1.875 / 3.1은 C-195 그대로.
