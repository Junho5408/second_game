using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Runtime.Systems
{
    /// <summary>PRESENTATION §9.1 audibility grades: V (seen or party involved), H (hero / party), A (always), U (UI).</summary>
    public enum SfxGrade
    {
        Visible,
        Hero,
        Always,
        Ui,
    }

    /// <summary>
    /// One effect request (IC-21f). <see cref="Pitch"/> 0 = drawn from the recipe range (P-18), else fixed. <see cref="AtImpact"/> =
    /// played at the clip's impact moment (else at the clip start). <see cref="Delay"/> = seconds after that moment.
    /// </summary>
    public readonly struct SfxCue
    {
        public SfxCue(string id, SfxGrade grade, float volumeScale = 1f, float pitch = 0f, bool atImpact = false, float delay = 0f)
        {
            Id = id;
            Grade = grade;
            VolumeScale = volumeScale;
            Pitch = pitch;
            AtImpact = atImpact;
            Delay = delay;
        }

        public string Id { get; }
        public SfxGrade Grade { get; }
        public float VolumeScale { get; }
        public float Pitch { get; }
        public bool AtImpact { get; }
        public float Delay { get; }

        public override string ToString() => Id + (AtImpact ? "@impact" : "") + (Delay > 0f ? "+" + Delay : "");
    }

    /// <summary>
    /// What <see cref="SfxTable.For"/> needs besides the event (IC-21f): the board's visibility when the step started (§1.6), the hero
    /// id, whether the event plays inside an attack clip (then hits sound at the impact) and whether the step was a continue.
    /// </summary>
    public sealed class SfxContext
    {
        /// <summary>Creature id → shown on the board when the step started (party members always). null → everything counts as seen.</summary>
        public Func<int, bool> CreatureShown;

        public int HeroId;

        /// <summary>The event belongs to an attack / skill clip (melee, bolt, beam, burst, self, summon).</summary>
        public bool InAttackClip;

        /// <summary>The step is the arrival of a continued run (no FloorEntered sound, §9.2 row 2).</summary>
        public bool Resumed;

        internal bool Shown(int id) => CreatureShown == null || CreatureShown(id);
    }

    /// <summary>
    /// PRESENTATION §9.2 event → effects — the only implementation (IC-21f; replaces IC-18 <c>SoundBoard.SfxFor</c>). 060 rows: 8
    /// (MoveUsed), 9 (AttackResolved, at the impact), 10 (HpChanged + the P-12 hero warning), 12 (StatusResisted), 15 (fainted), 46
    /// (CommandRejected) and, so the 11 legacy sounds keep playing, 2 (FloorEntered), 4 (hero step / swap — terrain footsteps P-38 are
    /// 064's: every hero step is <c>sfx_step</c>), 20 (level up), 24 (evolve), 25 (recruit), 29 (pickup), 31 (item use). 064 adds the
    /// rest. Catalogue ids are returned even while the data has only the legacy sounds — <see cref="SoundBoard.Resolve"/> picks the
    /// fallback. Only audible cues are returned (<see cref="IsAudible"/>).
    /// </summary>
    public static class SfxTable
    {
        /// <summary>P-12: warning sounds (and the hero faint instead of a warning).</summary>
        public const string HurtWarn = "sfx_hurt_warn", HurtCritical = "sfx_hurt_critical", Faint = "sfx_faint";

        /// <summary>P-08/§9.2 row 8 and 13: status texts and their sounds come 0.10 s after the impact.</summary>
        public const float StatusDelay = 0.10f;

        /// <summary>062 (P-24): boss moment sounds; the slain jingle starts 0.30 s into the defeat clip.</summary>
        public const string BossRoar = "sfx_boss_roar", BossPhase = "sfx_boss_phase", BossSlain = "sfx_boss_slain";
        public const float BossSlainDelay = 0.30f;

        /// <summary>P-15: a boss faints at pitch 0.70.</summary>
        public const float BossFaintPitch = 0.70f;

        private static readonly SfxCue[] None = new SfxCue[0];

        public static IReadOnlyList<SfxCue> For(GameEvent e, World w, SfxContext ctx)
        {
            if (e == null) return None;
            ctx = ctx ?? new SfxContext();
            var list = new List<SfxCue>(2);
            switch (e)
            {
                case FloorEnteredEvent f:
                    if (ctx.Resumed) break;
                    if (f.Floor <= 1) Add(list, new SfxCue("sfx_descend_deep", SfxGrade.Always), true, false);
                    else
                    {
                        Add(list, new SfxCue("sfx_stairs", SfxGrade.Always), true, false);
                        if (f.IsBoss || RegionStarts(w, f)) Add(list, new SfxCue("sfx_descend_deep", SfxGrade.Always), true, false);
                    }
                    break;
                case CreatureMovedEvent m when m.Id == ctx.HeroId:
                    if (m.How == MoveKind.Step) Add(list, new SfxCue("sfx_step", SfxGrade.Hero), true, true);
                    else if (m.How == MoveKind.Swap) Add(list, new SfxCue("sfx_swap", SfxGrade.Hero), true, true);
                    break;
                case MoveUsedEvent u:
                {
                    MoveDef def = MoveOf(w, u.MoveId);
                    string id = def == null || def.Shape == MoveShape.Melee ? "sfx_swing" : "sfx_cast_" + (def.ElementId ?? "plain");
                    Add(list, new SfxCue(id, SfxGrade.Visible), ctx.Shown(u.UserId), IsParty(w, u.UserId, ctx));
                    break;
                }
                case AttackResolvedEvent a:
                    Add(list, new SfxCue(HitId(a), SfxGrade.Visible, atImpact: ctx.InAttackClip),
                        ctx.Shown(a.UserId) || ctx.Shown(a.TargetId), IsParty(w, a.UserId, ctx) || IsParty(w, a.TargetId, ctx));
                    break;
                case HpChangedEvent h:
                    HpCues(list, h, w, ctx);
                    break;
                case StatusResistedEvent r when r.Reason == ResistReason.Immune || r.Reason == ResistReason.DazeImmune:
                    Add(list, new SfxCue("sfx_resist", SfxGrade.Visible, atImpact: ctx.InAttackClip, delay: ctx.InAttackClip ? StatusDelay : 0f),
                        ctx.Shown(r.Id), IsParty(w, r.Id, ctx));
                    break;
                case CreatureFaintedEvent f:
                {
                    bool boss = w != null && w.Content.TryGetSpecies(f.SpeciesId, out SpeciesDef sp) && sp.BossPhases.Count > 0;
                    Add(list, new SfxCue(Faint, SfxGrade.Visible, pitch: boss ? BossFaintPitch : 0f), ctx.Shown(f.Id), f.Side != Side.Wild);
                    break;
                }
                case LeveledUpEvent _:
                    Add(list, new SfxCue("sfx_level_up", SfxGrade.Hero), true, true);
                    break;
                case EvolvedEvent _:
                    Add(list, new SfxCue("sfx_evolve", SfxGrade.Hero), true, true);
                    break;
                case RecruitAttemptedEvent ra:
                    Add(list, new SfxCue(ra.Success ? "sfx_recruit_ok" : "sfx_recruit_fail", SfxGrade.Visible), ctx.Shown(ra.TargetId), true);
                    break;
                case ItemPickedUpEvent _:
                    Add(list, new SfxCue("sfx_pickup", SfxGrade.Hero), true, true);
                    break;
                case ItemUsedEvent iu:
                {
                    string id = null;
                    if (w != null && w.Content.TryGetItem(iu.ItemId, out ItemDef item))
                    {
                        if (item.Category == ItemCategory.Fruit) id = "sfx_use_fruit";
                        else if (item.Category == ItemCategory.Dew) id = "sfx_use_dew";
                        else if (item.Category == ItemCategory.Charm) id = "sfx_use_charm";
                    }
                    if (id != null) Add(list, new SfxCue(id, SfxGrade.Hero), true, true);
                    break;
                }
                case AiStateChangedEvent _ when SpiritDepths.Runtime.Gameplay.ClipPlanner.IsBossWake(e, w):
                    Add(list, new SfxCue(BossRoar, SfxGrade.Always), true, true);   // 062 P-24 wake
                    break;
                case BossPhaseChangedEvent _:
                    Add(list, new SfxCue(BossPhase, SfxGrade.Always), true, true);   // 062 P-24 phase 2
                    break;
                case BossDefeatedEvent _:
                    Add(list, new SfxCue(BossSlain, SfxGrade.Always, delay: BossSlainDelay), true, true);   // 062 P-24: 0.30 s into the clip
                    break;
                case CommandRejectedEvent _:
                    // Quiet rejections (F-027 4) never reach the player: the router does not enqueue them.
                    Add(list, new SfxCue("sfx_reject", SfxGrade.Ui), true, true);
                    break;
            }
            return list.Count == 0 ? (IReadOnlyList<SfxCue>)None : list;
        }

        /// <summary>V = the source or a target is seen, or a party member is involved; H, A, U = always.</summary>
        public static bool IsAudible(SfxCue cue, bool sourceVisible, bool partyInvolved) =>
            cue.Grade != SfxGrade.Visible || sourceVisible || partyInvolved;

        /// <summary>P-12 severity cap and floor.</summary>
        public const float MaxSeverity = 0.35f, MinSeverity = 0.05f;

        /// <summary>
        /// P-12: p = lost / max, q = remaining / max (0..1), s = min(0.35, 0.6 · p · (1 − q / 2)); s &lt; 0.05 → 0. maxHp ≤ 0 or
        /// lost ≤ 0 → 0. <c>ScreenFlash.HurtSeverity</c> is this.
        /// </summary>
        public static float HurtSeverity(int lost, int remaining, int maxHp)
        {
            if (maxHp <= 0 || lost <= 0) return 0f;
            float p = lost / (float)maxHp;
            float q = remaining / (float)maxHp;
            if (q < 0f) q = 0f;
            if (q > 1f) q = 1f;
            float s = Math.Min(MaxSeverity, 0.6f * p * (1f - q / 2f));
            return s < MinSeverity ? 0f : s;
        }

        /// <summary>§9.2 row 9: miss, 0 damage (block), strong, weak, normal.</summary>
        public static string HitId(AttackResolvedEvent a)
        {
            if (!a.Hit) return "sfx_miss";
            if (a.Damage <= 0) return "sfx_block";
            if (a.Effectiveness > 100) return "sfx_hit_strong";
            return a.Effectiveness < 100 ? "sfx_hit_weak" : "sfx_hit";
        }

        /// <summary>
        /// P-12 warning for a hero HP loss (s from <see cref="HurtSeverity"/>): s ≥ 0.25 → critical at min(1, 0.6 + s),
        /// 0.05 ≤ s &lt; 0.25 → warn at 0.4 + 2s, else none; a loss that faints the hero → none (the faint sound replaces it).
        /// </summary>
        public static bool TryHurtCue(int lost, int hpAfter, int maxHp, bool atImpact, out SfxCue cue)
        {
            cue = default;
            if (hpAfter <= 0) return false;
            float s = HurtSeverity(lost, hpAfter, maxHp);
            if (s <= 0f) return false;
            cue = s >= 0.25f
                ? new SfxCue(HurtCritical, SfxGrade.Hero, Math.Min(1f, 0.6f + s), atImpact: atImpact)
                : new SfxCue(HurtWarn, SfxGrade.Hero, 0.4f + 2f * s, atImpact: atImpact);
            return true;
        }

        private static void HpCues(List<SfxCue> list, HpChangedEvent h, World w, SfxContext ctx)
        {
            bool shown = ctx.Shown(h.Id), party = IsParty(w, h.Id, ctx);
            bool attack = ctx.InAttackClip && h.Cause == HpCause.Attack;
            if (!attack)
            {
                if (h.Delta < 0 && (h.Cause == HpCause.Burn || h.Cause == HpCause.Light))
                    Add(list, new SfxCue("sfx_dot", SfxGrade.Visible), shown, party);
                else if (h.Delta > 0 && (h.Cause == HpCause.Heal || h.Cause == HpCause.Dew || h.Cause == HpCause.Shrine))
                    Add(list, new SfxCue("sfx_heal", SfxGrade.Visible), shown, party);
            }
            if (h.Delta < 0 && h.Id == ctx.HeroId && TryHurtCue(-h.Delta, h.HpAfter, h.MaxHp, ctx.InAttackClip, out SfxCue warn))
                Add(list, warn, true, true);
        }

        private static void Add(List<SfxCue> list, SfxCue cue, bool sourceVisible, bool partyInvolved)
        {
            if (cue.Id != null && IsAudible(cue, sourceVisible, partyInvolved)) list.Add(cue);
        }

        private static bool IsParty(World w, int id, SfxContext ctx)
        {
            if (id == ctx.HeroId && id != 0) return true;
            Creature c = w?.Get(id);
            return c != null && c.Side != Side.Wild;
        }

        private static MoveDef MoveOf(World w, string moveId) =>
            w != null && moveId != null && w.Content.TryGetMove(moveId, out MoveDef d) ? d : null;

        private static bool RegionStarts(World w, FloorEnteredEvent f)
        {
            if (w == null || f.RegionId == null || !w.Content.TryGetRegion(f.RegionId, out RegionDef r) || r.Floors.Count == 0) return false;
            return r.Floors[0] == f.Floor;
        }
    }
}
