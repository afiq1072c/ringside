using Ringside.Sim;
using UnityEngine;

namespace Ringside.UI
{
    /// <summary>
    /// Connection check: runs the real pure-C# MatchSimulator inside Unity, one tick every 0.25s
    /// (8x speed), and prints momentum, crowd and the latest event. Replaced by the full match screen.
    /// </summary>
    public sealed class SimSmokeTest : MonoBehaviour
    {
        MatchSimulator _sim;
        string _last = "";
        float _timer;
        int _seed = 1;

        void Start() => NewMatch();

        void NewMatch()
        {
            var a = new WrestlerSnapshot { Name = "\"Mad Dog\" Mulligan", Archetype = Archetype.Powerhouse, Power = 75, Speed = 45, Toughness = 70, Charisma = 55, Stamina = 60, FinisherName = "Doghouse Driver" };
            var b = new WrestlerSnapshot { Name = "Kid Comet", Archetype = Archetype.HighFlyer, Power = 50, Speed = 80, Toughness = 50, Charisma = 65, Stamina = 65, FinisherName = "Comet Crash" };
            _sim = new MatchSimulator(MatchConfig.Singles(a, b, 1, _seed++));
            _sim.OnMove += (name, frame) => _last = $"{name} (hit frame {frame})";
            _sim.OnNearFall += e => _last = "NEAR-FALL! " + _last;
            _sim.OnPin += e => _last = $"{_sim.Wrestler(e.Actor).Name} WINS with the {_sim.Wrestler(e.Actor).FinisherName}!";
        }

        void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < 0.25f) return;
            _timer = 0;
            if (_sim.IsOver) { if (_sim.CurrentTick > 0 && Time.frameCount % 1 == 0) { _endWait += 0.25f; if (_endWait > 4f) { _endWait = 0; NewMatch(); } } return; }
            _sim.Step();
        }
        float _endWait;

        void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            float y = 60;
            GUI.Label(new Rect(20, y, 900, 30), $"Live sim check  |  tick {_sim.CurrentTick}  ({_sim.CurrentTick * Balance.SecondsPerTick / 60:0.0} min)  |  phase {_sim.CurrentPhase}", style); y += 34;
            GUI.Label(new Rect(20, y, 900, 30), $"{_sim.Wrestler(0).Name}: {Bar(_sim.Momentum(0))} {_sim.Momentum(0):0}", style); y += 30;
            GUI.Label(new Rect(20, y, 900, 30), $"{_sim.Wrestler(2).Name}: {Bar(_sim.Momentum(2))} {_sim.Momentum(2):0}", style); y += 30;
            GUI.Label(new Rect(20, y, 900, 30), $"Crowd: {Bar(_sim.CurrentCrowd)} {_sim.CurrentCrowd:0}", style); y += 30;
            GUI.Label(new Rect(20, y, 1200, 30), _last, style);
        }

        static string Bar(double v) => new string('|', (int)(v / 4)).PadRight(25, '.');
    }
}
