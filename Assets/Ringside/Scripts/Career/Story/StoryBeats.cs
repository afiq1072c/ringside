using System;
using System.Collections.Generic;
using Ringside.Sim;

namespace Ringside.Career
{
    /// <summary>What an answer does. Money is in match fees of the wrestler's tier, so it hurts as much at the Dome as in a back yard.</summary>
    public sealed class StoryAnswer
    {
        public string Label = "";
        /// <summary>What is said after it.</summary>
        public string Speaker = "", Reply = "";
        /// <summary>The bond between the manager and the wrestler, 0 to 10.</summary>
        public int Bond;
        public int Confidence, Popularity, Wear, Legacy, StatPoints, RivalHeat;
        public float Fees;
        public StatType Stat;
        /// <summary>The tag partner goes to Crane, or is hurt for some weeks, or is kept and knows it.</summary>
        public bool PartnerLeaves; public int PartnerHurtWeeks, PartnerTrust;
        public StoryAnswer Copy() => (StoryAnswer)MemberwiseClone();
    }

    /// <summary>
    /// A short scene between two chapters: one picture, two or three lines, sometimes a question that costs something.
    /// </summary>
    public sealed class StoryBeat
    {
        /// <summary>Saved: never rename one.</summary>
        public string Id = "";
        /// <summary>Played in the stretch after this chapter. Young Lion beats: after so many matches in the dojo instead.</summary>
        public StoryChapter After; public int DojoMatches = -1;
        /// <summary>Extra condition on the career, or null.</summary>
        public Func<CareerSave, bool> When;
        /// <summary>Two answers, or none.</summary>
        public StoryAnswer[] Answers = new StoryAnswer[0];
        /// <summary>Silas Crane does something in it.</summary>
        public bool Crane;
        /// <summary>One of a later career's own scenes (StoryHeirs): it can come once in every generation, turns that story to its next
        /// part or not, moves the bond by itself, and may speak of those who came before.</summary>
        public bool Heir, Turns, OlderLeft; public int Bond, Pairs; public string Older = "";
        public StoryBeat Copy() { var b = (StoryBeat)MemberwiseClone(); b.Answers = (StoryAnswer[])Answers.Clone(); return b; }
    }

    /// <summary>
    /// The beats: one about every six weeks, so the story never goes quiet for a season. The rules of the chapters hold
    /// (the wrestler by name, no "he" or "she"; nothing said that a later chapter reveals). Crane never jokes: each
    /// time he appears, something is taken away.
    /// </summary>
    public static partial class StoryScript
    {
        const string Dutch = "DUTCH", Friend = "{FRIEND}";

        static bool Seen(CareerSave s, string id) => s.Story.Beats.Contains(id);
        static bool HasPartner(CareerSave s) => s.Partner.Active && s.Partner.InjuredWeeks <= 0 && !string.IsNullOrEmpty(s.Partner.Name);

        /// <summary>The scene that shows the way to the farewell run.</summary>
        public const string WhenToStop = "when_to_stop";
        /// <summary>The story is over and the top has been home for a good while (a fall on the way does not start the count again).</summary>
        static bool LongAtTheTop(CareerSave s) => s.Player.Tier >= Balance.MaxTier && CareerManager.CanStartFinalRun(s)
            && s.Week - Math.Min(s.Player.WeekEnteredTier, s.Story.LastWeek) >= Balance.StoryFarewellWeeks;

