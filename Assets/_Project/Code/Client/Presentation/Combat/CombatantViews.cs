using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Mobs;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Все, по кому можно попасть, на экране: персонажи и существа одним списком.</summary>
    /// <remarks>
    /// Реестры у них разные, потому что тела собираются по-разному, а вопросы косметики попадания
    /// одни — их спрашивают через <see cref="ICombatantView"/>, не различая, кто перед ними.
    /// </remarks>
    public sealed class CombatantViews
    {
        private readonly CharacterViewRegistry _characters;
        private readonly MobViewRegistry _mobs;

        public CombatantViews(CharacterViewRegistry characters, MobViewRegistry mobs)
        {
            _characters = characters;
            _mobs = mobs;
        }

        /// <summary>Кладёт в список всех, кто сейчас на экране. Список очищается.</summary>
        public void CollectInto(List<ICombatantView> views)
        {
            views.Clear();

            foreach (CharacterView character in _characters.Views)
                views.Add(character);

            foreach (MobView mob in _mobs.Views)
                views.Add(mob);
        }

        public bool TryGetByNetworkId(uint networkId, out ICombatantView view)
        {
            if (_characters.TryGetByNetworkId(networkId, out CharacterView character))
            {
                view = character;

                return true;
            }

            if (_mobs.TryGetByNetworkId(networkId, out MobView mob))
            {
                view = mob;

                return true;
            }

            view = null;

            return false;
        }
    }
}
