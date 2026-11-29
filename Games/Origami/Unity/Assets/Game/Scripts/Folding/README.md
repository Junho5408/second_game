접기 테이블 화면 (`Origami.Runtime.Folding`, C-191, ORIGAMI-012).

- `FoldTable` — 종이 메시·끌기·겹 고르기·자석 강조·미리보기·애니메이션·가이드 표시·앉은 시점 궤도. 자체 `Update` 없음: 주인(`OrigamiApp`, 014)이 `ProcessFrame(PointerFrame, dt)`를 부른다.
  주인공 종이 재질(ORIGAMI-028): 시트 렌더러(`SheetRendererStatic`/`SheetRendererFlap`)의 앞(색)·뒤(흰) submesh에 `Materials.PaperSheet`(Paper 템플릿 + 섬유 맵, 매끄러움 0.1)를
  직접 만들어 쓰고 `OnDestroy`에서 파괴한다(`PaperFrontMaterial`/`PaperBackMaterial`). 템플릿이 없으면 `Materials.Lit` 대체.
- `IFoldTableHost` — 명령 연결(게임은 `FoldHostAdapter`, 테스트는 `FoldSession` 가짜 host). `PointerFrame`, `FoldTableGuide`, `FoldTableChangeKind`.
- `PaperMeshBuilder`, `OverlayBuilder`, `SphereMesh`, `VertexXform` — Fold3DSpike 이식 + 자국 선(`AddCreaseLines`).
- 자동 생성 훅 없음(통합은 ORIGAMI-014).
