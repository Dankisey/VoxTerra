using _Project.Code.Shared.Combat;

namespace _Project.Code.Client.Net
{
    /// <summary>Параметры боя, принятые от сервера после успешного рукопожатия.</summary>
    public sealed class CombatContentState
    {
        public bool IsValidated { get; private set; }
        public CombatAimParams Aim { get; private set; }

        public void Assign(CombatAimParams aim)
        {
            Aim = aim;
            IsValidated = true;
        }

        public void Reset()
        {
            Aim = default;
            IsValidated = false;
        }
    }
}
