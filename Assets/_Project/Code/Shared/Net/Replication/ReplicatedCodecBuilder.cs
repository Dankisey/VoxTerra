using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Разбирает тип поля отражением и собирает, как его значение пишется в пакет и читается обратно.</summary>
    /// <remarks>
    /// Годятся числа, <c>bool</c>, перечисления, структуры из них — <c>float3</c>, <c>quaternion</c>,
    /// состояние действия — и буферы фиксированного размера внутри структур, на которых держатся
    /// наборы статусов и статов. Всё остальное — ссылки, строки, массивы — отказ сразу, с именем
    /// поля: состояние, которое не снимается простыми данными, не снимется и снапшотом.
    /// Буфер фиксированного размера едет блоком памяти как есть: машины в проекте все с порядком
    /// байтов младшим вперёд, а сервер и клиент собраны из одного кода.
    /// </remarks>
    internal static class ReplicatedCodecBuilder
    {
        private const byte FALSE_BYTE = 0;
        private const byte TRUE_BYTE = 1;
        private const int BYTE_LENGTH = 1;
        private const int UINT16_LENGTH = 2;
        private const int UINT32_LENGTH = 4;
        private const int UINT64_LENGTH = 8;
        private const BindingFlags INSTANCE_FIELDS = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static ReplicatedFieldCodec[] FieldsOf(Type type, string path)
        {
            FieldInfo[] fields = type.GetFields(INSTANCE_FIELDS);
            Array.Sort(fields, (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));

            List<ReplicatedFieldCodec> codecs = new List<ReplicatedFieldCodec>(fields.Length);

            foreach (FieldInfo field in fields)
            {
                string fieldPath = path + "." + field.Name;
                FixedBufferAttribute fixedBuffer = field.GetCustomAttribute<FixedBufferAttribute>();
                ReplicatedValueCodec codec = fixedBuffer == null
                    ? ValueCodecOf(field.FieldType, fieldPath)
                    : FixedBufferCodecOf(field.FieldType, fixedBuffer, fieldPath);

                codecs.Add(new ReplicatedFieldCodec(field, codec));
            }

            return codecs.ToArray();
        }

        public static int LengthOf(ReplicatedFieldCodec[] fields)
        {
            int length = 0;

            foreach (ReplicatedFieldCodec field in fields)
                length += field.Codec.Length;

            return length;
        }

        private static ReplicatedValueCodec ValueCodecOf(Type type, string path)
        {
            if (type.IsEnum)
                return EnumCodecOf(type, path);

            if (TryGetPrimitiveCodec(type, out ReplicatedValueCodec primitive))
                return primitive;

            bool isPlainStruct = type.IsValueType && type.IsPrimitive == false;

            if (isPlainStruct)
                return StructCodecOf(type, path);

            throw Unsupported(type, path);
        }

        private static ReplicatedValueCodec EnumCodecOf(Type type, string path)
        {
            Type underlying = Enum.GetUnderlyingType(type);
            ReplicatedValueCodec number = ValueCodecOf(underlying, path);

            return new ReplicatedValueCodec(
                number.Length,
                (writer, value) => number.Write(writer, Convert.ChangeType(value, underlying)),
                reader => Enum.ToObject(type, number.Read(reader))
            );
        }

        private static ReplicatedValueCodec StructCodecOf(Type type, string path)
        {
            ReplicatedFieldCodec[] fields = FieldsOf(type, path);

            return new ReplicatedValueCodec(
                LengthOf(fields),
                (writer, value) => WriteFields(writer, value, fields),
                reader => ReadFields(reader, Activator.CreateInstance(type), fields)
            );
        }

        /// <remarks>
        /// Элементы буфера отражением не достать — у сгенерированного типа одно поле на весь блок, —
        /// поэтому блок переносится через неуправляемую память. Буфер из <c>bool</c> не берётся:
        /// он не копируется побайтно.
        /// </remarks>
        private static ReplicatedValueCodec FixedBufferCodecOf(Type bufferType, FixedBufferAttribute buffer, string path)
        {
            bool isCopyable = buffer.ElementType.IsPrimitive && buffer.ElementType != typeof(bool);

            if (isCopyable == false)
                throw Unsupported(buffer.ElementType, path);

            int size = Marshal.SizeOf(bufferType);

            return new ReplicatedValueCodec(
                size,
                (writer, value) => WriteBlock(writer, value, size),
                reader => ReadBlock(reader, bufferType, size)
            );
        }

        private static bool TryGetPrimitiveCodec(Type type, out ReplicatedValueCodec codec)
        {
            codec = null;

            if (type == typeof(bool))
                codec = new ReplicatedValueCodec(BYTE_LENGTH, (writer, value) => writer.WriteByte((bool)value ? TRUE_BYTE : FALSE_BYTE), reader => reader.ReadByte() != FALSE_BYTE);
            else if (type == typeof(byte))
                codec = new ReplicatedValueCodec(BYTE_LENGTH, (writer, value) => writer.WriteByte((byte)value), reader => reader.ReadByte());
            else if (type == typeof(sbyte))
                codec = new ReplicatedValueCodec(BYTE_LENGTH, (writer, value) => writer.WriteByte((byte)(sbyte)value), reader => (sbyte)reader.ReadByte());
            else if (type == typeof(short))
                codec = new ReplicatedValueCodec(UINT16_LENGTH, (writer, value) => writer.WriteUInt16((ushort)(short)value), reader => (short)reader.ReadUInt16());
            else if (type == typeof(ushort))
                codec = new ReplicatedValueCodec(UINT16_LENGTH, (writer, value) => writer.WriteUInt16((ushort)value), reader => reader.ReadUInt16());
            else if (type == typeof(char))
                codec = new ReplicatedValueCodec(UINT16_LENGTH, (writer, value) => writer.WriteUInt16((char)value), reader => (char)reader.ReadUInt16());
            else if (type == typeof(int))
                codec = new ReplicatedValueCodec(UINT32_LENGTH, (writer, value) => writer.WriteUInt32((uint)(int)value), reader => (int)reader.ReadUInt32());
            else if (type == typeof(uint))
                codec = new ReplicatedValueCodec(UINT32_LENGTH, (writer, value) => writer.WriteUInt32((uint)value), reader => reader.ReadUInt32());
            else if (type == typeof(long))
                codec = new ReplicatedValueCodec(UINT64_LENGTH, (writer, value) => writer.WriteUInt64((ulong)(long)value), reader => (long)reader.ReadUInt64());
            else if (type == typeof(ulong))
                codec = new ReplicatedValueCodec(UINT64_LENGTH, (writer, value) => writer.WriteUInt64((ulong)value), reader => reader.ReadUInt64());
            else if (type == typeof(float))
                codec = new ReplicatedValueCodec(UINT32_LENGTH, (writer, value) => writer.WriteUInt32(BitsOf((float)value)), reader => FloatOf(reader.ReadUInt32()));
            else if (type == typeof(double))
                codec = new ReplicatedValueCodec(UINT64_LENGTH, (writer, value) => writer.WriteUInt64(BitsOf((double)value)), reader => DoubleOf(reader.ReadUInt64()));

            return codec != null;
        }

        private static void WriteFields(ReplicationWriter writer, object owner, ReplicatedFieldCodec[] fields)
        {
            foreach (ReplicatedFieldCodec field in fields)
                field.Codec.Write(writer, field.Field.GetValue(owner));
        }

        /// <remarks>Владелец-структура приходит упакованной, и поля пишутся прямо в эту упаковку.</remarks>
        private static object ReadFields(ReplicationReader reader, object owner, ReplicatedFieldCodec[] fields)
        {
            foreach (ReplicatedFieldCodec field in fields)
                field.Field.SetValue(owner, field.Codec.Read(reader));

            return owner;
        }

        private static void WriteBlock(ReplicationWriter writer, object value, int size)
        {
            IntPtr memory = Marshal.AllocHGlobal(size);

            try
            {
                Marshal.StructureToPtr(value, memory, false);
                writer.WriteBytes(memory, size);
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }

        private static object ReadBlock(ReplicationReader reader, Type bufferType, int size)
        {
            IntPtr memory = Marshal.AllocHGlobal(size);

            try
            {
                reader.ReadBytes(memory, size);

                return Marshal.PtrToStructure(memory, bufferType);
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }

        private static InvalidOperationException Unsupported(Type type, string path)
        {
            return new InvalidOperationException(
                $"Поле {path} типа {type.Name} репликатор передать не умеет: годятся числа, bool, перечисления "
                + "и структуры из них. Убери [Replicated] с компонента или замени тип поля."
            );
        }

        private static unsafe uint BitsOf(float value)
        {
            return *(uint*)&value;
        }

        private static unsafe float FloatOf(uint bits)
        {
            return *(float*)&bits;
        }

        private static unsafe ulong BitsOf(double value)
        {
            return *(ulong*)&value;
        }

        private static unsafe double DoubleOf(ulong bits)
        {
            return *(double*)&bits;
        }
    }
}
