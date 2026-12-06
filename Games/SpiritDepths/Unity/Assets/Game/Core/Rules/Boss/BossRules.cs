using System;
using System.Collections.Generic;
using SpiritDepths.Core.Content;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Rules.Boss
{
    /// <summary>
    /// The boss slot (<see cref="RuleSet.Boss"/>, IC-10h, R-026): a registry script id → <see cref="IBossScript"/>
    /// ("moundmother", "bellcrab"). A boss's script is found by its species' <c>boss.script</c> id (species.json — equal to
    /// the species id in the content). Also the <see cref="IBehaviourCatalog"/> for <see cref="BehaviourKind.BossScript"/>
    /// (installed in <see cref="RuleSet.SubCatalogs"/>, so the content validator sees every script id).
    /// Stateless; fixed at construction.
    /// <para><see cref="TryScriptedAction"/>: the script's <see cref="IBossScript.TryAction"/> (no script → false).
    /// <see cref="OnDefeated"/>: BossDefeated(boss, species) → the script's <see cref="IBossScript.OnDefeated"/>.</para>
    /// </summary>
    public sealed class BossRules : IBossRules, IBehaviourCatalog
    {
        private readonly Dictionary<string, IBossScript> _scripts = new Dictionary<string, IBossScript>(StringComparer.Ordinal);

        public BossRules()
        {
            Register(new MoundmotherScript());
            Register(new BellcrabScript());
        }

        public bool Has(BehaviourKind kind, string id) => kind == BehaviourKind.BossScript && id != null && _scripts.ContainsKey(id);

        /// <summary>The script registered under <paramref name="scriptId"/>; none → null.</summary>
        internal IBossScript Find(string scriptId) =>
            scriptId != null && _scripts.TryGetValue(scriptId, out IBossScript s) ? s : null;

        /// <summary>The script of <paramref name="boss"/> (species boss.script, else the species id); not a boss or none → null.</summary>
        internal IBossScript ScriptOf(Creature boss)
        {
            if (boss == null || !boss.IsBoss) return null;
            return Find(boss.Species.BossScriptId ?? boss.SpeciesId);
        }

        public bool TryScriptedAction(World w, Creature boss)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (boss == null) throw new ArgumentNullException(nameof(boss));
            IBossScript script = ScriptOf(boss);
            return script != null && script.TryAction(w, boss);
        }

        public void OnDefeated(World w, Creature boss, Creature killer)
        {
            if (w == null) throw new ArgumentNullException(nameof(w));
            if (boss == null) throw new ArgumentNullException(nameof(boss));
            w.Emit(new BossDefeatedEvent(w.Now, boss.Id, boss.SpeciesId));
            ScriptOf(boss)?.OnDefeated(w, boss);
        }

        private void Register(IBossScript s) => _scripts.Add(s.SpeciesId, s);
    }
}
