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
        /// <summary>Nobody is in the chair tonight.</summary>
        public bool Empty;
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
                new StoryNote(Me, "Counted the crowd tonight. {player} asked how many. I said: more."),
                new StoryNote(Kid, "The farmer says we can have the barn if it rains. Dutch says it always rains."),
                new StoryNote(Me, "Somebody left a paper kite under the wiper of the van. Red. No name on it."),
                new StoryNote(Kid, "You're out of the chair before I land. How do you always know?"),
                new StoryNote(Me, "Fifteen years I kept away from rings. Now I know every field in the county."),
                new StoryNote(Me, "{player} asked who taught Theo to dive. Nobody did. That was the trouble."),
                new StoryNote(Kid, "Same field, same goat. I think the goat is a fan."),
                new StoryNote(Me, "Mended the van with a bootlace. Theo would have used the good tape."),
                new StoryNote(Kid, "Nobody rang again. That's all right. I wasn't waiting."),
                new StoryNote(Me, "{player} was waiting. I put the kettle on."),
                new StoryNote(Me, "Theo was in the back yards for two years. I never told {player} that. I should."),
                new StoryNote(Kid, "Two years? Then I'm early."),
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
                new StoryNote(Me, "Crane sent a car for us. We took the van."),
                new StoryNote(Kid, "You hum when you drive. Did you know that?"),
                new StoryNote(Me, "It was Theo's song. I hadn't noticed."),
                new StoryNote(Crane, "I knew what Theo paid in rent. I know what you pay."),
                new StoryNote(Me, "We drove past the turning for the hill. Neither of us said anything."),
                new StoryNote(Me, "I practised it in the mirror. It only takes eleven words."),
                new StoryNote(Kid, "If something was wrong, you'd tell me. Right?"),
                new StoryNote(Me, "I said: of course."),
                new StoryNote(Crane, "I still have your old number. I never throw a number away."),
                new StoryNote(Me, "The phone rang on Sunday. I let it ring. I don't know why I still do that."),
                new StoryNote(Kid, "There were people standing at the back tonight. They ran out of chairs."),
                new StoryNote(Crane, "Television is only a bigger room. The chairs are further away."),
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
                new StoryNote(Me, "One question about Theo every night, on the way home. I answer all of them now."),
                new StoryNote(Kid, "What was his favourite match? Not the best one. The favourite."),
                new StoryNote(Me, "I told {player}: a barn, in the rain, nine people. He talked about it for years."),
                new StoryNote(Me, "Grant Sterling waved at us from Crane's car. Crane wound the window up."),
                new StoryNote(Crane, "They still have that chair at the Grand Dome. I asked them to keep it."),
                new StoryNote(Kid, "When we get to the Dome, you walk in with me."),
                new StoryNote(Me, "Grant Sterling wrestled with his ribs taped. Crane told the papers it was a fashion."),
                new StoryNote(Kid, "I counted kites tonight. I lost count."),
                new StoryNote(Me, "Bought a third pair of socks for the boots. Put them in without a word."),
                new StoryNote(Crane, "You sit very still in that chair. I would have thought it was uncomfortable."),
                new StoryNote(Kid, "I slept in the van and dreamt he was driving. It was you."),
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
                new StoryNote(Grant, "Dad wants to know what a suplex is. I offered to show him. He said no."),
                new StoryNote(Me, "They found me a better chair, with a cushion. I gave it back."),
                new StoryNote(Kid, "I can hear you hold your breath, you know. From the top rope."),
                new StoryNote(Me, "Somebody asked {player} about Theo on the radio. {player} talked for an hour."),
                new StoryNote(Me, "It is thirty-one steps from the curtain to my chair. I counted tonight."),
                new StoryNote(Grant, "Caught one as long as my hand. Dad says I have small hands."),
                new StoryNote(Kid, "A kid asked who taught me to fall. I pointed at you."),
                new StoryNote(Me, "Crane's watch is in my drawer. I have never wound it."),
                new StoryNote(Me, "We drove past the old farmer's field. There's a ring in it again."),
                new StoryNote(Kid, "Do you ever miss it? Being in there?"),
                new StoryNote(Me, "I said no. Then I said yes. Then {player} bought me chips."),
                new StoryNote(Grant, "Watched {player} on television with the sound off. Dad did the commentary."),
                new StoryNote(Me, "The doctor says I should sit down more. I told him what I do for a living."),
                new StoryNote(Me, "A letter came for Theo, from a fan who hadn't heard. I wrote back four pages."),
                new StoryNote(Grant, "I teach six kids in the village hall now. The first thing I teach them is how to say no."),
                new StoryNote(Me, "Taught {player} Theo's song. Neither of us can sing."),
                new StoryNote(Kid, "The boots fit. I didn't want to say."),
                new StoryNote(Me, "I said they were {player}'s, whenever {player} wanted them."),
                new StoryNote(Kid, "Keep them by the chair. I like knowing where they are."),
                new StoryNote(Me, "Somebody flew a kite indoors tonight. Nobody stopped them."),
                new StoryNote(Me, "The same four people sit behind me every week. I know all their names now."),
                new StoryNote(Grant, "Dad forgot his chair at the pond. I gave him mine."),
                new StoryNote(Kid, "I rang home from the airport. Then I realised I'd rung you."),
                new StoryNote(Me, "Some nights I forget to be afraid until {player} is already up again."),
                new StoryNote(Me, "I found the photograph on the floor. New nail. It hangs straight now."),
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

        /// <summary>For a chapter that waits a long time: they say nothing about where the story is, so they fit after any of them.</summary>
        static readonly StoryNote[] Between =
        {
            new StoryNote(Me, "Long drive, wrong turning, good chips."),
            new StoryNote(Me, "Cleaned the red boots tonight. They weren't dirty."),
            new StoryNote(Me, "Somebody left a paper kite on the van. No note."),
            new StoryNote(Me, "New laces for {player}. Red ones. Nobody said anything about it."),
            new StoryNote(Me, "It rained on the queue and the queue stayed."),
            new StoryNote(Me, "Found an old ticket of Theo's in the glovebox. Put it back."),
            new StoryNote(Me, "{player} slept the whole way home. I drove slowly."),
            new StoryNote(Me, "A child in the front row asked whose boots those were. So I told the story."),
        };

        /// <summary>What is left to say when a stretch has used up its own notes. After the ending that can be years, so its own come round again too.</summary>
        public static List<StoryNote> Waiting(StoryChapter after, string player)
        {
            var l = new List<StoryNote>();
            foreach (var n in Between) l.Add(new StoryNote(Fill(n.From, player), Fill(n.Text, player)));
            if (after == StoryChapter.Ringside) l.AddRange(After(after, player));
            return l;
        }

        /// <summary>The farewell run, one a week, down to the week of the final match.</summary>
        static readonly StoryNote[] LastWeeks =
        {
            new StoryNote(Kid, "My choice. Nobody else's. I keep saying it out loud."),
            new StoryNote(Me, "{player} is signing everything tonight. Programmes, arms, a crutch."),
            new StoryNote(Grant, "We're coming to the last one. Both of us. Dad has ironed a shirt."),
            new StoryNote(Me, "Cleaned the boots. Tomorrow they walk to the chair with me."),
        };

        /// <summary>The farewell run's note with this many weeks to go.</summary>
        public static StoryNote Farewell(int weeksLeft, string player)
        {
            var n = LastWeeks[System.Math.Max(0, System.Math.Min(LastWeeks.Length - 1, LastWeeks.Length - 1 - weeksLeft))];
            return new StoryNote(Fill(n.From, player), Fill(n.Text, player));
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
