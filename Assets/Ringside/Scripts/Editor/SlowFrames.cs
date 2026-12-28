using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// "profile SECONDS" (remote hook, in play mode): records with Unity's own profiler and writes for every slow frame what
    /// the time went to, as a tree, to Temp/ringside-slow.txt. The game's own <see cref="Ringside.Presentation.Hitch"/> only
    /// knows the work it was told to watch.
    /// </summary>
    public static class SlowFrames
    {
        const float Slow = 60f, Branch = 4f; // ms: a frame worth writing down, a branch of it worth following
        const int Deepest = 26;
        static readonly string OutPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "ringside-slow.txt"));
        static double _until;
        static int _seen, _written;

        public static void Begin(float seconds)
        {
            EditorApplication.update -= Look;
            File.WriteAllText(OutPath, "");
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.enabled = true;
            _seen = -1; _written = 0;
            _until = EditorApplication.timeSinceStartup + seconds;
            EditorApplication.update += Look;
            Debug.Log("[Ringside] profiling for " + seconds + " s");
        }

        static void Look()
        {
            // A few frames behind the newest, which may still be on its way in.
            int last = ProfilerDriver.lastFrameIndex - 2, first = Mathf.Max(ProfilerDriver.firstFrameIndex, _seen + 1);
            for (int f = first; f >= 0 && f <= last; f++) { _seen = f; Read(f); }
            if (EditorApplication.isPlaying && EditorApplication.timeSinceStartup < _until) return;
            EditorApplication.update -= Look;
            ProfilerDriver.enabled = false;
            File.AppendAllText(OutPath, "done: " + _written + " slow frames\n");
            Debug.Log("[Ringside] profiling done: " + _written + " slow frames in " + OutPath);
        }

        static void Read(int frame)
        {
            using (var view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false))
            {
                if (view == null || !view.valid) return;
                var top = new List<int>();
                view.GetItemChildren(view.GetRootItemID(), top);
                float game = 0f;
                foreach (int id in top) if (view.GetItemName(id) != "EditorLoop") game += Total(view, id);
                if (game < Slow) return;
                _written++;
                var sb = new StringBuilder("frame " + frame + ", " + game.ToString("0") + " ms\n");
                foreach (int id in top) if (view.GetItemName(id) != "EditorLoop") Write(view, id, 1, sb);
                File.AppendAllText(OutPath, sb.ToString());
            }
        }

        static float Total(HierarchyFrameDataView v, int id) => v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnTotalTime);

        static void Write(HierarchyFrameDataView v, int id, int depth, StringBuilder sb)
        {
            float ms = Total(v, id);
            if (ms < Branch || depth > Deepest) return;
            sb.Append(' ', depth * 2).Append(v.GetItemName(id)).Append("  ").Append(ms.ToString("0.0")).Append(" ms, own ")
                .Append(v.GetItemColumnDataAsFloat(id, HierarchyFrameDataView.columnSelfTime).ToString("0.0")).Append(", calls ")
                .Append(v.GetItemColumnData(id, HierarchyFrameDataView.columnCalls)).Append(", memory ")
                .Append(v.GetItemColumnData(id, HierarchyFrameDataView.columnGcMemory)).Append('\n');
            var children = new List<int>();
            v.GetItemChildren(id, children);
            foreach (int child in children) Write(v, child, depth + 1, sb);
        }
    }
}
