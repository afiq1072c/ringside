using System;
using System.Collections.Generic;
using Ringside.Animation.Pixel;
using Ringside.Career;

namespace Ringside.Walk
{
    /// <summary>
    /// The retired star, now a trainer: in the gym of whoever comes next, from the first day on. That day there is something
    /// to say; after it a line a week, about the last match or about nothing much. By name only, no "he" or "she".
    /// </summary>
    public static partial class WalkTalks
    {
        /// <summary>Between the weights and the sparring mat, where the player talks to them (they stand to the right of it).</summary>
        public const int VeteranX = 215;

        /// <summary>The last one to retire, or null: nobody has, or the gym is somebody else's (the dojo, abroad), or the two of them have fallen out.</summary>
        static HallOfFameEntry Veteran(CareerManager c)
        {
            return c.IsYoungLion || c.IsOnExcursion || c.HeirStarAway ? null : c.HeirStar;
        }

        static WalkPerson VeteranPerson(CareerManager c, HallOfFameEntry who) => new WalkPerson
        {
            Id = who.NpcId, Name = who.Name, Place = WalkPlace.Gym, X = VeteranX, Archetype = who.Archetype, Outfit = PixelOutfit.Tracksuit,
            Alert = c.Player.Matches == 0 || c.HeirStarIsBack,
        };

        static WalkTalk VeteranTalk(CareerManager c, HallOfFameEntry who)
        {
            string me = c.Player.Name;
            if (c.HeirStarIsBack)
                return Speech(who, "It's a deal", new List<string>
                {
                    "Somebody kept my mug on the hook. I saw it. I'm not going to say anything about it.",
                    "For years they told me who I looked like in there. Then I went and did it to you.",
                    "So this is how it goes now, " + me + ". You ask, I answer. You don't ask, I eat a biscuit.",
                });
            if (c.Player.Matches > 0)
            {
                bool won = c.Player.WinStreak > 0;
                string text = Line(c, c.Week, who.NpcId, 5, VeteranLines, won ? VeteranAfterWin : VeteranAfterLoss)
                    .Replace("{me}", me).Replace("{losses}", Math.Max(2, who.Matches - who.Wins).ToString());
                return new WalkTalk { Speaker = who.Name, Text = Clip(text, MaxText) }.Add(Leave("See you"));
            }

            bool pupil = c.Save.History.Exists(e => e.Type == "MENTOR" && e.Detail.StartsWith("Took " + me + " ", StringComparison.Ordinal));
            var first = c.Save.MatchHistory.Find(m => m.PlayerName == who.Name && m.Week <= who.RetiredWeek);
            var said = new List<string>
            {
                pupil ? "There you are, " + me + ". No more carrying my bags. From today you carry your own."
                    : "So you're " + me + ". Come in. The heater works if you kick it. So do I.",
                "I left my boots in that ring so nobody would have to fill them. Bring your own.",
                first == null || string.IsNullOrEmpty(first.OpponentName) ? "Nobody remembers my first match. I remember every second of it."
                    : first.Won ? "I won my first match, against " + first.OpponentName + ". I thought it would always be like that. It isn't."
                    : "I lost my first match, to " + first.OpponentName + ". I was sure it was over. It was a Tuesday.",
                "Somebody sat in a chair at ringside for me, every night. When the bell goes, look for yours. I'll be in it.",
            };
            said.Add("Learn to fall. Everybody wants to learn to fly first. Now go and lift something.");
            return Speech(who, "Thank you", said, "What do I do first?");
        }

        /// <summary>Several boxes, one after the other, and the way out at the end.</summary>
        static WalkTalk Speech(HallOfFameEntry who, string goodbye, List<string> said, string before = "Go on")
        {
            var next = Leave(goodbye);
            for (int i = said.Count - 1; i >= 0; i--)
            {
                var t = new WalkTalk { Speaker = who.Name, Text = Clip(said[i], MaxText) };
                t.Add(next);
                next = new WalkChoice { Label = i == said.Count - 1 ? before : "Go on", Do = WalkDo.More, Next = t };
            }
            return next.Next;
        }

        static readonly string[] VeteranLines =
        {
            "You drop your shoulder before you throw, {me}. I can see it from the chair.",
            "I came in to give advice. Then I saw you warming up. Carry on.",
            "They still stop me for pictures. I send them to you now.",
            "My knee says rain. It has never been wrong, and it has never been useful.",
            "I miss the walk to the ring. I don't miss the walk back.",
            "Hit the mat flat, {me}. Everything else you can learn later.",
            "That is not breakfast. That is a drink. Sit down, I brought eggs.",
            "I still have the key to my old locker. I don't know what I'm guarding.",
            "When a crowd goes quiet, don't fill it. Let them wonder.",
            "I slept until nine today. It was awful. What time do we start?",
        };

        static readonly string[] VeteranAfterWin =
        {
            "Good win. Enjoy it until Thursday.",
            "I stood up for that one, {me}. My knee has filed a complaint.",
            "You looked for the chair before you looked for the camera. Keep doing that.",
            "They cheered your name. I listened for mine. Only once.",
        };

        static readonly string[] VeteranAfterLoss =
        {
            "You got up. I have seen champions who didn't.",
            "I lost {losses} of them, and they still let me in here. Lace up.",
            "Don't watch it back tonight. Tomorrow, with me, and with biscuits.",
            "Nobody left early, {me}. I looked.",
        };
    }
}
