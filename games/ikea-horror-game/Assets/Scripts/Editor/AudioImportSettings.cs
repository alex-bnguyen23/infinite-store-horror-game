using UnityEditor;
using UnityEngine;

// Import settings for everything under Assets/Audio, applied automatically on import.
//  - Music, the ambience bed and PA messages: stereo where the source is, compressed in memory, loaded in the background.
//  - Short effects: mono (they are spatialized or 2D one-shots), decompressed on load so they play instantly.
// Vorbis everywhere keeps the WebGL download small; the source WAVs stay lossless in asset/music/.
public sealed class AudioImportSettings : AssetPostprocessor
{
    const string Root = "Assets/Audio/";

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Root)) return;
        var importer = (AudioImporter)assetImporter;

        bool music = assetPath.StartsWith(Root + "Music/");
        bool bed = assetPath.Contains("AfterHours");
        bool speech = assetPath.StartsWith(Root + "Ambience/PA/");
        bool streamed = music || bed || speech;

        importer.forceToMono = !(music || bed);
        importer.loadInBackground = streamed;

        var settings = importer.defaultSampleSettings;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = streamed ? 0.6f : 0.7f;
        settings.loadType = streamed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        settings.preloadAudioData = true;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        importer.defaultSampleSettings = settings;
    }
}
