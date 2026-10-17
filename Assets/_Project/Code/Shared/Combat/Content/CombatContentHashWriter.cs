using System;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Targeting;

namespace _Project.Code.Shared.Combat.Content
{
    /// <summary>Копит байты в отпечаток FNV-1a. Числа раскладываются младшим байтом вперёд.</summary>
    /// <remarks>
    /// Раскладка по байтам сделана руками, а не через <c>BitConverter.GetBytes</c>: порядок байт
    /// там зависит от платформы, а отпечаток обязан совпасть у сервера и клиента где угодно.
    /// </remarks>
    public sealed class CombatContentHashWriter
    {
        private const ulong OFFSET_BASIS = 14695981039346656037UL;
        private const ulong PRIME = 1099511628211UL;
        private const byte TRUE_BYTE = 1;
        private const byte FALSE_BYTE = 0;
        private const byte ABSENT = 0;
        private const byte PRESENT = 1;
        private const int BITS_IN_BYTE = 8;
        private const int BYTES_IN_INT = 4;

        private ulong _hash = OFFSET_BASIS;

        public ulong Hash => _hash;

        public void AddByte(byte value)
        {
            _hash ^= value;
            _hash *= PRIME;
        }

        public void AddBool(bool value)
        {
            AddByte(value ? TRUE_BYTE : FALSE_BYTE);
        }

        public void AddUshort(ushort value)
        {
            AddByte((byte)value);
            AddByte((byte)(value >> BITS_IN_BYTE));
        }

        public void AddInt(int value)
        {
            uint bits = unchecked((uint)value);

            for (int byteIndex = 0; byteIndex < BYTES_IN_INT; byteIndex++)
                AddByte((byte)(bits >> (byteIndex * BITS_IN_BYTE)));
        }

        public void AddFloat(float value)
        {
            AddInt(BitConverter.SingleToInt32Bits(value));
        }

        /// <summary>Кладёт номер ссылки: пустая ссылка — ноль.</summary>
        /// <remarks>
        /// Сама ссылка в отпечаток не годится: на сервере и на клиенте это разные объекты
        /// в памяти. Одинаково обе стороны видят только номер — он же едет по сети.
        /// </remarks>
        public void AddDefinition(CombatDefinition definition)
        {
            AddUshort(CombatDefinition.IdOf(definition));
        }

        public void AddHitShape(CombatHitShapeDefinition shape)
        {
            if (shape == null)
            {
                AddByte(ABSENT);

                return;
            }

            AddByte(PRESENT);
            AddByte((byte)shape.Type);
            AddFloat(shape.LocalPosition.x);
            AddFloat(shape.LocalPosition.y);
            AddFloat(shape.LocalPosition.z);
            AddFloat(shape.Radius);
            AddFloat(shape.Height);
            AddFloat(shape.HalfAngleDegrees);
            AddByte(shape.ZoneIndex);
            AddFloat(shape.DamageMultiplier);

            // Размер пишется только у коробки: хэш прежних форм от него не меняется.
            if (shape.Type == CombatHitShapeType.YawBox)
            {
                AddFloat(shape.BoxSize.x);
                AddFloat(shape.BoxSize.y);
                AddFloat(shape.BoxSize.z);
            }
        }
    }
}
