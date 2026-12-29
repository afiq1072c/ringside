using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>Where a later career's own story stands. The line of names (third career on) has no Compared, Away and Back of its own: Compared is its middle.</summary>
    public enum HeirStage { Start, Compared, Away, Back, Top }

    /// <summary>
    /// The story of whoever comes after the first wrestler. The one who retired is in the ringside chair now, and in the gym.
    /// Second career, "the chair": the first loss, the first belt, being called the next somebody, the day the chair is
    /// empty again, the back row, and the star's own boots at the Grand Dome. From the third on, "the line": the same nights
    /// seen from a longer row of names. No Silas Crane, no kite line, and nobody says "I" but the two of them. {friend} is the
    /// one in the chair, {older} the one who sat there before.
    /// </summary>
    public static partial class StoryScript
    {
        public const string HeirLoss = "heir_loss", HeirBelt = "heir_belt", HeirCompared = "heir_compared", HeirBreak = "heir_break", HeirBack = "heir_back", HeirTop = "heir_top";
        public const string LineLoss = "line_loss", LineBelt = "line_belt", LineWall = "line_wall", LineWatched = "line_watched", LineTop = "line_top";

        /// <summary>Told once per career, not once per save. When each comes: CareerManager.Heirs.cs.</summary>
        public static readonly StoryBeat[] Heirs =
        {
            // ------------------------------------------------ the second career
            Heir(HeirLoss, false, 0,
                new StoryAnswer { Label = "Find the tape of {friend}'s own first loss", Bond = 1, Confidence = 3, Reply = "They watched it twice. The second time, {friend} laughed first." },
                new StoryAnswer { Label = "\"Back on the mat. Both of you.\"", Stat = StatType.Toughness, StatPoints = 2, Wear = 3, Speaker = Friend, Reply = "Chin down. Lower. No, lower. There. Again." }),
            Heir(HeirBelt, false, 1),
            Heir(HeirCompared, true, 0,
                new StoryAnswer { Label = "Leave the posters up", Popularity = 4, Confidence = -2, Bond = -1, Reply = "The hall sold out. {player} walked past every one of them, hood up." },
                new StoryAnswer { Label = "\"Print the name. Only the name.\"", Confidence = 3, Popularity = -1, Bond = 1, Speaker = Friend, Reply = "They called me the Red Kite's kid for years. Thank you." }),
            Heir(HeirBreak, true, -3,
                new StoryAnswer { Label = "\"Give {friend} time.\"", Confidence = -2, Speaker = Kid, Reply = "I only asked a question." },
                new StoryAnswer { Label = "Post {friend} a ticket", Fees = -1f, Bond = 1, Reply = "It was for the back row. That was all there was left." }),
            Heir(HeirBack, true, 4),
            Heir(HeirTop, true, 2),
            // ------------------------------------------------ the third, and every one after it
            Heir(LineLoss, false, 0,
                new StoryAnswer { Label = "Go and get the crisps", Bond = 1, Confidence = 3, Reply = "Salt and vinegar. Nobody said a word. It worked again." },
                new StoryAnswer { Label = "\"Back on the mat. Both of you.\"", Stat = StatType.Toughness, StatPoints = 2, Wear = 3, Speaker = Friend, Reply = "{older} would have made you do fifty. Do forty." }),
            Heir(LineBelt, false, 1),
            Heir(LineWall, true, 1),
            Heir(LineWatched, false, 0,
                new StoryAnswer { Label = "\"Say it anyway.\"", Stat = StatType.Speed, StatPoints = 2, Confidence = -1, Speaker = Friend, Reply = "Left foot first. That's all. Oh, that was killing me." },
                new StoryAnswer { Label = "Leave it unsaid", Bond = 1, Confidence = 3, Reply = "{friend} went home and told the kettle instead. Loudly." }),
            Heir(LineTop, true, 2),
        };

        static StoryBeat Heir(string id, bool turns, int bond, params StoryAnswer[] answers) =>
            new StoryBeat { Id = id, After = StoryChapter.BootsAgain, Heir = true, Turns = turns, Bond = bond, Answers = answers };

        /// <summary>A later career's scene with the names of this save in it.</summary>
        public static StoryBeat HeirFor(string id, string older, int pairs, bool olderLeft)
        {
            var b = Beat(id).Copy();
            b.Older = older; b.Pairs = pairs; b.OlderLeft = olderLeft;
            for (int i = 0; i < b.Answers.Length; i++) { b.Answers[i] = b.Answers[i].Copy(); b.Answers[i].Reply = Past(b.Answers[i].Reply, b); }
            return b;
        }

        static readonly string[] Counts = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };

        static string Past(string text, StoryBeat b) => text
            .Replace("{older}", string.IsNullOrEmpty(b.Older) ? "the one before me" : b.Older)
            .Replace("{pairs}", b.Pairs < Counts.Length ? Counts[Math.Max(2, b.Pairs)] : b.Pairs.ToString());

        static void HeirScene(B b, StoryBeat beat)
        {
            switch (beat.Id)
            {
                case HeirLoss:
                    b.Shot("heir_loss", StoryCut.Black, 1.2f, 2f, KiteTheme).Cam(1.25f, 0.46f, 0.6f, 1.05f, 0.5f, 0.58f)
                        .Say(Friend, "How long were you on your back?", 0.8f).Say(Kid, "Three seconds.", 1f)
                        .Say(Friend, "Felt like a week. I've had a year of those, all told.", 1.8f);
                    break;
                case HeirBelt:
                    b.Shot("heir_belt", StoryCut.Black, 1f, 2f, KiteTheme).Cam(1f, 0.5f, 0.58f, 1.3f, 0.5f, 0.56f)
                        .Say(Kid, "Here. You hold it for a minute.", 1f).Say(Friend, "No. That one's yours. Put it on.", 0.8f)
                        .Tell("{friend} looked at it for a moment longer than that.", 2.4f);
                    break;
                case HeirCompared:
                    b.Shot("heir_compared", StoryCut.Black, 1f, 1.8f, "").Cam(1f, 0.5f, 0.56f, 1.2f, 0.5f, 0.55f)
                        .Say("A REPORTER", "So what's it like, being the next {friend}?", 1.2f)
                        .Tell("By the morning it was on the posters. THE NEXT {FRIEND}.", 0.8f).Tell("The name underneath was very small.", 1.8f);
                    break;
                case HeirBreak:
                    b.Shot("heir_break", StoryCut.Black, 1.2f, 2f, "").Cam(1f, 0.5f, 0.56f, 1.3f, 0.5f, 0.56f)
                        .Say(Friend, "Again. That's not how I did it.", 1f).Say(Kid, "When you watch me, who are you watching?", 1.8f)
                        .Tell("There was no answer. On Saturday the chair at ringside was empty.", 2f);
                    break;
                case HeirBack:
                    b.Shot("heir_back", StoryCut.Black, 1.4f, 2.4f, KiteTheme).Cam(1f, 0.5f, 0.6f, 1.3f, 0.52f, 0.62f)
                        .Say(Kid, "Back row. In a hat. You stood up twice.", 1f).Say(Friend, "All year I was watching myself. I'm sorry.", 1f)
                        .Say(Friend, "Tonight I watched you. You're nothing like me. It was wonderful.", 1.2f).Say(Kid, "The chair's still empty, you know.", 2.6f);
                    break;
                case HeirTop:
                    b.Shot("heir_boots", StoryCut.Black, 1.6f, 2.2f, KiteTheme).Cam(1.5f, 0.52f, 0.8f, 1.05f, 0.5f, 0.6f)
                        .Tell("Somebody did move the boots in the end. They stand by the curtain at the Grand Dome.", 0.8f)
                        .Say(Kid, "Do you want them back?", 1.2f).Say(Friend, "No. One day, put yours beside them. Not soon.", 1.6f);
                    b.Shot("heir_trainer", StoryCut.Dissolve, 1.4f, 1.8f, null, "crowd").Cam(1f, 0.5f, 0.6f, 1.3f, 0.55f, 0.66f)
                        .Say("A SMALL VOICE", "Are you {player}'s trainer?", 1f)
                        .Tell("{friend} had been called a great many things. That was the best one.", 2.8f);
                    break;

                case LineLoss:
                    b.Shot("heir_loss", StoryCut.Black, 1.2f, 2f, KiteTheme).Cam(1.25f, 0.46f, 0.6f, 1.05f, 0.5f, 0.58f)
                        .Say(Friend, "When I lost, {older} came and stood right here.", 0.8f).Say(Kid, "What did {older} say?", 0.8f)
                        .Say(Friend, "Nothing. We had crisps.", 1.8f);
                    break;
                case LineBelt:
                    b.Shot("heir_belt", StoryCut.Black, 1f, 2f, KiteTheme).Cam(1f, 0.5f, 0.58f, 1.3f, 0.5f, 0.56f)
                        .Say(Kid, "Is it always this heavy?", 0.8f).Say(Friend, "Only the first night. Then it gets heavier.", 1f)
                        .Tell("{friend} gave it a polish with one sleeve, and gave it straight back.", 2.2f);
                    break;
                case LineWall:
                    b.Shot("heir_wall", StoryCut.Black, 1.2f, 2.2f, KiteTheme).Cam(1.35f, 0.44f, 0.4f, 1f, 0.5f, 0.5f)
                        .Tell("There is a photograph on the gym wall for everybody who left their boots in a ring.", 0.8f)
                        .Say(Kid, "There's a nail at the end with nothing on it.", 0.8f).Say(Friend, "Is there? How odd.", 2.4f);
                    break;
                case LineWatched:
                    b.Shot("heir_watched", StoryCut.Black, 1f, 2f, KiteTheme).Cam(1f, 0.5f, 0.56f, 1.2f, 0.5f, 0.56f)
                        .Say(Friend, "I nearly told you how I would have done it.", 0.6f).Say(Kid, "Why didn't you?", 0.8f)
                        .Say(Friend, beat.OlderLeft ? "{older} told me, once. That chair was empty for weeks." : "{older} never told me. I noticed.", 2f);
                    break;
                default: // LineTop
                    b.Shot("heir_row", StoryCut.Black, 1.6f, 2.2f, KiteTheme).Cam(1.5f, 0.45f, 0.8f, 1f, 0.5f, 0.6f)
                        .Tell("There are {pairs} pairs of boots by the curtain at the Grand Dome now.", 0.8f).Say(Kid, "Who dusts them?", 0.8f)
                        .Say(Friend, "Whoever's next. Leave a gap for your own.", 0.8f).Say(Friend, "Not soon.", 2.6f);
                    break;
            }
            foreach (var s in b.Seq.Shots) foreach (var l in s.Lines) l.Text = Past(l.Text, beat);
        }
    }

    /// <summary>What is said between those scenes: the one in the chair, the new one, and while the chair is empty, whoever sold the ticket.</summary>
    public static class HeirNotes
    {
        const string Star = "{FRIEND}", Kid = "{PLAYER}", Office = "THE BOX OFFICE";

        static StoryNote S(string text) => new StoryNote(Star, text);
        static StoryNote K(string text) => new StoryNote(Kid, text);

        static readonly StoryNote[] ChairStart =
        {
            S("You looked for the chair before the bell. I saw. I pretended I didn't."),
            K("Is this the field you started in? Is that the same goat?"),
            S("It's the goat's son, I think. Same face. Same opinions."),
            S("Somebody sat in this chair for me, for years, and never once said how cold it is."),
            K("{friend} tapes my wrist too tight and says it's affection."),
            S("I still flinch when you fall. I thought that wore off."),
            S("You signed a napkin tonight. Keep the first one. I didn't."),
            K("I found your name cut into the bench. Mine's going underneath."),
            S("You slept the whole way home. Now I know why somebody always drove so slowly."),
        };
        static readonly StoryNote[] ChairCompared =
        {
            K("They spelled my name right tonight. I've kept the poster."),
            S("A man asked me to sign your poster. I signed it 'not me'."),
            K("Somebody shouted your name when I won. It's all right. Mostly."),
            S("You turn the other way before the throw. I never would. Don't stop."),
            K("You were mouthing the moves tonight. My moves. A bit early."),
            S("I told you your left was late. Eleven times. I counted, on the way home."),
            K("The lady on the door calls me 'little {friend}'. I'm not little."),
            S("My old music came on in a shop. I stood by the tins until it finished."),
            S("I dreamed I was in the ring. I woke up with my boots on. Slippers. But still."),
            K("Can I do one night wrong? On purpose? Just to see your face."),
            S("You won, and I was cross about your footwork. What is the matter with me?"),
            S("I kept a ticket from tonight. I never kept any of mine."),
        };
        static readonly StoryNote[] ChairAway =
        {
            new StoryNote(Office, "One ticket, back row, paid in cash. Wore a hat indoors. Stood up twice."),
            K("I looked for the chair before the bell. Habit."),
            new StoryNote(Office, "The hat again. Asked us if {player} was eating properly."),
            K("The gym is very tidy. I don't like it."),
        };
        static readonly StoryNote[] ChairBack =
        {
            S("I've handed in the hat. The chair has a better view, and biscuits."),
            K("You didn't say one word about my footwork. Are you ill?"),
            S("I had a note about your footwork. I ate it."),
            K("{friend} laughed tonight, in the middle of my match. It put me right off."),
            S("You did something tonight I have never seen before. What was it?"),
            K("It was a mistake. I'm keeping it."),
            S("They asked me who you remind me of. I said nobody. It felt lovely."),
            K("How long is the walk to the ring at the Grand Dome?"),
            S("Forty-one steps. I'm not telling you which one is loose."),
        };
        static readonly StoryNote[] ChairTop =
        {
            S("Somebody asked for my autograph, and then asked if I could get yours."),
            K("There's a child at the gym who does my turn. It looks terrible. It looks great."),
            S("I dust them on the first of the month. The stagehand has started leaving me a cloth."),
            K("My knee clicked, and you looked up from across the room. How?"),
            S("You're better than me. I said it out loud, in the car. Nothing happened. Lovely evening."),
            K("I read an old interview of yours. You said you'd never sit down."),
            S("When you lose up here it's louder. When you get up, it's louder too."),
            K("You've started bringing two flasks."),
            S("Bought a cushion for the chair. Somebody did this for years without one."),
            K("Nobody has asked me about you since Tuesday. I brought you up myself."),
            S("I used to count wins. Now I count how long you lie there. Shorter, please."),
            K("They want both our names on a mug. Mine's on the side you drink from."),
            S("No hurry with those boots. I mean it."),
            K("I looked up in the middle of my match and you were eating a pie."),
        };

        static readonly StoryNote[] LineStart =
        {
            S("{older} sat in this chair for me. There's still a biscuit down the side of it."),
            K("Does everybody from this gym walk like that, or is it the floor?"),
            S("I said 'learn to fall' today, and heard {older} say it. Word for word."),
            K("How many of you are going to come and watch me lose?"),
            S("Nobody told me how cold this chair is. {older} says that's tradition."),
            K("I found the names cut into the bench. There's room for mine."),
            S("I still flinch when you fall. {older} says it doesn't wear off."),
            S("You slept the whole way home. I drove slowly. Somebody taught me that."),
        };
        static readonly StoryNote[] LineMiddle =
        {
            K("A man in the queue has seen every one of us. He says I'm the noisy one."),
            S("They asked me who you remind me of. I said we'd only just met."),
            K("The gym has four kettles now. Nobody will throw one away."),
            S("{older} came and watched you for a minute, and said 'hm'. I never got a 'hm'."),
            K("What does 'hm' mean?"),
            S("You turn the wrong way before the throw. I tried it in the garden. It's better."),
            K("There's a red paper kite on the van. Is that one of yours?"),
            S("No. That one is older than all of us."),
            S("You won and I forgot to clap. I was too busy being pleased."),
            K("My hands shook before the bell. {friend} held one out. Still shaking, after all these years."),
            S("I kept a ticket from tonight. There's a drawer."),
        };
        static readonly StoryNote[] LineTop =
        {
            S("Somebody asked if I'm your trainer. I've had it put on a mug."),
            K("I know which nail it is. I'm not looking at it."),
            S("No hurry with those boots. I mean it. {older} meant it too."),
            K("There's a child who does my turn. The wrong way round. The right way round?"),
            S("When you lose up here it's louder. When you get up, it's louder too."),
            K("You've started bringing two flasks."),
            S("I looked along that row of boots today. Every one of them was scared once. I asked."),
            K("Nobody gets sent away from that gym, do they? I've been counting the mugs."),
        };

        /// <summary>When a stretch has used up its own: these fit anywhere, in any career.</summary>
        static readonly StoryNote[] Between =
        {
            S("Long drive, wrong turning, good chips. Some things are for ever."),
            K("New laces. Red ones. There's a whole box, and nobody knows who buys them."),
            S("It rained on the queue, and the queue stayed."),
            S("Cleaned the red boots by the chair. They weren't dirty."),
            K("I fell asleep on the way home again. Who turns the radio down?"),
            S("A child asked whose red boots those are. I started at the beginning. We missed a match."),
            K("Good crowd. Somebody threw a sandwich. I think it was kindly meant."),
            S("The heater in the gym has died. There will be a short service on Monday."),
        };

        static readonly StoryNote[] LastWeeks =
        {
            K("My choice. I told the mirror first. The mirror was very good about it."),
            S("I said there was no hurry. I'm saying it again. Then I'll stop."),
            K("Signed everything tonight. Programmes, arms, {friend}."),
            S("Last one. I've brought both flasks. I won't be drinking either."),
        };

        static StoryNote[] Of(bool line, HeirStage stage)
        {
            switch (stage)
            {
                case HeirStage.Start: return line ? LineStart : ChairStart;
                case HeirStage.Top: return line ? LineTop : ChairTop;
                case HeirStage.Away: return ChairAway;
                case HeirStage.Back: return ChairBack;
                default: return line ? LineMiddle : ChairCompared;
            }
        }

        static List<StoryNote> Fill(IEnumerable<StoryNote> notes, string player, string star, string older)
        {
            var l = new List<StoryNote>();
            string F(string s) => s.Replace("{PLAYER}", player.ToUpperInvariant()).Replace("{FRIEND}", star.ToUpperInvariant()).Replace("{player}", player).Replace("{friend}", star).Replace("{older}", older);
            foreach (var n in notes) l.Add(new StoryNote(F(n.From), F(n.Text)));
            return l;
        }

        public static List<StoryNote> After(bool line, HeirStage stage, string player, string star, string older) => Fill(Of(line, stage), player, star, older);

        /// <summary>When those are used up. At the top that can be years, so its own come round again too.</summary>
        public static List<StoryNote> Waiting(bool line, HeirStage stage, string player, string star, string older)
        {
            var l = Fill(stage == HeirStage.Away ? ChairAway : Between, player, star, older);
            if (stage == HeirStage.Top) l.AddRange(After(line, stage, player, star, older));
            return l;
        }

        public static StoryNote Farewell(int weeksLeft, string player, string star, string older) =>
            Fill(LastWeeks, player, star, older)[Math.Max(0, Math.Min(LastWeeks.Length - 1, LastWeeks.Length - 1 - weeksLeft))];

        /// <summary>What the booth can see of it.</summary>
        public static List<string> Booth(bool line, HeirStage stage, string player, string star)
        {
            string[] said =
                stage == HeirStage.Away ? new[] { "That chair at ringside is empty tonight.", "{player} looked for that chair before the bell. Nobody there.", "The red boots are still at ringside. Nobody's minding them tonight." }
                : stage == HeirStage.Top ? new[] { "{friend} is in the chair, and hasn't looked away once.", "Red kites in the crowd. Some things get handed on.", line ? "How many champions has that gym given us now?" : "Nobody calls {player} the next anybody any more." }
                : stage == HeirStage.Back ? new[] { "Look who's back in the chair at ringside.", "{friend} hasn't mouthed a single move tonight. Just watching." }
                : stage == HeirStage.Compared && !line ? new[] { "The next {friend}, the posters say. {player} hasn't said it once.", "{friend} is in the chair, mouthing every move.", "Look who's in the chair at ringside." }
                : new[] { "Look who's in the chair at ringside.", "The red boots are still there. Different hands minding them.", "Red kites in the crowd. Some things get handed on." };
            var l = new List<string>();
            foreach (var s in said) l.Add(s.Replace("{player}", player).Replace("{friend}", star));
            return l;
        }
    }
}
