namespace Origami.Core.Boss
{
    /// <summary>What one boss Finish / Discard did (C-355, R-025).</summary>
    public enum BossTurnKind
    {
        /// <summary>Phase 1: the current demand was finished — HP −★, next demand.</summary>
        Hit = 1,
        /// <summary>Another model or crumpled paper (either phase) — one lamp out.</summary>
        Miss = 2,
        /// <summary>Phase 2: dragon ★1 — "아직 모자라", only the sheet is lost.</summary>
        TooWeak = 3,
        /// <summary>Phase 2: dragon ★2 or better — the boss night is won.</summary>
        Won = 4,
        /// <summary>Discard — only the sheet is lost.</summary>
        Discarded = 5,
    }
}
