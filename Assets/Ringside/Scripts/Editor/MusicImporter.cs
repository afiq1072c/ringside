using UnityEditor;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Import settings for the music (anything under Resources/Ringside/Music): in memory, still compressed (about 1.5 MB
    /// a song), read together with the clip so that <see cref="Ringside.Presentation.Music"/> can fetch it in the
    /// background. Unity's default unpacks a whole song, tens of megabytes; streaming opened the file in the middle of a
    /// match and froze it for up to a quarter of a second. The short sounds beside it are unpacked up front.
    /// </summary>
    public sealed class MusicImporter : AssetPostprocessor
    {
        const string Folder = "/Resources/Ringside/Music/", Sounds = "/Resources/Ringside/Audio/";

        public override uint GetVersion() => 2; // bump to re-import songs already in a project

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            bool song = path.Contains(Folder);
            if (!song && !path.Contains(Sounds)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.loadType = song ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = false;
        }
    }
}
