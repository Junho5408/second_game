using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Map;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;
using SpiritDepths.Core.Util;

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

        /// <summary>064: the event belongs to a throw clip (its landing and shatter sound at the impact = the landing).</summary>
        public bool InThrowClip;

        /// <summary>The step is the arrival of a continued run (no FloorEntered sound, §9.2 row 2).</summary>
        public bool Resumed;

        /// <summary>064: cell → in party vision when the step started (§1.6, cell rows of §9.2). null → every cell counts as seen.</summary>
        public Func<Pos, bool> CellShown;

        /// <summary>064 (review W-3): the event belongs to a trap clip with an impact (the HP loss shows at its 0.05 s impact, P-35) —
        /// the hero's hurt warning waits for it.</summary>
        public bool InTrapClip;

        /// <summary>064 (review W-2): the delay of a revive's sound — the faint part of the hero's lamp revive clip (0.30 s, scaled like
        /// the clip under fast moves); 0 when the revive clip has no faint part.</summary>
        public float ReviveDelay;

        /// <summary>064: the whole step the event belongs to (once-per-step rules: level up per creature, the alert, the trampled
        /// grass under a footstep). null → each event on its own.</summary>
        public StepResult Step;

        internal bool Shown(int id) => CreatureShown == null || CreatureShown(id);

        internal bool Seen(Pos p) => CellShown == null || CellShown(p);
    }

    /// <summary>
    /// PRESENTATION §9.2 event → effects — the only implementation (IC-21f; replaces IC-18 <c>SoundBoard.SfxFor</c>). All 49 rows (060
    /// rows 8, 9, 10, 12, 15, 46; 062 rows 18 boss wake, 43, 44; 064 the rest, P-38): rows without a sound return nothing. Three rows
    /// play elsewhere: 22 / 35 (the choice window's <c>sfx_ui_open</c>, P-62 — GameApp's window sounds) and 45 (<c>sfx_run_lost</c>, the
    /// defeat stage, P-23). Catalogue ids are returned even while the data has only the legacy sounds — <see cref="SoundBoard.Resolve"/>
    /// picks the fallback. Only audible cues are returned (<see cref="IsAudible"/>; V rows: the creature or cell was shown when the step
    /// started, or a party member is involved).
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
                case CreatureMovedEvent m when m.Id == ctx.HeroId && (m.How == MoveKind.Step || m.How == MoveKind.Swap):
                    if (m.How == MoveKind.Step) Add(list, new SfxCue(StepSound(w, m.To, ctx.Step), SfxGrade.Hero), true, true);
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
                case LeveledUpEvent lu when FirstLevelUp(lu, ctx.Step):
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
                // ---- 064 rows (§9.2)
                case CreatureSpawnedEvent sp:
                    Add(list, new SfxCue(sp.Reason == SpawnReason.Summon ? "sfx_summon" : "sfx_spawn", SfxGrade.Visible), ctx.Seen(sp.Cell),
                        sp.Side != Side.Wild);
                    break;
                case CreatureMovedEvent t when t.How == MoveKind.Teleport:
                    Add(list, new SfxCue("sfx_teleport", SfxGrade.Visible), ctx.Seen(t.From) || ctx.Seen(t.To), IsParty(w, t.Id, ctx));
                    break;
                case DoorChangedEvent d:
                    Add(list, new SfxCue(d.Open ? "sfx_door_open" : "sfx_door_close", SfxGrade.Visible), ctx.Seen(d.Cell), false);
                    break;
                case TileChangedEvent tc when tc.NewTile == Tile.SpringDry || tc.NewTile == Tile.StairsDown:
                    Add(list, new SfxCue(tc.NewTile == Tile.SpringDry ? "sfx_spring" : "sfx_stairs_appear", SfxGrade.Visible), ctx.Seen(tc.Cell), false);
                    break;
                case StatusAppliedEvent sa:
                {
                    string id = StatusSound(sa.StatusId);
                    if (id == null) break;
                    Add(list, new SfxCue(id, SfxGrade.Visible, sa.Restarted ? RestartedVolume : 1f, atImpact: ctx.InAttackClip,
                        delay: ctx.InAttackClip ? StatusDelay : 0f), ctx.Shown(sa.Id), IsParty(w, sa.Id, ctx));
                    break;
                }
                case StatusRemovedEvent sr when IsParty(w, sr.Id, ctx):
                    Add(list, new SfxCue("sfx_status_off", SfxGrade.Hero), true, true);
                    break;
                case CreatureRevivedEvent rv:
                    Add(list, new SfxCue("sfx_revive", SfxGrade.Visible, delay: ctx.ReviveDelay > 0f ? ctx.ReviveDelay : 0f), ctx.Shown(rv.Id),
                        IsParty(w, rv.Id, ctx));
                    break;
                case CreatureRemovedEvent rm when rm.Reason == RemovalReason.SummonDispelled:
                    Add(list, new SfxCue("sfx_dispel", SfxGrade.Visible), ctx.Shown(rm.Id), false);
                    break;
                case AiStateChangedEvent ai when IsAlert(ai, w, ctx) && FirstAlert(ai, w, ctx):
                    Add(list, new SfxCue("sfx_alert", SfxGrade.Visible), true, false);
                    break;
                case MoveLearnedEvent _:
                    Add(list, new SfxCue("sfx_learn", SfxGrade.Hero), true, true);
                    break;
                case AllyReleasedEvent _:
                    Add(list, new SfxCue("sfx_release", SfxGrade.Hero), true, true);
                    break;
                case PartyModeChangedEvent _:
                case FocusChangedEvent _:
                    Add(list, new SfxCue("sfx_ui_soft", SfxGrade.Ui), true, true);
                    break;
                case ItemPlacedEvent ip when ip.Reason != PlaceReason.Thrown:
                    Add(list, LandCue(w, ip.Cell, false, DropLandDelay), ctx.Seen(ip.Cell), false);
                    break;
                case ItemThrownEvent th:
                    Add(list, new SfxCue("sfx_throw", SfxGrade.Hero), true, true);
                    Add(list, LandCue(w, th.Landing, true, 0f), true, true);
                    break;
                case ItemShatteredEvent sh:
                    Add(list, new SfxCue("sfx_shatter", SfxGrade.Visible, atImpact: ctx.InThrowClip), ctx.Seen(sh.Center), false);
                    break;
                case ItemIdentifiedEvent idf:
                    Add(list, new SfxCue("sfx_identify", SfxGrade.Hero, idf.ByElimination ? EliminationVolume : 1f), true, true);
                    break;
                case KnotChangedEvent _:
                    Add(list, new SfxCue("sfx_knot", SfxGrade.Hero), true, true);
                    break;
                case LightChangedEvent lc when lc.Crossed:
                    Add(list, new SfxCue(lc.Band == LightBand.Out ? "sfx_light_out" : lc.Band == LightBand.Dim ? "sfx_light_dim" : "sfx_light_up",
                        SfxGrade.Hero), true, true);
                    break;
                case TrapTriggeredEvent tt:
                    Add(list, new SfxCue("sfx_trap", SfxGrade.Visible), ctx.Seen(tt.Cell), IsParty(w, tt.CreatureId, ctx));
                    break;
                case TrapRevealedEvent tr when tr.Reason != RevealReason.Trigger:
                    Add(list, new SfxCue("sfx_secret", SfxGrade.Visible), ctx.Seen(tr.Cell), false);
                    break;
                case SecretDoorRevealedEvent sd:
                    Add(list, new SfxCue("sfx_secret", SfxGrade.Visible), ctx.Seen(sd.Cell), false);
                    break;
                case MapRevealedEvent _:
                    Add(list, new SfxCue("sfx_map_reveal", SfxGrade.Hero), true, true);
                    break;
                case AlarmRaisedEvent _:
                    Add(list, new SfxCue("sfx_alarm", SfxGrade.Always), true, true);
                    break;
                case GuideTriggeredEvent _:
                    Add(list, new SfxCue("sfx_ui_toast", SfxGrade.Ui), true, true);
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

        /// <summary>064: a restarted status sounds at × 0.6 (§9.2 row 11); an item known by elimination × 0.6 (row 34).</summary>
        public const float RestartedVolume = 0.6f, EliminationVolume = 0.6f;

        /// <summary>064 (P-36): a dropped item lands 0.27 s after its drop starts; a landing on water is <c>sfx_step_water</c> at pitch 1.2.</summary>
        public const float DropLandDelay = 0.27f, WaterLandPitch = 1.2f;

        /// <summary>P-29 table: the sound of a status being applied; unknown → null.</summary>
        public static string StatusSound(string statusId)
        {
            switch (statusId)
            {
                case "burn": return "sfx_status_burn";
                case "icebound": return "sfx_status_ice";
                case "soaked": return "sfx_status_soak";
                case "asleep": return "sfx_status_sleep";
                case "dazed":
                case "slowed":
                case "scared": return "sfx_status_bad";
                case "empowered":
                case "guarded":
                case "hasted":
                case "regrowth": return "sfx_status_good";
                default: return null;
            }
        }

        /// <summary>
        /// P-38 footsteps by the arrival tile: short grass <c>sfx_step_grass</c>, tall grass <c>sfx_step_trample</c> (also when this step
        /// trampled it to short grass — <paramref name="step"/> has the TileChanged), water <c>sfx_step_water</c>, ash <c>sfx_step_ash</c>,
        /// anything else (floor, door, stairs, springs) <c>sfx_step</c>.
        /// </summary>
        public static string StepSound(World w, Pos to, StepResult step)
        {
            if (step != null)
            {
                foreach (GameEvent e in step.Events)
                {
                    if (e is TileChangedEvent tc && tc.Cell == to && tc.NewTile == Tile.ShortGrass) return "sfx_step_trample";
                }
            }
            if (w?.Floor == null || !w.Floor.Grid.InBounds(to)) return "sfx_step";
            switch (w.Floor.Grid[to])
            {
                case Tile.ShortGrass: return "sfx_step_grass";
                case Tile.TallGrass: return "sfx_step_trample";
                case Tile.Water: return "sfx_step_water";
                case Tile.Ash: return "sfx_step_ash";
                default: return "sfx_step";
            }
        }

        private static SfxCue LandCue(World w, Pos cell, bool atImpact, float delay)
        {
            bool water = w?.Floor != null && w.Floor.Grid.InBounds(cell) && w.Floor.Grid[cell] == Tile.Water;
            return water
                ? new SfxCue("sfx_step_water", SfxGrade.Visible, 1f, WaterLandPitch, atImpact, delay)
                : new SfxCue("sfx_item_land", SfxGrade.Visible, 1f, 0f, atImpact, delay);
        }

        /// <summary>§9.2 row 18: a wild turning to Hunting from another state, shown when the step started; a boss's first wake roars instead.</summary>
        private static bool IsAlert(AiStateChangedEvent ai, World w, SfxContext ctx) =>
            SpiritDepths.Runtime.Gameplay.ClipPlanner.IsNotice(ai) && ctx.Shown(ai.Id) && !SpiritDepths.Runtime.Gameplay.ClipPlanner.IsBossWake(ai, w);

        /// <summary>At most one alert per step: this is the step's first audible alert.</summary>
        private static bool FirstAlert(AiStateChangedEvent ai, World w, SfxContext ctx)
        {
            if (ctx.Step == null) return true;
            foreach (GameEvent e in ctx.Step.Events)
            {
                if (e is AiStateChangedEvent other && IsAlert(other, w, ctx)) return ReferenceEquals(other, ai);
            }
            return true;
        }

        /// <summary>§9.2 row 20 / P-33 AC-04: one level-up sound per creature per step.</summary>
        private static bool FirstLevelUp(LeveledUpEvent lu, StepResult step)
        {
            if (step == null) return true;
            foreach (GameEvent e in step.Events)
            {
                if (e is LeveledUpEvent other && other.Id == lu.Id) return ReferenceEquals(other, lu);
            }
            return true;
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
            if (h.Delta < 0 && h.Id == ctx.HeroId && TryHurtCue(-h.Delta, h.HpAfter, h.MaxHp, ctx.InAttackClip || ctx.InTrapClip, out SfxCue warn))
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
