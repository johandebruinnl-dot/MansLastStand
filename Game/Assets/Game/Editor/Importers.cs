using UnityEditor;
using UnityEngine;

namespace MLS.EditorTools
{
    /// <summary>Import settings follow from the file name: _n is a normal map, _m a mask (no colour space).</summary>
    class Importers : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Assets/Game/Resources/Textures")) return; var t = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            t.mipmapEnabled = true; t.anisoLevel = 8; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 2048; t.alphaSource = TextureImporterAlphaSource.FromInput; t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (n.EndsWith("_n")) { t.textureType = TextureImporterType.NormalMap; return; }
            t.textureType = TextureImporterType.Default; t.sRGBTexture = !(n.EndsWith("_m") || n == "noise" || n == "shiplights" || n == "hex");
            if (n.StartsWith("pl_")) { t.wrapModeV = TextureWrapMode.Clamp; if (n == "pl_rings") t.wrapMode = TextureWrapMode.Clamp; }
            if (n == "leaves" || n == "needles" || n == "grassblades") { t.wrapMode = TextureWrapMode.Clamp; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.42f; }
            if (n == "glow" || n == "smoke" || n == "fire" || n == "flash" || n == "ring" || n == "star" || n == "scorch" || n.StartsWith("face_")) t.wrapMode = TextureWrapMode.Clamp;
            if (n.StartsWith("art_")) t.wrapMode = TextureWrapMode.Clamp; // stored as 1024 x 2048, so that it can be compressed; the screen gives it its own shape back
            if (n.StartsWith("ic_")) { t.textureType = TextureImporterType.Default; t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = true; t.textureCompression = TextureImporterCompression.Uncompressed; }
        }
        void OnPreprocessAudio()
        {
            var a = (AudioImporter)assetImporter; bool music = assetPath.Contains("/music_"); var s = a.defaultSampleSettings; s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? 0.75f : 0.8f; a.defaultSampleSettings = s; a.forceToMono = !music && !assetPath.Contains("/amb_");
        }
    }
}
