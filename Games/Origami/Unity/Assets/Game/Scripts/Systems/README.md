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
