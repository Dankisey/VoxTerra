using System;
using System.Runtime.InteropServices;

namespace _Project.Code.Shared.Net.Replication
{
    public sealed class ReplicationWriter
    {
        private const int INITIAL_CAPACITY = 256;
        private const int GROWTH_FACTOR = 2;
        private const int BITS_IN_BYTE = 8;
        private const int UINT16_SIZE = 2;
        private const int UINT32_SIZE = 4;
        private const int UINT64_SIZE = 8;
        private const byte FALSE_BYTE = 0;
        private const byte TRUE_BYTE = 1;

        private byte[] _buffer = new byte[INITIAL_CAPACITY];
        private int _length;

        public int Length => _length;

        public ArraySegment<byte> WrittenBytes => new ArraySegment<byte>(_buffer, 0, _length);

        public void Clear()
        {
            _length = 0;
        }

        public void WriteByte(byte value)
        {
            Reserve(1);
            _buffer[_length] = value;
            _length++;
        }

        public void WriteUInt16(ushort value)
        {
            WriteLittleEndian(value, UINT16_SIZE);
        }

        public void WriteUInt32(uint value)
        {
            WriteLittleEndian(value, UINT32_SIZE);
        }

        public void WriteUInt64(ulong value)
        {
            WriteLittleEndian(value, UINT64_SIZE);
        }

        public void WriteBool(bool value)
        {
            WriteByte(value ? TRUE_BYTE : FALSE_BYTE);
        }

        public unsafe void WriteSingle(float value)
        {
            WriteUInt32(*(uint*)&value);
        }

        public unsafe void WriteDouble(double value)
        {
            WriteUInt64(*(ulong*)&value);
        }

        public void WriteBytes(ArraySegment<byte> bytes)
        {
            Reserve(bytes.Count);
            Buffer.BlockCopy(bytes.Array, bytes.Offset, _buffer, _length, bytes.Count);
            _length += bytes.Count;
        }

        public void WriteBytes(IntPtr source, int count)
        {
            Reserve(count);
            Marshal.Copy(source, _buffer, _length, count);
            _length += count;
        }

        private void WriteLittleEndian(ulong value, int size)
        {
            Reserve(size);

            for (int index = 0; index < size; index++)
                _buffer[_length + index] = (byte)(value >> (index * BITS_IN_BYTE));

            _length += size;
        }

        private void Reserve(int count)
        {
            int required = _length + count;

            if (required <= _buffer.Length)
                return;

            int capacity = Math.Max(required, _buffer.Length * GROWTH_FACTOR);
            Array.Resize(ref _buffer, capacity);
        }
    }
}
