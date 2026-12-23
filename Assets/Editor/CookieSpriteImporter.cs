#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CookieClicker.Editor
{
    public class CookieSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Sprites/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            if (assetPath.EndsWith("ui_card_rounded.png") || assetPath.EndsWith("ui_pill_rounded.png"))
            {
                importer.spriteBorder = new Vector4(28f, 28f, 28f, 28f);
            }
        }
    }
}
#endif
