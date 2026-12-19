# Review SPIRITDEPTHS-087: 070 연동 런타임 수정 (바쁨 표시 프레임, P-51 채움 알파, 초점 아이콘 8U, 아트 세트 완전성 시험)

- Reviewer: code-reviewer
- Base: 4a29b82 → head 71c3624 (구현 커밋 32563d3)
- **RESULT: APPROVED_WITH_WARNINGS**

## 실행한 검증
| 명령 | 결과 |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-087` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3616/3616 (새 ArtDataTests DS33 2건 포함) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `git diff 4a29b82` | 범위 안의 9개 파일, +383/−8 |

PlayMode 시험(PixelHudTests, PixelKitTests, PixelWindowTests, TitleStarterTests)은 여기서 돌릴 수 없다. 이 시험들은 unity-playmode CI가 판정한다.

## 수용 기준 확인
| AC | 판정 | 근거 |
|---|---|---|
| R-3 (P-61) | 충족 | `HudLayer.Dynamic.cs` `BusyFrame(step)`는 `step mod FrameCount` 프레임을 고르고, 그 스프라이트를 `it.Sprite`에 넣는다. `UiRoot.IconOf`는 `Sprite`를 `SpriteKey`보다 먼저 쓰므로 실제로 그 프레임이 그려진다. 캐시는 `ReferenceEquals(bank, _busyBank)`로 뱅크가 바뀌면 다시 만들고, `SpriteBank.Destroy` 뒤에는 Unity fake-null 비교로 한 장씩 다시 가져온다. 안정 상태에서는 프레임마다 새로 할당하는 것이 없다(`Get`의 캐시 키 문자열 생성도 피한다). 아트가 없거나 0장이면 null을 돌려 코드 대체 그림으로 간다. `P61_TheBusyArtShowsTheFrameOfTheStep`는 Travel 동안 매 프레임 `AreSame(art[step%4], IconOf(busy))`를 확인하고, 두 개 이상의 step과 frame≠0인 경우를 요구한다. 프레임 0에 멈추는 변이는 이 시험에서 실패한다. 시험은 지문 확인으로 끝난다. |
| R-4(a) (P-51) | 충족 | `UiChrome.ArtFillAlpha`는 아트 경로의 Slot과 Toast에만 적용된다. 가운데 픽셀과 RGBA가 같은 픽셀을 Slot은 `SlotFill`(#000000 a89)로, Toast는 같은 RGB에 a242로 바꾼다. 가운데가 투명하면 건너뛴다. 대체 경로(`Base`)는 그대로다. 출시 아트는 안전하다. slot 채움 `R` #15121D는 `k` #1B1426, `H` #2F2940과 다르고, 2링 이상에만 쓰인다. toast 채움 `G` #1F1B2A도 `k`, `D` #B5A47E와 다르고, 2링 이상에만 쓰인다. 따라서 테두리, 안쪽 선, 씨앗은 불투명하게 남는다. 다른 조각도 확인했다. P-51에서 반투명 채움은 칸과 알림·툴팁뿐이고 창, 단추, 태그, 막대는 불투명이다. 따라서 이 두 조각으로 제한한 것이 맞다. 이 변경은 `UiSkin`이 조각과 모양마다 한 번 만들어 캐시하는 경로 안에 있으므로 프레임 비용이 늘지 않는다. tint와 hover는 그 뒤에 적용되며 알파를 보존한다. `P51_TheShippedSlotAndToastArtKeepTheFillAlpha`는 DrawnPixels, 9-slice 합성, 스킨이 실제로 그리는 텍스처의 세 단계를 확인한다(가운데 89/242, 테두리와 안쪽 선 불투명, 창 채움과 씨앗 불투명). |
| R-5 (P-50/P-54/P-60) | 충족 | 사각형은 `(mode.x+3U, mode.y−1U, 8U, 8U)`이므로 1 ap = 1 up이고 정수 up이다(P-50 AC-02 유지). 아트의 보이는 6×6(ap 1..6)은 up (x+4..+9, y..+5)에 놓인다. 이는 10×10 모드 칸 안이고 모드 아이콘의 오른쪽 위 5×5와 겹친다(P-54 "그 위에 집중 표시"). 칸 밖으로 나가는 것은 투명 여백 1 up뿐이다. `IconOr`가 `ClickThrough = true`로 만들므로 모드 칸 툴팁(`modeHolder`)과 아래 항목의 클릭을 막지 않는다. 아트가 없으면 4×4 up 빨간 표시가 같은 오른쪽 위에 그려진다(이전에는 1×1 up). `P50_P54_TheFocusMarkIsDrawnAt8UBy8U`는 1280×720과 1920×1080에서 8U 크기, U 격자, 보이는 영역이 칸 안에 있음, 모드 아이콘 오른쪽 위 픽셀을 덮음을 확인하고 지문 확인으로 끝난다. |
| W-2 | 충족 | `DS33_TheUiChromeAndTitleSetsAreComplete`는 명세 리터럴 37/6개와 `MissingInSet`이 비어 있음, 그리고 ui_busy가 4장임을 확인한다. `DS33_DroppingTheUiChromeOrTitleSetFailsTheCompletenessCheck`는 세트를 빼면 시험이 실패함을 보여 준다. TitleStarterTests는 layer 0 타일과 로고가 `bank.Get(...)`과 같은 스프라이트(AreSame)인지, 로고가 Icon 종류인지 확인한다. |
| W-3 | 충족 | 문서 주석을 고쳤다. 출시 아트 단계는 투명 모서리(`px[0].a == 0`)로 아트 경로를 증명한다. 대체 단계는 `skin.Art = new SpriteBank(null)`(빈 뱅크)로 바꾸고 `finally`에서 원래 값으로 되돌린다. 누출 가능성도 확인했다. `UiSkin.Art` setter는 `DropTextures()`로 캐시를 비운다. 스킨은 앱마다 `ScreensInstall`이 만든다. `[TearDown] GameApp.Shutdown()`이 앱을 버린다. 따라서 다른 시험으로 새어 나갈 수 없다. |
| 070 R-1 (P-28) | 충족 | `P28_TheShippedBarFrameDangerRingIsClearlyRed`는 출시 bar 아트를 쓴다. 링 0 `D` #B5A47E에 위험 tint (FF,6B,5A)를 곱하면 R−G = 0xB5−0x44 = 113 ≥ 0x40이고, 보통 모양은 0x11 < 0x40이다. 위쪽 가장자리와 왼쪽 가장자리 두 점을 본다. |
| 시험 규칙 | 충족 | 화면 시험은 `Boot(w,h)`로 `Ui.ScreenSize`를 정한다. PixelKitTests의 순수 픽셀 시험은 화면이 필요 없다. 쓰인 단언(AreEqual, AreSame, AreNotEqual, IsTrue, IsFalse, IsNotNull, IsEmpty, GreaterOrEqual, Less, CollectionAssert.AreEquivalent)은 모두 W-03 목록 안에 있다. 걸음을 재생하는 두 시험(P61, P50_P54)은 `AssertRulesUnchanged`(지문)로 끝난다. |

## 발견 사항

### W-1 (낮음): 아트 경로 채움 규칙이 문서와 데이터 시험에 없다 (사전 리뷰 contract-1, 동의함)
- 위치: `Scripts/UI/Kit/UiChrome.cs` `ArtFillAlpha`(127–138행 부근), `Docs/tech/DATA_STRUCTURE.md` 634행(DS-33 ui_chrome), `Docs/tech/INTERFACE_CONTRACTS.md` IC-21h(4439행 "그림이 있으면 그것").
- 문제: 채움은 "가운데 픽셀과 RGBA가 같은 모든 픽셀"로 정해진다. 링이나 위치 제한은 없다. 그래서 나중 아트가 (a) 바깥 선이나 안쪽 선을 채움 색으로 그리면 그 선도 반투명해지고, (b) 채움을 디더링하거나 가운데에 하이라이트를 찍으면 나머지 채움이 불투명하게 남는다. 이 규칙("slot/toast 채움은 테두리에 쓰지 않는 한 가지 평평한 색")은 DS-33에도 IC-21h에도 없다. P51 시험은 오늘 아트의 고정 픽셀 몇 개만 보므로 위 두 경우를 잡지 못한다.
- 영향: 지금 출시 아트에서는 문제가 없다. 나중 아트 작업에서 시험 실패 없이 P-51의 모양이 깨질 수 있다.
- 권고: 다음 중 하나를 한다. ArtDataTests에 확인을 더한다. ui_frame_slot과 ui_frame_toast의 2링 이상 모든 픽셀이 가운데 색과 같고, 그 색이 0–1링에 없다는 확인이다. 또는 `ArtFillAlpha`를 2링 이상으로 제한한다. 어느 쪽이든 DS-33 행에 한 줄을 더한다. 계약 동기화(DECISIONS 162행)에 이 규칙을 넣는다. 후속 작업으로 처리해도 되고, 이 작업을 막지는 않는다.

### W-2 (낮음): 변이 시험 근거가 저장소에 남아 있지 않다
- 위치: 커밋 32563d3의 메시지와 작업 노트.
- 문제: 작업 노트에는 "19 mutants killed (see completion report)"라고만 적혀 있다. 변이 표 자체는 커밋에도 보고서에도 없고 대화 안의 완료 보고에만 있다(AGENTS §10 "대화 맥락에만 의존하지 않는다"). 리뷰어가 새 시험마다 맞는 변이를 직접 따져 보았고, 모두 잡힌다. 프레임 0 고정, ArtFillAlpha 제거, 모든 색을 바꾸는 변이(안쪽 선 단언), 5U 크기, 세트 제거, 타이틀 대체 그림, 위험 tint 제거, 대체 경로 단계가 그 변이들이다.
- 영향: 추적성만 약하다. 시험의 질에는 영향이 없다.
- 권고: 앞으로는 변이 표를 커밋 본문이나 작업 노트에 남긴다. 이 작업은 고칠 필요가 없다.

### I-1 (참고): BusyFrame 캐시 무효화 경로에 시험이 없다
- 위치: `HudLayer.Dynamic.cs` `BusyFrame`.
- 뱅크 교체와 `SpriteBank.Destroy` 뒤 다시 가져오기는 읽어서 맞다고 확인했지만, 시험이 없다. 운영에서 뱅크는 앱이 사는 동안 바뀌지 않으므로 위험은 낮다. 필요하면 088 같은 할당·캐시 작업에서 다룬다.

## 기각한 사전 리뷰 항목
없음. contract-1은 W-1로 받아들였다. 심각도 판단(낮음: 지금 결함은 없고 계약 동기화는 이미 예정됨)에도 동의한다.

## 계약 갱신 필요
- 새로 공개한 API는 없다. `BusyFrame`, `ArtFillAlpha`, `ToastFillAlpha`는 모두 private이다.
- 동작 문구만 갱신하면 된다.
  - IC-21h `UiChrome.DrawnPixels`/`Piece`: "그림이 있으면 그것"에 "단 Slot과 Toast는 가운데 색과 같은 픽셀을 P-51 채움 알파(칸 #000000 a89, 알림 a242)로 바꾼다"를 더한다. DECISIONS 162행에 이미 예정되어 있다.
  - DS-33 ui_chrome 행: "ui_frame_slot과 ui_frame_toast의 채움은 테두리에 쓰지 않는 한 가지 평평한 색"(W-1).

## 상태
APPROVED_WITH_WARNINGS → verification에 unity-* 항목이 있으므로 **AWAITING_UNITY**. review=pass.
