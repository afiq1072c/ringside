using System;
using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>
    /// The last night of any wrestler, in any generation: the question in the ring after the bell, and the boots that stay
    /// there. The first wrestler's own last chapter ("The Boots, Again") follows it. The rules of the chapters hold, and
    /// nobody says "I" here: after the first retirement somebody else is in the chair.
    /// </summary>
    public static partial class StoryScript
    {
        /// <summary>What can be answered, and what it means, in the order of the career event (0 = the boots stay in the ring).</summary>
        public static readonly (string label, string means)[] FinalAnswers =
        {
            ("Leave the boots in the ring", "Retire. Somebody new starts in the back yards."),
            ("\"Not done yet.\"", "Keep wrestling. There can be another farewell run."),
        };

        /// <summary>After the bell of the final match, up to the question.</summary>
        public static StorySequence FinalBell(string player, bool won)
        {
            var b = new B();
            b.Shot("story_final_bell", StoryCut.Black, 1.2f, 1.8f, KiteTheme, "crowd").Cam(1f, 0.5f, 0.58f, 1.3f, 0.5f, 0.68f)
                .Tell(won ? "{player} won the last one. Nobody in the building sat down." : "{player} lost the last one. Nobody in the building sat down.", 0.8f)
                .Tell("Then it went quiet, one row at a time.", 0.8f)
                .Tell("Do the boots stay in the ring?", 1.4f);
            return Finished(b, player);
        }

        /// <summary>The answer given: the film goes on with it.</summary>
        public static void FinalReply(StorySequence q, int answer, string player)
        {
            if (answer != 0)
            {
                Reply(q, new StoryAnswer { Reply = "{player} pulled the laces tight again. The roof nearly came off." }, player, "");
                return;
            }
            var b = new B();
            BootsLeft(b, StoryCut.Dissolve, "{player} set them down in the middle of the ring, and walked out in socks.");
            foreach (var s in Finished(b, player).Shots) q.Shots.Add(s);
        }

        /// <summary>The same goodbye for somebody who retired away from the ring (at the promoter's desk, or after a fall).</summary>
        public static StorySequence Farewell(string player)
        {
            var b = new B();
            BootsLeft(b, StoryCut.Black, "{player} went back to the ring once more, when the building was empty.");
            return Finished(b, player);
        }

        static void BootsLeft(B b, StoryCut cut, string how) =>
            b.Shot("story_boots_left", cut, 1.6f, 1.8f, KiteTheme, "").Cam(1f, 0.5f, 0.6f, 1.35f, 0.5f, 0.76f)
                .Tell(how, 0.8f).Tell("Nobody had the heart to move the boots.", 2.4f);

        static StorySequence Finished(B b, string player)
        {
            var q = b.Seq;
            q.Chapter = StoryChapter.BootsAgain; q.Title = "The Last Bell";
            RoomTone(q); Named(q, player);
            foreach (var s in q.Shots) s.Move = s.Seconds; // the picture waits for the answer
            return q;
        }
    }
}
