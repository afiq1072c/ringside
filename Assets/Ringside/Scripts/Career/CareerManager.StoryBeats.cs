using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>
    /// The short scenes between the chapters (Story/StoryBeats), what their answers do, and the bond between the manager
    /// and the wrestler. The bond starts in the middle, moves with the chapters and the answers, and when it is good a
    /// lost match hurts less: somebody is in the chair.
    /// </summary>
    public sealed partial class CareerManager
    {
        public int StoryBond => _s.Story.Bond;

        /// <summary>How the two of them get on, in words.</summary>
        public string StoryBondName => StoryBond <= 1 ? "Barely speaking" : StoryBond <= 3 ? "Careful with each other" : StoryBond <= 5 ? "Finding out" : StoryBond <= 8 ? "Close" : "Family";

        /// <summary>Confidence a lost match does not take, because of who is in the chair.</summary>
        public int StoryComfort => !StoryRunning && (!HeirRunning || HeirStarAway) || StoryBond < 6 ? 0 : StoryBond < 9 ? 1 : 2;

        void MoveBond(int by) => _s.Story.Bond = Math.Max(0, Math.Min(Balance.StoryBondMax, _s.Story.Bond + by));

        /// <summary>Chapters move the bond too, whatever was answered.</summary>
        void BondAfter(StoryChapter c)
        {
            switch (c)
            {
                case StoryChapter.EmptyChair: MoveBond(-3); break;
                case StoryChapter.OneMoreMatch: MoveBond(2); break;
                case StoryChapter.PhoneCall: MoveBond(-1); break;
                case StoryChapter.Ringside: MoveBond(3); break;
            }
        }

        /// <summary>The short scene for this week, or null. Never in a week that has a chapter (ask <see cref="StoryAfterWeek"/> first).</summary>
        public StoryBeat StoryBeatNow(bool lostMatch = false)
        {
            if (!StoryRunning && !HeirRunning || _pending != null || PendingFall != null || IsOnExcursion || _s.FinalRun.Active) return null;
            if (!StorySeen(StoryChapter.LearnToFall) || StoryAfterWeek(lostMatch).Count > 0) return null;
            if (HeirRunning) return HeirBeatNow();
            if (IsYoungLion)
            {
                // One at a time, never the week after a chapter; the later ones wait for their match.
                if (_s.Week <= Math.Max(_s.Story.LastWeek, _s.Story.LastBeatWeek)) return null;
                foreach (var b in StoryScript.Beats)
                    if (b.DojoMatches >= 0 && !_s.Story.Beats.Contains(b.Id)) return _s.YoungLion.Matches >= b.DojoMatches ? b : null;
                return null;
            }
            var last = StoryLast();
            if (last == null) return null;
            int gap = last == StoryChapter.Ringside ? Balance.StoryBeatGapAfterEnd : last == StoryChapter.EmptyChair ? Balance.StoryBeatGapTense : last == StoryChapter.LearnToFall ? Balance.StoryBeatGapYard : Balance.StoryBeatGapWeeks;
            if (_s.Week - Math.Max(_s.Story.LastWeek, _s.Story.LastBeatWeek) < gap) return null;
            var found = NextBeatAfter(last.Value);
            // The wait for the last night can be long: what the stretch before it had no time for still comes.
            return found ?? (last == StoryChapter.PhoneCall ? NextBeatAfter(StoryChapter.OneMoreMatch) : null);
        }

        StoryBeat NextBeatAfter(StoryChapter c)
        {
            foreach (var b in StoryScript.Beats)
                if (b.DojoMatches < 0 && b.After == c && !(b.Crane && CraneIsGone) && !_s.Story.Beats.Contains(b.Id) && (b.When == null || b.When(_s))) return b;
            return null;
        }

        /// <summary>Who a beat is about besides the two of them: the tag partner, or Benny; in a later career, the one in the chair.</summary>
        public string StoryFriend(StoryBeat b) => b.Heir ? HeirStar?.Name ?? "" : b.Id.StartsWith("partner", StringComparison.Ordinal) ? _s.Partner.Name : "Benny";

        int StoryMoney(float fees) => (int)Math.Round(fees * Math.Max(60, Balance.TierPay[_s.Player.Tier]));

        /// <summary>Can this answer be given? Only money can stand in the way.</summary>
        public bool CanAnswer(StoryAnswer a) => a.Fees >= 0f || a.PartnerTrust == 0 || _s.Player.Money + StoryMoney(a.Fees) >= 0;

        /// <summary>What an answer does, shown once it has been given: every effect, nothing else.</summary>
        public string AnswerEffects(StoryAnswer a)
        {
            if (!CanAnswer(a)) return "you need $" + -StoryMoney(a.Fees);
            var l = new List<string>();
            string N(int v) => (v > 0 ? "+" : "\u2212") + Math.Abs(v);
            int money = LossOf(a);
            if (money != 0) l.Add((money > 0 ? "+$" : "\u2212$") + Math.Abs(money));
            if (a.Bond != 0) l.Add((StoryRunning ? "you " : "they ") + (a.Bond > 0 ? "grow closer" : "drift apart"));
            if (a.Confidence != 0) l.Add(N(a.Confidence) + " confidence");
            if (a.Popularity != 0) l.Add(N(a.Popularity) + " popularity");
            if (a.StatPoints != 0) l.Add(N(a.StatPoints) + " " + a.Stat.ToString().ToLowerInvariant());
            if (a.Wear != 0) l.Add(N(a.Wear) + " wear");
            if (a.Legacy != 0) l.Add(N(a.Legacy) + " legacy");
            if (a.RivalHeat != 0) l.Add(N(a.RivalHeat) + " rivalry with " + _s.Rival.Name);
            if (a.PartnerLeaves) l.Add("your partner leaves");
            if (a.PartnerHurtWeeks > 0) l.Add("partner out " + a.PartnerHurtWeeks + " weeks");
            else if (a.PartnerTrust > 0) l.Add("your partner stays");
            return l.Count == 0 ? "nothing changes" : string.Join(", ", l);
        }

        /// <summary>What may be known before answering: only a price that has to be paid. The rest is a feeling, not a sum.</summary>
        public string AnswerPrice(StoryAnswer a) =>
            !CanAnswer(a) ? AnswerEffects(a) : a.Fees < 0f && a.PartnerTrust != 0 ? "costs $" + -StoryMoney(a.Fees) : "";

        /// <summary>The money an answer moves; nobody is ever put in debt by a scene.</summary>
        int LossOf(StoryAnswer a) { int m = StoryMoney(a.Fees); return m < 0 ? -Math.Min(-m, Math.Max(0, _s.Player.Money)) : m; }

        /// <summary>The beat was shown, and answered if it asked. Applies what the answer does.</summary>
        public void MarkBeat(StoryBeat b, int answer = -1)
        {
            if (b == null || _s.Story.Beats.Contains(BeatKey(b))) return;
            _s.Story.Beats.Add(BeatKey(b)); _s.Story.Answers.Add(answer);
            _s.Story.LastBeatWeek = _s.Week;
            if (b.Turns) _s.Story.StageWeek = _s.Week;
            MoveBond(b.Bond);
            if (answer < 0 || answer >= b.Answers.Length) return;
            var a = b.Answers[answer]; var p = _s.Player;
            Log("STORY", StoryScript.AnswerLabel(a, p.Name, StoryFriend(b)).Replace("\"", "") + ": " + AnswerEffects(a));
            p.Money += LossOf(a);
            MoveBond(a.Bond); AddConfidence(a.Confidence);
            if (a.Popularity != 0) AddPopularity(a.Popularity);
            if (a.StatPoints != 0) p.SetStat(a.Stat, p.Stat(a.Stat) + a.StatPoints);
            if (a.Wear != 0) p.Wear = Math.Max(0, Math.Min(Balance.WearMax, p.Wear + a.Wear));
            p.Legacy += a.Legacy;
            if (a.RivalHeat != 0) { var npc = _s.World.Npc(_s.Rival.NpcId); if (npc != null) AddRivalry(GetOrCreateRivalry(npc.Id, npc.Name), a.RivalHeat); }
            if (!_s.Partner.Active) return;
            if (a.PartnerLeaves)
            {
                Log("PARTNER", _s.Partner.Name + " signed with " + _s.Rival.ManagerName + ".");
                SetPartner(new TagPartnerState { Betrayals = _s.Partner.Betrayals });
                return;
            }
            _s.Partner.Trust = Math.Min(100, _s.Partner.Trust + a.PartnerTrust);
            if (a.PartnerHurtWeeks > 0) _s.Partner.InjuredWeeks = Math.Max(_s.Partner.InjuredWeeks, a.PartnerHurtWeeks);
        }
    }
}
