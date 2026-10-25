namespace _Project.Code.Shared.Combat.Content
{
    public static class CombatContentIds
    {
        public static class Stats
        {
            public const ushort HEALTH = 1;
            public const ushort STAMINA = 2;
            public const ushort MOVE_SPEED = 3;
            public const ushort DAMAGE_DEALT = 4;
            public const ushort DAMAGE_TAKEN = 5;
            public const ushort SWIM_SPEED_SHARE = 6;
            public const ushort MAX_BREATH = 7;
        }

        public static class DamageTypes
        {
            public const ushort PHYSICAL = 1;
        }

        public static class Statuses
        {
            public const ushort BURN = 1;
            public const ushort INSPIRATION = 2;
            public const ushort MARK = 3;
            public const ushort LEAP_INVULNERABILITY = 4;
            public const ushort SMOKE_INVULNERABILITY = 5;
            public const ushort INVISIBILITY = 6;
            public const ushort PARRY_WINDOW = 7;
            public const ushort SLOW = 8;
            public const ushort DODGE_IFRAMES = 9;
            public const ushort SPAWN_PROTECTION = 10;
            public const ushort RETURN_HOME_SHIELD = 11;
            public const ushort GOBLIN_RALLY = 12;
        }

        public static class Weapons
        {
            public const ushort KATANA = 1;
            public const ushort BOW = 2;
        }

        public static class Projectiles
        {
            public const ushort ARROW = 1;
            public const ushort KNIFE = 2;
            public const ushort TRAP_DART = 3;
        }

        public static class Zones
        {
            public const ushort TRAP = 1;
            public const ushort SMOKE = 2;
        }

        public static class EffectSets
        {
            public const ushort PARRY_STAGGER = 1;
            public const ushort GLIDER_HIT_STAGGER = 2;
        }

        public static class Actions
        {
            public static class Abilities
            {
                public const ushort KICK = 1;
                public const ushort KNIFE_THROW = 2;
                public const ushort BATTLE_CRY = 3;
                public const ushort SECOND_WIND = 4;
                public const ushort MARK = 5;
                public const ushort LEAP = 6;
                public const ushort SMOKE_SCREEN = 7;
                public const ushort TRAP = 8;
                public const ushort PARRY = 9;
            }

            public static class Katana
            {
                public const ushort FIRST_STRIKE = 101;
                public const ushort SECOND_STRIKE = 102;
                public const ushort THIRD_STRIKE = 103;
            }

            public static class Bow
            {
                public const ushort SHOT = 201;
            }

            public static class Creatures
            {
                public const ushort TROLL_OVERHEAD_STRIKE = 10;
                public const ushort TROLL_SWEEP = 11;
                public const ushort TROLL_BELLY_FLOP = 12;
                public const ushort TROLL_TORNADO = 13;
                public const ushort TROLL_LONG_TORNADO = 14;
                public const ushort GOBLIN_SPEAR_BOUNCE = 15;
                public const ushort GOBLIN_SPEAR_THRUST = 16;
                public const ushort GOBLIN_SPEAR_CHARGE = 17;
                public const ushort TROLL_GOBLIN_THROW = 18;
                public const ushort TROLL_EMPTY_HAND = 19;
                public const ushort TROLL_ROAR = 20;
                public const ushort WOLF_BITE = 301;
                public const ushort GOBLIN_BOW_SHOT = 302;
            }
        }
    }
}
