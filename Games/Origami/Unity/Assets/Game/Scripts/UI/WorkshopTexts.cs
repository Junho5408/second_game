namespace Origami.Runtime.UI
{
    /// <summary>
    /// Fixed dialog and button texts of the workshop GUI (DECISIONS 2026-11-27, review ORIGAMI-011 W-2): copied from FEATURE_SPECS
    /// F-003 (pause menu "계속 / 새로 시작", new-run confirm, sleep confirm "Enter = 예, Esc = 아니오", settlement "다음 날")
    /// and F-013 (seated button names). Game-rule texts (HUD, hints, rejections, settlement / counter / result lines) stay in
    /// Core <c>GameTexts</c>. PlayMode tests check these strings literally.
    /// </summary>
    internal static class WorkshopTexts
    {
        // F-003 pause menu (walking, Esc): 계속 / 새로 시작 — 새로 시작은 확인 후 NewRun.
        public const string PauseTitle = "일시정지";
        public const string Continue = "계속";
        public const string NewRun = "새로 시작";
        public const string PauseKeys = "Esc = 계속, Enter = 새로 시작";

        // F-003 new-run confirm.
        public const string ConfirmNewRunQuestion = "새로 시작할까요?";
        public const string Yes = "예";
        public const string No = "아니오";
        public const string YesNoKeys = "Enter = 예, Esc = 아니오";

        // F-003 sleep confirm (bed): Enter = 예, Esc = 아니오.
        public const string SleepTitle = "잠자기 확인";

        // F-003 settlement: Enter / button → next day; F-012 result: "새로 시작" (Enter).
        public const string NextDay = "다음 날";
        public const string ShowResult = "결과 보기";

        // Counter / bookshelf.
        public const string Close = "닫기";

        // F-013 seated buttons.
        public const string TakeSheet = "종이 꺼내기";
        public const string Finish = "완성";
        public const string Discard = "버리기";
        public const string Undo = "되돌리기";
        public const string Unfold = "처음으로";
        public const string Flip = "뒤집기";
        public const string Book = "책";
        public const string StandUp = "일어나기";
        public const string SkipGuide = "가이드 끄기";

        // F-013 walk hint, second line (Runtime text, C-194; moved here from OrigamiGui — review ORIGAMI-027 W-1).
        public const string LookHint = "마우스: 둘러보기";

        // C-394 story card (F-015 AC-06): the close hint under the text (E / Esc close the card, C-371).
        public const string StoryCloseHint = "E / Esc: 닫기";

        // C-394 letters list (door, F-015 — T10 minimum, T11 finishes the look).
        public const string LettersTitle = "편지";
        public const string LettersPick = "다시 읽을 편지를 고르세요";
        public const string LettersNone = "아직 받은 편지가 없어요";

        // C-394 T11 story card titles (Runtime texts; the story sentences themselves are Core StoryCatalog).
        public const string LetterTitle = "편지";
        public const string GuestTitle = "밤손님";

        /// <summary>Receipt card / counter title: "영수증 · Q원" (Q = the paid quota, InvariantCulture, no separators).</summary>
        public static string ReceiptTitle(int amount) =>
            "영수증 · " + amount.ToString(System.Globalization.CultureInfo.InvariantCulture) + "원";

        // F-016 AC-08 / CONTENT §6.8 "기름 사기(100)": the day-13 counter button (→ ScreenFlow.BuyLampOil).
        public static readonly string BuyLampOil =
            "기름 사기 (" + Origami.Core.Economy.RuleConstants.LampOilPrice.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";

        /// <summary>Button of a letter in the list: S1 "첫 편지", the receipts "영수증 n" (n = position in the list).</summary>
        public static string LetterLabel(string beatId, int index) =>
            beatId == Origami.Core.Story.StoryBeatIds.S1
                ? "첫 편지"
                : "영수증 " + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
