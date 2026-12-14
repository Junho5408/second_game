namespace SpiritDepths.Runtime.UI
{
    /// <summary>
    /// <see cref="Systems.UiItem.Name"/> values of the P14 screens (IC-18 name table — PlayMode tests find items by these).
    /// The IC-18 names are listed first; the names marked "P14 addition" are new and reported for the contract table.
    /// </summary>
    public static class UiNames
    {
        // ---- screens (IC-18) ----
        public const string ScreenTitle = "screen-title";
        public const string ScreenStarter = "screen-starter";
        public const string ScreenGame = "screen-game";
        public const string ScreenResult = "screen-result";

        // ---- title (IC-18) ----
        public const string BtnNewRun = "btn-new-run";
        public const string BtnContinue = "btn-continue";
        public const string BtnDeleteSave = "btn-delete-save";
        public const string BtnRecords = "btn-records";
        public const string BtnSettings = "btn-settings";

        // ---- title (P14 additions) ----
        public const string TitleLogo = "title-logo";
        public const string TitleSub = "title-sub";
        /// <summary>One-line notice: an incompatible save (F-019 AC-07) or a failed continue.</summary>
        public const string TitleMessage = "title-message";
        /// <summary>Records panel (profile summary + the last 10 runs), toggled by <see cref="BtnRecords"/>.</summary>
        public const string TitleRecords = "title-records";
        public const string TitleFooter = "title-footer";

        // ---- starter selection (P14 additions) ----
        public const string StarterHeading = "starter-heading";
        public const string BtnStarterBack = "btn-starter-back";
        public static string StarterCard(int i) => "starter-card-" + Digit(i);
        public static string StarterName(int i) => "starter-name-" + Digit(i);
        public static string StarterInfo(int i) => "starter-info-" + Digit(i);
        public static string BtnStarter(int i) => "btn-starter-" + Digit(i);
        /// <summary>Starter screen: a starter chosen while a resumable save exists (F-019 AC-06) → this confirm modal and its two
        /// buttons (drawn by <see cref="StarterScreen"/>, laid out in <see cref="UiLayout"/>'s starter screen).</summary>
        public const string ModalNewRun = "modal-new-run";
        public const string BtnNewRunOk = "btn-new-run-ok";
        public const string BtnNewRunCancel = "btn-new-run-cancel";

        // ---- HUD (IC-18) ----
        public const string HudParty = "hud-party";
        public const string HudLight = "hud-light";
        public const string HudExp = "hud-exp";
        public const string HudFloor = "hud-floor";
        public const string HudTime = "hud-time";
        public const string HudBar = "hud-bar";
        public const string HudMoves = "hud-moves";
        public const string HudMode = "hud-mode";
        public const string HudLog = "hud-log";
        /// <summary>Boss HP bar slot — drawn by P15; P14 only reserves its rectangle in <see cref="UiLayout.Hud"/>.</summary>
        public const string HudBoss = "hud-boss";
        public const string HudMemberPrefix = "hud-member-";
        public const string HudMovePrefix = "hud-move-";
        public static string HudMember(int i) => HudMemberPrefix + Digit(i);
        public static string HudMove(int slot) => HudMovePrefix + Digit(slot);

        // ---- HUD bottom-bar buttons (P14 additions, F-024 mouse column; children of hud-bar) ----
        public const string HudButtonPrefix = "hud-btn-";
        public const string HudBtnWait = "hud-btn-wait";
        public const string HudBtnRest = "hud-btn-rest";
        public const string HudBtnSearch = "hud-btn-search";
        public const string HudBtnBag = "hud-btn-bag";
        public const string HudBtnMenu = "hud-btn-menu";

        // ---- result (IC-18) ----
        public const string ResultOutcome = "result-outcome";
        public const string ResultFloor = "result-floor";
        public const string ResultHero = "result-hero";
        public const string ResultTime = "result-time";
        public const string ResultAlly = "result-ally";
        public const string ResultCause = "result-cause";
        public const string ResultSeed = "result-seed";
        public const string BtnRetry = "btn-retry";
        public const string BtnTitle = "btn-title";
        /// <summary>The result card behind the seven lines (P14 addition).</summary>
        public const string ResultPanel = "result-panel";

        /// <summary>062 (P-23): the result card's title "모험 기록".</summary>
        public const string ResultHeading = "result-heading";

        /// <summary>062 (P-25): the victory screen, its record board and its lines ("victory-line-0" … "-5").</summary>
        public const string ScreenVictory = "screen-victory", VictoryBoard = "victory-board", VictoryLine = "victory-line-";

        // ---- full log window (IC-18 log-full; close button P14 addition) ----
        public const string LogFull = "log-full";
        public const string BtnLogClose = "btn-log-close";

        private static string Digit(int i) => i.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