        /// <summary>Every beat, in the order they come within their stretch.</summary>
        public static readonly StoryBeat[] Beats =
        {
            // ------------------------------------------------ the dojo
            new StoryBeat { Id = "dojo_mop", DojoMatches = 2 },
            new StoryBeat { Id = "dojo_name", DojoMatches = 4, Answers = new[]
            {
                new StoryAnswer { Label = "Tell the truth: he trained Theo here", Bond = 1, Confidence = -2, Speaker = Kid, Reply = "Then I'll sweep that corner twice." },
                new StoryAnswer { Label = "Say he's getting old", Bond = -1, Confidence = 2, Reply = "It was a small lie. I was good at those." },
            } },
            new StoryBeat { Id = "dojo_night", DojoMatches = 6 },

            // ------------------------------------------------ after Learn to Fall
            new StoryBeat { Id = "van", After = StoryChapter.LearnToFall },
            new StoryBeat { Id = "first_pay", After = StoryChapter.LearnToFall, Answers = new[]
            {
                new StoryAnswer { Label = "Take it. A deal is a deal", Fees = 0.5f, Reply = "I put it in the tank. {player} wrote it down in a notebook, under PARTNERS." },
                new StoryAnswer { Label = "\"Keep it. Buy something hot.\"", Bond = 1, Confidence = 2, Reply = "{player} bought dinner for the two of us. It came to sixty-one." },
            } },
            new StoryBeat { Id = "tape", After = StoryChapter.LearnToFall },
            new StoryBeat { Id = "back_row", After = StoryChapter.LearnToFall, Crane = true },
            new StoryBeat { Id = "programme", After = StoryChapter.LearnToFall, Answers = new[]
            {
                new StoryAnswer { Label = "Under his name", Bond = 1, Popularity = 3, Confidence = -2, Reply = "{player} wrote it very small, and left a space between them." },
                new StoryAnswer { Label = "On a clean page", Confidence = 4, Speaker = Kid, Reply = "Then I'd better make it worth keeping." },
            } },
            new StoryBeat { Id = "boots_on", After = StoryChapter.LearnToFall },

            // ------------------------------------------------ after The Man in the Good Suit
            new StoryBeat { Id = "new_boots", After = StoryChapter.GoodSuit, Crane = true, Answers = new[]
            {
                new StoryAnswer { Label = "Send them back", Bond = 1, Reply = "The same box came again the next week. Crane could wait." },
                new StoryAnswer { Label = "Keep them. They're good boots", Bond = -1, Popularity = 2, Speaker = CraneName, Reply = "They suit you. No, nobody told me. I like to know how things fit." },
            } },
            new StoryBeat { Id = "bought_show", After = StoryChapter.GoodSuit, Crane = true, Answers = new[]
            {
                new StoryAnswer { Label = "Wrestle anyway", Bond = 1, Confidence = 3, Popularity = -3, Reply = "Eleven people and a man with a mop. {player} wrestled like it was the Dome." },
                new StoryAnswer { Label = "Walk out", Fees = -2f, Confidence = -2, Reply = "Crane kept our money. He had read the contract. We hadn't." },
            } },
            new StoryBeat { Id = "partner_signed", After = StoryChapter.GoodSuit, Crane = true, When = HasPartner, Answers = SignedAnswers() },
            new StoryBeat { Id = "dutch_leaves", After = StoryChapter.GoodSuit, Crane = true, Answers = new[]
            {
                new StoryAnswer { Label = "Shake his hand", Bond = 1, Confidence = -3, Fees = -1f, Speaker = Dutch, Reply = "He asked me what time you two sleep. I didn't tell him." },
                new StoryAnswer { Label = "Say nothing", Confidence = -6, Fees = -1f, Reply = "He left the keys on the bonnet. {player} drove us home." },
            } },
            new StoryBeat { Id = "grant_phone", After = StoryChapter.GoodSuit, Answers = new[]
            {
                new StoryAnswer { Label = "Lend it to him", Bond = 1, Reply = "He looked at it for a while. Then he said it was late at home, and gave it back." },
                new StoryAnswer { Label = "Walk on. He's Crane's", Bond = -1, Confidence = 2, Speaker = Kid, Reply = "He only wanted a phone." },
            } },
            new StoryBeat { Id = "knee", After = StoryChapter.GoodSuit },

            // ------------------------------------------------ after The Empty Chair
            new StoryBeat { Id = "letter", After = StoryChapter.EmptyChair, Answers = new[]
            {
                new StoryAnswer { Label = "Push it under the door", Bond = 2, Confidence = -2, Reply = "In the morning it was back under mine. It had been opened." },
                new StoryAnswer { Label = "Keep it in my coat", Reply = "It is still in my coat." },
            } },
            new StoryBeat { Id = "wrist", After = StoryChapter.EmptyChair },

            // ------------------------------------------------ after One More Match
            new StoryBeat { Id = "family", After = StoryChapter.OneMoreMatch },
            new StoryBeat { Id = "partner_hurt", After = StoryChapter.OneMoreMatch, Crane = true, When = HasPartner, Answers = HurtAnswers(6) },
            new StoryBeat { Id = "benny_hurt", After = StoryChapter.OneMoreMatch, Crane = true, When = s => !Seen(s, "partner_hurt"), Answers = HurtAnswers(0) },
            new StoryBeat { Id = "dive", After = StoryChapter.OneMoreMatch, Answers = new[]
            {
                new StoryAnswer { Label = "Teach it", Stat = StatType.Speed, StatPoints = 2, Wear = 3, Reply = "I stood underneath with my arms out, like a fool. Nobody needed me to." },
                new StoryAnswer { Label = "\"Not yet. Fall first.\"", Stat = StatType.Toughness, StatPoints = 2, Speaker = Kid, Reply = "That's what he used to say." },
            } },
            new StoryBeat { Id = "partner_signed", After = StoryChapter.OneMoreMatch, Crane = true, When = HasPartner, Answers = SignedAnswers() },
            new StoryBeat { Id = "small_kite", After = StoryChapter.OneMoreMatch },
            new StoryBeat { Id = "contract", After = StoryChapter.OneMoreMatch, Crane = true, Answers = new[]
            {
                new StoryAnswer { Label = "Take one night of his money", Fees = 3f, Bond = -2, Reply = "It was one night. He had somebody photograph the handshake." },
                new StoryAnswer { Label = "Tear it up", Bond = 2, Popularity = -3, Speaker = CraneName, Reply = "Everybody tears up the first one." },
            } },
            new StoryBeat { Id = "the_date", After = StoryChapter.OneMoreMatch },
            new StoryBeat { Id = "photo", After = StoryChapter.OneMoreMatch },

            // ------------------------------------------------ after The Phone Call
            new StoryBeat { Id = "bump", After = StoryChapter.PhoneCall },
            new StoryBeat { Id = "best_seat", After = StoryChapter.PhoneCall, Crane = true },
            new StoryBeat { Id = "partner_signed", After = StoryChapter.PhoneCall, Crane = true, When = HasPartner, Answers = SignedAnswers() },

            // ------------------------------------------------ after Ringside
            new StoryBeat { Id = WhenToStop, After = StoryChapter.Ringside, When = LongAtTheTop, Answers = new[]
            {
                new StoryAnswer { Label = "\"When you want to. Not before.\"", Bond = 1, Confidence = 3, Speaker = Kid, Reply = "Not tonight, then. But I'm glad I know where the door is." },
                new StoryAnswer { Label = "\"I'd like to see you walk away.\"", Bond = 1, Legacy = 2, Reply = "{player} thought about it for forty miles. \"Walking,\" said {player}. \"Yes.\"" },
            } },
            new StoryBeat { Id = "sunday", After = StoryChapter.Ringside },
            new StoryBeat { Id = "dutch_back", After = StoryChapter.Ringside, When = s => Seen(s, "dutch_leaves"), Answers = new[]
            {
                new StoryAnswer { Label = "Give him the keys", Fees = -1f, Bond = 1, Confidence = 4, Reply = "He had kept the old seat cushions. Both of them." },
                new StoryAnswer { Label = "\"Not yet, Dutch.\"", Speaker = Dutch, Reply = "Fair enough. I'll ask again." },
            } },
            new StoryBeat { Id = "new_kid", After = StoryChapter.Ringside, Answers = new[]
            {
                new StoryAnswer { Label = "Let {player} decide", Legacy = 2, Fees = -1f, Speaker = Kid, Reply = "Get in. First you learn to fall." },
                new StoryAnswer { Label = "\"Come back after the season.\"", Confidence = 2, Reply = "The next morning somebody was mopping our ring. They'd brought their own mop." },
            } },
            new StoryBeat { Id = "clicks", After = StoryChapter.Ringside },
            new StoryBeat { Id = "when_its_over", After = StoryChapter.Ringside },
        };

