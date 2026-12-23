using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>The chapters of the story, in order. Saved as numbers: only ever add at the end.</summary>
    public enum StoryChapter
    {
        Prologue = 0, Boots = 1, LearnToFall = 2, GoodSuit = 3, EmptyChair = 4, OneMoreMatch = 5, Greenwich = 6, PhoneCall = 7,
        LastNight = 8, Ringside = 9, BootsAgain = 10,
    }

    /// <summary>How a shot arrives: straight cut (shock), dissolve, or up from black (time has passed).</summary>
    public enum StoryCut { Cut, Dissolve, Black }

    public sealed class StoryLine
    {
        /// <summary>Empty = the manager telling the story; "ME" = the manager speaking.</summary>
        public string Speaker = "";
        public string Text = "";
        /// <summary>Seconds after the shot starts, and how long it stays.</summary>
        public float At, Hold;
    }

    /// <summary>One picture (a scene of StoryScenes), a slow camera move over it, and what is said.</summary>
    public sealed class StoryShot
    {
        public string Scene = "";
        public StoryCut Cut = StoryCut.Dissolve;
        /// <summary>Seconds of the cut or fade in.</summary>
        public float FadeIn = 0.8f;
        public float Seconds;
        /// <summary>Seconds the camera takes for its move; 0 = the whole shot. (A shot that waits for an answer goes on after it.)</summary>
        public float Move;
        public float Zoom0 = 1f, U0 = 0.5f, V0 = 0.5f, Zoom1 = 1.08f, U1 = 0.5f, V1 = 0.5f;
        /// <summary>Small title at the start of the shot ("FIFTEEN YEARS LATER").</summary>
        public string Caption = "";
        /// <summary>A track of Resources/Ringside/Music to change to; "" = silence; null = leave it.</summary>
        public string Music;
        /// <summary>A sound under the shot (wind, rain, crowd; "" = stop; null = leave it) and one at a moment.</summary>
        public string Bed, Sfx;
        public float SfxAt;
        public readonly List<StoryLine> Lines = new List<StoryLine>();
    }

    public sealed class StorySequence
    {
        public StoryChapter Chapter;
        public string Title = "";
        public readonly List<StoryShot> Shots = new List<StoryShot>();
        public float Seconds { get { float s = 0; foreach (var x in Shots) s += x.Seconds; return s; } }
    }

    /// <summary>
    /// The one story of Ringside: every word of it, shot by shot. Theo Vance, the Red Kite, died in front of an empty
    /// chair that was kept for his partner, the manager. The player's wrestler is Theo's child; Silas Crane is the man
    /// who said "one more match". The telling keeps a few rules: the wrestler is always called by name (the player made
    /// them, so no "he" or "she"), the manager is never shown, and the line about the kite is said twice only, at the two ends.
    /// Pure C#; the pictures are Animation/Core/Cinematic/StoryScenes, the player is UI/StoryPlayer.
    /// </summary>
    public static partial class StoryScript
    {
        public const string KiteTheme = "story_kite", CraneTheme = "story_crane";
        /// <summary>The opening and the naming screen keep the main menu's song (ringside_theme) running: afiq asked for one song there.</summary>
        public const string OpeningTheme = "ringside_theme";
        public const string KiteLine = "A kite only flies because somebody stays on the ground.";

        /// <summary>The picture behind a chapter's name.</summary>
        public const string CardScene = "story_card";
        public const float CardSeconds = 3.4f;

        public static readonly StoryChapter[] Order =
        {
            StoryChapter.Prologue, StoryChapter.Boots, StoryChapter.LearnToFall, StoryChapter.GoodSuit, StoryChapter.EmptyChair, StoryChapter.OneMoreMatch,
            StoryChapter.Greenwich, StoryChapter.PhoneCall, StoryChapter.LastNight, StoryChapter.Ringside, StoryChapter.BootsAgain,
        };

        public static string TitleOf(StoryChapter c)
        {
            switch (c)
            {
                case StoryChapter.Prologue: return "The Red Kite";
                case StoryChapter.Boots: return "The Boots";
                case StoryChapter.LearnToFall: return "Learn to Fall";
                case StoryChapter.GoodSuit: return "The Man in the Good Suit";
                case StoryChapter.EmptyChair: return "The Empty Chair";
                case StoryChapter.OneMoreMatch: return "One More Match";
                case StoryChapter.Greenwich: return "The Boy from Greenwich";
                case StoryChapter.PhoneCall: return "The Phone Call";
                case StoryChapter.LastNight: return "The Last Night";
                case StoryChapter.Ringside: return "Ringside";
                default: return "The Boots, Again";
            }
        }

        /// <summary>What has to happen for the chapter to come, said without giving it away.</summary>
        public static string GoalOf(StoryChapter c)
        {
            switch (c)
            {
                case StoryChapter.Boots: return "Wrestle the first match.";
                case StoryChapter.LearnToFall: return "Get through the first match.";
                case StoryChapter.GoodSuit: return "Make it out of the back yards. Somebody is watching.";
                case StoryChapter.EmptyChair: return "Make it to television.";
                case StoryChapter.OneMoreMatch: return "A bad night is coming. Be there for it.";
                case StoryChapter.Greenwich: return "Reach the Grand Dome.";
                case StoryChapter.PhoneCall: return "Watch Grant Sterling. Something is wrong.";
                case StoryChapter.LastNight:
                case StoryChapter.Ringside: return "Meet Grant Sterling on the biggest stage, with Silas Crane behind him.";
                case StoryChapter.BootsAgain: return "Take it all the way to the final match.";
                default: return "";
            }
        }

        // ------------------------------------------------------------------ building

        /// <summary>Reading time: a beat to find the line, then about eighteen characters a second.</summary>
        static float HoldFor(string text) => 1.5f + text.Length / 18f;

        sealed class B
        {
            public readonly StorySequence Seq = new StorySequence();
            StoryShot _s; float _at;

            public B Shot(string scene, StoryCut cut = StoryCut.Dissolve, float fade = 0.8f, float lead = 0.9f, string music = null, string bed = null, string sfx = null, float sfxAt = 0f, string caption = "")
            {
                _s = new StoryShot { Scene = scene, Cut = cut, FadeIn = cut == StoryCut.Cut ? 0f : fade, Music = music, Bed = bed, Sfx = sfx, SfxAt = sfxAt, Caption = caption };
                Seq.Shots.Add(_s);
                _at = lead; _s.Seconds = lead;
                return this;
            }
            /// <summary>Camera: from (zoom, u, v) to (zoom, u, v).</summary>
            public B Cam(float z0, float u0, float v0, float z1, float u1, float v1)
            { _s.Zoom0 = z0; _s.U0 = u0; _s.V0 = v0; _s.Zoom1 = z1; _s.U1 = u1; _s.V1 = v1; return this; }
            public B Say(string who, string text, float pause = 0.4f)
            {
                float h = HoldFor(text);
                _s.Lines.Add(new StoryLine { Speaker = who, Text = text, At = _at, Hold = h });
                _at += h + pause; _s.Seconds = _at;
                return this;
            }
            /// <summary>The manager, telling it.</summary>
            public B Tell(string text, float pause = 0.4f) => Say("", text, pause);
            /// <summary>Nobody speaks.</summary>
            public B Quiet(float seconds) { _at += seconds; _s.Seconds = _at; return this; }
        }

        const string Me = "ME", TheoName = "THEO", CraneName = "SILAS CRANE", GrantName = "GRANT STERLING", Kid = "{PLAYER}", Stranger = "THE KID AT THE DOOR";

        /// <summary>A chapter as it plays now. <paramref name="won"/> matters after the first match and after the Showdown.</summary>
        public static StorySequence Build(StoryChapter chapter, string player, bool won = true)
        {
            var b = new B();
            switch (chapter)
            {
                case StoryChapter.Prologue: Prologue(b); break;
                case StoryChapter.Boots: Boots(b); break;
                case StoryChapter.LearnToFall: LearnToFall(b, won); break;
                case StoryChapter.GoodSuit: GoodSuit(b); break;
                case StoryChapter.EmptyChair: EmptyChair(b); break;
                case StoryChapter.OneMoreMatch: OneMore(b); break;
                case StoryChapter.Greenwich: Greenwich(b); break;
                case StoryChapter.PhoneCall: PhoneCall(b); break;
                case StoryChapter.LastNight: LastNight(b); break;
                case StoryChapter.Ringside: Ringside(b, won); break;
                default: BootsAgain(b); break;
            }
            var q = b.Seq;
            q.Chapter = chapter; q.Title = TitleOf(chapter);
            RoomTone(q);
            Named(q, player);
            // A chapter opens with its name on black, as a film would; the opening and the last night do not stop for one.
            if (chapter != StoryChapter.Prologue && chapter != StoryChapter.LastNight && chapter != StoryChapter.Ringside)
            {
                q.Shots.Insert(0, new StoryShot { Scene = CardScene, Cut = StoryCut.Black, FadeIn = 0.4f, Seconds = CardSeconds, Zoom1 = 1f, Caption = q.Title.ToUpperInvariant(), Music = q.Shots[0].Music, Bed = q.Shots[0].Bed }); // the place is heard before it is seen
                q.Shots[1].Music = q.Shots[1].Bed = null;
            }
            return q;
        }

        static void Named(StorySequence q, string player)
        {
            string name = string.IsNullOrEmpty(player) ? "The kid" : player;
            foreach (var s in q.Shots)
                foreach (var l in s.Lines)
                {
                    l.Speaker = l.Speaker.Replace("{PLAYER}", name.ToUpperInvariant());
                    l.Text = l.Text.Replace("{player}", name);
                }
        }

        /// <summary>After the ending, won or lost: what became of everybody, and the names of who made it. The career goes on after it.</summary>
        public static StorySequence Epilogue(string player)
        {
            var b = new B();
            b.Shot("story_lake", StoryCut.Black, 1.8f, 2.4f, KiteTheme, "wind", caption: "GREENWICH").Cam(1.2f, 0.52f, 0.56f, 1.02f, 0.5f, 0.54f)
                .Tell("Grant Sterling went home. He writes to us once a month, mostly about fish.").Tell("They are always very small fish.", 1.2f);
            b.Shot("story_watch", StoryCut.Black, 1.4f, 1.8f, bed: "").Cam(1f, 0.5f, 0.6f, 1.45f, 0.5f, 0.74f)
                .Tell("Nobody has seen Silas Crane at ringside since.").Tell("They found his watch under the front row. It had stopped.", 1.2f);
            b.Shot("story_friday", StoryCut.Black, 1.4f, 1.8f, bed: "crowd").Cam(1.25f, 0.5f, 0.74f, 1f, 0.5f, 0.6f)
                .Tell("{player} had a match that Friday.").Tell("I was in the chair.", 1.8f);
            b.Shot("story_kite_color", StoryCut.Black, 2f, 2.6f, bed: "wind", caption: GameTitle.Logo).Cam(1.3f, 0.52f, 0.44f, 1.04f, 0.5f, 0.52f)
                .Say("A GAME BY", "afiq", 0.6f)
                .Say("MUSIC", "Songs by afiq, made with Treblo. The story's own score was made in code.", 0.6f)
                .Say("PICTURES AND SOUND", "Drawn and made in code for Red Boots.", 0.6f)
                .Say("MOVES", "Some of the motion comes from the CMU Graphics Lab Motion Capture Database.", 0.6f)
                .Say("ENGINE", "Made with Unity.", 0.6f)
                .Say("AND YOU", "Thank you for staying in the chair.", 1.4f)
                .Tell("{player}'s career goes on.", 2.4f);
            var q = b.Seq;
            q.Chapter = StoryChapter.Ringside; q.Title = "Afterwards";
            RoomTone(q); Named(q, player);
            return q;
        }

        /// <summary>Where neither music nor a sound is under the picture, the room itself is: silence that is meant, not a fault.</summary>
        static void RoomTone(StorySequence q)
        {
            string music = "", bed = "";
            foreach (var s in q.Shots)
            {
                if (s.Music != null) music = s.Music;
                if (s.Bed != null) bed = s.Bed;
                if (s.Bed == null && bed == "room" && music.Length > 0) s.Bed = bed = "";
                if (music.Length == 0 && bed.Length == 0) s.Bed = bed = "room";
            }
        }

        // ------------------------------------------------------------------ the chapters

        static void Prologue(B b)
        {
            b.Shot("story_kite", StoryCut.Black, 3.2f, 5.2f, OpeningTheme, "wind").Cam(1.35f, 0.55f, 0.42f, 1.1f, 0.5f, 0.5f);
            b.Shot("story_hill", StoryCut.Dissolve, 1.4f, 1.6f).Cam(1f, 0.5f, 0.55f, 1.1f, 0.5f, 0.46f)
                .Say(TheoName, "You know what keeps it up there?").Say("LITTLE KID", "The wind.")
                .Say(TheoName, "The wind only pushes. " + KiteLine, 1f);
            b.Shot("story_tag", bed: "").Cam(1.1f, 0.5f, 0.55f, 1.25f, 0.56f, 0.5f)
                .Tell("Theo Vance. The Red Kite. For six years he was my tag partner.").Tell("He flew. I held the string.");
            b.Shot("story_promise").Cam(1.3f, 0.55f, 0.66f, 1.45f, 0.55f, 0.6f)
                .Say(TheoName, "Whoever stops first sits ringside for the other. Every night. Deal?").Tell("I said deal. I stopped first.");
            b.Shot("story_deal", music: CraneTheme, lead: 2.4f).Cam(1f, 0.5f, 0.5f, 1.2f, 0.56f, 0.5f)
                .Tell("Then a man called Silas Crane came to watch us work.").Say(CraneName, "I only need the one who flies.");
            b.Shot("story_phone_ring", StoryCut.Black, 0.7f, 1.4f, "", "clock", sfx: "story_phone", sfxAt: 0f).Cam(1f, 0.5f, 0.5f, 1.7f, 0.545f, 0.36f)
                .Tell("Theo rang every Sunday. I was proud of him. I was jealous of him, too.").Tell("So I let it ring.", 2.6f);
            b.Shot("story_onemore", StoryCut.Cut, lead: 1.4f, music: CraneTheme, bed: "").Cam(1.1f, 0.5f, 0.62f, 1.3f, 0.54f, 0.58f)
                .Say(CraneName, "One more match, Theo.", 1f);
            b.Shot("story_dome", StoryCut.Cut, lead: 1f, music: "", bed: "crowd").Cam(1f, 0.5f, 0.5f, 1.3f, 0.5f, 0.62f)
                .Tell("The Grand Dome. Forty thousand people.");
            b.Shot("story_chair", StoryCut.Cut, lead: 1.2f).Cam(1f, 0.5f, 0.62f, 1.1f, 0.5f, 0.64f)
                .Tell("And one empty chair, with my name on it.", 1.2f);
            // The blow lands off screen: a cut to black, the bell, and then what is left.
            b.Shot("story_black", StoryCut.Cut, lead: 1.5f, bed: "", sfx: "story_fall", sfxAt: 0f);
            b.Shot("story_chair_after", StoryCut.Dissolve, 1.6f, 5.4f).Cam(1f, 0.5f, 0.62f, 1.28f, 0.5f, 0.68f);
            b.Shot("story_string", StoryCut.Dissolve, 1f, 5.4f, bed: "wind", sfx: "story_snap", sfxAt: 1.2f).Cam(1.1f, 0.52f, 0.4f, 1f, 0.5f, 0.5f);
            b.Shot("story_black", StoryCut.Dissolve, 1f, 1.2f, bed: "").Tell("I heard about it on the radio.", 1f);
            b.Shot("story_door", StoryCut.Black, 2f, 4.6f, bed: "rain", caption: "FIFTEEN YEARS LATER").Cam(1f, 0.5f, 0.5f, 1.22f, 0.5f, 0.5f)
                .Say(Stranger, "You're the one in the photograph. You were his partner.");
            b.Shot("story_photo", StoryCut.Cut, lead: 0.8f).Cam(1.25f, 0.5f, 0.5f, 1.4f, 0.53f, 0.46f).Quiet(2.6f);
            b.Shot("story_door_boots", StoryCut.Cut, lead: 0.7f).Cam(2.6f, 0.6f, 0.6f, 2.9f, 0.6f, 0.62f)
                .Say(Stranger, "He told me: if I ever wanted to learn, find the one who holds the string.");
            b.Shot("story_door", StoryCut.Dissolve, 1f, 1.4f).Cam(1.2f, 0.5f, 0.48f, 1.5f, 0.52f, 0.46f)
                .Tell("I should have told the truth, right there at the door.").Say(Me, "What do I call you?", 0.8f);
        }

        static void Boots(B b)
        {
            b.Shot("story_boots", StoryCut.Black, 1.2f, 1.6f, KiteTheme).Cam(1.6f, 0.62f, 0.95f, 1.15f, 0.52f, 0.62f)
                .Say(Kid, "They were his. They're two sizes too big for me.").Say(Me, "Then leave them with me. I'll mind them.");
            b.Shot("story_curtain").Cam(1f, 0.5f, 0.58f, 1.12f, 0.5f, 0.58f).Say(Kid, "Where will you be?").Say(Me, "In the chair.");
            b.Shot("story_first_chair", StoryCut.Dissolve, 1.2f, 1.4f, bed: "crowd").Cam(1.3f, 0.55f, 0.82f, 1f, 0.5f, 0.62f)
                .Tell("I hadn't sat down at ringside in fifteen years.").Tell("I put his boots where I could see them.", 1f);
        }

        static void LearnToFall(B b, bool won)
        {
            b.Shot(won ? "story_won" : "story_lost", StoryCut.Black, 1f, won ? 1.2f : 2.8f, "").Cam(1.08f, 0.5f, 0.64f, 1.35f, 0.5f, 0.7f);
            if (won) b.Say(Kid, "I won. So why does everything hurt?").Say(Me, "Because you don't know how to land.");
            else b.Say(Kid, "I lost.").Say(Me, "You got up. We can work with that.");
            b.Shot("story_hill_fall", StoryCut.Dissolve, 1.2f, 2f, KiteTheme, "wind").Cam(1.05f, 0.5f, 0.55f, 1.25f, 0.48f, 0.66f)
                .Say(TheoName, "Good. Again. Learn to fall first.").Say(TheoName, "Anybody can learn to fly.");
            b.Shot("story_again", bed: "").Cam(1f, 0.5f, 0.5f, 1.1f, 0.5f, 0.6f)
                .Say(Kid, "He used to say this thing about falling...").Say(Me, "I know what he used to say.")
                .Tell("I could have told {player} the rest. I said: again.", 0.8f);
        }

        static void GoodSuit(B b)
        {
            b.Shot("story_crane_arrives", StoryCut.Black, 1f, 2.8f, CraneTheme).Cam(1f, 0.5f, 0.6f, 1.12f, 0.48f, 0.6f)
                .Say(CraneName, "Red boots. I paid for a pair like that once.").Say(CraneName, "Silas Crane. I was very fond of your father.");
            b.Shot("story_grant", lead: 2f).Cam(1.05f, 0.5f, 0.52f, 1.2f, 0.58f, 0.52f)
                .Say(CraneName, "This is Grant Sterling. He is going to be the next one.").Say(GrantName, "Nice boots. Do they make them in a winner's size?");
            b.Shot("story_crane_close", StoryCut.Cut, lead: 1f).Cam(1.5f, 0.5f, 0.42f, 1.9f, 0.5f, 0.38f)
                .Say(CraneName, "When you're tired of small rooms, call me. I always pick up the phone.")
                .Tell("He looked at {player} exactly the way he had looked at Theo.", 1f);
        }

        static void EmptyChair(B b)
        {
            b.Shot("story_studio", StoryCut.Black, 1f, 2.4f, CraneTheme).Cam(1f, 0.5f, 0.58f, 1.15f, 0.5f, 0.56f)
                .Say(CraneName, "Has nobody told you about the chair?").Say(CraneName, "They kept one free at the Grand Dome, the night your father died.").Say(CraneName, "Ask your manager whose it was.");
            b.Shot("story_whose", StoryCut.Black, 1.2f, 2f, "").Cam(1f, 0.5f, 0.6f, 1.3f, 0.5f, 0.62f)
                .Say(Kid, "Was it yours?", 1.6f).Say(Me, "Yes.", 1.2f);
            b.Shot("story_thank", StoryCut.Cut, lead: 1.1f).Cam(1f, 0.5f, 0.46f, 1.14f, 0.5f, 0.44f).Say(Kid, "You let me thank you.", 2.4f);
            b.Shot("story_turned", StoryCut.Black, 1.4f, 2f, KiteTheme).Cam(1f, 0.5f, 0.62f, 1.3f, 0.5f, 0.82f)
                .Tell("The next night, somebody had turned my chair to face the wall.").Tell("The boots were gone. I sat down anyway.", 1.4f);
        }

        static void OneMore(B b)
        {
            b.Shot("story_hurt", StoryCut.Cut, lead: 1.8f, music: "", sfx: "story_fall", sfxAt: 0f).Cam(1.1f, 0.5f, 0.6f, 1.4f, 0.46f, 0.76f)
                .Say(Kid, "It's fine. It's nothing.");
            b.Shot("story_say_no", StoryCut.Black, 1f, 2.2f, CraneTheme).Cam(1f, 0.5f, 0.58f, 1.12f, 0.5f, 0.58f)
                .Say(CraneName, "They have already paid. One more match, and then you can rest.")
                .Tell("I knew those words. I had just never been in the room for them.");
            b.Shot("story_between", StoryCut.Cut, lead: 1.8f, music: "").Cam(1.05f, 0.5f, 0.58f, 1.2f, 0.56f, 0.55f)
                .Say(Me, "No.", 0.8f).Say(CraneName, "You don't get a say. You weren't even there.").Say(Me, "I'm here now.", 1f);
            b.Shot("story_turned_back", StoryCut.Black, 1.4f, 2f, KiteTheme).Cam(1.35f, 0.55f, 0.86f, 1.03f, 0.5f, 0.62f)
                .Tell("In the morning, my chair was facing the ring again.").Tell("So were the boots.", 1.4f);
        }

        static void Greenwich(B b)
        {
            b.Shot("story_grant_tunnel", StoryCut.Black, 1f, 1.8f, CraneTheme).Cam(1.1f, 0.5f, 0.55f, 1.35f, 0.5f, 0.55f)
                .Say(GrantName, "Did you ring my dad? Is he coming tonight?").Say(CraneName, "I rang him, Grant. He said no.", 1f)
                .Say(CraneName, "One more match.", 0.8f);
            b.Shot("story_grant_walk", lead: 1.6f).Cam(1f, 0.5f, 0.58f, 1.12f, 0.5f, 0.58f)
                .Say(Kid, "He can hardly stand up.").Say(Me, "I know.").Tell("I had heard about Theo's last night a hundred times.").Tell("I had never seen it.", 0.8f);
        }

        static void PhoneCall(B b)
        {
            b.Shot("story_rain", StoryCut.Black, 1.2f, 3f, "", "rain").Cam(1f, 0.5f, 0.5f, 1.25f, 0.58f, 0.52f)
                .Say(GrantName, "I rang my dad myself. Nobody had ever called him.").Say(GrantName, "He'd been sitting by the phone.", 0.8f)
                .Say(GrantName, "Crane laughed. He said he used the same line on the Red Kite.");
            b.Shot("story_onemore_asked", StoryCut.Cut, lead: 1.2f, music: CraneTheme, bed: "").Cam(1.15f, 0.48f, 0.62f, 1.3f, 0.52f, 0.58f)
                .Say(TheoName, "Did you ring? There's a chair out there.").Say(CraneName, "I rang. The answer was no.", 0.9f).Say(CraneName, "One more match, Theo.");
            b.Shot("story_phone_quiet", StoryCut.Black, 1.4f, 2.6f, "", "clock").Cam(1.25f, 0.5f, 0.4f, 1.9f, 0.545f, 0.36f)
                .Tell("I was home that night. I'd promised myself that if it rang, I would answer.", 0.6f);
            b.Shot("story_never_rang", StoryCut.Dissolve, 1.2f, 2.2f).Cam(1f, 0.5f, 0.46f, 1.12f, 0.47f, 0.46f).Tell("It never rang.", 2.6f);
            b.Shot("story_asked_close", StoryCut.Black, 1f, 1.8f, "", "rain").Cam(1f, 0.5f, 0.46f, 1.14f, 0.5f, 0.44f)
                .Say(Kid, "He asked for you.", 1.8f);
            b.Shot("story_he_asked", StoryCut.Cut, lead: 0f, music: KiteTheme).Cam(1.1f, 0.5f, 0.58f, 1.3f, 0.46f, 0.66f).Quiet(5.5f);
        }

        /// <summary>Before the Showdown (the words around it are ShowdownScript's).</summary>
        static void LastNight(B b)
        {
            b.Shot("story_two_chairs", StoryCut.Black, 1.2f, 1.6f, "", "crowd").Cam(1.3f, 0.5f, 0.78f, 1f, 0.5f, 0.62f)
                .Tell("I put out two chairs that night.", 0.8f);
        }

        static void Ringside(B b, bool won)
        {
            b.Shot(won ? "story_end_won" : "story_end_lost", StoryCut.Black, 1.2f, won ? 1.8f : 3f, "", "crowd").Cam(1f, 0.5f, 0.6f, 1.12f, 0.5f, 0.62f);
            if (won) b.Tell("{player} won. Forty thousand people on their feet.");
            else b.Tell("{player} lost. Nobody in the building cared who won.");
            b.Tell("I was watching the other one.");
            b.Shot("story_get_up", StoryCut.Cut, lead: 2.8f, music: CraneTheme, bed: "").Cam(1f, 0.5f, 0.6f, 1.2f, 0.56f, 0.58f)
                .Say(CraneName, "Get up, Grant. They're still in their seats. One more match.", 0.6f);
            b.Shot("story_father", StoryCut.Dissolve, 1.2f, 1.6f, "").Cam(1.35f, 0.6f, 0.78f, 1.05f, 0.5f, 0.62f)
                .Tell("I had made one phone call that week. It took ninety seconds.");
            b.Shot("story_grant_close", StoryCut.Cut, lead: 0.7f).Cam(1f, 0.5f, 0.46f, 1.14f, 0.5f, 0.44f).Say("GRANT'S FATHER", "Grant. Come home, son.", 2.6f);
            b.Shot("story_no", StoryCut.Cut, lead: 1.6f).Cam(1.25f, 0.55f, 0.58f, 1.03f, 0.5f, 0.6f)
                .Say(GrantName, "No.", 1f).Say(CraneName, "There is always another one.").Say(Kid, "Then we'll get to them first.", 1f);
            b.Shot("story_crane_alone", StoryCut.Black, 1.2f, 2f, sfx: "story_phone", sfxAt: 0.6f).Cam(1.15f, 0.5f, 0.6f, 1f, 0.5f, 0.62f)
                .Tell("He rang every name he had.", 0.6f);
            b.Shot("story_crane_nobody", StoryCut.Cut, lead: 0.9f).Cam(1f, 0.5f, 0.46f, 1.12f, 0.5f, 0.46f).Tell("Nobody picked up.", 2.6f);
            b.Shot("story_stayed", StoryCut.Black, 1.6f, 2.2f, KiteTheme).Cam(1.25f, 0.5f, 0.76f, 1f, 0.5f, 0.62f)
                .Say(Kid, "You stayed.", 1.4f).Say(Me, "I stayed.", 2.4f);
            b.Shot("story_kite_color", StoryCut.Dissolve, 2f, 5f, bed: "wind").Cam(1.1f, 0.5f, 0.5f, 1.3f, 0.52f, 0.42f);
        }

        static void BootsAgain(B b)
        {
            b.Shot("story_last_boots", StoryCut.Black, 1.4f, 2f, KiteTheme).Cam(1.45f, 0.54f, 0.9f, 1.05f, 0.5f, 0.62f)
                .Tell("{player} asked me to mind them until it was over.").Tell("It was over. They would have fitted for years by now.", 1f);
            b.Shot("story_child", lead: 2f).Cam(1f, 0.5f, 0.5f, 1.25f, 0.48f, 0.66f)
                .Say("A SMALL VOICE", "How do you do it? How do you fly like that?", 0.8f).Say(Kid, "I'll tell you a secret. " + KiteLine, 1f);
            b.Shot("story_new_chair", StoryCut.Black, 1.4f, 2f).Cam(1.2f, 0.52f, 0.74f, 1f, 0.5f, 0.62f)
                .Tell("The next summer there was a new name on the card.").Tell("{player} was already in the chair.", 1.4f);
            b.Shot("story_hill_color", StoryCut.Dissolve, 2.4f, 7f, bed: "wind").Cam(1.12f, 0.42f, 0.55f, 1f, 0.5f, 0.5f);
        }
    }
}
