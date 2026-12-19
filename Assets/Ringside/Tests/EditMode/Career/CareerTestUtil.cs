using System;
using System.Collections.Generic;
using Ringside.Career;
using Ringside.Quality;
using Ringside.Sim;

namespace Ringside.Tests.Career
{
    /// <summary>
    /// Test serializer for CareerSave. Headless (dotnet test): System.Text.Json with IncludeFields.
    /// In Unity's Test Runner: JsonUtility (which is what the game uses), so the same tests also prove
    /// CareerSave stays JsonUtility-compatible.
    /// </summary>
    public sealed class TestJsonSerializer : ISaveSerializer
    {
#if UNITY_5_3_OR_NEWER
        public string Serialize(CareerSave save) => UnityEngine.JsonUtility.ToJson(save);
        public CareerSave Deserialize(string text) => UnityEngine.JsonUtility.FromJson<CareerSave>(text);
#else
        static readonly System.Text.Json.JsonSerializerOptions Opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        public string Serialize(CareerSave save) => System.Text.Json.JsonSerializer.Serialize(save, Opts);
        public CareerSave Deserialize(string text) => System.Text.Json.JsonSerializer.Deserialize<CareerSave>(text, Opts);
#endif
    }

    public static class CareerTestUtil
    {
        public static readonly TestJsonSerializer Json = new TestJsonSerializer();

        public static QualityReport Stars(double s) => new QualityReport { Stars = s, DisplayStars = MatchQualityScorer.RoundToHalf(s) };

        /// <summary>Options that never depend on the stub scorer's exact values.</summary>
        public static CareerOptions Options(int seed, double stars = 2.5, Difficulty d = Difficulty.Standard)
        {
            return new CareerOptions { Seed = seed, Difficulty = d, Name = "Test Kid", QualityOverride = (c, r) => Stars(stars) };
        }

        /// <summary>Fake sim: the player (team A) wins or loses without running ticks.</summary>
        public static MatchResult Result(MatchConfig cfg, bool playerWins) => new MatchResult
        {
            WinningTeam = playerWins ? 0 : 1, WinnerSlot = playerWins ? 0 : 2, LoserSlot = playerWins ? 2 : 0,
            FinishType = FinishType.Pinfall, Ticks = 180, Seed = cfg.Seed,
        };

        public static CareerSave Clone(CareerSave s) => Json.Deserialize(Json.Serialize(s));

        /// <summary>Quick-week until the predicate holds (or the cap is hit). Returns weeks run.</summary>
        public static int RunUntil(CareerManager cm, Func<CareerManager, bool> done, int maxWeeks)
        {
            for (int i = 0; i < maxWeeks; i++)
            {
                if (done(cm)) return i;
                cm.QuickWeek();
            }
            return maxWeeks;
        }

        public static int Count(this IReadOnlyList<Offer> offers, Func<Offer, bool> f)
        {
            int n = 0;
            foreach (var o in offers) if (f(o)) n++;
            return n;
        }

        public static bool HasLog(CareerManager cm, string type, string contains = null)
        {
            foreach (var e in cm.Save.History) if (e.Type == type && (contains == null || e.Detail.Contains(contains))) return true;
            return false;
        }

        public static List<CareerLogEntry> Logs(CareerManager cm, string type)
        {
            var l = new List<CareerLogEntry>();
            foreach (var e in cm.Save.History) if (e.Type == type) l.Add(e);
            return l;
        }
    }
}