        static StoryAnswer[] SignedAnswers() => new[]
        {
            new StoryAnswer { Label = "Match his money", Fees = -4f, PartnerTrust = 15, Speaker = Friend, Reply = "Nobody ever outbid him before. All right. I'm staying." },
            new StoryAnswer { Label = "Let {friend} go", PartnerLeaves = true, Confidence = -5, RivalHeat = 15, Reply = "The locker was empty by the main event. There was a card in it: APEX." },
        };

        static StoryAnswer[] HurtAnswers(int weeks) => new[]
        {
            new StoryAnswer { Label = "Stay by the bed", Bond = 1, Confidence = -4, PartnerHurtWeeks = weeks, PartnerTrust = weeks > 0 ? 10 : 0, Reply = "{player} sat there until they turned off the lights. Then a little longer." },
            new StoryAnswer { Label = "Go and find Crane", RivalHeat = 20, Popularity = 2, Bond = -1, Confidence = -2, PartnerHurtWeeks = weeks, Speaker = CraneName, Reply = "Shout if you like. I have never once made anybody do anything." },
        };

        public static StoryBeat Beat(string id) => Array.Find(Beats, b => b.Id == id) ?? Array.Find(Heirs, b => b.Id == id);

        /// <summary>A beat as it plays now. <paramref name="friend"/>: who it happens to, when it is about a partner.</summary>
        public static StorySequence BuildBeat(StoryBeat beat, string player, string friend = "")
        {
            var b = new B();
            switch (beat.Id)
            {
                case "dojo_mop":
                    b.Shot("beat_mop", StoryCut.Black, 1f, 2.2f, KiteTheme).Cam(1.15f, 0.46f, 0.6f, 1f, 0.5f, 0.58f)
                        .Tell("{player} was not allowed in the ring yet. Only to clean it.").Say(Kid, "How long did they make you two do this?").Say(Me, "Until we stopped asking.", 2f);
                    break;
                case "dojo_name":
                    b.Shot("beat_dojo_name", StoryCut.Black, 1f, 1.8f, "").Cam(1f, 0.5f, 0.6f, 1.2f, 0.5f, 0.6f)
                        .Say("THE OLD TRAINER", "Elbows in, Theo.", 1.2f).Say(Kid, "What did he call me?", 1.8f);
                    break;
                case "dojo_night":
                    b.Shot("beat_dojo_night", StoryCut.Black, 1.2f, 1.8f, KiteTheme).Cam(1.3f, 0.45f, 0.72f, 1.05f, 0.5f, 0.6f)
                        .Say(Kid, "What if I lose on graduation night?").Say(Me, "Theo lost his.").Say(Kid, "He never told me that.").Say(Me, "He told everybody else. He was proud of it.", 2f);
                    break;
                case "van":
                    b.Shot("beat_van", StoryCut.Black, 1.2f, 2f, KiteTheme, "van").Cam(1.15f, 0.5f, 0.55f, 1f, 0.5f, 0.5f)
                        .Tell("Dutch drove. He had driven for Theo and me, when the van was new.").Say(Kid, "Did you two really share one bed on the road?").Say(Me, "Theo snored. I took the floor.")
                        .Tell("I hadn't said his name out loud in years.", 2f);
                    break;
                case "first_pay":
                    b.Shot("beat_pay", StoryCut.Black, 1f, 1.8f, "").Cam(1f, 0.5f, 0.58f, 1.12f, 0.5f, 0.58f)
                        .Say(Kid, "Sixty dollars. Half of it's yours.", 1.8f);
                    break;
                case "tape":
                    b.Shot("beat_tape", StoryCut.Black, 1.2f, 2.4f, KiteTheme).Cam(1f, 0.5f, 0.55f, 1.35f, 0.5f, 0.45f)
                        .Tell("{player} found an old tape of the Red Kite. Six minutes, no sound.").Say(Kid, "He keeps looking at something outside the ring. What is it?")
                        .Tell("I said: the crowd. On that tape, the chair was taken.", 2.2f);
                    break;
                case "programme":
                    b.Shot("beat_programme", StoryCut.Black, 1f, 1.8f, KiteTheme).Cam(1f, 0.5f, 0.58f, 1.2f, 0.5f, 0.56f)
                        .Say("AN OLD FAN", "Theo Vance signed this for me, in a field like this one.").Say("AN OLD FAN", "Would you sign it too?", 0.8f).Say(Kid, "Where do I write?", 1.8f);
                    break;
                case "back_row":
                    b.Shot("beat_back_row", StoryCut.Black, 1.2f, 2.4f, CraneTheme, "rain").Cam(1f, 0.5f, 0.55f, 1.5f, 0.71f, 0.5f)
                        .Tell("Rain. Nineteen people, and one good suit.").Say(Kid, "He keeps looking at his watch. Who is he?", 1f)
                        .Tell("I said he must be lost. I knew exactly who he was.", 2.2f);
                    break;
                case "boots_on":
                    b.Shot("beat_boots_on", StoryCut.Black, 1.2f, 2f, KiteTheme).Cam(1.6f, 0.46f, 0.92f, 1.08f, 0.5f, 0.6f)
                        .Say(Kid, "They slide when I run.").Say(Me, "He wore three pairs of socks.", 0.8f)
                        .Say(Kid, "He told me they fitted perfectly.").Say(Me, "He told everybody that.", 2.4f);
                    break;
                case "new_boots":
                    b.Shot("beat_new_boots", StoryCut.Black, 1f, 1.8f, CraneTheme).Cam(1.5f, 0.56f, 0.9f, 1.1f, 0.5f, 0.64f)
                        .Say(Kid, "New boots. My size. There's no card.").Say(Me, "There's always a card.", 1.8f);
                    break;
                case "bought_show":
                    b.Shot("beat_bought", StoryCut.Black, 1f, 2f, CraneTheme).Cam(1.12f, 0.5f, 0.6f, 1f, 0.5f, 0.6f)
                        .Say(CraneName, "I bought tonight's show. You are on first. Before the doors open.").Say(Kid, "There's nobody here.").Say(CraneName, "No.", 1.8f);
                    break;
                case "partner_signed":
                    b.Shot("beat_signed", StoryCut.Black, 1f, 1.8f, CraneTheme).Cam(1f, 0.5f, 0.58f, 1.2f, 0.54f, 0.56f)
                        .Say(Friend, "It's good money. You'd do the same.").Say(Kid, "No. I wouldn't.").Tell("Crane never takes the one he wants. He takes whoever is standing beside them.", 1.8f);
                    break;
                case "dutch_leaves":
                    b.Shot("beat_dutch", StoryCut.Black, 1f, 2f, CraneTheme, "rain").Cam(1f, 0.5f, 0.55f, 1.2f, 0.56f, 0.56f)
                        .Say(Dutch, "He's paying double. I've a girl starting school.").Tell("Eighteen years Dutch drove that van. Crane asked him his price. Nobody else ever had.", 1.8f);
                    break;
                case "grant_phone":
                    b.Shot("beat_grant_phone", StoryCut.Black, 1f, 2f, "").Cam(1f, 0.5f, 0.58f, 1.12f, 0.5f, 0.58f)
                        .Tell("Grant Sterling was sitting in a corridor by himself.").Say(GrantName, "You haven't got a phone I could borrow, have you?", 1.8f);
                    break;
                case "knee":
                    b.Shot("beat_van_two", StoryCut.Black, 1.2f, 2f, KiteTheme, "van").Cam(1f, 0.5f, 0.5f, 1.2f, 0.45f, 0.58f)
                        .Say(Kid, "Crane says you stopped first. Is that true?").Say(Me, "My knee stopped. I went with it.").Tell("That was true. It wasn't what {player} was asking.", 2.2f);
                    break;
                case "letter":
                    b.Shot("beat_letter", StoryCut.Black, 1.2f, 2f, "").Cam(1f, 0.5f, 0.6f, 1.35f, 0.42f, 0.72f)
                        .Tell("I wrote it all down. Four pages. The Sundays, the phone, the chair.", 1.8f);
                    break;
                case "wrist":
                    b.Shot("beat_wrist", StoryCut.Black, 1.2f, 2f, "").Cam(1f, 0.5f, 0.6f, 1.35f, 0.5f, 0.72f)
                        .Say(Kid, "Somebody has to tape my wrist.", 1.4f).Tell("It took four minutes. Neither of us said a word.", 1.2f).Say(Kid, "Thanks.", 2.4f);
                    break;
                case "family":
                    b.Shot("beat_van_kid", StoryCut.Black, 1.2f, 2f, KiteTheme, "van").Cam(1.2f, 0.55f, 0.58f, 1f, 0.5f, 0.5f)
                        .Say(Kid, "Did you never want a family?", 1f).Say(Me, "I had a tag partner.", 1f).Tell("{player} turned the radio up, so I could wipe my face.", 2.4f);
                    break;
                case "partner_hurt":
                case "benny_hurt":
                    b.Shot("beat_ward", StoryCut.Black, 1.2f, 2f, CraneTheme).Cam(1f, 0.5f, 0.57f, 1.08f, 0.49f, 0.58f);
                    if (beat.Id == "benny_hurt") b.Tell("Benny Marsh worked the opening match. Nineteen years old.");
                    b.Say(CraneName, "{friend} had one more match in those legs. I only asked.").Say(Kid, beat.Id == "benny_hurt" ? "The doctor says he won't wrestle again." : "The doctor says six weeks.", 1.8f);
                    break;
                case "dive":
                    b.Shot("beat_dive", StoryCut.Black, 1f, 1.8f, KiteTheme).Cam(1f, 0.5f, 0.55f, 1.08f, 0.5f, 0.55f)
                        .Say(Kid, "Teach me the dive. His dive.").Say(Me, "I only ever saw it from underneath.", 1.8f);
                    break;
                case "small_kite":
                    b.Shot("beat_small_kite", StoryCut.Black, 1.2f, 2.2f, KiteTheme, "crowd").Cam(1.35f, 0.62f, 0.7f, 1f, 0.5f, 0.62f)
                        .Tell("The child beside me had made a red kite out of a crisp packet.").Say("A SMALL VOICE", "My mum says the Kite was the best there ever was.", 0.8f).Say(Me, "Your mum's right.", 2.2f);
                    break;
                case "contract":
                    b.Shot("beat_contract", StoryCut.Black, 1f, 2f, CraneTheme).Cam(1f, 0.5f, 0.58f, 1.2f, 0.56f, 0.55f)
                        .Say(CraneName, "One year with me. You will never wrestle hurt again.").Say(CraneName, "Leave the chair at home.", 1.8f);
                    break;
                case "the_date":
                    b.Shot("beat_date", StoryCut.Black, 1.6f, 2.6f, KiteTheme, "wind").Cam(1.1f, 0.5f, 0.6f, 1f, 0.5f, 0.52f)
                        .Tell("It was the date. We drove out to the hill. Nobody brought a kite.").Say(Kid, "I was holding the string when he left for that show.", 0.8f)
                        .Tell("In all those years, I had never asked who was holding the string.", 2.6f);
                    break;
                case "photo":
                    b.Shot("story_photo", StoryCut.Black, 1.2f, 2.2f, KiteTheme, "rain").Cam(1.25f, 0.5f, 0.5f, 1f, 0.5f, 0.52f)
                        .Tell("{player} was at my door again, straightening the photograph.").Say(Kid, "You both look so happy.").Say(Me, "We had just lost. In eleven minutes.", 2.4f);
                    break;
                case "bump":
                    b.Shot("beat_bump", StoryCut.Black, 1f, 2f, KiteTheme).Cam(1f, 0.5f, 0.62f, 1.2f, 0.5f, 0.66f)
                        .Tell("{player} was practising falls at six in the morning. I got in and took one too.").Say(Kid, "Are you hurt?").Say(Me, "Of course I'm hurt.", 0.8f).Tell("It was the first time we'd laughed since the phone.", 2f);
                    break;
                case "best_seat":
                    b.Shot("beat_best_seat", StoryCut.Black, 1.2f, 2.2f, CraneTheme).Cam(1.12f, 0.5f, 0.6f, 1f, 0.5f, 0.6f)
                        .Say(CraneName, "This is the best seat in the house. You can see everything from it.", 1f).Say(CraneName, "That's the trouble with it.", 1f).Tell("He waited for me to get up. I didn't.", 2.4f);
                    break;
                case WhenToStop:
                    b.Shot("beat_when_to_stop", StoryCut.Black, 1.4f, 2.2f, KiteTheme).Cam(1f, 0.5f, 0.58f, 1.25f, 0.52f, 0.62f)
                        .Say(Kid, "How will I know when to stop?", 1f).Say(Me, "Theo never got to choose. You do.", 1f)
                        .Say(Me, "Ask the promoter for a farewell run. The last night is yours.", 2f);
                    break;
                case "sunday":
                    b.Shot("beat_sunday", StoryCut.Black, 1f, 1.4f, "", "", "story_phone", 0.4f).Cam(1f, 0.5f, 0.5f, 1.5f, 0.53f, 0.38f)
                        .Tell("It rang on a Sunday. I got there before the second ring.").Say(Kid, "Nothing's wrong. I just rang.", 2.8f);
                    break;
                case "dutch_back":
                    b.Shot("beat_dutch_back", StoryCut.Black, 1f, 1.8f, KiteTheme).Cam(1f, 0.5f, 0.55f, 1.2f, 0.56f, 0.56f)
                        .Say(Dutch, "Crane's gone. I heard you might need a driver.").Say(Dutch, "I should have asked you to match it. I was ashamed.", 1.8f);
                    break;
                case "new_kid":
                    b.Shot("beat_new_kid", StoryCut.Black, 1f, 2f, KiteTheme).Cam(1f, 0.5f, 0.6f, 1.2f, 0.52f, 0.6f)
                        .Say("A STRANGER WITH A BAG", "Somebody told me you don't send people away.", 1.8f);
                    break;
                case "clicks":
                    b.Shot("beat_van_kid", StoryCut.Black, 1.2f, 2f, KiteTheme, "van").Cam(1f, 0.5f, 0.5f, 1.2f, 0.56f, 0.58f)
                        .Say(Kid, "My knee clicks now.").Say(Me, "Mine has clicked for thirty years. You get used to the tune.").Tell("That night I watched {player} climb the steps. One at a time.", 2.2f);
                    break;
                case string _ when beat.Heir: HeirScene(b, beat); break;
                default: // when_its_over
                    b.Shot("story_stayed", StoryCut.Black, 1.4f, 2.2f, KiteTheme).Cam(1f, 0.5f, 0.62f, 1.25f, 0.5f, 0.76f)
                        .Say(Kid, "What will you do when it's over?", 1f).Say(Me, "Same as every night. Sit down.", 2.6f);
                    break;
            }
            var q = b.Seq;
            q.Chapter = beat.After;
            RoomTone(q);
            foreach (var s in q.Shots) { s.Move = s.Seconds; foreach (var l in s.Lines) { l.Speaker = Fill(l.Speaker, player, friend); l.Text = Fill(l.Text, player, friend); } }
            return q;
        }

        static string Fill(string text, string player, string friend)
        {
            string name = string.IsNullOrEmpty(player) ? "The kid" : player, f = string.IsNullOrEmpty(friend) ? "Benny" : friend;
            return text.Replace("{PLAYER}", name.ToUpperInvariant()).Replace("{player}", name).Replace("{FRIEND}", f.ToUpperInvariant()).Replace("{friend}", f);
        }

        public static string AnswerLabel(StoryAnswer a, string player, string friend) => Fill(a.Label, player, friend);

        /// <summary>The answer given: its reply is said over the same picture, which simply goes on.</summary>
        public static void Reply(StorySequence q, StoryAnswer a, string player, string friend)
        {
            var s = q.Shots[q.Shots.Count - 1];
            string text = Fill(a.Reply, player, friend);
            float at = s.Seconds, hold = HoldFor(text);
            s.Lines.Add(new StoryLine { Speaker = Fill(a.Speaker, player, friend), Text = text, At = at, Hold = hold });
            s.Seconds = at + hold + 2.2f;
        }
    }
}
