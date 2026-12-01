using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SpiritDepths.Core.Content;

namespace SpiritDepths.Core.State
{
    /// <summary>Unidentified names and identified kinds (R-023, DS-20 "identify"). Lists are in item definition order.</summary>
    public sealed class IdentifyState
    {
        private readonly ContentDb _content;
        private readonly Dictionary<string, string> _assigned = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _identified = new HashSet<string>(StringComparer.Ordinal);
        private IReadOnlyList<string> _identifiedView;

        internal IdentifyState(ContentDb content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            AssignedName = new ReadOnlyDictionary<string, string>(_assigned);
        }

        /// <summary>Dew/charm ItemId → colour/glyph ID (serialized in item definition order).</summary>
        public IReadOnlyDictionary<string, string> AssignedName { get; }

        /// <summary>Always true for items that are not unidentified kinds (and for unknown IDs).</summary>
        public bool IsIdentified(string itemId)
        {
            if (itemId == null) return false;
            if (!_content.TryGetItem(itemId, out ItemDef def) || !def.Unidentified) return true;
            return _identified.Contains(itemId);
        }

        /// <summary>Identified unidentified-kind items, item definition order.</summary>
        public IReadOnlyList<string> IdentifiedIds
        {
            get
            {
                // Cached until the next Identify (review W6: no allocation per read).
                if (_identifiedView != null) return _identifiedView;
                var list = new List<string>();
                foreach (ItemDef d in _content.ItemList)
                {
                    if (d.Unidentified && _identified.Contains(d.Id)) list.Add(d.Id);
                }
                _identifiedView = list.AsReadOnly();
                return _identifiedView;
            }
        }

        internal void Assign(string itemId, string nameId)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (nameId == null) throw new ArgumentNullException(nameof(nameId));
            _assigned[itemId] = nameId;
        }

        /// <summary>Marks a kind identified. Items that are not unidentified kinds are ignored (they are always identified).</summary>
        internal void Identify(string itemId)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (_content.TryGetItem(itemId, out ItemDef def) && def.Unidentified && _identified.Add(itemId)) _identifiedView = null;
        }

        internal ContentDb Content => _content;
    }
}
