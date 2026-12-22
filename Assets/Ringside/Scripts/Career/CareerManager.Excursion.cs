using System;
using System.Collections.Generic;
using Ringside.Sim;
using Ringside.World;

namespace Ringside.Career
{
    /// <summary>
    /// EXCURSION: a Young Lion who graduates is offered a learning tour abroad. No home offers while away, tougher
    /// opponents, losses cost nothing. They come back stronger and choose who they are now: a new nickname, finisher,
    /// colours and specialty, or the same as before. Tunables: Balance.Excursion.cs.
    /// </summary>
    public sealed partial class CareerManager
    {
        public bool IsOnExcursion => _s.Excursion.Active;

        void OfferExcursion()
        {
            AddEvent(CareerEventKind.ExcursionOffer, "An Excursion Abroad",
                "The dojo wants to send " + _s.Player.Name + " overseas to learn: " + Balance.ExcursionWeeks + " weeks, far from the home crowd.",
                new[] { Opt("Go abroad", "No home offers until you're back. Tougher opponents, and you come home changed."), Opt("Stay home", "Take bookings here right away.") }, 1, "");
        }

        void StartExcursion()
        {
            var x = _s.Excursion;
            x.Active = true;
            x.EndWeek = _s.Week + Balance.ExcursionWeeks;
            VacatePlayerTitles("excursion"); // nobody defends a belt from the other side of the world
            _s.Offers.Clear();
            _s.Tournament = new TournamentState();
            _s.TournamentInvite = "";
            Log("EXCURSION", _s.Player.Name + " leaves on excursion. Nobody at home will see them for " + Balance.ExcursionWeeks + " weeks.");
        }

        PendingMatch PlanExcursion(Random rng, PromotionDef home)
        {
            // The foreign locker room is a step up: the next tier's roster.
            var abroad = PresetWrestlers.PromotionsAt(1)[0];
            var recent = RecentOpponentIds(Balance.OpponentRecentAvoid);
            var pool = _s.World.Available(abroad.Id);
            pool.RemoveAll(n => n.Id == _s.Rival.NpcId);
            var fresh = pool.FindAll(n => !recent.Contains(n.Id));
            if (fresh.Count > 0) pool = fresh;
            var opp = pool.Count > 0 ? pool[rng.Next(pool.Count)] : PickOpponent(rng, abroad.Id);
            var pm = PlanSingles(rng, home, opp, Stakes.Standard, MatchKind.Singles, Balance.LabelExcursion);
            pm.IsExcursion = true;
            pm.Config.Venue = ArenaVenue.Overseas;
            pm.ArenaName = pm.Config.ArenaName = Balance.ExcursionArena;
            return pm;
        }

        void AfterExcursionMatch(bool won, double stars)
        {
            var x = _s.Excursion;
            x.Matches++;
            if (won) x.Wins++;
            x.TotalStars += stars;
        }

        void ExcursionClock()
        {
            if (_s.Excursion.Active && _s.Week + 1 >= _s.Excursion.EndWeek) ReturnFromExcursion();
        }

        void ReturnFromExcursion()
        {
            var x = _s.Excursion;
            var p = _s.Player;
            x.Active = false; x.Done = true;
            double avg = x.Matches > 0 ? x.TotalStars / x.Matches : 0;
            int gain = (int)Math.Round(Balance.ExcursionStatBase + avg * Balance.ExcursionStatPerStar);
            foreach (StatType st in Enum.GetValues(typeof(StatType))) Learn(st, gain);
            AddPopularity(Balance.ExcursionReturnPopularity);
            AddNotable("excursion:done");
            Log("RETURN", p.Name + " is back from excursion: " + x.Wins + "-" + (x.Matches - x.Wins) + " abroad, +" + gain + " to every stat.");
            OfferNewIdentity();
        }

        /// <summary>Raise a stat by up to <paramref name="gain"/>, never past the next tier's training cap (and never lowering it).</summary>
        void Learn(StatType st, int gain)
        {
            var p = _s.Player;
            int cap = Balance.ArchetypeCap(Math.Min(Balance.MaxTier, p.Tier + 1), (int)p.Archetype, (int)st);
            p.SetStat(st, Math.Max(p.Stat(st), Math.Min(cap, p.Stat(st) + gain)));
        }

        // Personas: what they call themselves now and what they sharpened. The index is stored in the event.
        static readonly string[] PersonaTitles = { "The showman", "The ace", "The wrecking ball" };
        static readonly StatType[][] PersonaStats =
        {
            new[] { StatType.Charisma, StatType.Speed }, new[] { StatType.Stamina, StatType.Toughness }, new[] { StatType.Power, StatType.Toughness },
        };

        void OfferNewIdentity()
        {
            var p = _s.Player;
            var rng = CareerRng.For(_s.Seed, _s.Week, CareerRng.StreamEvents, 57);
            var nicks = new List<string>(PresetWrestlers.Nicknames);
            nicks.Remove(p.Nickname);
            var finishers = new List<string>(PresetWrestlers.FinishersFor(p.FinisherType));
            finishers.Remove(p.FinisherName);
            var options = new List<EventOption>();
            var picks = new List<string>();
            for (int i = 0; i < PersonaTitles.Length; i++)
            {
                string nick = Take(rng, nicks), finisher = Take(rng, finishers);
                picks.Add(nick + "|" + finisher + "|" + rng.Next(1000) + "|" + rng.Next(1000));
                options.Add(Opt("\u201C" + nick + "\u201D", PersonaTitles[i] + ": new colours, finisher " + finisher + ", +" + Balance.ExcursionPersonaStatBonus
                    + " " + PersonaStats[i][0] + " and " + PersonaStats[i][1] + "."));
            }
            options.Add(Opt("Come back as yourself", "Same name, same finisher, same colours."));
            AddEvent(CareerEventKind.ExcursionReturn, "The Return", "The lights go out. Who steps through the curtain?",
                options.ToArray(), options.Count - 1, string.Join(";", picks));
        }

        static string Take(Random rng, List<string> from)
        {
            int i = rng.Next(from.Count);
            string s = from[i];
            from.RemoveAt(i);
            return s;
        }

        void TakeNewIdentity(CareerEvent e, int idx)
        {
            var picks = e.SubjectId.Split(';');
            if (idx < 0 || idx >= picks.Length) return;
            var parts = picks[idx].Split('|');
            if (parts.Length < 4) return;
            var p = _s.Player;
            p.Nickname = parts[0];
            p.FinisherName = parts[1];
            var look = p.Look ?? new LookChoice();
            // Keep the face and body; change the gear.
            if (!look.Custom) { int v = ((p.LookVariant % 6) + 6) % 6; look.Skin = v; look.Hair = v; look.Head = v % 5; look.Body = 0; } // 0 = automatic build
            look.Custom = true;
            int.TryParse(parts[2], out int a);
            int.TryParse(parts[3], out int b);
            look.Primary = a; look.Secondary = a % 12 == b % 12 ? b + 5 : b; look.Gear = b % 5; look.CustomPads = false;
            p.Look = look;
            foreach (var st in PersonaStats[idx]) Learn(st, Balance.ExcursionPersonaStatBonus);
            Log("PERSONA", p.Name + " returns as \u201C" + p.Nickname + "\u201D with a new finisher: " + p.FinisherName + ".");
        }
    }
}
