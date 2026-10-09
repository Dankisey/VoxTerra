using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace _Project.Code.Tests.Net
{
    /// <summary>Заполняет каждое поле компонента своим значением, чтобы перепутанные или пропущенные поля были видны в байтах.</summary>
    /// <remarks>
    /// Отражение здесь — только в тесте: оно проверяет код, который генератор написал без отражения.
    /// Значения зависят лишь от номера заполнения и порядка полей, поэтому одинаковы от прогона к прогону.
    /// Байты буферов фиксированного размера меньше 64: старший байт float тогда не даёт NaN, и
    /// сравнение значений после чтения не спотыкается о NaN.
    /// </remarks>
    internal sealed class DistinctFieldValues
    {
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int BLOCK_BYTE_LIMIT = 64;
        private const int FIRST_VALUE = 1;
        private const float FLOAT_FRACTION = 0.25f;
        private const double DOUBLE_FRACTION = 0.125;

        private int _next;

        public DistinctFieldValues(int seed)
        {
            _next = seed + FIRST_VALUE;
        }

        public object Create(Type type)
        {
            object owner = Activator.CreateInstance(type);
            FillFields(owner);

            return owner;
        }

        private void FillFields(object owner)
        {
            FieldInfo[] fields = owner.GetType().GetFields(INSTANCE_FIELDS);
            Array.Sort(fields, (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));

            foreach (FieldInfo field in fields)
            {
                FixedBufferAttribute buffer = field.GetCustomAttribute<FixedBufferAttribute>();
                object value = buffer == null ? ValueOf(field.FieldType) : BlockOf(field.FieldType);
                field.SetValue(owner, value);
            }
        }

        private object ValueOf(Type type)
        {
            int number = _next++;

            if (type.IsEnum)
                return Enum.ToObject(type, number % sbyte.MaxValue);

            if (type == typeof(bool))
                return number % 2 == 1;

            if (type == typeof(float))
                return number + FLOAT_FRACTION;

            if (type == typeof(double))
                return number + DOUBLE_FRACTION;

            // Остаток по sbyte.MaxValue помещается в любой целый тип, включая sbyte.
            if (type.IsPrimitive)
                return Convert.ChangeType(number % sbyte.MaxValue, type);

            return Create(type);
        }

        private object BlockOf(Type bufferType)
        {
            int size = Marshal.SizeOf(bufferType);
            byte[] bytes = new byte[size];
            int start = _next++;

            for (int index = 0; index < size; index++)
                bytes[index] = (byte)((start + index) % BLOCK_BYTE_LIMIT);

            IntPtr memory = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.Copy(bytes, 0, memory, size);

                return Marshal.PtrToStructure(memory, bufferType);
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }
    }
}
