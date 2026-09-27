namespace _Project.Code.Shared.Characters
{
    /// <remarks>
    /// Вид решает, кто управляет конечностью: нога ищет опору и шагает, рука висит и качается,
    /// крыло машет по той же фазе, что ведёт шаг, но земли не касается.
    /// </remarks>
    public enum CreatureLimbKind
    {
        Leg = 0,
        Arm = 1,
        Wing = 2
    }
}
