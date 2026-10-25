using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace _Project.Code.Editor.UI.Fonts
{
    // Reads the XML variant of the AngelCode BMFont description.
    public sealed class BitmapFontXmlReader
    {
        private const string INFO_ELEMENT = "info";
        private const string COMMON_ELEMENT = "common";
        private const string CHARS_ELEMENT = "chars";
        private const string CHAR_ELEMENT = "char";
        private const string FACE_ATTRIBUTE = "face";
        private const string SIZE_ATTRIBUTE = "size";
        private const string LINE_HEIGHT_ATTRIBUTE = "lineHeight";
        private const string ATLAS_WIDTH_ATTRIBUTE = "scaleW";
        private const string ATLAS_HEIGHT_ATTRIBUTE = "scaleH";
        private const string ID_ATTRIBUTE = "id";
        private const string X_ATTRIBUTE = "x";
        private const string Y_ATTRIBUTE = "y";
        private const string WIDTH_ATTRIBUTE = "width";
        private const string HEIGHT_ATTRIBUTE = "height";
        private const string OFFSET_X_ATTRIBUTE = "xoffset";
        private const string OFFSET_Y_ATTRIBUTE = "yoffset";
        private const string ADVANCE_ATTRIBUTE = "xadvance";

        public BitmapFontLayout Read(string xmlText)
        {
            XElement font = XDocument.Parse(xmlText).Root;
            XElement info = font.Element(INFO_ELEMENT);
            XElement common = font.Element(COMMON_ELEMENT);
            List<BitmapFontGlyph> glyphs = new();

            foreach (XElement glyph in font.Element(CHARS_ELEMENT).Elements(CHAR_ELEMENT))
                glyphs.Add(ReadGlyph(glyph));

            return new BitmapFontLayout(
                (string)info.Attribute(FACE_ATTRIBUTE),
                ReadNumber(info, SIZE_ATTRIBUTE),
                ReadNumber(common, LINE_HEIGHT_ATTRIBUTE),
                ReadNumber(common, ATLAS_WIDTH_ATTRIBUTE),
                ReadNumber(common, ATLAS_HEIGHT_ATTRIBUTE),
                glyphs
            );
        }

        private BitmapFontGlyph ReadGlyph(XElement glyph)
        {
            return new BitmapFontGlyph(
                (uint)ReadNumber(glyph, ID_ATTRIBUTE),
                ReadNumber(glyph, X_ATTRIBUTE),
                ReadNumber(glyph, Y_ATTRIBUTE),
                ReadNumber(glyph, WIDTH_ATTRIBUTE),
                ReadNumber(glyph, HEIGHT_ATTRIBUTE),
                ReadNumber(glyph, OFFSET_X_ATTRIBUTE),
                ReadNumber(glyph, OFFSET_Y_ATTRIBUTE),
                ReadNumber(glyph, ADVANCE_ATTRIBUTE)
            );
        }

        private int ReadNumber(XElement element, string attribute)
        {
            return int.Parse((string)element.Attribute(attribute), NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
    }
}
