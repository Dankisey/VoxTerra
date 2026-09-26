using System.Globalization;
using Unity.Profiling;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <remarks>
    /// Инвариантная культура: текст оверлея английский, и на русской локали иначе выходит «2,1 ms».
    /// </remarks>
    public static class DebugNumberFormatter
    {
        public const string NO_VALUE = "—";

        private const string ONE_DECIMAL = "0.0";
        private const string TWO_DECIMALS = "0.00";
        private const float BYTES_PER_KILOBYTE = 1024f;
        private const float BYTES_PER_MEGABYTE = 1024f * 1024f;

        public static string OneDecimal(float value)
        {
            return value.ToString(ONE_DECIMAL, CultureInfo.InvariantCulture);
        }

        public static string Milliseconds(double milliseconds)
        {
            bool isMeasured = milliseconds > 0d;

            return isMeasured ? milliseconds.ToString(TWO_DECIMALS, CultureInfo.InvariantCulture) + " ms" : NO_VALUE;
        }

        public static string Megabytes(long bytes)
        {
            float megabytes = bytes / BYTES_PER_MEGABYTE;

            return OneDecimal(megabytes) + " MB";
        }

        public static string Count(ProfilerRecorder recorder)
        {
            return recorder.Valid ? recorder.LastValue.ToString() : NO_VALUE;
        }

        public static string Memory(ProfilerRecorder recorder)
        {
            return recorder.Valid ? Megabytes(recorder.LastValue) : NO_VALUE;
        }

        /// <summary>Аллокации на кадр читаются в килобайтах, мелочь — в байтах.</summary>
        public static string CompactBytes(ProfilerRecorder recorder)
        {
            if (recorder.Valid == false)
                return NO_VALUE;

            long bytes = recorder.LastValue;
            float kilobytes = bytes / BYTES_PER_KILOBYTE;

            return bytes < BYTES_PER_KILOBYTE ? bytes + " B" : OneDecimal(kilobytes) + " KB";
        }
    }
}
