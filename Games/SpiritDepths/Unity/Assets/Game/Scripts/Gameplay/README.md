Unity 의존 게임플레이 코드. 규칙 자체는 Core에. 네임스페이스 `SpiritDepths.Runtime.Gameplay` (P12, ARCHITECTURE §5·§9).

- `BoardView` — 지형 텍스처(층마다 하나, 바뀐 칸만 다시 그림, 시야·기억 음영), 생물·아이템 SpriteRenderer, 피해 숫자, `ScreenToCell`.
- `EventPlayer` — StepResult 재생(이동 0.12/0.06초, 공격 0.2초·60% 지점 숫자), `FinishAll`(입력 시 빨리 감기). 규칙을 부르지 않음.
- `InputMapper` — 게임 화면 키·마우스 → Core 명령(F-024 표). `CameraRig` — 정수 배율 정사영 카메라.
