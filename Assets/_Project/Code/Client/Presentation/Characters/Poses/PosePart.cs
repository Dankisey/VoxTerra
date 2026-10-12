namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Часть тела, которую ведёт дорожка позы.</summary>
    /// <remarks>
    /// Кисть задаётся либо стороной, либо ролью. Роль нужна позам с оружием: ведущая кисть — та, что держит
    /// оружие, и левша с луком получает ту же позу зеркально по ролям, а не по сторонам.
    /// </remarks>
    public enum PosePart
    {
        /// <summary>Таз: точка и поворот. Наклон таза уносит корпус вместе с собой.</summary>
        Hips = 0,

        /// <summary>Позвоночник и грудь: наклон и скрутка от таза, высота корпуса.</summary>
        Torso = 1,

        /// <summary>Голова: поворот в осях тела. Шея берёт середину между грудью и головой.</summary>
        Head = 2,

        LeftHand = 3,

        RightHand = 4,

        /// <summary>Кисть с оружием; без оружия — правая.</summary>
        WeaponHand = 5,

        /// <summary>Кисть напротив ведущей.</summary>
        FreeHand = 6,

        LeftFoot = 7,

        RightFoot = 8
    }
}
