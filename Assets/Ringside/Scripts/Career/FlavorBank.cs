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
        };

        public static readonly string[] FlavorTitles =
        {
            "Fan Mail", "Dinner with the Promoter", "The Kid at the Signing", "Old-Timer's Advice", "A Sponsor Calls", "The Podcast",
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
                "\"Do the {taunt} thing again,\" a fan letter begs. Three exclamation marks.",
                "A letter from a kid in {hometown}: \"When you {dream}, can I come?\"",
                "Fan mail, written on a napkin: \"{formerChampionLine} Still my favorite.\"");
            c.Register("flavor.promoter_dinner",
                "{promoter} buys dinner and talks about the old days for two hours. You learn three things and forget two.",
                "Dinner with {promoter}. They want to know about {name}'s dream: \"{dream}.\" They nod a lot.",
                "{promoter} picks up the check and says, \"Keep doing what you're doing.\" From them, that's a sonnet.",
                "Over cold fries, {promoter} admits they were once afraid of {fear} too.",
                "{promoter} sketches a storyline on a napkin. It's terrible. You keep the napkin.");
            c.Register("flavor.kid_signing",
                "A kid at the signing asks {name} to do the {taunt}. The line waits. Worth it.",
                "A little girl in a homemade {name} shirt asks if wrestling is real. \"The hurt is,\" {name} says.",
                "A kid from {hometown} brings his dad's old {name} sign. \"{formerChampionLine}\" it reads.",
                "At the signing table, a kid asks what {name} is scared of. The honest answer is {fear}.",
                "A shy kid hands {name} a drawing of a championship belt with their name on it.");
            c.Register("flavor.veteran_advice",
                "An old-timer at the bar: \"Slow down. Sell the knee. They'll believe you.\"",
                "A grizzled veteran says {name} reminds him of himself. He means it as a warning and a compliment.",
                "\"Never fear {fear},\" a veteran tells {name}. \"Fear being boring.\"",
                "A retired legend watches {name}'s match tape and just says, \"Again. Slower.\"",
                "\"The crowd remembers how you made them feel,\" says the veteran. {returningLine}");
            c.Register("flavor.sponsor",
                "A local {hometown} gym wants {name} on a billboard. The photo makes everyone look orange.",
                "An energy drink company sends a case of something called THUNDER JUICE. Nobody drinks it.",
                "A car dealership wants {name} for a commercial. The script says \"{taunt}\" twice.",
                "A sponsor asks whether {name} can say their slogan after the {taunt}. Negotiations continue.",
                "A protein bar brand sends samples and a contract nobody reads.");
            c.Register("flavor.podcast",
                "{name} goes on a wrestling podcast and talks for an hour about {dream}. Downloads: respectable.",
                "On a podcast, the host asks about {fear}. {name} pauses a long time before answering.",
                "A podcast clip of {name} doing the {taunt} in a tiny studio goes semi-viral.",
                "The podcast host calls {name} \"underrated.\" {formerChampionLine}",
                "{name} tells the {hometown} story on a podcast again. It gets better every time.");

            // Career beats (the career log, career history, toasts)
            c.Register("career.title_win",
                "{name} wins the {title}! {formerChampionLine}",
                "Gold around the waist: {name}, {title} champion.",
                "{name} has done it: the {title} is theirs.",
                "From {hometown} to {title} champion. {returningLine}",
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
                "Former {title} champion.",
                "Once held the {title}.",
                "The {title} has had their name on it.",
                "Wore the {title} once. Wants it again.",
                "A former {title} titleholder.");
            c.Register("career.returning",
                "Welcome back, {name}.",
                "{name} has been here before.",
                "The veteran returns.",
                "{name} knows this road.",
                "This isn't {name}'s first climb.");
        }
    }
}
