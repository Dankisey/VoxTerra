namespace _Project.Code.Shared.Combat
{
    /// <summary>Оружие: общая часть, от которой наследуются его виды.</summary>
    /// <remarks>
    /// <b>Виды оружия — это разные классы, а не один класс с необязательными полями.</b>
    /// Раньше определение оружия несло параметры лука всегда, даже у катаны: у половины
    /// оружия половина полей была мёртвой, и понять по конфигу, какие из них читаются,
    /// было нельзя. Кто спрашивает мувсет — берёт <see cref="MeleeWeaponDefinition"/>,
    /// кто спрашивает натяжение — <see cref="BowWeaponDefinition"/>, и пустых полей нет
    /// ни у кого.
    ///
    /// Общего здесь только номер: он лежит в <see cref="CombatDefinition"/>.
    /// </remarks>
    public abstract class WeaponDefinition : CombatDefinition
    {
    }
}
