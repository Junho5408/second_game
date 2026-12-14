using System.Globalization;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;
using SpiritDepths.Runtime.Fx;
using UnityEngine;

namespace SpiritDepths.Runtime.Gameplay
{
    /// <summary>One P-13 floating text an event asks for: over which creature, the text, its colour and size.</summary>
    public readonly struct FloatSpec
    {
        public FloatSpec(int creatureId, string text, Color32 colour, FloatSize size)
        {
            CreatureId = creatureId;
            Text = text;
            Colour = colour;
            Size = size;
        }

        public int CreatureId { get; }
        public string Text { get; }
        public Color32 Colour { get; }
        public FloatSize Size { get; }

        public override string ToString() => "#" + CreatureId + " \"" + Text + "\" " + Size;
    }

    /// <summary>
    /// The P-13 word table (closed list, PRESENTATION P-13) — the only place that maps an event to its floating text. Pure: reads the
    /// event and the content only. The hero's wait "..." is not an event (the router shows <see cref="InputRouter.WaitDots"/>).
    /// <list type="bullet">
    /// <item>AttackResolved: miss → "빗나감" (word #BFE3FF); a 0-damage hit (R-007: only a power-0 move, e.g. snow_lull) → "0" Small
    /// #A9A9B3; damage → the number, Normal #FF6B5A, strong Big #FFD84A, weak Small #A9A9B3.</item>
    /// <item>HpChanged that is not an attack's: a loss → Normal, burn #FF9A3C else #FF6B5A; a gain → "+n" #7CE68A, natural regen
    /// Small, else Normal.</item>
    /// <item>StatusApplied → the status name (word; bad #FFA04A, good #8FE3FF). StatusResisted Immune / DazeImmune → "면역" (word
    /// #C8C8D0); Weaker → nothing at all (P-13 AC-07).</item>
    /// <item>LeveledUp "레벨 업!" #B6F27A, Evolved "진화!" #FFE08A, RecruitAttempted "영입!" #FF9EC8 / "실패" #C8C8D0 (over the
    /// target), MoveLearned "새 기술!" #8FE3FF.</item>
    /// </list>
    /// </summary>
    public static class FloatTexts
    {
        public const string MissWord = "빗나감", ImmuneWord = "면역", LevelUpWord = "레벨 업!", EvolveWord = "진화!", RecruitWord = "영입!",
                            RecruitFailWord = "실패", NewMoveWord = "새 기술!";

        /// <summary>The text an event shows (see class remarks); none → false.</summary>
        public static bool TryFor(GameEvent e, World w, out FloatSpec spec)
        {
            spec = default;
            switch (e)
            {
                case AttackResolvedEvent a:
                {
                    if (!a.Hit)
                    {
                        spec = new FloatSpec(a.TargetId, MissWord, FxColors.Miss, FloatSize.Word);
                        return true;
                    }
                    if (a.Damage <= 0)
                    {
                        spec = new FloatSpec(a.TargetId, "0", FxColors.Weak, FloatSize.Small);
                        return true;
                    }
                    string n = N(a.Damage);
                    if (a.Effectiveness > 100) spec = new FloatSpec(a.TargetId, n, FxColors.Strong, FloatSize.Big);
                    else if (a.Effectiveness < 100) spec = new FloatSpec(a.TargetId, n, FxColors.Weak, FloatSize.Small);
                    else spec = new FloatSpec(a.TargetId, n, FxColors.Damage, FloatSize.Normal);
                    return true;
                }
                case HpChangedEvent h:
                {
                    if (h.Delta == 0 || h.Cause == HpCause.Attack) return false;
                    if (h.Delta > 0)
                    {
                        spec = new FloatSpec(h.Id, "+" + N(h.Delta), FxColors.Heal, h.Cause == HpCause.NaturalRegen ? FloatSize.Small : FloatSize.Normal);
                        return true;
                    }
                    spec = new FloatSpec(h.Id, N(-h.Delta), h.Cause == HpCause.Burn ? FxColors.Burn : FxColors.Damage, FloatSize.Normal);
                    return true;
                }
                case StatusAppliedEvent sa:
                {
                    if (w == null || !w.Content.TryGetStatus(sa.StatusId, out StatusDef def) || string.IsNullOrEmpty(def.Name)) return false;
                    spec = new FloatSpec(sa.Id, def.Name, def.IsBad ? FxColors.BadStatus : FxColors.GoodStatus, FloatSize.Word);
                    return true;
                }
                case StatusResistedEvent sr:
                    if (sr.Reason == ResistReason.Weaker) return false;
                    spec = new FloatSpec(sr.Id, ImmuneWord, FxColors.Immune, FloatSize.Word);
                    return true;
                case LeveledUpEvent lu:
                    spec = new FloatSpec(lu.Id, LevelUpWord, FxColors.Growth, FloatSize.Word);
                    return true;
                case EvolvedEvent ev:
                    spec = new FloatSpec(ev.Id, EvolveWord, FxColors.Evolve, FloatSize.Word);
                    return true;
                case RecruitAttemptedEvent ra:
                    spec = ra.Success
                        ? new FloatSpec(ra.TargetId, RecruitWord, FxColors.Recruit, FloatSize.Word)
                        : new FloatSpec(ra.TargetId, RecruitFailWord, FxColors.Immune, FloatSize.Word);
                    return true;
                case MoveLearnedEvent ml:
                    spec = new FloatSpec(ml.Id, NewMoveWord, FxColors.GoodStatus, FloatSize.Word);
                    return true;
                default:
                    return false;
            }
        }

        private static string N(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
