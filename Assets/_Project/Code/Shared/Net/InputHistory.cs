namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Кольцевой буфер последних команд ввода, проиндексированный номером тика.
    /// </summary>
    /// <remarks>
    /// Нужен клиенту для переигрывания прошлых тиков при предсказании (веха M5) и серверу —
    /// чтобы сглаживать джиттер приходящих пакетов. Ёмкости хватает примерно на секунду
    /// симуляции: дальше этого окна расхождение всё равно чинится снапшотом от сервера.
    /// </remarks>
    public sealed class InputHistory
    {
        public const int CAPACITY = 32;

        private readonly InputCommand[] _commands = new InputCommand[CAPACITY];
        private readonly bool[] _isOccupied = new bool[CAPACITY];

        public void Add(InputCommand command)
        {
            int slot = SlotOf(command.Tick);
            _commands[slot] = command;
            _isOccupied[slot] = true;
        }

        public bool TryGet(int tick, out InputCommand command)
        {
            int slot = SlotOf(tick);
            command = _commands[slot];

            return _isOccupied[slot] && command.Tick == tick;
        }

        public void Clear()
        {
            for (int i = 0; i < CAPACITY; i++)
                _isOccupied[i] = false;
        }

        private static int SlotOf(int tick)
        {
            int slot = tick % CAPACITY;

            return slot < 0 ? slot + CAPACITY : slot;
        }
    }
}
