using System.Collections.Generic;

namespace _Project.Code.Editor.UI.Fonts
{
    public sealed class BitmapFontLayout
    {
        public BitmapFontLayout(string familyName, int pointSize, int lineHeight, int atlasWidth, int atlasHeight, IReadOnlyList<BitmapFontGlyph> glyphs)
        {
            FamilyName = familyName;
            PointSize = pointSize;
            LineHeight = lineHeight;
            AtlasWidth = atlasWidth;
            AtlasHeight = atlasHeight;
            Glyphs = glyphs;
        }

        public string FamilyName { get; }
        public int PointSize { get; }
        public int LineHeight { get; }
        public int AtlasWidth { get; }
        public int AtlasHeight { get; }
        public IReadOnlyList<BitmapFontGlyph> Glyphs { get; }
    }
}
