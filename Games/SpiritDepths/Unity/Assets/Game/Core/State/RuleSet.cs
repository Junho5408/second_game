using System;
using System.Collections.Generic;
using SpiritDepths.Core.Commands;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>
    /// Extension points through which earlier modules call later ones (IC-08, ARCHITECTURE §3.2). Built once, filled by the
    /// install partials, then <see cref="Freeze"/>d; a frozen RuleSet is immutable and may be shared by many sessions
    /// (behaviour objects are stateless). Also the <see cref="IBehaviourCatalog"/> the content validator asks.
    /// </summary>
    public sealed class RuleSet : IBehaviourCatalog
    {
        private readonly FreezableList<ITimePhase> _timePhases = new FreezableList<ITimePhase>("TimePhases");
        private readonly FreezableList<IStatModifierSource> _statSources = new FreezableList<IStatModifierSource>("StatSources");
        private readonly FreezableList<IMovementListener> _movementListeners = new FreezableList<IMovementListener>("MovementListeners");
        private readonly FreezableList<IDamageListener> _damageListeners = new FreezableList<IDamageListener>("DamageListeners");
        private readonly FreezableList<IKillReward> _killRewards = new FreezableList<IKillReward>("KillRewards");
        private readonly FreezableList<IBehaviourCatalog> _subCatalogs = new FreezableList<IBehaviourCatalog>("SubCatalogs");

        private readonly FreezableDictionary<CommandKind, ICommandHandler> _commandHandlers =
            new FreezableDictionary<CommandKind, ICommandHandler>("CommandHandlers", null);
        private readonly FreezableDictionary<string, IAiBrain> _brains =
            new FreezableDictionary<string, IAiBrain>("Brains", StringComparer.Ordinal);
        private readonly FreezableDictionary<string, IMoveEffect> _moveEffects =
            new FreezableDictionary<string, IMoveEffect>("MoveEffects", StringComparer.Ordinal);
        private readonly FreezableDictionary<string, IItemEffect> _itemEffects =
            new FreezableDictionary<string, IItemEffect>("ItemEffects", StringComparer.Ordinal);

        private readonly List<string> _installed = new List<string>();

        private ICombatRules _combat = new NullCombatRules();
        private IStatusRules _status = new NullStatusRules();
        private IFloorBuilder _floors = new NullFloorBuilder();
        private IGrowthRules _growth = new NullGrowthRules();
        private IReviver _reviver = new NullReviver();
        private IBossRules _boss = new NullBossRules();

        private RuleSet()
        {
            InstalledModules = _installed.AsReadOnly();
        }

        /// <summary>All slots at their Null defaults, all lists and registries empty, not frozen.</summary>
        public static RuleSet CreateBare() => new RuleSet();

        public bool Frozen { get; private set; }

        /// <summary>Stable-sorts the ordered lists by Order, then locks everything. Later changes (slots, lists, registries,
        /// MarkInstalled) → <see cref="InvalidOperationException"/>. Calling Freeze twice is allowed (no-op).</summary>
        public void Freeze()
        {
            if (Frozen) return;
            _timePhases.Freeze(p => p.Order);
            _statSources.Freeze(s => s.Order);
            _movementListeners.Freeze(l => l.Order);
            _damageListeners.Freeze(l => l.Order);
            _killRewards.Freeze(k => k.Order);
            _subCatalogs.Freeze(null);
            _commandHandlers.Freeze();
            _brains.Freeze();
            _moveEffects.Freeze();
            _itemEffects.Freeze();
            Frozen = true;
        }

        // ---- single slots (default = Null implementation; null assignment → ArgumentNullException) ----

        /// <summary>P05. Null: Bump → InvalidOperationException("combat not installed"), ApplyDamage only lowers HP.</summary>
        public ICombatRules Combat { get => _combat; set => _combat = SetSlot(value); }

        /// <summary>P05. Null: no forced wait, cost 100, Apply only adds the instance.</summary>
        public IStatusRules Status { get => _status; set => _status = SetSlot(value); }

        /// <summary>P07 (P04 installs FallbackFloorBuilder). Bare: SetupRun no-op, Build → InvalidOperationException.</summary>
        public IFloorBuilder Floors { get => _floors; set => _floors = SetSlot(value); }

        /// <summary>P08 (AD-31). Null: GiveExp → InvalidOperationException("growth not installed"), ProcessLearnQueue no-op.</summary>
        public IGrowthRules Growth { get => _growth; set => _growth = SetSlot(value); }

        /// <summary>P09. Null: false.</summary>
        public IReviver Reviver { get => _reviver; set => _reviver = SetSlot(value); }

        /// <summary>P10. Null: no scripted action, OnDefeated does nothing.</summary>
        public IBossRules Boss { get => _boss; set => _boss = SetSlot(value); }

        // ---- ordered lists (Order ascending after Freeze) ----

        public IList<ITimePhase> TimePhases => _timePhases;

        public IList<IStatModifierSource> StatSources => _statSources;

        public IList<IMovementListener> MovementListeners => _movementListeners;

        public IList<IDamageListener> DamageListeners => _damageListeners;

        public IList<IKillReward> KillRewards => _killRewards;

        // ---- registries ----

        public IDictionary<CommandKind, ICommandHandler> CommandHandlers => _commandHandlers;

        /// <summary>"ally", "wild", "boss".</summary>
        public IDictionary<string, IAiBrain> Brains => _brains;

        /// <summary>MoveEffectDef.Type → behaviour.</summary>
        public IDictionary<string, IMoveEffect> MoveEffects => _moveEffects;

        /// <summary>ItemId → behaviour.</summary>
        public IDictionary<string, IItemEffect> ItemEffects => _itemEffects;

        /// <summary>Module-internal registries (statuses, traps, painters, boss scripts) reported to the validator.</summary>
        public IList<IBehaviourCatalog> SubCatalogs => _subCatalogs;

        /// <summary>MoveEffect / ItemEffect: the registries above; any kind: also every sub-catalog.</summary>
        public bool Has(BehaviourKind kind, string id)
        {
            if (id == null) return false;
            if (kind == BehaviourKind.MoveEffect && _moveEffects.ContainsKey(id)) return true;
            if (kind == BehaviourKind.ItemEffect && _itemEffects.ContainsKey(id)) return true;
            for (int i = 0; i < _subCatalogs.Count; i++)
            {
                if (_subCatalogs[i].Has(kind, id)) return true;
            }
            return false;
        }

        // ---- install markers (AD-23) ----

        /// <summary>Installed module names in install order.</summary>
        public IReadOnlyList<string> InstalledModules { get; }

        /// <summary>Same name twice or after Freeze → <see cref="InvalidOperationException"/>.</summary>
        public void MarkInstalled(string module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            if (Frozen) throw new InvalidOperationException("RuleSet is frozen: cannot mark '" + module + "' installed");
            for (int i = 0; i < _installed.Count; i++)
            {
                if (string.Equals(_installed[i], module, StringComparison.Ordinal))
                    throw new InvalidOperationException("module '" + module + "' is already installed");
            }
            _installed.Add(module);
        }

        private T SetSlot<T>(T value) where T : class
        {
            if (Frozen) throw new InvalidOperationException("RuleSet is frozen: slots cannot change");
            return value ?? throw new ArgumentNullException(nameof(value));
        }
    }
}
