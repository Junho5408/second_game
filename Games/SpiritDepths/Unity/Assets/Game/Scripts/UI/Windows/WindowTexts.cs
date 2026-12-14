using System.Globalization;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// Korean texts of the P15 windows (F-026 wording) and small text helpers. Item names always come from Core's
    /// <see cref="Texts.ItemName"/> (R-023: an unidentified kind shows its assigned colour/glyph name — never its id or real
    /// name, QA 013 O-2); an unidentified kind's description is <see cref="UnidentifiedDescription"/>.
    /// </summary>
    public static class WindowTexts
    {
        public const string BagTitle = "가방";
        public const string BagHint = "방향키·WASD 이동 · Enter·클릭 행동 · Esc·I 닫기";
        public const string BagEmptySlot = "";
        public const string MenuHint = "숫자 키·방향키+Enter·클릭으로 고르기 · Esc 돌아가기";

        public const string Drink = "마시기";
        public const string FeedPrefix = "먹이기: ";
        public const string ThrowText = "던지기";
        public const string DropText = "버리기";
        public const string Read = "읽기";
        public const string Eat = "먹기";
        public const string Give = "건네기";
        public const string Wear = "달기";
        public const string NoRibbonTarget = "곁에 건넬 정령이 없어요";
        public const string SameKnot = "이미 같은 매듭을 지녔어요";
        public const string LampNote = "가방에 있으면 쓰러질 때 저절로 켜져요";
        public const string WearTitleSuffix = ": 누구에게 달까요?";
        public const string UnidentifiedDescription = "아직 무엇인지 모른다";

        public const string ChoiceWho = ": 누구에게?";
        public const string ChoiceIdentify = "무엇을 감정할까요?";
        public const string MustChoose = "골라야 해요";
        public const string ChoiceHint = "숫자 키·방향키+Enter·클릭으로 고르기";

        public const string LearnTitleSuffix = "이(가) 새 기술을 배우려 해요";
        public const string LearnSkip = "배우지 않기";
        public const string LearnHint = "1·2·3: 그 기술을 잊고 배우기 · 4·N: 배우지 않기";
        public const string LearnMustChoose = "고르기 전에는 닫을 수 없어요";

        public const string PartyTitle = "파티";
        public const string ModeFollow = "따라와 (F1)";
        public const string ModeFight = "싸워 (F2)";
        public const string ModeHold = "기다려 (F3)";
        public const string FocusText = "집중 (F4)";
        public const string PartyHint = "1~3 파티원 · F1~F3 모드 · F4 집중 · Esc·P 닫기";
        public const string MemberInfo = "정보 보기";
        public const string MemberUnequip = "매듭 풀기";
        public const string MemberRelease = "보내기";
        public const string NoKnot = "매듭이 없어요";
        public const string HeroCannotLeave = "주인공은 보낼 수 없어요";

        public const string ReleaseQuestionSuffix = " 보낼까요? 되돌릴 수 없어요.";
        public const string ReleaseOk = "보내기 (Y)";
        public const string ReleaseCancel = "취소 (N)";

        public const string EscTitle = "메뉴";
        public const string EscContinue = "계속하기";
        public const string EscSettings = "설정";
        public const string EscSaveTitle = "저장하고 타이틀로";
        public const string EscSaveQuit = "저장하고 끄기";

        public const string SettingsTitle = "설정";
        public const string SettingsBgm = "배경음";
        public const string SettingsSfx = "효과음";
        public const string SettingsSpeed = "이동 연출";
        public const string SettingsFullscreen = "전체 화면";
        public const string SettingsGuides = "상황 가이드";
        public const string SettingsGuidesReset = "가이드 다시 보기 (초기화)";
        public const string SettingsClose = "닫기";
        // 067: the rows added for F-027 3 (hold-to-walk), the screen effects, the grid and the P-67 key settings
        public const string SettingsHoldWalk = "누르고 있으면 계속 걷기";
        public const string SettingsScreenFx = "화면 효과";
        public const string FxNormal = "보통", FxWeak = "약하게", FxOff = "끄기";
        public const string SettingsGrid = "격자";
        public const string SettingsKeys = "키 설정";
        public const string SpeedNormal = "보통";
        public const string SpeedFast = "빠르게";
        public const string On = "켜짐";
        public const string Off = "꺼짐";
        public const string GuidesWereReset = "가이드를 처음부터 다시 보여 줘요";
        public const string SettingsHint = "↑↓ 고르기 · ←→ 바꾸기 · Enter 켜기/끄기 · Esc 닫기";

        // Cursor hints: {키:동작} is filled from the key table in use (CursorWindow.HintText → KeyMap.Format, 059, F-027 5).
        public const string CursorAimHint = "{키:공격 대상 바꾸기} 다음 대상 · 방향키 커서 · 같은 키·Enter·클릭 사용 · Esc 취소";
        public const string CursorThrowHint = "방향키 커서 · {키:공격 대상 바꾸기} 다음 · Enter·클릭 던지기 · Esc 취소";
        public const string CursorRibbonHint = "{키:공격 대상 바꾸기} 다음 정령 · Enter·클릭 건네기 · Esc 취소";
        public const string CursorInfoHint = "방향키 커서 · Enter 살펴보기 · Esc 취소";
        public const string CursorFocusHint = "{키:공격 대상 바꾸기} 다음 야생 · Enter·클릭 집중 · Esc 취소";
        public const string CursorNoCandidate = "맞힐 수 있는 대상이 없어요";
        public const string CursorOutOfRange = "닿지 않는 칸이에요";
        public const string CursorNoWild = "그 칸에 보이는 야생 정령이 없어요";

        /// <summary>Shown item name (R-023).</summary>
        public static string ItemName(World w, string itemId) => Texts.ItemName(w, itemId);

        /// <summary>The description the party may know: the real one when identified, else <see cref="UnidentifiedDescription"/>.</summary>
        public static string ItemDescription(World w, string itemId)
        {
            if (itemId == null || !w.Content.TryGetItem(itemId, out ItemDef def)) return string.Empty;
            if (def.Unidentified && !w.Identify.IsIdentified(itemId)) return UnidentifiedDescription;
            return def.Description ?? string.Empty;
        }

        /// <summary>Species name of a creature (the HUD's name).</summary>
        public static string CreatureName(Creature c)
        {
            if (c == null) return Texts.Unknown;
            return c.Species != null ? c.Species.Name : c.SpeciesId;
        }

        /// <summary>"불씨톨 Lv 3 · HP 18/20".</summary>
        public static string MemberSummary(Creature c) =>
            CreatureName(c) + " Lv " + Num(c.Level) + " · HP " + Num(c.Hp) + "/" + Num(c.MaxHp);

        /// <summary>"<이름>을(를) 보낼까요? 되돌릴 수 없어요." with the right particle.</summary>
        public static string ReleaseQuestion(string name) => EulReul(name) + ReleaseQuestionSuffix;

        public static string Num(int v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>word + 을/를 (Hangul final consonant; other endings → 를).</summary>
        public static string EulReul(string word) => word + (HasFinal(word) ? "을" : "를");

        /// <summary>word + 이/가.</summary>
        public static string IGa(string word) => word + (HasFinal(word) ? "이" : "가");

        private static bool HasFinal(string word)
        {
            if (string.IsNullOrEmpty(word)) return false;
            char last = word[word.Length - 1];
            if (last < '가' || last > '힣') return false;
            return (last - '가') % 28 != 0;
        }
    }
}
