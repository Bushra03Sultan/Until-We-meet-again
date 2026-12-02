using UnityEditor;
using UnityEngine;

namespace PenguinGame.EditorTools
{
    /// <summary>
    /// Keeps pixel art crisp. Any texture imported under Assets/PenguinGame/Art gets point filtering, no compression and
    /// no mipmaps, including final art dropped in later. Textures anywhere else in the project are not touched.
    /// Sprite type, pixels-per-unit and 9-slice borders are set on the first import only, so manual tweaks are kept.
    /// </summary>
    public class PixelArtImportRules : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/PenguinGame/Art/";

        private void OnPreprocessTexture()
        {
            if (!IsManaged(assetPath)) return;
            Apply((TextureImporter)assetImporter, assetPath, assetImporter.importSettingsMissing);
        }

        public static bool IsManaged(string path) =>
            path.StartsWith(ArtRoot, System.StringComparison.OrdinalIgnoreCase);

        /// <summary>Applies the pixel-art rules. With <paramref name="full"/> it also sets sprite type, PPU and borders.</summary>
        public static void Apply(TextureImporter importer, string path, bool full)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            if (!full) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            string file = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);

            if (path.Contains("/Art/UI/"))
            {
                // 25 PPU on a 100 reference-PPU canvas: one art pixel = 4 reference pixels (crisp 4x at 1920x1080).
                importer.spritePixelsPerUnit = 25f;
                if (file.StartsWith("button_")) importer.spriteBorder = new Vector4(3, 3, 3, 3);
                else if (file == "panel") importer.spriteBorder = new Vector4(5, 5, 5, 5);
                else importer.spriteBorder = Vector4.zero;
            }
            else if (path.Contains("/Art/Cutscenes/"))
            {
                importer.spritePixelsPerUnit = 100f;
            }
        }
    }
}
