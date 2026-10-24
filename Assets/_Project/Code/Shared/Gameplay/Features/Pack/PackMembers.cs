using System.Collections.Generic;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    public sealed class PackMembers
    {
        private readonly Dictionary<uint, List<GameEntity>> _membersByPackId = new Dictionary<uint, List<GameEntity>>();
        private readonly Stack<List<GameEntity>> _freeLists = new Stack<List<GameEntity>>();
        private readonly List<GameEntity> _noMembers = new List<GameEntity>();

        public void Read(List<GameEntity> mobsByNetworkId)
        {
            foreach (List<GameEntity> members in _membersByPackId.Values)
            {
                members.Clear();
                _freeLists.Push(members);
            }

            _membersByPackId.Clear();

            foreach (GameEntity mob in mobsByNetworkId)
                ListOf(mob.mobPackId.Value).Add(mob);
        }

        public List<GameEntity> GetBufferFor(uint packId)
        {
            return _membersByPackId.TryGetValue(packId, out List<GameEntity> members) ? members : _noMembers;
        }

        private List<GameEntity> ListOf(uint packId)
        {
            if (_membersByPackId.TryGetValue(packId, out List<GameEntity> members))
                return members;

            members = _freeLists.Count > 0 ? _freeLists.Pop() : new List<GameEntity>();
            _membersByPackId.Add(packId, members);

            return members;
        }
    }
}
