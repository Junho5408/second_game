namespace Origami.Core.Story
{
    /// <summary>What fires a story beat (C-340, R-024).</summary>
    public enum StoryTriggerKind
    {
        /// <summary>A morning starts (number = day): NewRun day 1 (S1·S2), day 8 (S6).</summary>
        DayMorning = 1,
        /// <summary>Quota n was paid in the night settlement (number = 1..4): S3·S5·S7·S8.</summary>
        QuotaPaid = 2,
        /// <summary>A book became the shown book for the first time (book ID): B3 → S4.</summary>
        BookFirstOpen = 3,
        /// <summary>StartBoss: S9.</summary>
        BossIntro = 4,
        /// <summary>The Finish that brought the boss HP to 0: S10.</summary>
        BossPhase2 = 5,
        /// <summary>The Finish that won with the dragon: S11.</summary>
        BossWin = 6,
    }
}
