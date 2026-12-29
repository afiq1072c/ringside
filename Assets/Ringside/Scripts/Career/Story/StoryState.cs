using System;
using System.Collections.Generic;

namespace Ringside.Career
{
    /// <summary>How far the story has been told in this career. Part of the save; old saves load with Version 0.</summary>
    [Serializable]
    public sealed class StoryState
    {
        /// <summary>1 = this career started with the story (or was brought up to it when it was loaded).</summary>
        public int Version;
        /// <summary>Chapters already shown (StoryChapter numbers), and the week of the last one.</summary>
        public List<int> Seen = new List<int>();
        public int LastWeek = -1000;
        /// <summary>How the first match went, for watching that chapter again.</summary>
        public bool FirstMatchWon;
        /// <summary>Short scenes already shown (StoryBeat ids), the answer given to each (-1 = it did not ask), and the week of the last.</summary>
        public List<string> Beats = new List<string>();
        public List<int> Answers = new List<int>();
        public int LastBeatWeek = -1000;
        /// <summary>A later career's own story (CareerManager.Heirs.cs): the week it last turned. Its scenes are in Beats as "g1:id".</summary>
        public int StageWeek = -1000;
        /// <summary>How the manager and the wrestler get on, 0 to 10; in a later career, the wrestler and the one in the chair.</summary>
        public int Bond = Ringside.Balance.StoryBondStart;
    }
}
