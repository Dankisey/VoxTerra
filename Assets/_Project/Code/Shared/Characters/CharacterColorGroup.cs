namespace _Project.Code.Shared.Characters
{
    // Values are written into part meshes and read by the character shader: append only.
    public enum CharacterColorGroup : byte
    {
        None = 0,
        Skin = 1,
        Hair = 2,
        Eyes = 3,
        Clothing = 4,
        SkinLight = 5,
        SkinDark = 6,
        SkinHorn = 7
    }
}
