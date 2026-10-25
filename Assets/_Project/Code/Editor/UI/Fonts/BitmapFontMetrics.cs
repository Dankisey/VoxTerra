namespace _Project.Code.Editor.UI.Fonts
{
    // Measured from the glyph pixels: the BMFont "base" value of a hand-made atlas is often wrong.
    public readonly struct BitmapFontMetrics
    {
        public BitmapFontMetrics(int baselineFromTop, int ascent, int capHeight, int xHeight, int descent, int spaceAdvance)
        {
            BaselineFromTop = baselineFromTop;
            Ascent = ascent;
            CapHeight = capHeight;
            XHeight = xHeight;
            Descent = descent;
            SpaceAdvance = spaceAdvance;
        }

        public int BaselineFromTop { get; }
        public int Ascent { get; }
        public int CapHeight { get; }
        public int XHeight { get; }
        public int Descent { get; }
        public int SpaceAdvance { get; }
    }
}
