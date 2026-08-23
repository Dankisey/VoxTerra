using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Features.Input.Systems
{
    /// <summary>
    /// Запоминает отправленные команды, чтобы прошлые тики можно было переиграть.
    /// </summary>
    /// <remarks>
    /// В локальном срезе история никем не читается, и это нормально: она заводится сейчас,
    /// потому что в вехе M5 клиентское предсказание переигрывает тики от подтверждённого
    /// сервером до текущего, подставляя ровно эти записи. Смоделировать ввод сначала как
    /// «текущее состояние клавиатуры», а потом переделать, означало бы переписать заодно
    /// каждую систему, которая ввод читает.
    /// </remarks>
    public sealed class RecordInputHistorySystem : IteratingSystem
    {
        private readonly InputHistory _history;

        public RecordInputHistorySystem(Contexts contexts, InputHistory history)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.LocalPlayer, GameMatcher.Input))
        {
            _history = history;
        }

        protected override void Execute(GameEntity entity)
        {
            _history.Add(entity.input.Value);
        }
    }
}
