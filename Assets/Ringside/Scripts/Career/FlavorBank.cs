using System.Collections.Generic;
using Ringside.Sim.Commentary;

namespace Ringside.Career
{
    /// <summary>
    /// Downtime flavor events (no mechanics) + career beat lines, procedural with slots from narrative traits
    /// ({name}, {hometown}, {dream}, {fear}, {taunt}) and world-remembers slots ({formerChampionLine}, {returningLine}).
    /// 5+ variants per key.
    /// </summary>
    public sealed class FlavorBank
    {
        public static readonly string[] FlavorKeys =
        {
            "flavor.fan_letter", "flavor.promoter_dinner", "flavor.kid_signing", "flavor.veteran_advice", "flavor.sponsor", "flavor.podcast",
            "flavor.road", "flavor.gym", "flavor.paper", "flavor.referee", "flavor.merch", "flavor.locker", "flavor.home_call", "flavor.tape",
        };

        public static readonly string[] FlavorTitles =
        {
            "Fan Mail", "Dinner with the Promoter", "The Kid at the Signing", "Old-Timer's Advice", "A Sponsor Calls", "The Podcast",
            "Three Hundred Miles", "Before the Gym Opens", "The Local Paper", "A Word from the Referee", "The Merch Table", "The Locker Room", "A Call from Home", "Watching the Tape",
        };

        readonly TemplateComposer _c;
        public TemplateComposer Composer => _c;

        public FlavorBank(int seed)
        {
            _c = new TemplateComposer(seed);
            Register(_c);
        }

        public string Compose(string key, IDictionary<string, string> slots) => _c.Compose(key, slots);

