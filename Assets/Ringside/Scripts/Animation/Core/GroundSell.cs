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
    }
}
