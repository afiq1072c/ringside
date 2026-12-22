using System.Collections.Generic;
using Ringside.Sim.Commentary;

namespace Ringside.World
{
    /// <summary>
    /// Procedural news-feed templates (5+ variants per key) on the shared TemplateComposer.
    /// Optional slots ({formerChampionLine}, {returningLine}) collapse when empty.
    /// </summary>
    public sealed class NewsBank
    {
        readonly TemplateComposer _c;
        public TemplateComposer Composer => _c;

        public NewsBank(int seed)
        {
            _c = new TemplateComposer(seed);
            Register(_c);
        }

        public string Compose(string key, IDictionary<string, string> slots) => _c.Compose(key, slots);

        public static Dictionary<string, string> Slots(params string[] kv)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
            return d;
        }

        public static void Register(TemplateComposer c)
        {
            c.SetVariants("hype", "stunned", "shocked", "electrified", "rocked", "silenced");
            c.Register("news.title_change",
                "{winner} wins the {title}! {loser}'s reign is over.",
                "NEW CHAMPION: {winner} takes the {title} from {loser} at {promotion}.",
                "{promotion} has a new {title} holder: {winner}. The locker room is buzzing.",
                "{loser} drops the {title} to {winner} in a match fans will talk about for weeks.",
                "It's official: {winner} is your {belt} champion.",
                "{winner} finally climbs the mountain in {promotion}: {belt} champion.");
            // A vacant title has no loser to name.
            c.Register("news.title_filled",
                "{winner} wins the vacant {title}!",
                "NEW CHAMPION: {winner} claims the vacant {title} at {promotion}.",
                "{promotion} fills the vacancy: {winner} is {belt} champion.",
                "The {title} has an owner again, and it's {winner}.",
                "{winner} seizes the empty throne in {promotion}: {belt} champion.");
            c.Register("news.title_defense",
                "{winner} retains the {title} against {loser}.",
                "{loser} came close, but {winner} is still {belt} champion.",
                "Another night, another defense: {winner} keeps the {title}.",
                "{winner} turns back {loser}. The {title} stays home.",
                "{promotion}: {winner} survives {loser} with the {title} on the line.");
            // Tag titles: two people and plural belts.
            c.Register("news.title_change.tag",
                "{winner} win the {title}! The reign of {loser} is over.",
                "NEW CHAMPIONS: {winner} take the {title} from {loser} at {promotion}.",
                "{promotion} has new {belt} champions: {winner}.",
                "{loser} drop the {title} to {winner} in a match fans will talk about for weeks.",
                "It's official: {winner} are your {belt} champions.");
            c.Register("news.title_filled.tag",
                "{winner} win the vacant {title}!",
                "NEW CHAMPIONS: {winner} claim the vacant {title} at {promotion}.",
                "{promotion} fills the vacancy: {winner} are {belt} champions.",
                "The {title} are back in business, and {winner} have them.",
                "{winner} are the new {belt} champions in {promotion}.");
            c.Register("news.title_defense.tag",
                "{winner} retain the {title} against {loser}.",
                "{loser} came close, but {winner} are still {belt} champions.",
                "Another night, another defense for {winner}.",
                "{winner} turn back {loser} and keep the gold.",
                "{promotion}: {winner} survive {loser} with the {title} on the line.");
            c.Register("news.upset",
                "UPSET at {promotion}: {winner} beats {loser}!",
                "Nobody saw it coming: {winner} topples {loser}.",
                "{loser} was supposed to roll. {winner} had other plans.",
                "The crowd at {promotion} was {hype} when {winner} pinned {loser}.",
                "Underdog story of the week: {winner} over {loser}.");
            c.Register("news.result",
                "{winner} defeats {loser} at {promotion}.",
                "{winner} picks up a win over {loser}.",
                "{promotion} results: {winner} def. {loser}.",
                "{winner} stays hot with a win against {loser}.",
                "{loser} comes up short against {winner}.");
            c.Register("news.champion_injured",
                "{champion} is injured! The {title} is vacated.",
                "Bad news in {promotion}: {champion} is hurt and the {title} is up for grabs.",
                "{champion} will miss months. {promotion} declares the {title} vacant.",
                "Injury forces {champion} to surrender the {title}.",
                "The {title} has no owner: {champion} is out injured.");
            c.Register("news.tournament_slot",
                "A slot just opened in the {event}. Who wants it?",
                "{name} withdraws from the {event}; {promotion} is looking for a replacement.",
                "Late scratch: the {event} needs one more name.",
                "{promotion} has an open spot in the {event}.",
                "Injury opens a door in the {event}.");
            c.Register("news.tournament_win",
                "{winner} wins the {event}!",
                "The {event} belongs to {winner}.",
                "{winner} survives the {event} and earns a title shot.",
                "{event} final: {winner} def. {loser}.",
                "After weeks of war, {winner} is your {event} winner.");
            c.Register("news.rival_climb",
                "{rival} signs with {promotion}. {manager} is already talking trash.",
                "{manager}'s client {rival} moves up: {promotion} comes calling.",
                "{rival} makes the jump to {promotion}. {player} must be watching.",
                "The Golden Boy climbs again: {rival} debuts in {promotion}.",
                "{rival} is on the rise. {manager}: \"{player} who?\"");
            c.Register("news.rival_title",
                "{rival} wins the {title}! {manager} calls it \"inevitable.\"",
                "{rival} is the new {belt} champion. {player} has some catching up to do.",
                "Gold for the Golden Boy: {rival} takes the {title}.",
                "{manager} raises {rival}'s hand: {belt} champion.",
                "{rival} wins the {title} and calls out {player} on the mic.");
            c.Register("news.rival_taunt", // Silas Crane never jokes: he does something, or he says very little
                "{manager} watched {player}'s last match from the back row. He left before the end.",
                "{manager} buys another small promotion. Everybody who worked there is let go.",
                "Asked about {player}, {manager} looks at his watch. \"There is time.\"",
                "{rival} works a third night in a row. {manager}: \"He asked for it.\"",
                "{manager} is seen in {hometown}, asking old neighbours about {player}.");
            c.Register("news.rival_taunt.later", // the next rivals' manager is a salesman, not a second Crane
                "{manager} tells the local paper that {rival} has already beaten {player}. They haven't met.",
                "{manager} sends {player} a signed photograph of {rival}. Frame included.",
                "{manager} books the biggest table in {hometown} and leaves one seat empty for {player}.",
                "{rival} trains in the rain. {manager} holds the umbrella over the camera.");
            c.Register("news.player_title",
                "{player} wins the {title}! {formerChampionLine}",
                "{player} is the new {belt} champion. {returningLine}",
                "From {hometown} to the {title}: {player} wins gold.",
                "{player} takes the {title}. {manager} is nowhere to be found.",
                "Champion: {player}, {title}.");
            c.Register("news.player_tier",
                "{player} signs with {promotion}. {returningLine}",
                "{promotion} lands {player}. {formerChampionLine}",
                "{player} debuts in {promotion} next week.",
                "Big move: {player} heads to {promotion}.",
                "{promotion} welcomes {player}. {returningLine}");
            c.Register("news.player_fall",
                "{player} steps away from {promotion}. Fans wonder if this is the end.",
                "A hard week for {player}: the top of the card will look different without them.",
                "{player}'s run at the top comes to an end. For now.",
                "Everyone falls. {player} just did, in public.",
                "{player} leaves {promotion}. \"I'll be back,\" says one sign in the crowd.");
            c.Register("news.retirement",
                "{name} retires after a long career.",
                "{name} hangs up the boots.",
                "Farewell to {name}: a career remembered.",
                "{name} says goodbye to {promotion}.",
                "One last bow from {name}.");
            c.Register("news.debut",
                "{name} debuts in {promotion}.",
                "New face in {promotion}: {name}.",
                "{promotion} signs {name} out of {hometown}.",
                "Keep an eye on {name}: just signed with {promotion}.",
                "{name} arrives in {promotion} with something to prove.");
        }
    }
}
