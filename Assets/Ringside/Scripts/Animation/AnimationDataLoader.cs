using System.Collections.Generic;
using Ringside.Sim;
using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>Loads pose/move JSON TextAssets from Resources/Ringside/{Poses,Moves}; falls back to the embedded defaults.</summary>
    public static class AnimationDataLoader
    {
        static AnimationDatabase _db;

        public static AnimationDatabase Database
        {
            get
            {
                if (_db == null) _db = Load();
                return _db;
            }
        }

        public static void Reload() => _db = Load();

        static AnimationDatabase Load()
        {
            var errors = new List<string>();
            var db = AnimationDatabase.Load(
                a => Resources.Load<TextAsset>("Ringside/Poses/" + a)?.text,
                Resources.Load<TextAsset>("Ringside/Moves/moves")?.text,
                errors);
            foreach (var e in errors) Debug.LogWarning("[Ringside] Animation data fell back to defaults: " + e);
            return db;
        }
    }
}
