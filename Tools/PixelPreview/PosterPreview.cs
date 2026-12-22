using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ringside.Animation.Pixel;
using Ringside.Sim;

namespace PixelPreview
{
    /// <summary>
    /// The pictures of the pre-match screen for a few bookings: dotnet run -- outDir poster (add "film" for the whole
    /// signature reel). The texts are laid out in
    /// Unity; pre_match_mock.py puts the same measures over these pictures for a look without Unity.
    /// </summary>
    static class PosterPreview
    {
        public static void Run(string outDir, bool film)
        {
            MovesPreview.UseMotionAssets();
            var db = Ringside.Animation.AnimationDatabase.Default();
            var hero = new PixelLook { Trunks = Rgba.Hex(0xE0A020), Boots = Rgba.Hex(0xE8E4DA), Hair = Rgba.Hex(0x3A2414), Archetype = Archetype.Technician };
            var big = new PixelLook { Trunks = Rgba.Hex(0x3A3F52), Boots = Rgba.Hex(0x30303C), Skin = Rgba.Hex(0x9A6242), Hair = Rgba.Hex(0x1A1418), Head = PixelHead.LongHair, Body = PixelBody.Heavy, Archetype = Archetype.Powerhouse };
            var mask = new PixelLook { Trunks = Rgba.Hex(0x19B359), Boots = Rgba.Hex(0xF2D03A), Head = PixelHead.Mask, Body = PixelBody.Light, Tights = true, Archetype = Archetype.HighFlyer };
            var show = new PixelLook { Trunks = Rgba.Hex(0x9433CC), Boots = Rgba.Hex(0xE8E4DA), Head = PixelHead.Mohawk, Singlet = true, Archetype = Archetype.Showman };
            WrestlerSnapshot W(string name, Archetype type, int p, int s, int t, int c, int st, string town, string finisher, params Trait[] traits) => new WrestlerSnapshot
            { Name = name, Archetype = type, Power = p, Speed = s, Toughness = t, Charisma = c, Stamina = st, Hometown = town, FinisherName = finisher, Traits = new List<Trait>(traits) };
            var danny = W("Danny Vega", Archetype.Technician, 58, 66, 61, 55, 70, "Fresno", "Vega Lock", Trait.ComebackKid, Trait.CounterWrestler);
            var goliath = W("Goliath Okoro", Archetype.Powerhouse, 82, 41, 78, 60, 52, "Lagos", "Landslide", Trait.Juggernaut);
            var rey = W("El Relampago", Archetype.HighFlyer, 44, 80, 47, 63, 58, "Puebla", "Lightning Strike", Trait.Daredevil);
            var longName = W("The Magnificent Bartholomew Kings", Archetype.Showman, 60, 57, 54, 79, 59, "Upper Saddle River", "The Standing Ovation", Trait.Showman, Trait.SubmissionSpecialist, Trait.CrowdFavorite);
            var people = new Dictionary<PixelLook, WrestlerSnapshot> { { hero, danny }, { big, goliath }, { mask, rey }, { show, longName } };
            void One(string name, int tier, ArenaVenue venue, Stakes stakes, MatchStipulation rules, PixelLook[] a, PixelLook[] b, string arena, string between, string moment = "", GamePlan plan = GamePlan.None)
            {
                var cfg = new MatchConfig { Tier = tier, Venue = venue, Stakes = stakes, Stipulation = rules, Seed = 7, ArenaName = arena, PlanA = plan, CareerMomentFlag = moment.Length > 0, CareerMomentLabel = moment };
                foreach (var l in a) cfg.TeamA.Add(people[l]);
                foreach (var l in b) cfg.TeamB.Add(people[l]);
                var la = FightPosterLayout.NameLines(cfg.TeamA.ConvertAll(w => w.Name)); var lb = FightPosterLayout.NameLines(cfg.TeamB.ConvertAll(w => w.Name));
                var plans = new List<object>();
                foreach (var g in GamePlans.All) plans.Add(new { name = GamePlans.Name(g), text = GamePlans.Describe(g), on = g == plan });
                object Side(List<WrestlerSnapshot> t) => t.ConvertAll(w => new { type = w.Archetype.ToString(), town = w.Hometown, finisher = w.FinisherName, signature = SignatureMoves.NameFor(w), traits = w.Traits.ConvertAll(x => x.ToString()) });
                // The video screen: which shot each picture shows, 20 pictures a second at the game's normal speed.
                var signature = new SignatureReel(SignatureReel.ShotsFor(cfg, a, b), db, stakes, rules);
                var reel = new List<int>();
                var screen = new PixelCanvas(SignatureReel.Width, SignatureReel.Height);
                PixelArenaLayers arenaLayers = null;
                string frames = Path.Combine(outDir, name + "_reel");
                if (Directory.Exists(frames)) Directory.Delete(frames, true);
                Directory.CreateDirectory(frames);
                double clock = 0; int shown = 0, last = signature.Shots.Count - 1; bool seenLast = false;
                while (reel.Count < 1200)
                {
                    signature.Render(screen, () => arenaLayers ??= PixelArenaPainter.Paint(tier, 7, venue));
                    Png.Save(screen.Crop(0, 0, signature.ViewWidth, signature.ViewHeight).Upscale(FightPosterLayout.ScreenW / signature.ViewWidth), Path.Combine(frames, $"f{reel.Count:0000}.png"));
                    reel.Add(signature.Current);
                    if (!film && (signature.Clip?.ImpactFrame ?? -1) >= 0) break; // one picture of a move landing is enough
                    clock += 60 * Ringside.Balance.PlayRate1x / 20; signature.Step((int)clock - shown); shown = (int)clock;
                    seenLast |= signature.Current == last;
                    if (seenLast && signature.Current != last) break;
                }
                File.WriteAllText(Path.Combine(outDir, name + ".json"), System.Text.Json.JsonSerializer.Serialize(new
                {
                    head = FightPosterLayout.Headline(cfg, null), place = FightPosterLayout.Place(cfg), moment, rules = FightPosterLayout.Rules(rules), between,
                    reel, shots = signature.Shots.Select(x => new { move = x.MoveName, by = x.Wrestler, right = x.Right }),
                    rows = FightPosterLayout.Rows(cfg).ConvertAll(r => new object[] { r.label, r.a, r.b }),
                    nameA = la, sizeA = FightPosterLayout.NameSize(la), nameB = lb, sizeB = FightPosterLayout.NameSize(lb),
                    a = Side(cfg.TeamA), b = Side(cfg.TeamB), scouting = GamePlans.Scouting(cfg.TeamA, cfg.TeamB), plans,
                    odds = MonteCarloOdds.WinRateA(cfg, Ringside.Balance.OddsSimulations), hype = Ringside.Quality.MatchQualityScorer.ComputeHype(cfg, 50).Total,
                }));
                string P(string part) => Path.Combine(outDir, name + "_" + part + ".png");
                Png.Save(FightPosterArt.Backdrop(tier, venue), P("back"));
                Png.Save(FightPosterArt.Corner(a, stakes, false), P("a"));
                Png.Save(FightPosterArt.Corner(b, stakes, true), P("b"));
                Png.Save(FightPosterArt.Tape(stakes, rules), P("tape"));
            }
            One("title", 3, ArenaVenue.ByTier, Stakes.Title, MatchStipulation.Standard, new[] { hero }, new[] { big }, "The Grand Dome", "Rivalry 62/100 · head-to-head 1-2", "First title shot", GamePlan.WearDown);
            One("hardcore", 1, ArenaVenue.ByTier, Stakes.Grudge, MatchStipulation.Hardcore, new[] { hero }, new[] { show }, "Eastside Rec Center", "Rivalry 40/100 · head-to-head 0-1 · GRUDGE MATCH");
            One("tag", 2, ArenaVenue.ByTier, Stakes.Standard, MatchStipulation.Standard, new[] { hero, mask }, new[] { show, big }, "Channel 9 Arena", "First meeting.");
            One("backyard", 0, ArenaVenue.ByTier, Stakes.Standard, MatchStipulation.Standard, new[] { hero }, new[] { mask }, "Mulligan's Backyard", "First match. Nobody knows your name yet.");
            One("ironman", 3, ArenaVenue.ByTier, Stakes.Standard, MatchStipulation.IronMan, new[] { mask }, new[] { show }, "The Grand Dome", "First meeting · WIN AND THE TITLE SHOT IS YOURS");
            One("dojo", 1, ArenaVenue.Dojo, Stakes.Standard, MatchStipulation.TwoOutOfThreeFalls, new[] { hero }, new[] { big }, "The Dojo", "A senior across the ring. Losing is expected: give them a match to remember.");
        }
    }
}
