using _Project.Code.Editor.UI.Fonts;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.UI
{
    [TestFixture]
    public sealed class BitmapFontTests
    {
        private const string LAYOUT_XML = @"<?xml version=""1.0""?>
<font>
    <info face=""test"" size=""10""/>
    <common lineHeight=""12"" base=""10"" scaleW=""12"" scaleH=""10"" pages=""1""/>
    <chars count=""2"">
        <char id=""65"" x=""0"" y=""0"" width=""6"" height=""10"" xoffset=""0"" yoffset=""0"" xadvance=""6""/>
        <char id=""32"" x=""6"" y=""0"" width=""6"" height=""10"" xoffset=""0"" yoffset=""0"" xadvance=""4""/>
    </chars>
</font>";

        [Test]
        public void XmlReader_ReadsSizesAndGlyphs()
        {
            BitmapFontLayout layout = new BitmapFontXmlReader().Read(LAYOUT_XML);

            Assert.That(layout.PointSize, Is.EqualTo(10));
            Assert.That(layout.LineHeight, Is.EqualTo(12));
            Assert.That(layout.AtlasWidth, Is.EqualTo(12));
            Assert.That(layout.Glyphs.Count, Is.EqualTo(2));
            Assert.That(layout.Glyphs[0].Unicode, Is.EqualTo(65));
            Assert.That(layout.Glyphs[1].Advance, Is.EqualTo(4));
        }

        [Test]
        public void Cutter_KeepsOnlyTheDrawnPixelsOfACell()
        {
            BitmapFontLayout layout = new BitmapFontXmlReader().Read(LAYOUT_XML);
            Texture2D sheet = new Texture2D(12, 10, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[12 * 10]);
            DrawFromTop(sheet, 1, 2);
            DrawFromTop(sheet, 3, 7);
            sheet.Apply();

            BitmapGlyphPixels glyph = new BitmapGlyphCutter().Cut(sheet, layout.Glyphs[0]);
            Object.DestroyImmediate(sheet);

            Assert.That(glyph.Left, Is.EqualTo(1));
            Assert.That(glyph.Top, Is.EqualTo(2));
            Assert.That(glyph.Width, Is.EqualTo(3));
            Assert.That(glyph.Height, Is.EqualTo(6));
        }

        [Test]
        public void Cutter_GivesAnEmptyCellNoPixels()
        {
            BitmapFontLayout layout = new BitmapFontXmlReader().Read(LAYOUT_XML);
            Texture2D sheet = new Texture2D(12, 10, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[12 * 10]);
            sheet.Apply();

            BitmapGlyphPixels space = new BitmapGlyphCutter().Cut(sheet, layout.Glyphs[1]);
            Object.DestroyImmediate(sheet);

            Assert.That(space.Width, Is.EqualTo(0));
            Assert.That(space.Height, Is.EqualTo(0));
        }

        private void DrawFromTop(Texture2D sheet, int x, int rowFromTop)
        {
            sheet.SetPixel(x, sheet.height - 1 - rowFromTop, Color.white);
        }
    }
}
