using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace _Project.Code.Editor.UI.Fonts
{
    // TextCore has no importer for drawn atlases. Glyphs are cut to their drawn pixels and repacked with a gap,
    // because text rendering samples slightly outside a glyph and cells drawn edge to edge would bleed into each other.
    public sealed class BitmapFontAssetBuilder
    {
        private const string TEXT_SHADER = "Hidden/Internal-GUITextureClipText";
        private const string ATLAS_RENDER_MODE_FIELD = "m_AtlasRenderMode";
        private const string ATLAS_WIDTH_FIELD = "m_AtlasWidth";
        private const string ATLAS_HEIGHT_FIELD = "m_AtlasHeight";
        private const string ATLAS_PADDING_FIELD = "m_AtlasPadding";
        private const string MAIN_TEXTURE_PROPERTY = "_MainTex";
        private const int GLYPH_GAP = 2;
        private const int ATLAS_WIDTH = 128;

        private readonly BitmapGlyphCutter _cutter = new();

        public FontAsset Build(BitmapFontLayout layout, Texture2D source, in BitmapFontMetrics metrics)
        {
            List<BitmapGlyphPixels> glyphs = CutGlyphs(layout, source);
            Texture2D atlas = PackAtlas(glyphs, layout.FamilyName, out List<RectInt> places);
            FontAsset font = ScriptableObject.CreateInstance<FontAsset>();
            font.name = layout.FamilyName;
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.faceInfo = FaceInfoOf(layout, metrics);
            font.atlasTextures = new[] { atlas };
            font.material = MaterialFor(atlas, layout.FamilyName);
            WriteAtlasSettings(font, atlas);
            FillGlyphs(font, layout, glyphs, places, metrics);
            font.ReadFontAssetDefinition();

            return font;
        }

        private List<BitmapGlyphPixels> CutGlyphs(BitmapFontLayout layout, Texture2D source)
        {
            List<BitmapGlyphPixels> glyphs = new();

            foreach (BitmapFontGlyph glyph in layout.Glyphs)
                glyphs.Add(_cutter.Cut(source, glyph));

            return glyphs;
        }

        private Texture2D PackAtlas(List<BitmapGlyphPixels> glyphs, string familyName, out List<RectInt> places)
        {
            places = new List<RectInt>();
            int x = GLYPH_GAP;
            int y = GLYPH_GAP;
            int rowHeight = 0;

            foreach (BitmapGlyphPixels glyph in glyphs)
            {
                bool isRowFull = x + glyph.Width + GLYPH_GAP > ATLAS_WIDTH;

                if (isRowFull)
                {
                    x = GLYPH_GAP;
                    y += rowHeight + GLYPH_GAP;
                    rowHeight = 0;
                }

                places.Add(new RectInt(x, y, glyph.Width, glyph.Height));
                x += glyph.Width + GLYPH_GAP;
                rowHeight = Mathf.Max(rowHeight, glyph.Height);
            }

            int atlasHeight = Mathf.NextPowerOfTwo(y + rowHeight + GLYPH_GAP);

            return DrawAtlas(glyphs, places, atlasHeight, familyName);
        }

        private Texture2D DrawAtlas(List<BitmapGlyphPixels> glyphs, List<RectInt> places, int atlasHeight, string familyName)
        {
            Texture2D atlas = new Texture2D(ATLAS_WIDTH, atlasHeight, TextureFormat.Alpha8, false);
            atlas.name = familyName + " Atlas";
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.SetPixels32(new Color32[ATLAS_WIDTH * atlasHeight]);

            for (int index = 0; index < glyphs.Count; index++)
                glyphs[index].DrawInto(atlas, places[index]);

            atlas.Apply(false, false);

            return atlas;
        }

        private FaceInfo FaceInfoOf(BitmapFontLayout layout, in BitmapFontMetrics metrics)
        {
            FaceInfo face = new FaceInfo();
            face.familyName = layout.FamilyName;
            face.pointSize = layout.PointSize;
            face.scale = 1f;
            face.lineHeight = layout.LineHeight;
            face.ascentLine = metrics.Ascent;
            face.capLine = metrics.CapHeight;
            face.meanLine = metrics.XHeight;
            face.baseline = 0f;
            face.descentLine = -metrics.Descent;
            face.underlineOffset = -1f;
            face.underlineThickness = 1f;
            face.strikethroughOffset = metrics.XHeight / 2f;
            face.strikethroughThickness = 1f;
            face.tabWidth = metrics.SpaceAdvance;

            return face;
        }

        private Material MaterialFor(Texture2D atlas, string familyName)
        {
            Material material = new Material(Shader.Find(TEXT_SHADER));
            material.name = familyName + " Material";
            material.SetTexture(MAIN_TEXTURE_PROPERTY, atlas);

            return material;
        }

        private void WriteAtlasSettings(FontAsset font, Texture2D atlas)
        {
            SerializedObject serializedFont = new SerializedObject(font);
            serializedFont.FindProperty(ATLAS_RENDER_MODE_FIELD).intValue = (int)GlyphRenderMode.RASTER_HINTED;
            serializedFont.FindProperty(ATLAS_WIDTH_FIELD).intValue = atlas.width;
            serializedFont.FindProperty(ATLAS_HEIGHT_FIELD).intValue = atlas.height;
            serializedFont.FindProperty(ATLAS_PADDING_FIELD).intValue = GLYPH_GAP / 2;
            serializedFont.ApplyModifiedPropertiesWithoutUndo();
        }

        private void FillGlyphs(FontAsset font, BitmapFontLayout layout, List<BitmapGlyphPixels> glyphs, List<RectInt> places, in BitmapFontMetrics metrics)
        {
            List<Glyph> glyphTable = font.glyphTable;
            List<Character> characters = font.characterTable;
            glyphTable.Clear();
            characters.Clear();

            for (int index = 0; index < glyphs.Count; index++)
            {
                Glyph glyph = GlyphOf(layout.Glyphs[index], glyphs[index], places[index], (uint)index, metrics.BaselineFromTop);
                glyphTable.Add(glyph);
                characters.Add(new Character(layout.Glyphs[index].Unicode, font, glyph));
            }
        }

        // Atlas rows run bottom to top in TextCore, while the drawn cell and the baseline count from the top.
        private Glyph GlyphOf(in BitmapFontGlyph source, BitmapGlyphPixels pixels, RectInt place, uint glyphIndex, int baselineFromTop)
        {
            int left = source.OffsetX + pixels.Left;
            int topAboveBaseline = baselineFromTop - (source.OffsetY + pixels.Top);
            GlyphMetrics metrics = new GlyphMetrics(pixels.Width, pixels.Height, left, topAboveBaseline, source.Advance);
            GlyphRect rect = new GlyphRect(place.x, place.y, place.width, place.height);

            return new Glyph(glyphIndex, metrics, rect);
        }
    }
}
