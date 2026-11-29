효과음 연결 (ORIGAMI-031, C-197, F-014, CONTENT_SPECS §6.9). 소리는 규칙 상태를 읽기만 한다(R-001).

- `SoundIds` — 15개 id, 변형 수, 표 크기 `Volume`, 파일 크기 보정 `PlayVolume`(아래 표).
- `SoundRequest` — 요청 기록 한 줄(id, 변형, 프레임, 누적 시간, 실제 재생 여부).
- `SoundBoard` — `OrigamiApp` GameObject의 컴포넌트(앱의 자식 목록은 방·테이블·책·리그 그대로). `Update` 없음:
  `OrigamiApp.ProcessFrame` 8단계에서 `UseListener(리그 카메라)` → `Observe(WalkedLastFrame)` → `Tick(dt)`.
  일회성 소스와 2D 방 소리는 이 GameObject에, 3D 불 소리는 `Workshop` 아래 `FireSound`(위치 `FirePosition`, Linear, 1~8 m).

| 결정 | 내용 |
|---|---|
| 관찰 | 이전 `Observe`와 비교(스냅샷·`LastSheetChange`·`PendingSettlement`·테이블 애니메이션). 거부된 명령은 상태가 그대로라 소리 0(R-019). 새 런(Reset)·`DebugApplyState`(`Rebaseline`) 직후 첫 관찰은 기준값만 |
| 접기 끝 | `FoldTable`에 애니메이션 끝 일련번호가 없어(C-191: 만들지 않기로 함, ORIGAMI-036 반영) 공개 상태로 판단: Folded/Creased 수락 → 대기, `IsAnimating`이 거짓인 첫 관찰에서 요청. 테이블 끌기는 0.4/0.6초 뒤, 흐름에 직접 낸 접기(애니메이션 없음)는 바로. 새 변화가 애니메이션을 끊으면 대기 소리를 먼저 낸다 |
| 책 | 펴기 = `book_1`(bookOpen), 닫기 = `book_2`(bookClose) — 차례 돌림 대신 파일 내용에 맞춤 |
| 동전 | `OwnedModelIds` 증가 1당 1번. 정산 = 새 `PendingSettlement` → `sleep` + `Lines.Count`번을 0.12초 간격으로 `Tick`에서 |
| 기록 크기 | `Requests`는 최근 `MaxRequests`(4096)개만, `TotalRequests`는 전체 수(리뷰 W-1) |
| 한 프레임에 명령 여러 개 | 마지막 시트 변화만 보인다(게임은 프레임당 명령 1개) |

크기(`PlayVolume` = 표 크기 × 10^((−20 − 파일 Max100)/20), 최대 1; 파일 값은 `Audio/CREDITS.md`, 반복 소리는 보정 없음):

| id | 표 | 파일 (dBFS) | 재생 |
|---|---|---|---|
| amb_room / amb_fire | 0.20 / 0.70 | (반복, 12 s / 24 s) | 0.20 / 0.70 |
| step | 0.35 | −22 | 0.441 |
| chair, paper_take, paper_unfold, book, sleep | 0.50, 0.50, 0.50, 0.50, 0.40 | −20 | 그대로 |
| paper_fold, paper_crease | 0.60 | −20 | 0.60 |
| paper_flip, page_turn | 0.45 | −20 | 0.45 |
| paper_crumple | 0.60 | −22 | 0.755 |
| finish_chime | 0.50 | −22 | 0.629 |
| coin | 0.60 | −23.5 | 0.898 |

일시정지 덮개(PauseMenu·ConfirmNewRun) 동안 모든 소스 크기 × 0.3(`MasterVolume`). 플레이테스트(F-014 AC-06)로 조정한다.
창 포커스를 잃어도 코드는 소리를 멈추지 않지만, 실제로 계속 들리는지는 `runInBackground`(ProjectSettings 없음 = Unity 기본값)에 달려 있어 미검증이다(리뷰 031 W-4, 플레이테스트 항목).
시험: `Tests/PlayMode/Audio/SoundBoardTests.cs`(요청 기록 + AudioSource 설정, 오디오 장치 불필요).
