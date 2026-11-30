효과음 연결 (ORIGAMI-031, C-197, F-014, CONTENT_SPECS §6.9; v3 C-397 — T10·T11·T12 ORIGAMI-054). 소리는 규칙 상태를 읽기만 한다(R-001).

- `SoundIds` — 17개 id(v3 `hit`·`lamp_out` 포함), 변형 수, 표 크기 `Volume`, 파일 크기 보정 `PlayVolume`(아래 표), `IsSpatial`(`lamp_out`만 3D).
- `SoundRequest` — 요청 기록 한 줄(id, 변형, 프레임, 누적 시간, 실제 재생 여부).
- `SoundBoard` — `OrigamiApp` GameObject의 컴포넌트(앱의 자식 목록은 방·테이블·책·리그 그대로). `Update` 없음:
  `OrigamiApp.ProcessFrame` 8단계에서 `UseListener(리그 카메라)` → `Observe(WalkedLastFrame)` → `Tick(dt)`.
  일회성 소스와 2D 방 소리는 이 GameObject에, 3D 불 소리는 `Workshop` 아래 `FireSound`(위치 `FirePosition`, Linear, 1~8 m).

| 결정 | 내용 |
|---|---|
| 관찰 | 이전 `Observe`와 비교(스냅샷·`LastSheetChange`·`PendingSettlement`·테이블 애니메이션). 거부된 명령은 상태가 그대로라 소리 0(R-019). 새 런(Reset)·`DebugApplyState`(`Rebaseline`) 직후 첫 관찰은 기준값만 — 단 부팅(`Bind` 뒤 첫 관찰)과 새 런(Reset, 「처음부터」)이 여는 S1 편지 덮개는 이야기 덮개이므로 기준값을 잡은 뒤 `paper_unfold` 1번(리뷰 052 W-1·W-5). `Rebaseline`(디버그 점프)은 조용하다 |
| 이야기 덮개 (v3 T11) | Overlay가 Story로 바뀜(또는 다음 장면으로 바뀜) → `paper_unfold` 1번, 문 편지 목록에서 다른 편지를 고름 → 1번 |
| 동전 (v3) | `TotalBookCost` 증가(책 사기)·`TotalOilCost` 증가(기름) 1번씩, 정산의 할당량 냄(`Quota.Status == Paid`) 1번(판매 동전과 별도) |
| 보스 밤 (v3 T12) | `chair`: 걷기 → 보스(13일 테이블 E). `hit`: `Boss.Hp`가 줄면 1번(★와 무관). `lamp_out`: `Boss.Lamps`가 줄 때 꺼진 등불마다 1번, 그 등불 위치의 3D 소스(`LampOutSource(0 벽난로 · 1 판매대 등불 · 2 침대 촛불)`, `NightLights.LampPosition`, Linear 1~8 m). 보스 중 종이 치우기는 진열·실패 수가 그대로라 흐름의 새 메시지로 구분: 작품 인식 줄(또는 용 ★1 안내) → `finish_chime`, 구겨진 종이 줄·메시지 없음(버리기) → `paper_crumple` |
| 접기 끝 | `FoldTable`에 애니메이션 끝 일련번호가 없어(C-191: 만들지 않기로 함, ORIGAMI-036 반영) 공개 상태로 판단: Folded/Creased 수락 → 대기, `IsAnimating`이 거짓인 첫 관찰에서 요청. 테이블 끌기는 0.4/0.6초 뒤, 흐름에 직접 낸 접기(애니메이션 없음)는 바로. 새 변화가 애니메이션을 끊으면 대기 소리를 먼저 낸다 |
| 책 | 펴기 = `book_1`(bookOpen), 닫기 = `book_2`(bookClose) — 차례 돌림 대신 파일 내용에 맞춤 |
| 정산 | 새 `PendingSettlement` → `sleep` + `Lines.Count`번을 0.12초 간격으로 `Tick`에서 |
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
| hit (v3) | 0.60 | −20 | 0.60 |
| lamp_out (v3, 3D) | 0.70 | −20 | 0.70 |

일시정지 덮개(PauseMenu·ConfirmNewRun) 동안 모든 소스 크기 × 0.3(`MasterVolume`). 플레이테스트(F-014 AC-06)로 조정한다.
창 포커스를 잃어도 코드는 소리를 멈추지 않지만, 실제로 계속 들리는지는 `runInBackground`(ProjectSettings 없음 = Unity 기본값)에 달려 있어 미검증이다(리뷰 031 W-4, 플레이테스트 항목).
시험: `Tests/PlayMode/Audio/SoundBoardTests.cs`(요청 기록 + AudioSource 설정, 오디오 장치 불필요).
