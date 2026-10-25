using System.Globalization;

namespace _Project.Code.Shared.World
{
    // A number is used as is; other text becomes a seed through FNV-1a, so the same words give the same world.
    public sealed class WorldSeedTextReader
    {
        private const uint OFFSET_BASIS = 2166136261u;
        private const uint PRIME = 16777619u;

        public bool TryRead(string text, out int seed)
        {
            seed = 0;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string trimmed = text.Trim();

            if (int.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed))
                return true;

            seed = (int)HashOf(trimmed);

            return true;
        }

        private uint HashOf(string text)
        {
            uint hash = OFFSET_BASIS;

            for (int index = 0; index < text.Length; index++)
            {
                hash ^= text[index];
                hash *= PRIME;
            }

            return hash;
        }
    }
}
