using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>The player's own match this week, as shown before they choose what to do with the week.</summary>
    public sealed class WeekCard
    {
        public string PromotionName = "";
        /// <summary>Both empty when the night is a surprise.</summary>
        public string OpponentId = "", OpponentName = "";
        public bool IsTitle, IsDefence, IsTag, IsGrudge, IsTournament, IsBigShow, IsFinal;
        public string Label = "";
    }

    public sealed partial class CareerManager
    {
        string _cardKey;
        WeekCard _card;

        /// <summary>
        /// The match waiting this week if the player trains (no offer taken); null when there is none. Found by playing the
        /// week on a copy of the career, so nothing here changes and the week itself books the same match.
        /// </summary>
        public WeekCard CardThisWeek()
        {
            if (_pending != null) return CardOf(_pending);
            if (IsInjured || PendingFall != null) return null;
            string key = _s.Week + ":" + _s.History.Count + ":" + _s.Events.Count + ":" + _s.Offers.Count + ":" + _s.Player.TierPopularity[_s.Player.Tier];
            if (key == _cardKey) return _card;

            var copy = (CareerSave)DeepCopy(_s, new Dictionary<object, object>(ReferenceComparer.Instance));
            copy.SimpleMode = false;
            var dry = Load(copy, new CareerOptions { InteractiveMatches = true });
            dry.ForcedOpponentId = ForcedOpponentId;
            dry.Perform(CanTrainSomething(out var stat) ? CareerAction.Train(stat) : CareerAction.Presence());
            _cardKey = key;
            _card = dry.PendingMatch == null ? null : dry.CardOf(dry.PendingMatch);
            return _card;
        }

        bool CanTrainSomething(out StatType weakest)
        {
            weakest = StatType.Power;
            int lo = int.MaxValue;
            foreach (StatType st in Enum.GetValues(typeof(StatType)))
                if (_s.Player.Stat(st) < TrainCap(_s, st) && _s.Player.Stat(st) < lo) { lo = _s.Player.Stat(st); weakest = st; }
            return lo != int.MaxValue;
        }

        WeekCard CardOf(PendingMatch pm)
        {
            var card = new WeekCard
            {
                PromotionName = PresetWrestlers.Promotion(string.IsNullOrEmpty(pm.PromotionId) ? _s.HomePromotionId : pm.PromotionId)?.Name ?? "",
                OpponentId = pm.OpponentId ?? "", OpponentName = pm.OpponentName ?? "", Label = pm.Label ?? "",
                IsTitle = pm.IsTitleMatch, IsDefence = pm.IsTitleMatch && pm.PlayerIsChampion, IsTag = pm.IsTag,
                IsGrudge = pm.IsGrudge, IsTournament = pm.IsTournament, IsBigShow = pm.IsBigShow, IsFinal = pm.IsFinalMatch,
            };
            if (pm.IsShowdown) { card.OpponentId = ""; card.OpponentName = ""; card.Label = ""; }
            return card;
        }

        /// <summary>A save is plain data (fields, lists, arrays): copy all of it, keeping shared objects shared.</summary>
        static object DeepCopy(object o, Dictionary<object, object> done)
        {
            if (o == null) return null;
            var type = o.GetType();
            if (type.IsPrimitive || type.IsEnum || o is string) return o;
            if (done.TryGetValue(o, out var had)) return had;
            if (o is Array array)
            {
                var copyArray = (Array)array.Clone();
                done[o] = copyArray;
                for (int i = 0; i < array.Length; i++) copyArray.SetValue(DeepCopy(array.GetValue(i), done), i);
                return copyArray;
            }
            if (o is IList list)
            {
                var copyList = (IList)Activator.CreateInstance(type);
                done[o] = copyList;
                foreach (var item in list) copyList.Add(DeepCopy(item, done));
                return copyList;
            }
            var copy = Clone.Invoke(o, null);
            done[o] = copy;
            for (var t = type; t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    f.SetValue(copy, DeepCopy(f.GetValue(o), done));
            return copy;
        }

        static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
