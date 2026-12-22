using UnityEditor;
using UnityEngine;

namespace Ringside.EditorTools
{
    /// <summary>
    /// Import settings for the music (anything under Resources/Ringside/Music): stream from disk. Unity's default
    /// decompresses a whole song into memory when it is first loaded, which stalls the frame and keeps tens of
    /// megabytes per song.
    /// </summary>
    public sealed class MusicImporter : AssetPostprocessor
    {
        const string Folder = "/Resources/Ringside/Music/";

        public override uint GetVersion() => 1; // bump to re-import songs already in a project

        void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains(Folder)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            s.preloadAudioData = false;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = true;
        }
    }
}
