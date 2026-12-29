using System;

namespace Ringside.UI
{
    public sealed partial class GameRoot
    {
        /// <summary>The next generation's look, before their first day: dealt at random, and the player's to change.</summary>
        public void ShowNewRookie(Action next)
        {
            if (Career == null || !Career.CanChangeLook) { next?.Invoke(); return; }
            Router.SetVisible(true);
            Router.Show(new NewCareerScreen(next));
        }
    }
}
