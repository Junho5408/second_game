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
        /// <summary>067 P-54: the drawn part of the hero experience bar.</summary>
        public const string HudExpFill = "hud-exp-fill";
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

        // ---- HUD (067, P-53 – P-61 additions) ----
        /// <summary>P-60 guide toast / cursor hint column (click-through).</summary>
        public const string HudGuide = "hud-guide";
        /// <summary>P-61 busy indicator (icon) and its "아무 키: 멈추기" text (click-through).</summary>
        public const string HudBusy = "hud-busy", HudBusyText = "hud-busy-text";
        /// <summary>P-57 tag column and the five tags.</summary>
        public const string HudTags = "hud-tags", HudTagPrefix = "hud-tag-";
        public const string HudTagDanger = "hud-tag-danger", HudTagAttack = "hud-tag-attack", HudTagLoot = "hud-tag-loot",
                            HudTagStairs = "hud-tag-stairs", HudTagResume = "hud-tag-resume";
        /// <summary>P-57: the picture inside a tag ("hud-tag-attack-icon", …) and the danger count.</summary>
        public static string HudTagIcon(string tag) => tag + "-icon";
        public const string HudTagCount = "hud-tag-danger-count";
        /// <summary>P-53 tooltip (one at a time, drawn by the tooltip layer).</summary>
        public const string Tooltip = "ui-tooltip";
        /// <summary>P-53 long-press bar under the wait button / a skill slot.</summary>
        public const string HudHoldBar = "hud-hold-bar";
        /// <summary>P-53 skill slot overlay (cooldown cover), its turns number and the 0.15 s white flash.</summary>
        public static string HudMoveCover(int slot) => HudMove(slot) + "-cover";
        public static string HudMoveTurns(int slot) => HudMove(slot) + "-turns";
        public static string HudMoveFlash(int slot) => HudMove(slot) + "-flash";
        /// <summary>P-54 card parts: portrait (button), creature picture, low-HP cover, white flash, "Lv" number, HP number.</summary>
        public static string HudPortrait(int i) => HudMember(i) + "-portrait";
        public static string HudPicture(int i) => HudMember(i) + "-picture";
        public static string HudLowHp(int i) => HudMember(i) + "-lowhp";
        public static string HudFlash(int i) => HudMember(i) + "-flash";
        public static string HudLevel(int i) => HudMember(i) + "-lv";
        /// <summary>P-54 (review 067 F-16 a): the 2× "Lv" number for 0.20 s after a level-up, the lost part of the HP bar for 0.15 s,
        /// and the old species picture fading out over 0.30 s after an evolution.</summary>
        public static string HudLevelPop(int i) => HudMember(i) + "-lv-pop";
        public static string HudHpLost(int i) => HudMember(i) + "-hp-lost";
        public static string HudEvolveFade(int i) => HudMember(i) + "-evolve-fade";
        public static string HudHp(int i) => HudMember(i) + "-hp";
        /// <summary>P-54: the level-up sparkles (unnamed count via the prefix).</summary>
        public const string HudSparkPrefix = "hud-spark-";
        /// <summary>P-55: member i's status icon k and its remaining-value number.</summary>
        public static string HudStatus(int i, int k) => HudMember(i) + "-status-" + Digit(k);
        public static string HudStatusTurns(int i, int k) => HudStatus(i, k) + "-n";
        /// <summary>P-56: the pickup flight pictures ("hud-flight-0" …).</summary>
        public const string HudFlightPrefix = "hud-flight-";
        /// <summary>P-53 skill info panel (right click / long press on a skill slot).</summary>
        public const string HudMoveInfo = "hud-move-info";
        /// <summary>P-55 a vanishing status icon ("hud-status-vanish-&lt;creature id&gt;:&lt;status id&gt;").</summary>
        public const string HudStatusVanish = "hud-status-vanish-";
        /// <summary>P-54 AC-03 the board outline of the hovered card's member.</summary>
        public const string HudOutline = "hud-member-outline";
        /// <summary>P-56 the bag button's glow after a flight arrives.</summary>
        public const string HudBagGlow = "hud-btn-bag-glow";
        /// <summary>P-52: the pixel-font number pictures of the floor, the time and the light value.</summary>
        public const string HudFloorNumber = "hud-floor-n", HudTimeNumber = "hud-time-n", HudLightNumber = "hud-light-n";

        // ---- windows (067) ----
        /// <summary>P-51 modal scrim and window shadow.</summary>
        public const string WindowScrim = "window-scrim", WindowShadow = "window-shadow";

        // ---- key settings (067, P-67) ----
        public const string KeyBindPanel = "keybind-panel", KeyBindTitle = "keybind-title", KeyBindHeader = "keybind-header",
                            KeyBindNotice = "keybind-notice", KeyBindHelp1 = "keybind-help-1", KeyBindHelp2 = "keybind-help-2",
                            BtnKeyBindDefaults = "btn-keybind-defaults", BtnKeyBindBack = "btn-keybind-back", KeyBindScroll = "keybind-scroll";
        /// <summary>Row r's action name label and its two key cells (slot 0 / 1).</summary>
        public static string KeyBindRow(int r) => "keybind-row-" + Digit(r);
        public static string KeyBindCell(int r, int slot) => "keybind-cell-" + Digit(r) + "-" + Digit(slot);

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
