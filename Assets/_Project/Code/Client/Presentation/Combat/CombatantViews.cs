using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Mobs;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Все, по кому можно попасть, на экране: персонажи и существа одним списком.</summary>
    public sealed class CombatantViews
    {
        private readonly CharacterViewRegistry _characters;
        private readonly MobViewRegistry _mobs;

        public CombatantViews(CharacterViewRegistry characters, MobViewRegistry mobs)
        {
            _characters = characters;
            _mobs = mobs;
        }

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
