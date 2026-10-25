namespace _Project.Code.Editor.UI.Fonts
{
    // Positions follow the BMFont convention: atlas Y grows down from the top edge.
    public readonly struct BitmapFontGlyph
    {
        public BitmapFontGlyph(uint unicode, int x, int y, int width, int height, int offsetX, int offsetY, int advance)
        {
            Unicode = unicode;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            OffsetX = offsetX;
            OffsetY = offsetY;
            Advance = advance;
        }

        public uint Unicode { get; }
        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }
        public int OffsetX { get; }
        public int OffsetY { get; }
        public int Advance { get; }
    }
}
