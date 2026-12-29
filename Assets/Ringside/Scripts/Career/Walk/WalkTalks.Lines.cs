namespace Ringside.Walk
{
    // What gets said. Every list needs two lines or more, and no line appears twice: the week's parity picks among them.
    public static partial class WalkTalks
    {
        // {me} the player, {yours}/{theirs} wins in the head-to-head.

        static readonly string[] FeudLines =
        {
            "You have some nerve using the same air as me, {me}.",
            "Enjoy the bench, {me}. Next time you go under it.",
            "Don't talk to me. Talk to a doctor, ahead of time.",
            "I put your name on my water bottle. So I remember to squeeze.",
            "Say it to my face. Oh. This is my face. Go on.",
            "The office likes us angry. I would have done it for free.",
        };

        static readonly string[] FeudEndLines =
        {
            "One more, {me}. After that one of us stops being funny.",
            "I've stopped sleeping. I just lie there picking your pin.",
            "No mic, no chairs talk. Just the bell. Well. Maybe chairs.",
            "My mother rang. She says finish it and come for dinner.",
            "Whatever happens, {me}, it ends. Pack something soft.",
            "Last one. I even washed my gear for it.",
        };

        static readonly string[] PartnerLines =
        {
            "Partner! Tag me in before you do anything clever.",
            "I saved you the bench without the wet patch. That is love.",
            "If I get squashed tonight, tell people I was winning.",
            "Same plan as always: you get hit, I look concerned.",
            "Matching jackets. Think about it, {me}. Then say yes.",
            "I've got your back. Front is your own problem.",
        };

        /// <summary>Somebody who came out of the player's own school.</summary>
        static readonly string[] PupilLines =
        {
            "I still count to three when I fall, {me}. The way the school taught me.",
            "My mother has a picture of your school on the wall. Mine is behind it.",
            "First day in your school I cried in the toilet. Best money you ever spent.",
            "The new kids asked if I know {me}. I said a bit. I was very cool about it.",
            "If we ever get booked together, I am not going easy. You taught me that.",
        };

        /// <summary>The same, once the founder has retired.</summary>
        static readonly string[] GraduateLines =
        {
            "I came up in {founder}'s school. You learn to fall, then you learn to get up.",
            "{founder}'s name is over that door for a reason. Wipe your boots.",
            "They still tell stories about {founder} in there. Half are even true.",
            "Same school, same ring, {me}. We should make the place look good.",
        };

        static readonly string[] ShakyPartnerLines =
        {
            "Funny how the tag is always one inch too far for you.",
            "We're fine, {me}. This is my fine face.",
            "I'm a partner, not a coat you hang up between matches.",
            "Remember when we had a plan? I wrote it down. You sat on it.",
        };

        static readonly string[] StableLines =
        {
            "Family dinner is Sunday. Attendance is not optional.",
            "Hold your head up, {me}. You are wearing our name.",
            "If anybody touches you, they get all of us. Mostly me.",
            "We voted on a handshake. It has nine parts. Learn it.",
            "You owe the kitty for tape. We all saw.",
            "Good people in here. Loud, broke, good.",
        };

        static readonly string[] RivalStableLines =
        {
            "Wrong side of the room, {me}. The towels here are ours.",
            "Tell your little club we counted them. Not impressed.",
            "Walk carefully. There are more of us than there are of you.",
            "Your lot sing in the showers. That is why we hate you.",
        };

        static readonly string[] RivalLines =
        {
            "Still here, {me}? I keep expecting a goodbye card.",
            "Somebody's climbing faster. I won't say who. Me. It's me.",
            "My manager says not to talk to you. So: nothing. Enjoy it.",
            "One of us ends up on the poster. The other one buys it.",
            "I don't think about you. I was just not thinking about you.",
            "Keep training. A win over nobody is worth nothing to me.",
        };

        static readonly string[] GrudgeLines =
        {
            "I offered a hand once. Count your own from now on.",
            "Busy, {me}? Thought so. You always are.",
            "No is a short word. I've had a long time with it.",
            "Don't worry. I haven't asked you for anything. Won't.",
        };

        static readonly string[] FavourLines =
        {
            "I owe you one, {me}. Don't spend it on moving house.",
            "You came through. I don't forget that. I forget keys.",
            "Anything you need. Except money. Or an early start.",
            "Told the office you're all right. They looked surprised.",
        };

        static readonly string[] HeatLines =
        {
            "Every time I turn round, there you are. Getting on my nerves.",
            "The crowd wants us again, {me}. My ribs would like a word.",
            "We keep this up and they'll sell shirts with both of us.",
            "I had a dream about you. You lost. Lovely dream.",
            "Say one more thing on that mic and we skip the booking.",
            "It's getting personal, isn't it? Good. I was bored.",
        };

        static readonly string[] ClassmateLines =
        {
            "Swept the ring yet? I did yours. You owe me a sweep.",
            "Five hundred squats. I counted four hundred. Don't tell.",
            "Only one of us graduates first, {me}. Stretch quietly.",
            "Sensei nodded at me today. Might have been a twitch.",
        };

        static readonly string[] JustBeatenLines =
        {
            "My shoulder was up. I have asked several people to agree.",
            "Good match. I hate it. Good match.",
            "You got me, {me}. Once. Frame it.",
            "I'm not limping because of you. I limp for style.",
            "Rematch. When I can feel my neck again.",
            "Fair and square. Disgusting.",
        };

        static readonly string[] JustWonLines =
        {
            "No hard feelings, {me}. I have none at all. I won.",
            "How's the back? Asking because I did that.",
            "You nearly had me. Nearly is a lovely little word.",
            "I watched the tape twice. It gets better.",
            "Chin up. Somebody has to look at the lights.",
            "Ice it, sleep on it, lose to me again sometime.",
        };

        static readonly string[] ChampionLines =
        {
            "Careful near the belt. I just polished it.",
            "Get in line, {me}. The line is long and I nap between.",
            "Being champion is mostly sitting on hotel floors. Want it?",
            "I see you looking. Everybody looks. Beat somebody first.",
        };

        static readonly string[] TrailingLines =
        {
            "{yours} to {theirs}, you. I'm not counting. I have a chart.",
            "You're ahead, {me}. Enjoy it, I've been studying.",
            "I know what you do now. Took me long enough.",
            "Every time we wrestle I learn something. Mostly pain.",
        };

        static readonly string[] LeadingLines =
        {
            "{theirs} to {yours}, me. I could say it again slower.",
            "Don't sulk, {me}. You're improving. I'm just better.",
            "Next time try the thing you didn't try. Any of them.",
            "You again. My favourite win of the week.",
        };

        static readonly string[] AboveLines =
        {
            "You're the new one. No? Well, you have a new one face.",
            "Autograph? Oh, you work here. Awkward for both of us.",
            "Keep your head down and your boots laced, {me}. It comes.",
            "I used to change next to the mop too. Character building.",
            "Watch my match tonight. Take notes. Take them quietly.",
            "Somebody said you were good. I said prove it to me.",
        };

        static readonly string[] BelowLines =
        {
            "{me}! Could you put a word in for me upstairs? A small one.",
            "I watched your last one from the curtain. How do you do that?",
            "They chant your name out there. They spell mine wrong.",
            "Any advice? Don't say work harder. Say something else.",
            "Can I have the hot water first? No? Worth asking a star.",
            "My nephew has your shirt. Traitor. He's six.",
        };

        static readonly string[] NeutralLines =
        {
            "Somebody took my left boot. I'm not saying. I'm looking.",
            "The vending machine ate my money. It has ring rust.",
            "Six hours in a van and I still smell like the van.",
            "Drink water. Tape your wrists. Ring your mother.",
            "Pay day is Friday. Which Friday, nobody knows.",
            "Good crowd tonight. Forty people and a very loud dog.",
        };

        static readonly string[] YourBeltLines =
        {
            "That the belt? Heavier than it looks, I bet. Let me hold it.",
            "Champ. Don't let the gold on your bag go to your head.",
            "Lovely belt, {me}. It would suit me much better.",
            "Sleep with one eye open, champ. Or on the belt.",
        };

        // By Archetype: Powerhouse, Technician, HighFlyer, Showman.
        static readonly string[][] ArchetypeLines =
        {
            new[]
            {
                "I ate nine eggs. I feel nothing. Nine more.",
                "Bench is taken. I'm lifting it.",
                "Somebody said leg day. I left the room.",
                "I don't do arm holds. I do arms. Held.",
                "Door came off again. Flimsy door.",
                "You want a spot? I want a bigger bar.",
            },
            new[]
            {
                "Your left foot is lazy. You're welcome.",
                "There are forty ways out of a headlock. You use one.",
                "A wrist lock is a conversation. Most people shout.",
                "I watched tape until four. Somebody's elbow is wrong.",
                "Fundamentals, {me}. Then fundamentals again.",
                "I don't need the crowd. I need the other wrist.",
            },
            new[]
            {
                "How high is that rafter? Asking for no reason.",
                "I landed on my feet today. Twice. On purpose once.",
                "Gravity and I are not speaking.",
                "My knees are nineteen. The rest of the knees are ninety.",
                "You ever jump off a van? Recommend. Once.",
                "The top rope is the only quiet place here.",
            },
            new[]
            {
                "Darling, the lighting back here is a crime.",
                "I've got a new catchphrase. You may not use it.",
                "Is this my good side? Trick question. Both.",
                "I practised my surprised face. Look. No, wait. Look.",
                "Entrance music matters more than cardio. Fight me later.",
                "Somebody booed me at the grocery. Best day this month.",
            },
        };

        static readonly string[][] Tics =
        {
            new[] { "(Cracks every knuckle.)", "(Eats something from a tub.)" },
            new[] { "(Retapes a wrist, evenly.)", "(Folds a towel into thirds.)" },
            new[] { "(Balances on the bench.)", "(Stretches against a locker.)" },
            new[] { "(Checks the mirror.)", "(Fixes one hair.)" },
        };

        static readonly string[] SparLines =
        {
            "Mat's free. Show me the mean face. No, the other mean face.",
            "Cut a promo at me. I'll pretend to be hurt.",
            "Say your line like you mean it, {me}. You're ordering soup.",
            "I'll bump, you brag. Then we swap. Mostly you brag.",
            "Lock up, talk loud, don't drop me. Easy rules.",
            "The mirror's honest. I'm worse. Go.",
        };

        // Show night: {opp} tonight's opponent, {arena} where.

        static readonly string[] TonightLines =
        {
            "{opp} tonight. Start fast and don't admire your own work.",
            "I saw {opp} warming up. Looked tired. Might be an act.",
            "Never wrestled {opp}? Keep your chin in till you know.",
            "{me}, {opp}, one ring. Come back with all your teeth.",
        };

        static readonly string[] TonightAheadLines =
        {
            "You've had the better of {opp} before. {opp} remembers that.",
            "{opp} will have a new trick tonight. You beat the old ones.",
            "Don't relax because it's {opp}. That's how it turns round.",
            "{opp} again. Same result, please, I've got money on it.",
        };

        static readonly string[] TonightBehindLines =
        {
            "{opp} thinks this one is free. Make it expensive.",
            "Last time with {opp} hurt to watch. Don't do that bit.",
            "New night, {me}. {opp} only knows the old you.",
            "You owe {opp} one. Pay it back with interest.",
        };

        static readonly string[] TonightTitleLines =
        {
            "Title on the line against {opp}. Breathe out. Now in.",
            "Beat {opp} and you leave with gold. No pressure at all.",
            "{opp} has held tight so far. Make those hands tired.",
            "I put your name by the belt in my head. Don't waste it.",
        };

        static readonly string[] TonightDefenceLines =
        {
            "{opp} wants your belt. Say no, loudly, several times.",
            "Champions get the other one's best. {opp} brought it.",
            "Keep the shoulders off the mat and the belt stays home.",
            "{opp} practised lifting a belt. Make it wasted time.",
        };

        static readonly string[] TonightGrudgeLines =
        {
            "It's {opp}. I'd say stay calm but where's the fun.",
            "Settle it with {opp}, {me}. I'm sick of hearing about it.",
            "Hit {opp} once for the van. Long story.",
            "No handshakes with {opp} tonight. Count your fingers after.",
        };

        static readonly string[] TonightTagLines =
        {
            "{opp} across the ring. Stay near your corner.",
            "Tags win it, {me}. Don't get greedy against {opp}.",
            "{opp} like to trap one. Don't be the one.",
            "Call the tag early. {opp} will not wait politely.",
        };

        static readonly string[] TonightShowdownLines =
        {
            "This is it. {opp}. Everything you did was walking here.",
            "I won't give advice. {opp} is yours. Go and take it.",
            "Every seat is for you and {opp}. Don't look up yet.",
            "Whatever {opp} says out there, let your boots answer.",
        };

        static readonly string[] CrowdLines =
        {
            "Crowd's warm at {arena}. Somebody brought a cowbell.",
            "Ropes are tight, floor's hard, crowd's hungry. Normal night.",
            "You're up soon. They're booing the raffle, so they're awake.",
            "Watch the third step by the curtain. It bites.",
        };

        static readonly string[] CrowdTitleLines =
        {
            "Belt night at {arena}. Nobody's gone for a drink.",
            "They know what's at stake. Listen to that floor shake.",
            "Gold is at the timekeeper's table. Don't trip over it.",
            "Sold the last seat an hour ago. Title crowds do that.",
        };

        static readonly string[] CrowdBigLines =
        {
            "Big one tonight. Cameras, smoke, a man selling foam hands.",
            "{arena} is packed to the doors. Walk tall and slow.",
            "They paid extra for this. Give them the extra.",
            "Loudest I've heard it this year. My teeth are buzzing.",
        };

        static readonly string[] TonightLastLines =
        {
            "The last one, {me}. I'll be right here when you come back.",
            "{opp}, one more time, and then you're done. Take the long way to the ring.",
            "The whole locker room is watching this one, {me}. Nobody went home.",
            "I had a speech ready. Forget it. Go and enjoy {opp}.",
        };

        static readonly string[] CrowdLastLines =
        {
            "Your last time through this curtain. I'll hold it open as long as you like.",
            "They know it's the last one. Listen to them.",
            "Nobody in {arena} is sitting down. They came to say goodbye.",
            "After tonight there's no next week, {me}. Take your time.",
        };

        static readonly string[] CrowdHugeLines =
        {
            "Listen. Hear that? They've been saying two names all night.",
            "I've opened this curtain for years. Never shook before.",
            "Nobody in {arena} is sitting down. Take your time.",
            "Whatever happens out there, they'll say they were here.",
        };
    }
}
