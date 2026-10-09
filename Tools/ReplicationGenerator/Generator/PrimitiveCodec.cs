using Microsoft.CodeAnalysis;

namespace CubePG.ReplicationGenerator
{
    /// <summary>Как число или bool едет в пакете: вызов записи, выражение чтения и длина.</summary>
    /// <remarks>
    /// Знаковые типы едут беззнаковыми того же размера, float/double — своими битами: так же,
    /// как их писал прежний кодек на отражении, иначе байты пакета разошлись бы.
    /// </remarks>
    internal readonly struct PrimitiveCodec
    {
        /// <summary>Строка записи; <c>{0}</c> — выражение значения.</summary>
        public readonly string WriteFormat;
        public readonly string Read;
        public readonly int Length;

        private PrimitiveCodec(string writeFormat, string read, int length)
        {
            WriteFormat = writeFormat;
            Read = read;
            Length = length;
        }

        public static bool TryGet(SpecialType type, out PrimitiveCodec codec)
        {
            switch (type)
            {
                case SpecialType.System_Boolean:
                    codec = new PrimitiveCodec("writer.WriteBool({0});", "reader.ReadBool()", 1);
                    return true;

                case SpecialType.System_Byte:
                    codec = new PrimitiveCodec("writer.WriteByte({0});", "reader.ReadByte()", 1);
                    return true;

                case SpecialType.System_SByte:
                    codec = new PrimitiveCodec("writer.WriteByte((byte){0});", "(sbyte)reader.ReadByte()", 1);
                    return true;

                case SpecialType.System_Int16:
                    codec = new PrimitiveCodec("writer.WriteUInt16((ushort){0});", "(short)reader.ReadUInt16()", 2);
                    return true;

                case SpecialType.System_UInt16:
                    codec = new PrimitiveCodec("writer.WriteUInt16({0});", "reader.ReadUInt16()", 2);
                    return true;

                case SpecialType.System_Char:
                    codec = new PrimitiveCodec("writer.WriteUInt16({0});", "(char)reader.ReadUInt16()", 2);
                    return true;

                case SpecialType.System_Int32:
                    codec = new PrimitiveCodec("writer.WriteUInt32((uint){0});", "(int)reader.ReadUInt32()", 4);
                    return true;

                case SpecialType.System_UInt32:
                    codec = new PrimitiveCodec("writer.WriteUInt32({0});", "reader.ReadUInt32()", 4);
                    return true;

                case SpecialType.System_Int64:
                    codec = new PrimitiveCodec("writer.WriteUInt64((ulong){0});", "(long)reader.ReadUInt64()", 8);
                    return true;

                case SpecialType.System_UInt64:
                    codec = new PrimitiveCodec("writer.WriteUInt64({0});", "reader.ReadUInt64()", 8);
                    return true;

                case SpecialType.System_Single:
                    codec = new PrimitiveCodec("writer.WriteSingle({0});", "reader.ReadSingle()", 4);
                    return true;

                case SpecialType.System_Double:
                    codec = new PrimitiveCodec("writer.WriteDouble({0});", "reader.ReadDouble()", 8);
                    return true;

                default:
                    codec = default(PrimitiveCodec);
                    return false;
            }
        }

        /// <summary>Размер элемента буфера фиксированного размера; bool и char не копируются блоком.</summary>
        public static bool TryGetBlockElementSize(SpecialType type, out int size)
        {
            switch (type)
            {
                case SpecialType.System_Byte:
                case SpecialType.System_SByte:
                    size = 1;
                    return true;

                case SpecialType.System_Int16:
                case SpecialType.System_UInt16:
                    size = 2;
                    return true;

                case SpecialType.System_Int32:
                case SpecialType.System_UInt32:
                case SpecialType.System_Single:
                    size = 4;
                    return true;

                case SpecialType.System_Int64:
                case SpecialType.System_UInt64:
                case SpecialType.System_Double:
                    size = 8;
                    return true;

                default:
                    size = 0;
                    return false;
            }
        }
    }
}
