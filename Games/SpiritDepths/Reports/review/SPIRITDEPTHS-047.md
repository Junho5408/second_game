# Review SPIRITDEPTHS-047 — P14·P15 후속 (AD-60..AD-67, W2-1) — 재리뷰 (수정 1회차)

- 리뷰 대상: 수정 커밋 `52af721`, `c0c08d9` (+ 1회차 대상 `65ecc85`, `ef1a426`, `c538190`; base `68f0447`)
- 결과: **APPROVED_WITH_WARNINGS**

## 이력
- 1회차 (`d331824`): CHANGES_REQUESTED. R-1 [high] AD-64 이후 `HudTests.F024_HudButtonsTakeTheKeyPath`가 실패함. R-2 [medium] ForMove/KnownHit의 "본 적 없는 벽 = 실제 지형" 분기를 고정하는 시험이 없음. 경고 W-1 ~ W-4.
- 2회차 (이 보고서): 필수 항목 모두 해결. W-3만 의도적으로 미뤄서 경고로 남김.

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-047` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 3307/3307 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| 리뷰 하니스(가짜 UnityEngine + NUnit, 1회차와 동일)로 Scripts/ + Tests/PlayMode/ 전체 실행 | pass 240 · fail 0 · skip 4 (skip 4개는 1회차와 같고, 047과 무관한 P12 임시 진입·키 시험) |
| 변이 M1: `WalkLine`에서 ForMove가 본 적 없는 칸을 열림으로 봄(1회차 R-2 변이) | `AD63_ForMoveKeepsTheRealTerrainBehindANeverSeenWall` 실패 → 시험이 잡음 |
| 변이 M2: 격자 밖 칸을 선에 넣음 | `AD63_TheLineStopsBeforeTheGridEdge` 실패 → 시험이 잡음 |
| 변이 M3: `StarterScreen` :94-95에서 `!modal` → `true` | `MenuTests.AD65_TheNewRunConfirmButtonsAreDisabledUnderAModal` 실패 → 시험이 잡음 |

변이는 모두 작업 폴더 밖의 복사본에서만 했고, 저장소는 건드리지 않았다.

## 1회차 항목 처리
| 항목 | 상태 | 근거 |
|---|---|---|
| R-1 [high] HudTests F024가 AD-64와 충돌 | **해결** | `Tests/PlayMode/Screens/HudTests.cs:260-349`. 같은 앱 흐름으로 키 1 경로와 `hud-move-1` 경로를 비교한다. 단언 내용: Aim 모드, Slot 1, 아무것도 제출되지 않음, 시간과 Fingerprint 불변, 기본 대상·조준선 동일, 확정(Enter / 같은 숫자 키) 뒤 Fingerprint·Accepted·Reject·종료 모드가 키 경로와 같음. 이 파일이 `using UnityEngine;`을 쓰므로 §3 `CursorMode` 별칭을 추가했다. 하니스에서 PASS. 다른 `hud-move-*` 사용처는 CursorTests뿐이며, AD-64 규칙을 이미 따른다. |
| R-2 [medium] ForMove 실제 지형 시험 | **해결** | `TargetingTests.AD63_ForMoveKeepsTheRealTerrainBehindANeverSeenWall`. 전제(실제 벽이고 본 적 없음, 동료 시야로 야생이 보임, 사거리 안)를 먼저 단언한다. 그다음 ForMove 후보 없음, KnownLine은 벽을 지나 야생에 닿음, 벽이 없는 대조군에서는 후보 1을 확인한다. M1 변이에서 실패한다. |
| W-1 스타터 새 런 확인 버튼 모달 게이팅 | **해결** | `MenuTests.AD65_TheNewRunConfirmButtonsAreDisabledUnderAModal`. 비활성, Click false, 저장·기록·세션 불변, 닫은 뒤 다시 활성화됨을 확인한다. M3 변이에서 실패한다. |
| W-2 격자 가장자리 분기 | **해결** | `TargetingTests.AD63_TheLineStopsBeforeTheGridEdge`. 본 적 없는 테두리 벽까지 4칸이고, 사거리 5보다 짧다. M2 변이에서 실패한다. |
| W-3 F-019 AC-11 [Core] 시험이 PlayMode에 있음 | **미룸** (아래 W-3) | 필요한 폴더가 scope 밖이다. Orchestrator 후속 태스크로 넘긴다. |
| W-4 F-021 AC-07 글자 맞춤 모델 | **해결** | 패딩을 `UiSkin.Get(Panel, Modal)`에서 읽고 `wordWrap`을 전제로 단언한다. 줄 높이는 1.5em(CJK 1.448em 이상)이다. U+00B7, U+2000-U+27FF, 대문자를 1em으로 센다. 주석의 "upper bound" 표현이 이제 사실과 맞는다. 개발자 노트 기준 최악 G01은 96/100 px로 여유가 작지만, 모델이 상한이므로 거짓 실패 쪽으로만 치우친다. |

## 경고 (Warnings)
- **W-3 [low] F-019 AC-11 [Core] 시험이 아직 PlayMode에 있다** — 위치: `Unity/Assets/Game/Tests/PlayMode/Windows/MenuTests.cs` (F-019 AC-11 시험).
  - 문제: Core 전용 내용인데 `core-tests`(dotnet)가 실행하지 않는다. Unity CI의 `unity-playmode`에서만 검증된다.
  - 영향: 회귀를 로컬 Core 시험으로 잡지 못한다.
  - 수정: 후속 태스크에서 `Tests/EditMode/Core/Save/`(또는 `Session/`)로 옮긴다. 이때 `AppRig.Db(app)`는 `TestContent.Db`로 바꾼다.
- **W-5 [info] Runtime·PlayMode 동작은 아직 리뷰 하니스(가짜 UnityEngine)로만 확인했다.**
  - 내용: R-1, W-1, W-4 수정과 F-021 AC-07 시험은 `unity-compile`, `unity-editmode`, `unity-playmode`, `unity-build` CI에서 판정한다.
  - 특히 볼 것: AC-07은 CI 스크린숏이 실제 증거다.

## 계약 갱신 필요 (다음 계약 동기화 — architect)
1. **IC-18 CursorWindow·ARCHITECTURE AD-60 ①** (INTERFACE_CONTRACTS.md:3351-3353, :3451 ②): 최종 규칙 B로 고쳐 쓴다.
   - 규칙: "`Close(WindowId.Cursor)` = 현재 고르기의 `Cancel()`. X·키 1~3·HUD 기술 버튼·`BeginAim/Throw/Ribbon/Focus` 중 무엇으로 시작했든 같다. 고르기가 없으면 아무 효과 없음. `IsOpen`은 바뀌지 않음(상시 청취자)."
   - `WindowContext.CloseAll`의 `Cursor?.Cancel()`은 안전장치로 남겨 둔다고 적는다.
   - DECISIONS W2-1 행의 "protected 재설정" 문구도 이에 맞춘다.
2. **IC-18 WindowBase.Opened**: `protected bool Opened { get; set; }`. setter는 protected다. 하위 클래스가 Open/Close 밖에서 열림 상태를 시작하거나 끝낼 때 쓴다(지금은 CursorWindow만 쓴다).
3. **IC-15 `Targeting.KnownLine(World, MoveDef, Pos)`** (:2506 등): "047에서 추가" 표시를 지우고 확정 계약 문구로 바꾼다. IC-18 :3371 `CursorWindow.KnownLine` 줄("047에서 지움")은 삭제한다.
4. **IC-18 `UiItem.Sprite`·`UiRoot.IconOf(UiItem)`**: "047에서 추가" 표시를 지운다. `IconOf`는 소스가 가짜 null을 줄 때 진짜 null로 바꿔 돌려준다는 점(`s != null ? s : null`)을 적는다.
5. **IC-18 `SoundBoard.BgmVolume`·`SfxVolume`**: "047에서 추가" 표시를 지운다. 동작은 get, private set, 0..100 clamp, 시작값 80이다(AD-67).
6. **DATA_STRUCTURE DS-14**: 새 검증 규칙 `recruitMin <= recruitMax`를 추가한다.
   - 두 키가 모두 있을 때만 검사한다.
   - 오류 경로: `values.recruitMin`
   - 메시지: "recruitMin must be <= recruitMax (a > b)"
7. 상단 "계약 동기화 9" 머리말(:15)의 "047에서 추가 멤버는 아직 코드에 없다" 문장을 갱신한다.

## Orchestrator 후속 (이번 태스크 밖)
- W-3: F-019 AC-11 시험을 Core 시험 폴더로 옮기는 태스크를 만든다.
- 위 "계약 갱신 필요" 1-7을 다음 계약 동기화에서 처리한다.
- AWAITING_UNITY: 이 게임의 `unity` CI 실행(job `unity (SpiritDepths)`)으로 4개 unity-* 항목을 판정한다.
