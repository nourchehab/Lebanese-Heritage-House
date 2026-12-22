// Import settings for the game's 2D pictures: everything under Assets/Resources/ItemIcons and
// Assets/Resources/Minigames is a UI sprite (with transparency).
using UnityEditor;
using UnityEngine;

public class GameAssetImportSettings : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/SFX/")) return;
        var a = (AudioImporter)assetImporter;
        var st = a.defaultSampleSettings;
        if (assetPath.Contains("ambience"))
        {
            // the long nature recording streams from disk instead of sitting in memory
            st.loadType = AudioClipLoadType.Streaming;
            st.compressionFormat = AudioCompressionFormat.Vorbis;
            st.quality = 0.5f;
        }
        else
        {
            st.loadType = AudioClipLoadType.DecompressOnLoad; // short effects start instantly
        }
        a.defaultSampleSettings = st;
        a.loadInBackground = false;
    }

    void OnPreprocessTexture()
    {
        if (!(assetPath.StartsWith("Assets/Resources/ItemIcons/") || assetPath.StartsWith("Assets/Resources/Minigames/"))) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.isReadable = false;
    }
}
