using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class AppearanceAnswerMessageSerializer
    {
        public static void WriteAppearanceAnswerMessage(this Writer writer, AppearanceAnswerMessage value)
        {
            writer.WriteBoolean(value.IsAccepted);
        }

        public static AppearanceAnswerMessage ReadAppearanceAnswerMessage(this Reader reader)
        {
            return new AppearanceAnswerMessage(reader.ReadBoolean());
        }
    }
}
