using System.Collections.Generic;
using Ringside.Animation;
using Ringside.Animation.Pixel;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Presentation
{
    /// <summary>
    /// Hardcore matches on screen: the chair in the swinger's hands, the table (standing, then broken), blood on the
    /// wrestlers and the mat. The sim always records blood; <see cref="MatchPresentationOptions.ShowBlood"/> off means
    /// none of it is drawn or talked about. Art: PixelHardcorePainter. Pixel presentation only.
    /// </summary>
    public sealed partial class MatchDirector
    {
        const int TableOrder = 50, StainOrder = -65; // table behind the wrestlers; stains on the mat, under the shadows

        readonly SpriteRenderer[] _chairs = new SpriteRenderer[4];
        readonly string[] _chairShown = new string[4];
        readonly int[] _chairDx = new int[4], _chairDy = new int[4];
        static readonly Dictionary<string, Sprite> _hardcoreSprites = new Dictionary<string, Sprite>();
        SpriteRenderer _table;
        bool _tableBreaking;
        int _stains;

        static Sprite HardcoreSprite(string key, System.Func<PixelCanvas> paint)
        {
            if (!_hardcoreSprites.TryGetValue(key, out var s) || s == null)
            {
                var c = paint();
                _hardcoreSprites[key] = s = PixelSprites.ToSprite(c, key, PixelSprites.PivotOf(c));
            }
            return s;
        }

        SpriteRenderer HardcoreRenderer(string name, Transform parent, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Every frame, after the bodies are placed: the folded chair follows the hands while it is being swung.</summary>
        void ApplyWeapons()
        {
            if (!_pixel || _cfg == null || _cfg.Stipulation != MatchStipulation.Hardcore) return;
            for (int i = 0; i < 4; i++)
            {
                var v = _views[i];
                if (v == null || v.Anim.Pixel == null) continue;
                string sprite = v.Anim.Pixel.CurrentSprite;
                if (sprite != PixelPosesExtra.ChairWindup && sprite != PixelPosesExtra.ChairSwing)
                {
                    if (_chairs[i] != null) _chairs[i].enabled = false;
                    continue;
                }
                if (_chairs[i] == null) _chairs[i] = HardcoreRenderer("Chair", v.Anim.transform, 0);
                var sr = _chairs[i];
                // the grip offset depends only on the pose, so it is looked up (and the chair painted) when the pose changes
                if (_chairShown[i] != sprite)
                {
                    var canvas = PixelHardcorePainter.ChairInHands(sprite, out _chairDx[i], out _chairDy[i]);
                    sr.sprite = HardcoreSprite("chair " + sprite, () => canvas);
                    _chairShown[i] = sprite;
                }
                int dx = _chairDx[i], dy = _chairDy[i];
                float ppu = Balance.PixelPPU;
                sr.enabled = true;
                sr.flipX = v.Anim.Facing < 0;
                sr.sortingOrder = v.Anim.Pixel.SortingBase + 3;
                sr.transform.localPosition = new Vector3((v.Anim.Facing < 0 ? -dx : dx) / ppu, (v.Anim.LiftPx - dy) / ppu, 0f);
            }
        }

        void ResetHardcore()
        {
            for (int i = 0; i < 4; i++) { _chairs[i] = null; _chairShown[i] = null; }
            _table = null; _tableBreaking = false; _stains = 0;
        }

        void ShowTable(bool broken, float x)
        {
            if (!_pixel) return;
            if (_table == null) _table = HardcoreRenderer("Table", _world, TableOrder);
            _table.sprite = broken ? HardcoreSprite("table broken", PixelHardcorePainter.TableBroken) : HardcoreSprite("table", PixelHardcorePainter.Table);
            _table.transform.position = new Vector3(PixelLayout.Snap(x), PixelLayout.Snap(FloorY), 0f);
        }

        void ShowBlood(WrestlerView v, int level)
        {
            if (!_pixel || v == null || v.Anim.Pixel == null || !_opts.ShowBlood) return;
            v.Anim.Pixel.SetBlood(level);
        }

        void AddStain(WrestlerView v)
        {
            if (!_pixel || v == null || !_opts.ShowBlood) return;
            var sr = HardcoreRenderer("Stain", _world, StainOrder);
            int variant = _stains++ % PixelHardcorePainter.StainVariants;
            sr.sprite = HardcoreSprite("stain " + variant, () => PixelHardcorePainter.Stain(variant));
            sr.transform.position = new Vector3(PixelLayout.Snap(v.Anim.FeetX), PixelLayout.Snap(v.Anim.BaseY), 0f);
        }

        /// <summary>Before the main move: the table is dragged under the man about to go through it.</summary>
        void PrepareHardcore(List<MatchEvent> events, MatchEvent main)
        {
            foreach (var e in events)
            {
                if (e.Type != MatchEventType.Weapon) continue;
                if (e.Detail == "chair") { _hud.Banner("CHAIR!", "", new Color(0.85f, 0.88f, 0.95f), Real(0.9f)); _audio.Gasp(); }
                else if (e.Detail == "table broken")
                {
                    var def = View(e.Target);
                    if (def == null) continue;
                    ShowTable(false, def.Anim.HomeX);
                    _tableBreaking = true;
                }
            }
        }

        /// <summary>The impact of a weapon move: the table gives way.</summary>
        void WeaponImpact(ImpactInfo info)
        {
            if (info.Move == MoveCatalog.ChairShot && info.Landed) _audio.Chair();
            if (!_tableBreaking || info.Move != MoveCatalog.TableSlam || !info.Landed) return;
            _audio.Table();
            _tableBreaking = false;
            ShowTable(true, info.Def.Anim.FeetX);
            _cam.Shake(Balance.ShakeMedium * Juice());
            _arena.Pop(1f);
            _audio.Pop(1f);
        }

        /// <summary>After the main move: a table set up, a wrestler busted open.</summary>
        void FinishHardcore(List<MatchEvent> events)
        {
            foreach (var e in events)
            {
                if (e.Type == MatchEventType.Weapon && e.Detail == "table")
                {
                    var v = View(e.Actor);
                    ShowTable(false, v != null && v.Anim.HomeX < 0f ? 1.5f : -1.5f);
                    _hud.Banner("TABLE!", "", new Color(1f, 0.75f, 0.4f), Real(1f));
                    _arena.Pop(0.7f);
                    _audio.Pop(0.5f);
                }
                else if (e.Type == MatchEventType.Blood)
                {
                    var v = View(e.Actor);
                    _audio.Gasp();
                    ShowBlood(v, (int)e.Value);
                    AddStain(v);
                }
            }
        }

        /// <summary>Catch the picture up with the sim after a skip or a highlight seek.</summary>
        void SyncHardcore()
        {
            if (!_pixel || _sim == null || _cfg.Stipulation != MatchStipulation.Hardcore) return;
            _tableBreaking = false;
            bool up = false, broken = false;
            foreach (var e in _sim.Result.Events)
                if (e.Type == MatchEventType.Weapon) { up |= e.Detail == "table"; broken |= e.Detail == "table broken"; }
            if (up) ShowTable(broken, broken ? 0f : 1.5f);
            else if (_table != null) _table.sprite = null;
            for (int i = 0; i < 4; i++)
                if (_views[i] != null) ShowBlood(_views[i], _sim.BloodLevel(i));
        }
    }
}
