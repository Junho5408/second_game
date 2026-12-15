# Review: SPIRITDEPTHS-080: 067 후속 (W-7 기술 정보 창과 HUD 창 버튼, W-8 HUD 프레임 할당)

- Reviewer: code-reviewer
- Base: b33178b → HEAD 3c24805 (구현 커밋 0190dcf)
- **Result: APPROVED_WITH_WARNINGS**. AC 3개(W-7 동작과 시험, W-8 구조 시험과 바이트 예산 시험, 새 공개 멤버 보고)를 모두 충족한다. 코드에서 동작 결함은 찾지 못했다. 남은 것은 새 풀링과 캐시를 지키는 시험의 빈틈(medium 2건)과 계약 문서 빈틈(low)이다. 모두 후속 작업으로 처리할 수 있어 경고로 둔다. Unity 판정(unity-compile, unity-playmode)은 CI가 한다.

## 검증

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-080` | OK |
| `verify_core.sh SpiritDepths` | PASS 3593/3593 |
| `check_meta.py Games/SpiritDepths/Unity` | OK (`HudLayer.Pool.cs.meta`, `HudFollowUpTests.cs.meta` 새로 추가) |
| `git diff b33178b --stat` | 10개 파일. 모두 file_scope(`Scripts/UI/Hud/`, `Scripts/UI/Kit/TooltipLayer.cs`, `Tests/PlayMode/Windows/`)와 task 파일 안이다 |
| Unity | 여기서는 실행할 수 없다. 개발자의 stub 하니스 결과 788/0/4는 참고용이다 |

## AC 확인

| AC | 상태 | 근거 |
|---|---|---|
| W-7 | 충족 | `HudLayer.Open(WindowId)`(HudLayer.cs:144)이 `RequestWindow` 전에 `CloseInfo()`를 부른다. 가방, 메뉴, 로그, 초상화가 모두 이 경로를 쓴다(HudLayer.cs:229/230/242/283). `W7_TheBagButtonClosesTheSkillInfoFirst`와 `W7_APortraitClosesTheSkillInfoFirst`가 InfoSlot 0, hud-move-info 없음, 버튼 enabled, Esc 1회로 닫힘, 메뉴·명령 0, 지문 불변을 단언한다. 키 경로는 바뀌지 않았다(정보 창의 HandleWindowInput이 키를 먹고 닫기만 함, 067 F-3) |
| W-8 SkillInfo | 충족 | `AlwaysRebuild`를 지웠다. 줄과 본문은 `OnOpen`에서 한 번 만들고, HUD 레이아웃은 화면 크기마다 한 번 만든다. 캐시 무효화: `IsOpen`이 LastResult와 World를 참조로 비교하므로, 스텝(레벨업, 기술 배움, 진화, 쓰러짐)이나 새 런이 오면 패널이 닫힌 것으로 본다. 다시 열면 `OnOpen`이 줄을 새로 만든다. 스텝 없이 기술이 바뀌는 경로는 찾지 못했다. LearnChoice는 명령(스텝)이고, 키 재설정은 모달인데 Esc가 정보 창을 먼저 닫으며 `KeyMap.Assign`은 새 표를 돌려준다. 시험: `W8_TheSkillInfoIsNotRebuiltWhileIdle`(120프레임 동안 같은 리스트·항목·문자열, 1920×1080에서 1회 재빌드와 위치) |
| W-8 Tooltip | 충족 | `Plain`은 문자열이 바뀔 때만 만든다. 키 문자열을 만들던 것을 이름/사각형/본문 비교로 바꿨다(이전 키와 같은 의미이고, 차이는 이전 `Rect.ToString()` 반올림뿐이다). 시험: `W8_TheTooltipPlainTextIsMadeOncePerText` |
| W-8 HUD | 충족 | 동적 항목은 풀에서 오고(`HudLayer.Pool.cs`), 이름·키·스프라이트·KeyMap·경험치 문자열은 캐시하며, 태그마다 delegate가 하나다. `W8_AnIdleHudFrameMakesNoNewItems`(구조 시험)와 `W8_AnIdleHudFrameAllocatesNothing`(GC.Alloc Recorder 시험, UTF의 AllocatingGCMemory와 같은 절차)이 있다 |
| 공개 멤버 보고 | 충족 | 아래 "계약 갱신 필요" 절 |

## 중점 확인 결과

- **풀 항목 수명.** 풀 항목을 Build 사이에 들고 있는 곳을 모두 확인했다.
  - `UiRoot.Refresh`를 부르는 곳은 GameApp의 ProcessFrame 끝, AttachHost, Boot, `Ui.Click`, RunPendingPress, 그리고 포즈와 ShotTour뿐이다. OnGUI의 `Press(it)`와 다음 프레임 첫 `RunPendingPress` 사이에는 Refresh가 없으므로, 참조로 맞춘 항목은 같은 프레임의 내용이다.
  - 풀 버튼은 태그 버튼 3개뿐이다. 그 OnClick(`SubmitAction`)은 Refresh를 다시 부르지 않으므로, OnClick 뒤의 `PressSound(it)`과 `ShowPressed(it.Name)`도 안전하다.
  - HudAlpha<1에서는 `AddAllFaded`가 복사본을 만든다. TooltipLayer의 `hit`은 그 프레임 안에서만 쓴다. HudLayer.Build를 부르는 곳은 UiRoot와 시험뿐이다.
  - 기존 시험 가운데 HUD 동적 항목을 프레임 너머로 들고 있는 곳(PixelHudTests:341/652/675/942/1255/1295)은 지금 모두 같은 슬롯을 다시 읽거나 프레임 전에 값을 복사한다. 깨지는 곳은 없다. 다만 이 가정은 클래스 주석에만 있다(W-6).
- **ResetItem.** UiItem의 공개 필드 20개와 1:1로 맞고 기본값도 같다(Visible/Enabled true, Alpha 1, 나머지 기본값). 반사 시험이 있지만 빈틈은 W-1, W-3, W-4에 적었다.
- **캐시 무효화.** 전리품 태그 그림과 툴팁은 item·World·LastResult로, 공격 태그 툴팁은 종 이름으로, 위험 태그는 개수로, 계단과 재개는 KeyMap 참조로 무효화한다. KeyMap은 불변이다(`Assign`이 새 표를 돌려줌). 경험치 문자열은 World·Level·Exp로 무효화한다. hero가 null이면 그 전에 return하므로 NRE가 없다. 비행 이름·키·스프라이트는 첫 프레임에 고정되지만, 비행 중(1초 미만)에는 감정이 일어나지 않는다. `Solid` 캐시는 Swatches 소유자와 Unity null 검사로 다시 가져온다. 모두 맞다. 다만 전리품 무효화는 시험이 없다(W-2).
- **Unity 함정.**
  - `?.`/`??`를 UnityEngine.Object에 쓴 곳: `_s.Board?.ItemSprite`를 `!= null`로 바꿨다. 새 `??`는 KeyMap과 string에만 쓴다.
  - 이름 충돌: HudTags에 추가한 `using SpiritDepths.Core.Events`에서 쓰는 것은 `Side`뿐이고, UnityEngine에는 같은 이름이 없다. 시험의 `CursorMode`는 별칭을 썼다.
  - 배열 경계: 상태 이름 [3,6]은 루프의 `k < 6`, 파티 `i < 3`, 기술 1..3, 불꽃 `SparkCount`와 맞는다.
  - 시험은 1280×720(U 2)을 명시해서 설정하고, 지문 검사(`AssertRulesUnchanged`)가 있다.
  - `Assert.Ignore`는 W-03 허용 목록에 있다. CODING_CONVENTION §5의 "Ignore 금지"는 픽셀 단언에만 해당한다.
- **GC.Alloc Recorder.**
  - 먼저 알려진 할당으로 Recorder가 동작하는지 확인하고, 아무것도 기록하지 않을 때만 Ignore한다. 측정 전에 워밍업도 한다.
  - Mono에서만 할당이 생길 수 있는 곳을 찾아봤다. 클로저 생성, LINQ, 문자열 연결, 인터페이스 foreach는 경로에 없다. 상태 Dictionary는 struct 키 `StatusKey`를 쓰는데 IEquatable을 구현하고, 정적 키 `Key.Equals(Key)`도 박싱하지 않는다. 남는 위험은 열거형 키 Dictionary(WindowHost)뿐인데 Unity 6 Mono에서는 박싱하지 않는다.
  - 그래도 CI에서 0이 아니면 시험이 그 값을 보여줄 것이다. 그 경우 후속 수정 작업으로 처리한다.

## 경고 (APPROVED_WITH_WARNINGS)

선행 검토의 5건(contract-1, tests-unity-1~4)은 코드를 다시 읽어 모두 확인했고, 하나도 빼지 않았다. W-6은 새로 찾은 것이다.

### W-1 (medium, tests-unity-1): 풀 슬롯이 다른 항목에 재사용될 때 초기화되는지 아무 시험도 확인하지 않는다
- 위치: `Scripts/UI/Hud/HudLayer.Pool.cs:70`(`NewItem`의 `ResetItem(it);`). 시험 `HudFollowUpTests.cs:370-388`은 `ResetItem`만 따로 부른다.
- 문제: `W8_AnIdleHudFrameMakesNoNewItems`는 유휴 프레임만 본다. 유휴 프레임에서는 각 슬롯이 매 프레임 같은 항목을 받는다. 그래서 `NewItem`에서 `ResetItem` 호출을 지워도 전체 PlayMode 스위트가 통과한다(선행 검토의 변이 실행: 0 fail).
- 영향: 그 호출이 빠지는 회귀가 생기면 동적 집합이 바뀔 때 앞 항목의 값이 새 항목에 남는다. 예를 들어 저 HP 덮개가 사라지면 hud-tag-danger에 ClickThrough=True가 남아 클릭이 보드로 빠지고, 엉뚱한 Sprite·Alpha·Tooltip이 붙는다. 이번 변경의 핵심 위험인데 시험이 이를 지키지 않는다.
- 권장: HudFollowUpTests에 시험을 추가한다. BusyRoom에서 `s.Testing.SetHp(hero.Id, MaxHp)`로 저 HP 덮개를 없애거나 레벨업 섬광이 끝나게 한 뒤 refresh한다. 그다음 태그 버튼(danger/attack/loot)이 ClickThrough false, Sprite null, Alpha 1이고 `Ui.Click(UiNames.HudTagDanger)`가 받아들여지는지 단언한다. 더 넓게는, 그 상태로 새로 부팅한 HUD의 같은 이름 항목들과 Kind/ClickThrough/Sprite/Tooltip/OnClick≠null/Alpha/Tint를 비교한다.

### W-2 (medium, tests-unity-2): 전리품 태그 캐시의 무효화에 시험이 없다
- 위치: `Scripts/UI/Hud/HudTags.cs` `LootPicture`(:226-238)와 `Tip`(:241-258).
- 문제: 그림과 툴팁을 item·World·LastResult가 바뀔 때만 새로 만든다. 감정 뒤에 이름과 그림이 갱신되는 것은 스텝 비교 덕분이다. 그런데 world/step 비교를 지워도 스위트가 통과한다(변이 M13, M14).
- 영향: 회귀가 생기면, 미감정 이슬 더미 위에서 같은 종류를 마셔 감정해도 태그가 옛 이름과 아이콘을 계속 보여줄 수 있다.
- 권장: PlayMode 시험을 추가한다. 영웅이 미감정 이슬 더미 위에 서 있고 가방에 같은 종류가 있게 한다. 그것을 마셔(스텝 1회, 감정) refresh한 뒤, `HudTagIcon(HudTagLoot)`의 SpriteKey와 `HudTagLoot`의 Tooltip이 `ItemIcons.Key(world, item)`와 `Texts.ItemName(world, item)`(감정된 이름)과 같은지 단언한다. 선택으로 새 런에서 같은 item id인 경우도 넣는다.

### W-3 (low, contract-1): UiItem 필드 목록을 HudLayer.ResetItem에 손으로 복사했고, 이 규칙이 계약에 없다
- 위치: `HudLayer.Pool.cs:37-60`. 계약 문서는 INTERFACE_CONTRACTS IC-21h(UiItem)다.
- 문제: UiItem에 필드를 추가하는 작업은 이제 `Scripts/UI/Hud/HudLayer.Pool.cs`도 고쳐야 한다. 이 규칙은 코드 주석에만 있다. 반사 시험이 Unity CI에서 실패를 알려 주므로 조용히 깨지지는 않는다. 선행 검토가 든 068 시나리오는 추측이라 보고 낮췄다(068의 AC에는 UiItem 변경이 없다).
- 권장: 다음 계약 동기화 때 IC-21h에 다음 주석을 추가한다. "UiItem에 새 필드나 속성을 추가하면 HudLayer.ResetItem에도 초기화를 추가한다. 검사 시험: HudFollowUpTests.W8_APooledItemIsResetLikeANewItem". 장기적으로는 Systems 작업에서 `UiItem.Reset()`으로 옮기는 것을 검토한다.

### W-4 (low, tests-unity-4): 반사 검사가 공개 필드만 센다
- 위치: `HudFollowUpTests.cs:377` `GetFields(BindingFlags.Public | BindingFlags.Instance)`.
- 문제: 자동 속성(private backing field)이나 internal 필드가 새로 생기면 세지 못한다. 지금 UiItem에는 공개 필드만 있어서 실제 누락은 없다.
- 권장: `Public | NonPublic | Instance`로 세거나, `GetProperties`에 setter가 있는 멤버가 없다는 것을 함께 단언한다.

### W-5 (low, tests-unity-3): 항상 참인 단언
- 위치: `HudFollowUpTests.cs:272`, `:295` `Assert.AreSame(danger.OnClick, Find(app, UiNames.HudTagDanger).OnClick, …)`.
- 문제: `danger`는 풀 항목이다. 따라서 루프 뒤 `Find`가 같은 객체를 돌려주고, 이 단언은 자기 자신과 비교하게 된다. 실제 검사는 루프 안의 `clicks[i]` 비교가 한다.
- 권장: 루프 전에 `System.Action dangerClick = danger.OnClick;`로 받아 두고 그것과 비교한다. 아니면 이 줄을 지운다.

### W-6 (low, 새로 찾음): 풀 항목의 수명 규칙이 계약에 없다
- 위치: `HudLayer.Pool.cs:18-20`(클래스 주석의 Assumption). 계약 문서는 IC-18 UiRoot/UiItem이다.
- 문제: 이번 변경으로, HUD 동적 항목 참조는 다음 `Build`(`UiRoot.Refresh`) 때 다른 내용의 항목이 될 수 있다. 지금은 안전하다(위 "풀 항목 수명" 참고). 하지만 IC-18은 이를 말하지 않는다. `RunPendingPress`는 참조로 먼저 맞춘다. 그래서 앞으로 누군가 OnGUI 누름과 다음 프레임 사이에 Refresh를 넣거나(예: 포즈, 화면 크기 변경 시 즉시 refresh) 항목을 프레임 너머로 보관하면, 다른 버튼의 OnClick이 실행되거나 스냅숏이 바뀐다. 이 버그는 찾기 어렵다.
- 권장: 계약 동기화 때 IC-18에 다음 주석을 추가한다. "HudLayer의 동적 항목(풀)은 다음 Build까지만 유효하다. 프레임 너머로 보관하지 말고, Press와 RunPendingPress 사이에 Refresh를 넣지 않는다".

## 계약 갱신 필요

다음 계약 동기화(architect)에서 INTERFACE_CONTRACTS와 CODING_CONVENTION에 반영할 항목이다.

- `HudLayer.PoolSize`(public int, get): 지금까지 만든 풀 항목 수(시험용)
- `HudLayer.PoolUsed`(public int, get): 마지막 Build가 쓴 풀 항목 수(시험용)
- `HudLayer.ResetItem(UiItem)`(public static): 항목을 새 UiItem 값으로 되돌린다. null이면 아무것도 하지 않는다. W-3의 규칙과 검사 시험도 함께 적는다
- 풀 항목 수명 규칙(W-6, IC-18)
- `SkillInfoWindow.Lines`의 의미: 열 때 만든 같은 리스트 인스턴스를 돌려준다. 닫히거나 스텝·런이 바뀌면 null이다. 이 창은 AlwaysRebuild를 쓰지 않는다
- `TooltipLayer.Shown`: 같은 본문이면 같은 문자열 인스턴스다
- internal(계약 대상 아님, 참고): `HudLayer.NewPanel/NewLabel/NewButton/NewIcon`, `HudLayer.Keys`, `HudLayer.CreatureKey`

## Unity CI 확인 사항

- PlayMode `HudFollowUpTests` 7개, 특히 `W8_AnIdleHudFrameAllocatesNothing`이 Ignore가 아닌 Pass로 나오는지 CI 로그에서 확인한다. Ignore라면 Recorder가 동작하지 않은 것이므로 예산을 측정하지 못한 셈이다. 0이 아닌 값이 나오면 Mono 전용 할당이므로 수정 작업을 만든다.
