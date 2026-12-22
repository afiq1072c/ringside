namespace Ringside.Animation
{
    /// <summary>
    /// Selling a move that lands on a body already lying on the mat (elbow drops, splashes, moonsaults): the stock
    /// sells open with a standing hit-react, which made the downed man pop up on his feet for the whole hit-stop
    /// (and flash white standing) before dropping again. On the mat the sell starts at its first "down" key instead.
    /// </summary>
    public static class GroundSell
    {
        /// <summary><paramref name="sell"/> from its first down key (unchanged when it has none or starts down).</summary>
        public static MoveSequence ForDowned(MoveSequence sell)
        {
            if (sell == null) return null;
            int at = sell.Keys.FindIndex(k => k.PoseName == PoseNames.Down);
            if (at <= 0) return sell;
            var s = new MoveSequence { Name = sell.Name + " (on the mat)", Sell = sell.Sell };
            for (int i = at; i < sell.Keys.Count; i++) s.Keys.Add(sell.Keys[i]);
            return s;
        }

        /// <summary>
        /// <paramref name="sell"/> stretched by <paramref name="extra"/> frames: longer flat on the mat, then up in stages (sitting,
        /// one knee) before the get-up it already has. A sell that never goes down sways on its feet for a while instead.
        /// </summary>
        public static MoveSequence Longer(MoveSequence sell, int extra)
        {
            if (sell == null || extra <= 0) return sell;
            int down = sell.Keys.FindIndex(k => k.PoseName == PoseNames.Down);
            var s = new MoveSequence { Name = sell.Name, Sell = sell.Sell };
            if (down < 0)
            {
                // on his feet: rocked, then a slow sway back to his guard (at most a second of it)
                int sway = System.Math.Min(extra, 60);
                for (int i = 0; i < sell.Keys.Count; i++)
                {
                    if (i == sell.Keys.Count - 1)
                        for (int f = 0, n = 0; f < sway; f += 10, n++) s.Add(n % 2 == 0 ? PoseNames.Stagger : PoseNames.StaggerB, 10, EaseType.Snap);
                    s.Keys.Add(sell.Keys[i]);
                }
                return s;
            }
            int seated = (int)(extra * Balance.SellSeatedShare), kneel = (int)(extra * Balance.SellKneelShare);
            bool staged = false;
            for (int i = 0; i < sell.Keys.Count; i++)
            {
                var k = sell.Keys[i];
                if (i == down) k = Held(k, extra - seated - kneel);
                else if (i > down && !staged && k.PoseName != PoseNames.Down)
                {
                    staged = true;
                    if (k.PoseName == Pixel.PixelPosesExtra.Seated) k = Held(k, seated);
                    else if (seated > 0) s.Add(Pixel.PixelPosesExtra.Seated, seated, EaseType.Snap);
                    s.Keys.Add(k);
                    if (i + 1 < sell.Keys.Count && sell.Keys[i + 1].PoseName == Pixel.PixelPosesExtra.Kneel) { s.Keys.Add(Held(sell.Keys[i + 1], kneel)); i++; }
                    continue;
                }
                s.Keys.Add(k);
            }
            return s;
        }

        /// <summary>The shoulder comes up, and that is all he has: flat again, then sitting, then a knee, then his feet.</summary>
        public static MoveSequence KickedOut(int frames) => new MoveSequence { Name = "kickout" }
            .Add(PoseNames.GetUp, 7, EaseType.EaseOut).Add(PoseNames.Down, (int)(frames * 0.5f), EaseType.EaseIn)
            .Add(Pixel.PixelPosesExtra.Seated, (int)(frames * 0.28f), EaseType.Snap).Add(Pixel.PixelPosesExtra.Kneel, (int)(frames * 0.22f), EaseType.Snap)
            .Add(PoseNames.GetUp, 8, EaseType.EaseOut).Add(PoseNames.Idle, 10, EaseType.EaseInOut);

        /// <summary>The man who had him beaten: thrown off the cover, on his knees, and slow to believe it.</summary>
        public static MoveSequence Disbelief(int frames) => new MoveSequence { Name = "disbelief" }
            .Add(PoseNames.HitReact, 5, EaseType.EaseOut).Add(Pixel.PixelPosesExtra.Kneel, (int)(frames * 0.75f), EaseType.Snap)
            .Add(PoseNames.GetUp, 8, EaseType.EaseOut).Add(PoseNames.Idle, 10, EaseType.EaseInOut);

        static MoveKeyframe Held(MoveKeyframe k, int frames) =>
            new MoveKeyframe { PoseName = k.PoseName, Frames = k.Frames + frames, Ease = k.Ease, IsHit = k.IsHit, Lunge = k.Lunge, Stretch = k.Stretch };
    }
}
