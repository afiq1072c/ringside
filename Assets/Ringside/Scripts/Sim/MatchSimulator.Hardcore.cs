namespace Ringside.Sim
{
    /// <summary>
    /// Hardcore rules: chairs and one table come into play after the opening wrestling, weapon shots can bust a
    /// wrestler open, and the fight spills outside more often. Weapon moves go through the same stat-weighted hit roll
    /// as every other move. Numbers in Balance.Stipulations.cs. A match without the stipulation draws no extra RNG.
    /// </summary>
    public sealed partial class MatchSimulator
    {
        bool Hardcore => _cfg.Stipulation == MatchStipulation.Hardcore;

        int _chairShots, _lastWeaponTick = -999;
        bool _settingTable, _tableUp, _tableBroken;
        bool? _tableMatch; // decided once, at the first chance to fetch one
        readonly int[] _blood = new int[4];

        /// <summary>Blood level of <paramref name="slot"/> (0 = not cut, up to Balance.HardcoreMaxBlood).</summary>
        public int BloodLevel(int slot) => _blood[slot];
        /// <summary>A table is set up and has not been broken yet.</summary>
        public bool TableStanding => _tableUp && !_tableBroken;

        /// <summary>The weapon move (or the table set-up) <paramref name="atk"/> goes for this tick; null = wrestle on.</summary>
        MoveDef PickHardcoreMove(int atk, int def)
        {
            if (!Hardcore || _exchangeOn || _tick <= Balance.HardcoreEarliestWeaponTick) return null;
            double chairChance = Balance.HardcoreChairChance[(int)_beat];
            if (chairChance <= 0) return null; // the opening is still wrestled

            if (TableStanding && Roll() < Balance.HardcoreTableSlamChance) return MoveCatalog.TableSlam;
            if (_tick - _lastWeaponTick < Balance.HardcoreWeaponCooldownTicks) return null;
            if (!_tableUp && _beat >= MatchBeat.Comeback)
            {
                if (_tableMatch == null) _tableMatch = Roll() < Balance.HardcoreTableMatchChance;
            }
            if (!_tableUp && _tableMatch == true && Roll() < Balance.HardcoreTableSetupChance)
            {
                _settingTable = true;
                return MoveCatalog.Taunt; // he drags it out and plays to the crowd; a counter stops him
            }
            if (_chairShots < Balance.HardcoreMaxChairShots && Roll() < chairChance)
            {
                _chairShots++; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "chair" });
                return MoveCatalog.ChairShot;
            }
            return null;
        }

        void AfterHardcoreHit(int atk, int def, MoveDef move)
        {
            if (_settingTable)
            {
                _settingTable = false; _tableUp = true; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "table" });
                Pop(Balance.CrowdPopTable);
                return;
            }
            double cut;
            if (move == MoveCatalog.TableSlam)
            {
                _tableBroken = true; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "table broken" });
                Pop(1.0);
                cut = Balance.HardcoreTableBloodChance;
            }
            else if (move == MoveCatalog.ChairShot)
            {
                Pop(Balance.CrowdPopChairShot);
                cut = Balance.HardcoreChairBloodChance;
            }
            else return;

            if (_blood[def] >= Balance.HardcoreMaxBlood || Roll() >= cut) return;
            _blood[def]++;
            Emit(new MatchEvent { Type = MatchEventType.Blood, Actor = def, Target = atk, Value = _blood[def] });
        }
    }
}
