using System;
using System.Runtime.InteropServices;

namespace _Project.Code.Shared.Net.Replication
{
    /// <summary>Читает пакет репликации, записанный <see cref="ReplicationWriter"/>.</summary>
    /// <remarks>Пакет короче ожидаемого — ошибка формата, а не повод дочитать нули: это значит, что стороны собраны из разного кода.</remarks>
    public sealed class ReplicationReader
    {
        private const int BITS_IN_BYTE = 8;
        private const int UINT16_SIZE = 2;
        private const int UINT32_SIZE = 4;
        private const int UINT64_SIZE = 8;
        private const byte FALSE_BYTE = 0;

        private readonly ArraySegment<byte> _source;

        private int _position;

        public ReplicationReader(ArraySegment<byte> source)
        {
            _source = source;
        }

        public bool IsAtEnd => _position >= _source.Count;

        public int Position => _position;

        public byte ReadByte()
        {
            Require(1);
            byte value = _source.Array[_source.Offset + _position];
            _position++;

            return value;
        }

        public ushort ReadUInt16()
        {
            return (ushort)ReadLittleEndian(UINT16_SIZE);
        }

        public uint ReadUInt32()
        {
            return (uint)ReadLittleEndian(UINT32_SIZE);
        }

        public ulong ReadUInt64()
        {
            return ReadLittleEndian(UINT64_SIZE);
        }

        /// <remarks>Любой ненулевой байт — true, как и у прежнего кодека на отражении.</remarks>
        public bool ReadBool()
        {
            return ReadByte() != FALSE_BYTE;
        }

        public unsafe float ReadSingle()
        {
            uint bits = ReadUInt32();

            return *(float*)&bits;
        }

        public unsafe double ReadDouble()
        {
            ulong bits = ReadUInt64();

            return *(double*)&bits;
        }

        public void ReadBytes(IntPtr destination, int count)
        {
            Require(count);
            Marshal.Copy(_source.Array, _source.Offset + _position, destination, count);
            _position += count;
        }

        /// <summary>Перешагивает значение, не читая его: длину знает кодек.</summary>
        public void Skip(int count)
        {
            Require(count);
            _position += count;
        }

        private ulong ReadLittleEndian(int size)
        {
            Require(size);

            ulong value = 0ul;
            int start = _source.Offset + _position;

            for (int index = 0; index < size; index++)
                value |= (ulong)_source.Array[start + index] << (index * BITS_IN_BYTE);

            _position += size;

            return value;
        }

        private void Require(int count)
        {
            bool isTruncated = _position + count > _source.Count;

            if (isTruncated)
                throw new InvalidOperationException("Пакет репликации оборвался посреди значения: сервер и клиент собраны из разного кода?");
        }
    }
}
