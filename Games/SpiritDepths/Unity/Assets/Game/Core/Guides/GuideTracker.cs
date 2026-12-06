using System;
using System.Collections.Generic;
using SpiritDepths.Core.Events;
using SpiritDepths.Core.Session;
using SpiritDepths.Core.State;

namespace SpiritDepths.Core.Guides
{
    /// <summary>
    /// F-021 host observer (IC-15, installed by <c>GuidesInstall</c>): after every host step, each guide whose condition holds
    /// (<see cref="GuideConditions.Evaluate"/>) and that the profile has not seen yet is marked seen and announced with a
    /// <see cref="GuideTriggeredEvent"/> appended to the step result, in id order (G01 first — the UI shows them one by one,
    /// F-021 AC-06). Then the profile is written through the host's codec and store (seen guides survive the run, AC-01).
    /// Guides off (<c>Profile.GuidesEnabled</c> false) → nothing at all: no event, no record (AC-02).
    /// <para>Changes only the profile: the world, its time and its fingerprint stay as they were (AC-05). No log line is added
    /// (the "도움말" tab is built by the UI from the event's guide id and guides.json). Nothing on the step that ends the run
    /// (or leaves the hero at 0 HP). Stateless.</para>
    /// </summary>
    public sealed class GuideTracker : IStepObserver
    {
        public void OnStep(GameHost host, GameSession s, StepResult r)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (r == null) throw new ArgumentNullException(nameof(r));
            Profile p = host.Profile;
            if (s == null || p == null || !p.GuidesEnabled) return;
            // The step that ends the run (or leaves the hero at 0 HP) shows the result screen, not guides (review 013 W-2):
            // G12 "rest to recover" or G04 would only be used up there.
            Creature hero = s.World.Hero;
            if (s.World.Run.Ended || hero == null || hero.Hp <= 0) return;
            IReadOnlyList<string> ids = GuideConditions.Evaluate(host, s, r);
            bool any = false;
            for (int i = 0; i < ids.Count; i++)
            {
                if (!p.MarkGuideSeen(ids[i])) continue;
                r.Append(new GuideTriggeredEvent(s.World.Now, ids[i]));
                any = true;
            }
            if (!any) return;
            string json = host.Persistence.EncodeProfile(p);
            if (json != null) host.Store.WriteProfile(json);
        }
    }
}
