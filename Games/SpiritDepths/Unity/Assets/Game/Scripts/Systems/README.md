Unity 의존 공통 시스템 코드 (P12, ARCHITECTURE §9, IC-18). 네임스페이스 `SpiritDepths.Runtime.Systems`.

- `GameApp` — 유일한 `Update`, `Boot`/`Shutdown`/`ProcessFrame`/`AttachHost`(시험 접점), `AppOptions`, `AppServices`, `AppWiring`(P14·P15 설치 partial).
- IMGUI 바탕: `UiRoot`(유일한 `OnGUI`, 항목 모델 `Find`/`Click`/`Press`), `UiItem`·`UiItemKind`·`IUiLayer`, `IUiSkin`(P14 구현), `KoreanFont`.
  화면 미설치 시 `TemporaryEntryLayer`(`screen-game`), 콘텐츠 오류 시 `ErrorScreenLayer`(`screen-error`).
- 입력: `InputReader`(레거시 Input Manager를 읽는 유일한 곳) → `InputFrame`/`GameKey`. 창: `WindowHost`·`IWindow`·`WindowId`(P15).
- 자료: `ContentBoot`(Resources → ContentDb), `SpriteBank`(픽셀아트 → Sprite, 대체 그림), `SoundBoard`(합성 → AudioClip), `PixelFont`(3×5 글자).
- 저장: `FileSaveStore`(쓰기 순서·`.bak` 복구 AD-34) + `ISaveFileSystem`/`DiskSaveFileSystem`(실패 경로 시험 접점, W3-05).
- `ShotTour`/`ShotPose` — CI 플레이어 화면 캡처(`-origami-shots`, AD-25). P12 장면: `board`.
