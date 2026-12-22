using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>A line of the story between two chapters: something the manager writes down (no name), or a message.</summary>
    public readonly struct StoryNote
    {
        public readonly string From, Text;
        public StoryNote(string from, string text) { From = from; Text = text; }
    }

    /// <summary>What the story puts at ringside in an ordinary match (drawn by Animation/Core/Cinematic/StoryRingside).</summary>
    public sealed class StoryCorner
    {
        /// <summary>The red boots stand by the chair.</summary>
        public bool Boots = true;
        /// <summary>The first wrestler has retired and has taken the chair.</summary>
        public bool Retired;
        /// <summary>How many red kites the crowd holds up.</summary>
        public int Kites;
    }

    /// <summary>
    /// The weeks between the chapters. The career runs ten or twenty weeks from one chapter to the next, so the story
    /// keeps talking: a note every few weeks on the hub's story card, and what the booth sees at ringside. The rules
    /// of StoryScript hold here too (the wrestler by name, never "he" or "she"), and a note never tells what a later
    /// chapter reveals.
    /// </summary>
    public static class StoryNotes
    {
        const string Me = "", Crane = "SILAS CRANE", Grant = "GRANT STERLING", Kid = "{PLAYER}";

        static readonly Dictionary<StoryChapter, StoryNote[]> Weeks = new Dictionary<StoryChapter, StoryNote[]>
        {
            [StoryChapter.LearnToFall] = new[]
            {
                new StoryNote(Me, "Four hours home in the van. {player} slept. Theo used to sing."),
                new StoryNote(Kid, "Dad talked about you, you know. Not often. But kindly."),
                new StoryNote(Me, "I still don't breathe until {player} lands."),
                new StoryNote(Me, "Somebody asked whose boots those are, under my chair. I said I'm minding them."),
                new StoryNote(Me, "Taught {player} to tuck the chin. Theo taught me that."),
                new StoryNote(Kid, "You never sit back in that chair. You sit like you're about to run."),
            },
            [StoryChapter.GoodSuit] = new[]
            {
                new StoryNote(Crane, "I saw the match. There are bigger rooms than that one."),
                new StoryNote(Me, "{player} asked what Crane is like. I said: polite."),
                new StoryNote(Kid, "Crane says he knew my dad well. Better than you did, he says."),
                new StoryNote(Crane, "Grant earns in a night what you earn in a season. I only mention it."),
                new StoryNote(Me, "There is something I have to tell {player}. I'll do it after the next match."),
                new StoryNote(Me, "I didn't do it after the next match."),
                new StoryNote(Crane, "Your manager is very quiet about the Grand Dome. Have you noticed?"),
            },
            [StoryChapter.EmptyChair] = new[]
            {
                new StoryNote(Me, "{player} drove to the show alone. I took the bus."),
                new StoryNote(Me, "We talk about holds and start times now. Nothing else."),
                new StoryNote(Crane, "My door is open. There are no empty chairs in here."),
                new StoryNote(Me, "The chair was facing the wall again. I turned it round and sat down."),
                new StoryNote(Kid, "You can stay. I just don't want to talk."),
            },
            [StoryChapter.OneMoreMatch] = new[]
            {
                new StoryNote(Kid, "I saved you the front seat."),
                new StoryNote(Me, "{player} asked for something small about Theo. I said he couldn't cook. We laughed for a mile."),
                new StoryNote(Crane, "You are holding that kid back. You of all people know what that costs."),
                new StoryNote(Me, "Saw Grant Sterling limping down a corridor. Crane was carrying his coat."),
                new StoryNote(Me, "The boots are back under my chair. Still two sizes too big."),
                new StoryNote(Kid, "I tried them on again. Don't tell anyone."),
            },
            [StoryChapter.Greenwich] = new[]
            {
                new StoryNote(Me, "Grant Sterling asked me if his match was any good. Nobody had told him."),
                new StoryNote(Me, "Crane looks at his watch a lot, for a man who is never late."),
                new StoryNote(Kid, "Somebody should help him."),
            },
            [StoryChapter.PhoneCall] = new[]
            {
                new StoryNote(Me, "{player} has not mentioned the phone again. I think that is kindness."),
                new StoryNote(Me, "I answer every call now. Even the wrong numbers."),
                new StoryNote(Grant, "He says one more after this one. Then I can rest."),
                new StoryNote(Me, "I found a number for a house in Greenwich. I haven't rung it yet."),
                new StoryNote(Crane, "Grant will be there. Grant always says yes."),
                new StoryNote(Kid, "Whatever happens up there. You'll be in the chair?"),
                new StoryNote(Me, "Every night."),
            },
            [StoryChapter.Ringside] = new[]
            {
                new StoryNote(Grant, "Slept till noon. Dad made breakfast. It was terrible. Tell {player} thanks."),
                new StoryNote(Me, "Crane's office has a sign in the window: TO LET."),
                new StoryNote(Me, "Grant sent a photograph. Him, his dad, and a very small fish."),
                new StoryNote(Kid, "They nearly fit now."),
                new StoryNote(Me, "{player} still looks for the chair before the bell. Every night."),
            },
        };

        /// <summary>What the booth can say about it in a match. Two of these at most, in a quiet moment.</summary>
        static readonly Dictionary<StoryChapter, string[]> Booth = new Dictionary<StoryChapter, string[]>
        {
            [StoryChapter.LearnToFall] = new[] { "There's a pair of red boots by that ringside chair. Nobody's wearing them.", "{player}'s manager hasn't sat back once tonight." },
            [StoryChapter.GoodSuit] = new[] { "Red boots at ringside. The older fans know whose those were.", "Silas Crane is in the building. He's looking at his watch.", "One red kite, up in the crowd. Somebody remembers." },
            [StoryChapter.EmptyChair] = new[] { "No red boots by the chair tonight.", "{player} and the manager didn't walk in together.", "{player} hasn't looked at that chair once." },
            [StoryChapter.OneMoreMatch] = new[] { "The red boots are back by the chair.", "{player} looked for that chair before the bell. Just a glance.", "Silas Crane is watching from the tunnel, and he isn't smiling." },
            [StoryChapter.Greenwich] = new[] { "More red kites in the crowd every week.", "This is the building where the Red Kite fell. {player} knows it.", "Silas Crane is by the curtain. He's looking at his watch." },
            [StoryChapter.PhoneCall] = new[] { "Red kites all over this crowd tonight.", "Same chair, same boots, every single night.", "Grant Sterling is watching this one from the tunnel. Silas Crane is watching him." },
            [StoryChapter.LastNight] = new[] { "This is the building where the Red Kite fell.", "{player}'s manager hasn't looked away once.", "Silas Crane is at ringside. He's looking at his watch.", "Red kites, all the way up to the roof." },
            [StoryChapter.Ringside] = new[] { "Look at the kites up there. More than ever.", "Nobody in the tunnel with a watch tonight.", "The manager's in the chair. Of course." },
            [StoryChapter.BootsAgain] = new[] { "Look who's in the chair at ringside.", "The red boots are still there. Different hands minding them.", "Red kites in the crowd. Some things get handed on." },
        };

        static string Fill(string s, string player) => s.Replace("{PLAYER}", player.ToUpperInvariant()).Replace("{player}", player);

        /// <summary>Every note of the stretch after a chapter, in order (empty when there is nothing to say).</summary>
        public static List<StoryNote> After(StoryChapter c, string player)
        {
            var l = new List<StoryNote>();
            if (Weeks.TryGetValue(c, out var notes)) foreach (var n in notes) l.Add(new StoryNote(Fill(n.From, player), Fill(n.Text, player)));
            return l;
        }

        /// <summary>The Showdown has its own: both of them are in the ring.</summary>
        public static List<string> BoothLastNight(string player) => BoothAfter(StoryChapter.LastNight, player);

        public static List<string> BoothAfter(StoryChapter c, string player)
        {
            var l = new List<string>();
            if (Booth.TryGetValue(c, out var lines)) foreach (var s in lines) l.Add(Fill(s, player));
            return l;
        }
    }
}