        public static void Register(TemplateComposer c)
        {
            c.Register("flavor.fan_letter",
                "A letter arrives from {hometown}: \"You're the reason I started watching.\" {returningLine}",
                "A fan writes that {name} helped them through a hard year. The envelope smells like a bowling alley.",
                "Someone mailed a hand-drawn poster of {name}'s finisher. The proportions are heroic.",
                "A fan letter describes, move by move, the moment {name} {taunt}. Three exclamation marks.",
                "A letter from a kid in {hometown}: \"I heard you want to {dream}. Can I come?\"",
                "Fan mail, written on a napkin: \"Still my favorite.\" {formerChampionLine}",
                "A postcard with no return address: \"Saw you wrestle in the rain. Worth it.\"",
                "A fan sends {name} a knee brace. \"You looked like you needed it.\"",
                "Someone writes four pages ranking every match {name} has had. They are harsh and mostly right.",
                "A nurse writes that the whole night shift watches {name}'s matches on their break.",
                "An envelope holds a ticket stub from the first time they saw {name}. They want it back, signed.",
                "A fan sends homemade cookies shaped like a championship belt. Mostly shaped like it.",
                "A letter in crayon: a ring, a referee, and {name} about ten feet tall.",
                "\"My dad and I stopped talking for a year,\" a letter says. \"We started again over your match.\"",
                "A fan warns {name} that the next opponent looks sneaky. It does not say which one.");
            c.Register("flavor.road",
                "The van breaks down outside town. {name} sells two shirts to the tow driver.",
                "Three hundred miles with the windows stuck open. Nobody says a word after the first hour.",
                "A gas station clerk recognises {name} and gives the coffee away.",
                "The map is wrong, the show is real, and {name} changes in the car park.",
                "Somewhere past midnight the driver asks what {name} would do if not this. Nobody has an answer.");
            c.Register("flavor.gym",
                "The gym is dark when {name} gets there. It usually is.",
                "A stranger at the next rack asks if the falls are real. {name} shows them a bruise.",
                "The owner of the gym pins a picture of {name} by the door, slightly crooked.",
                "Two hundred squats in, {name} remembers why {hometown} felt small.",
                "The old heavy bag splits. {name} is charged for it and quietly proud.");
            c.Register("flavor.paper",
                "The {hometown} paper runs a paragraph on {name}, between a bake sale and a parking dispute.",
                "A reporter gets the record wrong and the hometown right.",
                "The photo in the paper is mostly the referee. It goes on the fridge anyway.",
                "A headline calls {name} a local hero. The article does not say of what.",
                "Somebody from school phones about the article, then asks for free tickets.");
            c.Register("flavor.referee",
                "The referee says, without looking up: \u201CYou leave your shoulder down too long.\u201D",
                "A referee admits counting slow for {name} once. Only once.",
                "The senior referee shares a sandwich and three rules nobody wrote down.",
                "\u201CI have seen a thousand of you,\u201D the referee says, and then watches the whole warm-up.",
                "The referee asks {name} to stop arguing the two count. It was a two.");
            c.Register("flavor.merch",
                "The first shirt with {name} on it has one letter printed backwards. It sells out.",
                "A woman buys two shirts: one to wear and one for her son who could not come.",
                "The merch table folds in half mid-sale. {name} holds it up with a knee.",
                "Someone haggles over a signed photo for ten minutes, then pays double.",
                "A kid tries on a {name} shirt that reaches the knees and refuses to take it off.");
            c.Register("flavor.locker",
                "Someone has hidden {name}'s boots in the ice chest. This is apparently affection.",
                "The locker room goes quiet, then argues for an hour about the best sandwich in {hometown}.",
                "A veteran tapes {name}'s wrists without being asked and says nothing about it.",
                "The card game in the corner finally deals {name} in.",
                "A bench, a bucket of ice and four people pretending nothing hurts.");
            c.Register("flavor.home_call",
                "A call from {hometown}: the dog is fine, the roof is not.",
                "Mum watched the match with one eye shut and wants to know which part was pretend.",
                "An old friend calls to say {name} looks tired. It is meant kindly.",
                "Home asks when the next visit is. {name} looks at the calendar for a long time.",
                "Somebody at home still has {name}'s first pair of kneepads.");
            c.Register("flavor.tape",
                "{name} watches last week's match with the sound off and winces twice.",
                "Frame by frame, the finish was half a second late. Nobody else noticed.",
                "An old tape from the territory days: {name} rewinds one suplex eleven times.",
                "On the tape, {name} {taunt}, and the front row loses its mind.",
                "The tape ends before the three count. {name} remembers it anyway.");
            c.Register("goal.offer",
                "A quiet week. {promoter} asks what you want people to say about this year.",
                "You've made it to the top of the card. Staying there is easier with something to chase.",
                "An old-timer corners {name}: \"Everybody gets to the top. What are you doing up here?\"",
                "The calendar turns over. {name} writes one thing on the inside of the locker door.");
            c.Register("goal.done",
                "{goal}: done. {name} said it would happen and then went and did it.",
                "That's {goal} in the books. Even {rival} can't argue with it.",
                "{name} closes out {goal} and, for one night, has nothing left to prove.",
                "{goal} is complete. {promoter} pretends to have planned it.");
            c.Register("stable.invite",
                "{leader} waits by your bag after the show. \"We've got room in {stable}. One room. Don't make me ask twice.\"",
                "{leader} and {member} sit down across from you uninvited. \"{rivalStable} have been sizing you up. You want them alone, or with us?\"",
                "A {stable} shirt is folded on your chair, your size. {leader} pretends not to know anything about it.",
                "\"You keep losing friends and winning matches,\" says {leader}. \"{stable} can fix one of those.\"",
                "{leader} buys the first round. \"Say yes and you never walk to that ring alone.\"");
            c.Register("stable.join",
                "You throw up the {stable} sign beside {leader}. Half the building boos, which is the point.",
                "{name} is {stable} now. {member} hands you the shirt and says it has to be washed separately.",
                "{leader} raises your hand in the middle of the ring. {stable} has a new name on the door.",
                "First night in {stable}: {member} takes your seat in the car and {leader} takes your phone charger.",
                "{name} joins {stable}. Somewhere, {rivalStable} stop laughing.");
            c.Register("stable.challenge",
                "The others have started looking at you before they answer {leader}. Everyone has noticed, including {leader}.",
                "{member} catches you alone. \"We all know who's carrying {stable}. Say the word.\"",
                "{leader} misses another meeting. {stable} waits to see what you'll do about it.",
                "The crowd chants your name over {leader}'s entrance. That kind of thing doesn't go away.",
                "\"If you want it, take it to my face,\" says {leader}, who does not look as sure as that sounds.");
            c.Register("stable.lead",
                "{name} takes the front of the {stable} walk. {leader} moves half a step back.",
                "{stable} is yours. {member} asks what time practice is, and you realize you have to know.",
                "You hold the microphone for {stable} now. {leader} never once let go of it that easily.",
                "{name} leads {stable}. The first order of business is {rivalStable}.");
            c.Register("stable.walkout",
                "{leader} leaves the shirt on the floor and doesn't look back. That one will cost you.",
                "{leader} won't carry your bags. They're gone before the main event, and they'll be back.",
                "\"I built this,\" says {leader}, and walks out of {stable} meaning to knock it down.");
            c.Register("stable.save",
                "{rivalStable} jump you after the bell. {leader} comes down the aisle swinging and clears the ring.",
                "{attacker} has you pinned to the ropes for a beating until {member} slides in with a chair.",
                "After the match {rivalStable} circle the ring. Then {stable} arrive, and it becomes a very short meeting.");
            c.Register("stable.nosave",
                "{rivalStable} jump you after the bell. {stable} watch from the curtain and don't move.",
                "{attacker} and friends put the boots in. Your stable is suddenly very busy somewhere else.",
                "You take the beating alone. {leader} says afterwards the door was locked. It wasn't.");
            c.Register("stable.kicked",
                "The lights come up and {stable} are standing around you. {leader} swings first.",
                "{leader} raises your hand, then doesn't let go. {stable} do the rest. You're out.",
                "You find your {stable} shirt cut in half in your locker. {leader} wants to hear no questions.",
                "\"Nothing personal,\" says {leader}, and makes it very personal with a chair to your back.");
            c.Register("stable.overthrown",
                "{leader} calls a meeting you weren't invited to. By the time you arrive, {stable} has a new leader.",
                "Your own people put you down in the middle of the ring. {leader} keeps the {stable} name.",
                "\"You stopped winning for us,\" says {leader}. {stable} walk out without you.");
            c.Register("stable.leave",
                "{name} hands {leader} the shirt and walks. {stable} will not be sending a card.",
                "You leave {stable} on your own two feet. {leader} says you'll regret it, and writes it down.",
                "{name} is done with {stable}. {leader} doesn't argue, which is worse.");
            c.Register("flavor.promoter_dinner",
                "{promoter} buys dinner and talks about the old days for two hours. You learn three things and forget two.",
                "{promoter} wants to hear the dream over dinner. \"{dream},\" {name} says. A lot of nodding follows.",
                "{promoter} picks up the check and says, \"Keep doing what you're doing.\" From them, that's a sonnet.",
                "{promoter} admits over cold fries to being afraid of {fear} once too.",
                "{promoter} sketches a storyline on a napkin. It's terrible. You keep the napkin.",
                "{promoter} spends dinner explaining why the ring ropes cost so much now.",
                "{promoter} orders for both of you without asking. It is all beige.",
                "{promoter} says the last wrestler with {name}'s drive either made it big or sold insurance.",
                "{promoter} takes three phone calls, then says this was a great talk.",
                "{promoter} asks who {name} wants to wrestle, writes it down, and loses the paper.",
                "{promoter} tells the story about the bear again. The bear gets bigger every time.",
                "{promoter} splits the bill to the penny and calls it a business dinner.");
            c.Register("flavor.kid_signing",
                "A kid at the signing waits to see if {name} really {taunt}. The line waits too. Worth it.",
                "A little girl in a homemade {name} shirt asks if wrestling is real. \"The hurt is,\" {name} says.",
                "A kid from {hometown} brings a parent's old {name} sign. The tape is holding it together.",
                "At the signing table, a kid asks what {name} is scared of. The honest answer is {fear}.",
                "A shy kid hands {name} a drawing of a championship belt with their name on it.",
                "A kid challenges {name} to arm wrestle. {name} loses, loudly.",
                "A kid has copied {name}'s gear with markers and a swim cap. It is a very good effort.",
                "A kid asks {name} to sign a cast. The break happened \"practicing.\" {name} has a serious talk.",
                "A kid says {name} is their second favorite. The first is a dog.",
                "A kid asks for advice. {name} says to finish school, then thinks about it for the whole drive home.",
                "A baby in a tiny {name} shirt cries through the whole photo.",
                "A kid whispers the plan for beating {name}'s next opponent. It involves a chair and a nap.");
            c.Register("flavor.veteran_advice",
                "An old-timer at the bar: \"Slow down. Sell the knee. They'll believe you.\"",
                "A grizzled veteran says {name} is just like they were. It is both a warning and a compliment.",
                "\"Never fear {fear},\" a veteran tells {name}. \"Fear being boring.\"",
                "A retired legend watches {name}'s match tape and just says, \"Again. Slower.\"",
                "\"The crowd remembers how you made them feel,\" says the veteran. {returningLine}",
                "\"Tape your wrists even when they don't hurt,\" says an old hand. \"Especially then.\"",
                "\"Count to three before you get up,\" a veteran says. \"Let them worry about you.\"",
                "A veteran with two fake hips tells {name} to skip the dive. Then describes their best dive.",
                "\"Shake the referee's hand,\" an old-timer says. \"He decides more than you think.\"",
                "\"Never drive home angry,\" a veteran says, and hands over a sandwich.",
                "\"Your best move is the one they wait for,\" says an old champion. \"Make them wait.\"",
                "A veteran explains how to fall for an hour. It is the best hour of the month.",
                "\"Save money,\" says a man who once owned three boats and now owns none.");
            c.Register("flavor.sponsor",
                "A local {hometown} gym wants {name} on a billboard. The photo makes everyone look orange.",
                "An energy drink company sends a case of something called THUNDER JUICE. Nobody drinks it.",
                "A car dealership wants {name} for a commercial. The script says \"unbeatable\" six times.",
                "A sponsor asks whether {name} can say their slogan mid-match. Negotiations continue.",
                "A protein bar brand sends samples and a contract nobody reads.",
                "A mattress store offers one free mattress for the logo on {name}'s gear. It is a tempting mattress.",
                "A diner in {hometown} names a sandwich after {name}. It has too much of everything.",
                "A tire shop wants an autographed tire. {name} signs the tire.",
                "A hot sauce maker wants a {name} flavor. The first batch removes paint.",
                "A dentist offers free checkups for one shout-out. Honestly, a great deal.",
                "A man selling ring ropes wants {name}'s endorsement. The sample rope is a garden hose.");
            c.Register("flavor.podcast",
                "{name} goes on a wrestling podcast and talks for an hour about the plan to {dream}. Downloads: respectable.",
                "On a podcast, the host asks about {fear}. {name} pauses a long time before answering.",
                "A tiny studio clip where {name} {taunt} goes semi-viral.",
                "The podcast host calls {name} \"underrated.\" {formerChampionLine}",
                "{name} tells the {hometown} story on a podcast again. It gets better every time.",
                "The host mispronounces {name} for the whole episode. {name} lets it go until the last minute.",
                "A podcast asks {name} to rank the locker room. {name} is too smart for that. Mostly.",
                "The episode is recorded in a closet. The host's mom asks if anyone wants soup.",
                "{name} is asked for a catchphrase on the spot and says, \"Well, there it is.\" Fans print shirts.",
                "The host has seen every one of {name}'s matches and has notes. Many notes.",
                "A two-hour episode, forty minutes of it about the best gas station food on the road.");

            // Choice events that come round again and again
            c.Register("event.rival_taunt",
                "{manager} says {player} will never be in {rival}'s class.",
                "{manager} tells a reporter that {player} is what {rival} wrestles to stay warm.",
                "{manager} holds up a picture of {player} and yawns for the camera.",
                "{manager} says {rival} could beat {player} in a suit and dress shoes.",
                "{manager} calls {player} \"a nice story with a bad ending coming.\"",
                "{manager} promises {rival} would end this whole {player} thing in five minutes.",
                "{manager} sends {player} a signed photo of {rival}. It is signed by {manager}.",
                "{manager} says the only reason anyone knows {player} is {rival}.");
            c.Register("event.handshake",
                "{opponent} offers a handshake after the bell.",
                "{opponent} stands over you, thinks about it, and holds out a hand.",
                "{opponent} waits in the middle of the ring with an open hand.",
                "Still breathing hard, {opponent} reaches out a hand.",
                "{opponent} nods and offers to shake. The crowd wants to see what you do.");
            c.Register("event.sponsor_deal",
                "A sponsor wants their logo on your gear. The network is watching how you handle it.",
                "A soft drink company has a check and a very bright patch. The network is paying attention.",
                "A sponsor offers good money for a logo across your trunks. The network has opinions.",
                "A new sponsor wants you in their jacket on camera. The office will be watching.");
            c.Register("event.press",
                "The media wants a headline. The office wants you on message.",
                "A room full of microphones. Someone asks what you really think of the locker room.",
                "A reporter asks if you are the best in the company. The office holds its breath.",
                "Cameras are rolling and the first question is about your critics.");

            // Career beats (the career log, career history, toasts)
            c.Register("career.title_win",
                "{name} wins the {title}! {formerChampionLine}",
                "Gold around the waist: {name}, {belt} champion.",
                "{name} has done it: the {title} is theirs.",
                "From {hometown} to {belt} champion. {returningLine}",
                "The {title} has a new face: {name}.");
            c.Register("career.fall",
                "{name}'s run at the top ends here. This is where legends are made.",
                "Everyone falls. What {name} does next is the story.",
                "The top was real. So is the fall. {name} starts again.",
                "{name} steps back down the ladder, wiser and angrier.",
                "The crowd will remember {name}. Now {name} has to remind them.");
            c.Register("career.comeback",
                "{name} is back where they belong. {returningLine}",
                "The comeback is complete: {name} has returned to the top.",
                "They wrote {name} off. {name} wrote back.",
                "{name}, been there, done that, doing it again.",
                "Veteran's Resolve: {name} climbs back to the mountain.");
            c.Register("career.rivalry",
                "{name} and {opponent} can't stay away from each other.",
                "Another chapter: {name} vs {opponent}.",
                "The heat between {name} and {opponent} is getting personal.",
                "{opponent} has {name}'s full attention now.",
                "Every time {name} and {opponent} meet, the building shakes a little more.");
            c.Register("career.former_champion",
                "Former {belt} champion.",
                "Once held the {title}.",
                "The {title} has had their name on it.",
                "Wore the {title} once. Wants it again.",
                "A former {belt} champion.");
            c.Register("career.returning",
                "Welcome back, {name}.",
                "{name} has been here before.",
                "The veteran returns.",
                "{name} knows this road.",
                "This isn't {name}'s first climb.");
        }
    }
}
