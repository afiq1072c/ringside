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

        // chairs: fetched and then swung (or lost), left lying on the mat to be landed on
        int _armed = -1, _armedTick, _chairLandings;
        bool _fetching, _chairDown, _lastSpotHit;

        /// <summary>The weapon move (or the fetch, or the table set-up) <paramref name="atk"/> goes for this tick; null = wrestle on.</summary>
        MoveDef PickHardcoreMove(int atk, int def)
        {
            if (!Hardcore) return null;
            _fetching = false;
            if (_exchangeOn || _tick <= Balance.HardcoreEarliestWeaponTick) return null;
            if (_armed >= 0)
            {
                if (TeamOf(atk) == _armed) { _armed = -1; return SwingChair(atk, def); }
                _armed = -1; _chairDown = true;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "disarm" });
                return null;
            }
            double chairChance = Balance.HardcoreChairChance[(int)_beat];
            if (chairChance <= 0) return null;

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
                if (Roll() >= Balance.HardcoreFetchChance) return SwingChair(atk, def);
                _fetching = true; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "fetch" });
                return MoveCatalog.Taunt; // he goes under the ring for it; a counter stops him
            }
            return null;
        }

        MoveDef SwingChair(int atk, int def)
        {
            _chairShots++; _lastWeaponTick = _tick; _chairDown = true;
            Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "chair" });
            return MoveCatalog.ChairShot;
        }

        /// <summary>The man who has just picked up a chair usually gets to use it. Rolls only while somebody holds one.</summary>
        bool ArmedInitiative(out int team)
        {
            team = _armed;
            if (team < 0) return false;
            if (_tick - _armedTick > Balance.HardcoreArmedTicks) { _armed = -1; return false; }
            return CanWinTick(team) && Roll() < Balance.HardcoreArmedInitiative;
        }

        /// <summary>A chair shot out on the floor.</summary>
        bool FloorChair(int atk, int def)
        {
            if (!Hardcore || _tick <= Balance.HardcoreEarliestWeaponTick || _count < 2 || _chairShots >= Balance.HardcoreMaxChairShots || Roll() >= Balance.HardcoreFloorChairChance) return false;
            _chairShots++; _lastWeaponTick = _tick;
            Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "chair" });
            return true;
        }

        void AfterHardcoreMiss() { _settingTable = false; _fetching = false; }

        void AfterHardcoreHit(int atk, int def, MoveDef move)
        {
            if (_settingTable)
            {
                _settingTable = false; _tableUp = true; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "table" });
                Pop(Balance.CrowdPopTable);
                return;
            }
            if (_fetching)
            {
                _fetching = false; _armed = TeamOf(atk); _armedTick = _tick;
                Pop(Balance.CrowdPopChairFetch);
                return;
            }
            if (move == MoveCatalog.TableSlam)
            {
                _tableBroken = true; _lastWeaponTick = _tick;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "table broken" });
                Pop(1.0);
                Bleed(atk, def, Balance.HardcoreTableBloodChance);
            }
            else if (move == MoveCatalog.ChairShot)
            {
                Pop(Balance.CrowdPopChairShot);
                Bleed(atk, def, Balance.HardcoreChairBloodChance);
            }
            else if (move.Kind == MoveKind.Slam && _chairDown && _loc[def] == RingLocation.InRing
                     && _chairLandings < Balance.HardcoreMaxChairLandings && Roll() < Balance.HardcoreChairLandingChance)
            {
                _chairLandings++;
                Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = "onto chair" });
                Pop(Balance.CrowdPopChairShot);
                Bleed(atk, def, Balance.HardcoreChairBloodChance);
            }
        }

        /// <summary>Most hardcore finishers go through something (the table if one is standing, else a chair); the rest are clean.</summary>
        void HardcoreFinisher(int atk, int def)
        {
            if (Roll() >= Balance.HardcoreWeaponFinishChance) { _armed = -1; return; }
            bool table = TableStanding;
            _armed = -1;
            if (table) _tableBroken = true;
            _lastWeaponTick = _tick;
            Emit(new MatchEvent { Type = MatchEventType.Weapon, Actor = atk, Target = def, Detail = table ? "finish table" : "finish chair" });
            Bleed(atk, def, table ? Balance.HardcoreTableBloodChance : Balance.HardcoreChairBloodChance);
        }

        void Bleed(int atk, int def, double chance)
        {
            if (_blood[def] >= Balance.HardcoreMaxBlood || Roll() >= chance) return;
            _blood[def]++;
            Emit(new MatchEvent { Type = MatchEventType.Blood, Actor = def, Target = atk, Value = _blood[def] });
        }
    }
}
