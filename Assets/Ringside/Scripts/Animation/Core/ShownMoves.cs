using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Animation
{
    /// <summary>
    /// What each wrestler has shown in this match, by the label the viewer reads. A move that can be shown several ways
    /// (<see cref="Balance.PixelMoveVariants"/>) takes the one this wrestler has shown least, so nobody does the same thing all night.
    /// Same match, same picks: it never touches the simulator's dice.
    /// </summary>
    public sealed class ShownMoves
    {
        readonly Dictionary<string, int>[] _count = { new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>() };
        readonly Dictionary<string, string> _picked = new Dictionary<string, string>();

        /// <summary>Times this wrestler has shown what this sequence is labelled.</summary>
        public int Times(int slot, string sequence)
        {
            string label = MoveCaptions.For(sequence);
            return label != null && slot >= 0 && slot < 4 && _count[slot].TryGetValue(label, out int n) ? n : 0;
        }

        /// <summary>Everything this wrestler has shown: label and times.</summary>
        public IReadOnlyDictionary<string, int> By(int slot) => _count[slot];

        public void Note(int slot, string sequence)
        {
            string label = MoveCaptions.For(sequence);
            if (label == null || slot < 0 || slot > 3) return;
            _count[slot].TryGetValue(label, out int n);
            _count[slot][label] = n + 1;
        }

        /// <summary>A wrestling clinic: a rest hold is a real hold on the mat or on the neck, never one more tie-up.</summary>
        public bool RealHolds;

        double HoldWeight(string simMove, string seq) => !RealHolds || simMove != "Grapple" ? 1.0 : seq == simMove ? 0.0 : ExtraMoves.TargetHeld(seq) ? Balance.ShownClinicHoldWeight : 1.0;

        /// <summary>The sequence to show. Asked twice for one event (the booth, then the stage), it answers the same.</summary>
        /// <param name="works">The part of the other man this move is meant to hurt: a move that goes for it is likelier.</param>
        /// <param name="canStage">Whether a sequence's set-up is possible where the pair are now.</param>
        public string Pick(string simMove, Archetype archetype, int tick, int actor, Func<MoveSetup, bool> canStage, BodyPart works = BodyPart.None)
        {
            if (simMove == null) return null;
            string key = tick + ":" + actor + ":" + simMove;
            if (_picked.TryGetValue(key, out var had) && canStage(ExtraMoves.SetupFor(had))) return had;
            return _picked[key] = MoveVariants.Pick(simMove, archetype, tick, actor,
                seq => seq != simMove && !canStage(ExtraMoves.SetupFor(seq)) ? 0 : HoldWeight(simMove, seq) * Math.Pow(Balance.ShownAgainWeight, Times(actor, seq)) * (works != BodyPart.None && ExtraMoves.Works(seq) == works ? Balance.WorksThePartWeight : 1));
        }
    }
}
