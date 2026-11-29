Unity 쪽 공통 시스템 코드 (`Origami.Runtime.Systems`, C-190).

- `Materials` — 코드로 만든 머티리얼 (`Lit`/`Unlit`, 셰이더 대체 순서, 로그 없음, 다 실패해도 머티리얼 반환) +
  `MaterialTemplate`/`FromTemplate`/`HasTemplate`(ORIGAMI-025): 빌드·테스트 전에 생성한 Standard 템플릿 `MatTemplates/<이름>`의 복제본.
  색(알파 포함)은 호출자가 넘김(Fade 유리 = 반투명 색), 키워드는 템플릿 그대로, 템플릿이 없으면 `Lit` + 경고 1번. `Shader.Find("Standard")` 없음.
- `MeshFactory` — 상자·원기둥·구·캡슐 코드 메시 (`GameObject.CreatePrimitive` 대신 — 3D physics 모듈 없음) +
  `Box(size, metresPerTile)`(세계 크기 UV + tangent, 질감이 늘어나지 않음)·`Quad(size)`(+z를 보는 판, 발광 카드·접촉 그림자) (ORIGAMI-025)
- `NightLights` — 밤 조명 표(그림자 빛 2개 = 책상 램프 스포트·램프 불빛 점광, 약한 달빛, 판매대 등불, 침대 촛불, 청록 강조 = 6개)와
  전역 설정(`pixelLightCount` 6, 그림자 All/High/12 m/단계 1, 단색 환경광 #0A0806, 반사 0.1, 안개 끔). 조정 메모는 상수 주석 (ORIGAMI-025)
- `PostVolume` — 런타임 전역 PPv2 볼륨(레이어 0): ACES·노출·온도·채도, Bloom, Vignette #090604, Scalable AO ≤ 0.5. `WorkshopView`가 만든다 (ORIGAMI-025)
- `ArtKeys` — 가져온 아트의 Resources 키 상수(유일한 위치, ARCHITECTURE §14.2, C-196), Crafter 클립 이름, 창문 유리 머티리얼 이름 (ORIGAMI-019),
  책상 구석 모델·표면·종이 질감 키와 질감 한 번 반복의 크기(m) (ORIGAMI-025)
- `ModelFit` / `FitSpec` / `FitMode` — `Resources.Load` + 렌더러 경계로 Core 상자에 맞춤(Box 축별 ±40% 규칙 → 넘으면 균등, Inside, Height, Scale),
  바닥 가운데 정렬(또는 원점 고정), 실패 시 null(던지지·로그 남기지 않음) → 호출자가 코드 메시로 대체 (ORIGAMI-019)
- `ShotTour` / `ShotPoses` — CI 스크린숏(C-198). `_rt` 샷은 HDR 렌더 텍스처에 그린 뒤 8비트 sRGB로 복사(ORIGAMI-025, 리뷰 022 W-1), 임시 볼륨·블룸 탐침 없음

## 밤 조명·후처리 현재 값 (ORIGAMI-025 수정 1차 기준, 정본은 코드 상수 — architect가 ARCHITECTURE §7·CONTENT §6.4를 맞출 때 사용)

| 항목 | 값 | 문서와 다른 점 / 이유 |
|---|---|---|
| 책상 램프 스포트 | (1.95, 1.22, 1.95) → 종이 (2.5, 0.75, 1.6), `#FFB36B`, 세기 **1.4**, 3.0 m / 70°, 부드러운 그림자 0.9 | CONTENT 2.8 → 1.4: Built-in의 `lightsUseLinearIntensity = false`라 Linear 플레이어에서 세기가 (색×세기)^2.2로 커짐. 높이 +2 cm(024 N-3) |
| 램프 불빛 점광 | 불꽃 (1.95, 1.05, 1.95), `#FFB36B`, 세기 **2.0**, 범위 **3.5 m**, 부드러운 그림자 0.9 | 문서에 없음(새 빛). 벽·소품을 밝히고 그림자로 책상 밑을 어둡게. 그림자 빛 2번 자리 사용(벽난로는 026b에서 재배정) |
| 달빛 | 방향광, 북→남 높이각 35°, `#8FA8D8`, 0.2, 그림자 없음 | 같음 |
| 판매대 등불 | (3.3, 2.0, −2.3), `#FFC27A`, 1.4, 3.5 m, 그림자 없음 | 같음 |
| 침대 촛불 | (−2.2, 0.95, 2.6), `#FFA552`, 0.8, 2.5 m, 그림자 없음 | 위치: 지금 협탁 위(CONTENT는 서쪽 벽 선반 (−3.85, 0.95, 2.7)) |
| 청록 강조 | (2.5, 2.45, −1.9) → (2.5, 1.0, −2.3), `#6FB7C8`, 0.8, 3.0 m / 30° | 같음 |
| 전역 | 단색 환경광 `#0A0806`, `pixelLightCount` 6, 그림자 All/High/12 m/단계 1, 반사 세기 0.1, 안개 없음 | 반사 0.1: 기본 하늘 반사가 밤 방을 밝히지 않게 |
| PostVolume | ACES(HDR 등급), 노출 **+0.5**, 온도 **+5**, 채도 −10, Bloom **1.5 / 문턱 1.5** / 무릎 0.5, Vignette 0.4 / 0.4 `#090604`, Scalable AO 0.3 | 계획 D2: 노출 +0.3, 온도 +10, Bloom 2/1 |
| 책상 색 | `Props/Desk` 렌더러에 `_Color` (0.80, 0.74, 0.70) (MaterialPropertyBlock) | 리뷰 025 F-2: 앉은 화면이 붉은 주황으로 가득 참 |
| 발광 카드 | 불꽃 (3.0, 1.9, 0.9), 유리 갓 (1.6, 1.0, 0.5, α 0.35), 등불 (2.0, 1.5, 0.9, α 0.8), 촛불 (1.8, 1.2, 0.6, α 0.6) | Sprites/Default 색 × 밝기(Linear에서 감마 변환되어 약 5~11) |

조정 요령: 책상 화면이 어두우면 `LampGlowIntensity` +0.2(≈ +23 %) 또는 `PostExposure` +0.25 EV, 종이가 너무 밝으면 `DeskLampIntensity` −0.2, 빛 번짐이 강하면 `BloomThreshold` ↑.
