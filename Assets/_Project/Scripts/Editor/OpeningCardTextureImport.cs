using System.IO;
using UnityEditor;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.EditorTools
{
    /// <summary>
    /// Import settings for Epsilon's opening-card lettering (opening_line_*.png). The @2x line 2 is
    /// ~6000 px wide, past Unity's default 2048 Max Size, so it would be silently downscaled.
    /// Sets Sprite, no mipmaps, clamp, 8192 max, high-quality compression (BC7 on Windows keeps clean alpha).
    /// Runs only on first import or reimport; it won't fight manual changes to other textures.
    /// </summary>
    public sealed class OpeningCardTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            string file = Path.GetFileName(assetPath);
            if (!file.StartsWith("opening_line_") || !file.EndsWith(".png")) return;

            TextureImporter ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 8192;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
