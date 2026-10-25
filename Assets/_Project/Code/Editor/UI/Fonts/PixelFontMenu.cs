using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using Object = UnityEngine.Object;

namespace _Project.Code.Editor.UI.Fonts
{
    // Rebuilding keeps each asset's GUID, so USS references survive.
    public sealed class PixelFontMenu
    {
        public const string TEXT_FONT_PATH = "Assets/_Project/UI/Fonts/Monogram/Monogram.asset";
        public const string TITLE_FONT_PATH = "Assets/_Project/UI/Fonts/Minogram/Minogram.asset";
        private const string TEXT_SOURCE_PATH = "Assets/_Project/UI/Fonts/Monogram/MonogramExtendedUa.ttf";
        private const string TITLE_LAYOUT_PATH = "Assets/_Project/UI/Fonts/Minogram/Minogram6x10.xml";
        private const string TITLE_ATLAS_PATH = "Assets/_Project/UI/Fonts/Minogram/Minogram6x10.png";

        // monogram draws one font pixel per screen pixel at this size.
        private const int TEXT_PIXEL_SIZE = 16;
        private const int TEXT_ATLAS_SIZE = 512;
        private const int TEXT_GLYPH_PADDING = 1;
        private const int LOADED_SIZE_PLACEHOLDER = 2;

        private const int TITLE_BASELINE_FROM_TOP = 8;
        private const int TITLE_ASCENT = 8;
        private const int TITLE_CAP_HEIGHT = 7;
        private const int TITLE_X_HEIGHT = 5;
        private const int TITLE_DESCENT = 2;
        private const int TITLE_SPACE_ADVANCE = 4;

        private const int FIRST_PRINTABLE_ASCII = 0x20;
        private const int LAST_PRINTABLE_ASCII = 0x7E;
        private const int FIRST_LATIN_SUPPLEMENT = 0xA0;
        private const int LAST_LATIN_SUPPLEMENT = 0xFF;
        private const int FIRST_CYRILLIC = 0x400;
        private const int LAST_CYRILLIC = 0x45F;
        private const int UKRAINIAN_GHE_UPPER = 0x490;
        private const int UKRAINIAN_GHE_LOWER = 0x491;

        [MenuItem("VoxTerra/UI/Build Pixel Fonts")]
        public static void BuildFromMenu()
        {
            new PixelFontMenu().BuildAll();
        }

        public void BuildAll()
        {
            BuildTitleFont();
            BuildTextFont();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fonts] Built {TITLE_FONT_PATH} and {TEXT_FONT_PATH}.");
        }

        private void BuildTitleFont()
        {
            Texture2D source = ReadableTexture(TITLE_ATLAS_PATH);
            BitmapFontLayout layout = new BitmapFontXmlReader().Read(File.ReadAllText(TITLE_LAYOUT_PATH));
            BitmapFontMetrics metrics = new BitmapFontMetrics(
                TITLE_BASELINE_FROM_TOP,
                TITLE_ASCENT,
                TITLE_CAP_HEIGHT,
                TITLE_X_HEIGHT,
                TITLE_DESCENT,
                TITLE_SPACE_ADVANCE
            );
            FontAsset font = new BitmapFontAssetBuilder().Build(layout, source, metrics);
            Object.DestroyImmediate(source);
            font.name = Path.GetFileNameWithoutExtension(TITLE_FONT_PATH);
            new FontAssetFile().Save(font, TITLE_FONT_PATH);
        }

        private void BuildTextFont()
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>(TEXT_SOURCE_PATH);
            FontAsset font = FontAsset.CreateFontAsset(
                source,
                TEXT_PIXEL_SIZE,
                TEXT_GLYPH_PADDING,
                GlyphRenderMode.RASTER_HINTED,
                TEXT_ATLAS_SIZE,
                TEXT_ATLAS_SIZE,
                AtlasPopulationMode.Dynamic,
                false
            );
            font.name = Path.GetFileNameWithoutExtension(TEXT_FONT_PATH);
            AddCharactersIfPresent(font);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.atlasTexture.filterMode = FilterMode.Point;
            font.atlasTexture.name = font.name + " Atlas";
            font.material.name = font.name + " Material";
            new FontAssetFile().Save(font, TEXT_FONT_PATH);
        }

        private void AddCharactersIfPresent(FontAsset font)
        {
            StringBuilder characters = new StringBuilder();
            AppendRange(characters, FIRST_PRINTABLE_ASCII, LAST_PRINTABLE_ASCII);
            AppendRange(characters, FIRST_LATIN_SUPPLEMENT, LAST_LATIN_SUPPLEMENT);
            AppendRange(characters, FIRST_CYRILLIC, LAST_CYRILLIC);
            AppendRange(characters, UKRAINIAN_GHE_UPPER, UKRAINIAN_GHE_LOWER);
            font.TryAddCharacters(characters.ToString(), out string missingCharacters);
            int addedCount = characters.Length - missingCharacters.Length;
            Debug.Log($"[Fonts] {font.name}: {addedCount} characters added, {missingCharacters.Length} not in the font.");
        }

        private void AppendRange(StringBuilder characters, int first, int last)
        {
            for (int code = first; code <= last; code++)
                characters.Append((char)code);
        }

        // Read from the file, so the import settings of the drawn sheet do not matter.
        private Texture2D ReadableTexture(string path)
        {
            Texture2D texture = new Texture2D(LOADED_SIZE_PLACEHOLDER, LOADED_SIZE_PLACEHOLDER, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));

            return texture;
        }
    }
}
