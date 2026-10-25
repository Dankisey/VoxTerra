namespace _Project.Code.Shared.Net.Session
{
    public sealed class NicknameRules
    {
        public const int MIN_LENGTH = 3;
        public const int MAX_LENGTH = 16;

        private const char UNDERSCORE = '_';

        public bool IsValid(string nickname)
        {
            if (nickname == null)
                return false;

            bool hasValidLength = nickname.Length >= MIN_LENGTH && nickname.Length <= MAX_LENGTH;

            if (hasValidLength == false)
                return false;

            for (int index = 0; index < nickname.Length; index++)
            {
                if (IsAllowed(nickname[index]) == false)
                    return false;
            }

            return true;
        }

        private bool IsAllowed(char symbol)
        {
            bool isLatin = (symbol >= 'a' && symbol <= 'z') || (symbol >= 'A' && symbol <= 'Z');
            bool isCyrillic = (symbol >= 'а' && symbol <= 'я') || (symbol >= 'А' && symbol <= 'Я') || symbol == 'ё' || symbol == 'Ё';
            bool isDigit = symbol >= '0' && symbol <= '9';

            return isLatin || isCyrillic || isDigit || symbol == UNDERSCORE;
        }
    }
}
