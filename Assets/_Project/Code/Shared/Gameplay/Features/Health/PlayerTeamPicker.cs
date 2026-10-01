using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Выбирает игроку команду: свою при появлении и следующую по отладочной клавише.</summary>
    /// <remarks>
    /// Союзник — это совпадающий номер команды, поэтому общая команда по умолчанию делала
    /// союзниками всех. Новый игрок получает наименьший номер, не занятый другими: ушедший
    /// освобождает свой, и байта хватает на любой состав сессии. Команду существ
    /// (<see cref="CombatTeams.CREATURES"/>) игрок не получает никогда. Зовёт только сервер.
    /// </remarks>
    public sealed class PlayerTeamPicker
    {
        private const int TEAM_NUMBER_COUNT = byte.MaxValue + 1;
        private const byte SHARED_TEAM_WHEN_ALL_TAKEN = CombatTeams.CREATURES - 1;

        private readonly IGroup<GameEntity> _players;
        private readonly List<GameEntity> _buffer = new List<GameEntity>();
        private readonly bool[] _isTaken = new bool[TEAM_NUMBER_COUNT];

        public PlayerTeamPicker(Contexts contexts)
        {
            _players = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.TeamId));
        }

        public byte FreeTeam()
        {
            MarkTeamsTakenByPlayersOtherThan(null);

            return FirstFreeTeam();
        }

        /// <summary>
        /// Следующая по кругу из команд других игроков и одной свободной — чтобы можно было
        /// и встать к любому игроку, и вернуться в команду, где ты один.
        /// </summary>
        public byte NextTeamFor(GameEntity player)
        {
            MarkTeamsTakenByPlayersOtherThan(player);

            byte current = player.teamId.Value;
            byte teamOfItsOwn = FirstFreeTeam();
            _isTaken[teamOfItsOwn] = true;

            for (int team = current + 1; team < TEAM_NUMBER_COUNT; team++)
            {
                if (_isTaken[team])
                    return (byte)team;
            }

            for (int team = 0; team < current; team++)
            {
                if (_isTaken[team])
                    return (byte)team;
            }

            return current;
        }

        private void MarkTeamsTakenByPlayersOtherThan(GameEntity excluded)
        {
            for (int team = 0; team < TEAM_NUMBER_COUNT; team++)
                _isTaken[team] = false;

            _players.GetEntities(_buffer);

            foreach (GameEntity player in _buffer)
            {
                if (player != excluded)
                    _isTaken[player.teamId.Value] = true;
            }
        }

        /// <remarks>Все номера заняты только при 255 игроках разом; тогда лишние делят последнюю команду.</remarks>
        private byte FirstFreeTeam()
        {
            for (int team = 0; team < TEAM_NUMBER_COUNT; team++)
            {
                bool isFree = _isTaken[team] == false && team != CombatTeams.CREATURES;

                if (isFree)
                    return (byte)team;
            }

            return SHARED_TEAM_WHEN_ALL_TAKEN;
        }
    }
}
