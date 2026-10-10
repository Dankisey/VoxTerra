using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Воксельные данные мира: пул слотов фиксированного размера плюс карта
    /// «координата чанка — слот».
    /// </summary>
    /// <remarks>
    /// Хранилище — это пул слотов, а не словарь массивов, потому что вложенные нативные
    /// контейнеры запрещены: <c>NativeArray</c> внутри <c>NativeHashMap</c> не положить,
    /// а заданию нужен доступ и к карте, и к самим данным.
    ///
    /// <b>Однородный чанк слота не занимает вовсе</b> — он лежит одним байтом в отдельной
    /// карте. Это главная экономия всего слоя: над рельефом и глубоко под ним чанки
    /// однородны, и без этой оптимизации дальность прорисовки стоила бы вчетверо дороже.
    ///
    /// Данные лежат здесь, а не в компонентах Entitas, и это записанное исключение
    /// из правила «игровое состояние только в компонентах» (обоснование — в
    /// <c>.claude/decisions.md</c>). Ландшафт однозначно выводится из сида, то есть это
    /// кэш вычисления; настоящим состоянием станут только дельты правок мира.
    ///
    /// Хранилище одно на мир: в host-билде серверная и клиентская половины смотрят
    /// в один экземпляр этого мира. Два хранилища — это удвоенная память, удвоенная генерация
    /// и возможность расхождения «мира сервера» и «мира клиента».
    /// </remarks>
    public sealed class ChunkStore : IDisposable
    {
        /// <summary>Число возможных значений байта типа блока: длина таблицы обратного поиска по палитре.</summary>
        private const int BLOCK_TYPE_VALUE_COUNT = 256;

        /// <summary>Признак «этого типа в палитре ещё нет». Настоящим индексом быть не может: их всего 16.</summary>
        private const byte NOT_IN_PALETTE = 0xFF;

        private readonly int _slotCapacity;

        private NativeArray<byte> _packed;
        private NativeArray<byte> _palettes;
        private NativeArray<byte> _paletteSizes;
        private NativeHashMap<int3, int> _slotByChunk;
        private NativeHashMap<int3, byte> _uniformChunks;
        private NativeList<int> _freeSlots;

        public ChunkStore(int slotCapacity)
        {
            _slotCapacity = slotCapacity;

            _packed = new NativeArray<byte>(slotCapacity * WorldConstants.PACKED_BYTES_PER_CHUNK, Allocator.Persistent);
            _palettes = new NativeArray<byte>(slotCapacity * WorldConstants.MAX_PALETTE_SIZE, Allocator.Persistent);
            _paletteSizes = new NativeArray<byte>(slotCapacity, Allocator.Persistent);
            _slotByChunk = new NativeHashMap<int3, int>(slotCapacity, Allocator.Persistent);
            _uniformChunks = new NativeHashMap<int3, byte>(slotCapacity, Allocator.Persistent);
            _freeSlots = new NativeList<int>(slotCapacity, Allocator.Persistent);

            for (int slot = slotCapacity - 1; slot >= 0; slot--)
                _freeSlots.Add(slot);
        }

        /// <summary>Сколько слотов ещё свободно. Нужно тестам и профилированию.</summary>
        public int FreeSlotCount => _freeSlots.Length;

        /// <summary>Сколько чанков сейчас резидентно, вместе с однородными. Нужно профилированию.</summary>
        public int ResidentChunkCount => _slotByChunk.Count + _uniformChunks.Count;

        /// <summary>Сколько всего слотов в хранилище. Нужно профилированию.</summary>
        public int SlotCapacity => _slotCapacity;

        /// <summary>
        /// Сколько байт нативной памяти занимают воксели и палитры.
        /// </summary>
        /// <remarks>
        /// Число постоянно и не зависит от прогрузки: буферы выделяются на всю ёмкость
        /// при создании хранилища. Именно поэтому оно и интересно профилированию — это
        /// цена, которую процесс платит за <see cref="SlotCapacity"/>, а не текущий расход.
        /// </remarks>
        public long VoxelMemoryBytes =>
            (long)_slotCapacity * (WorldConstants.PACKED_BYTES_PER_CHUNK + WorldConstants.MAX_PALETTE_SIZE + 1);

        public bool IsResident(int3 chunkCoordinate)
        {
            return _slotByChunk.ContainsKey(chunkCoordinate) || _uniformChunks.ContainsKey(chunkCoordinate);
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return ChunkVoxelReader.Read(worldPosition, _packed, _palettes, _slotByChunk, _uniformChunks);
        }

        /// <summary>
        /// Отдаёт единственный тип блока чанка, если чанк однороден.
        /// </summary>
        /// <remarks>
        /// Нужно конвейеру: чанк из сплошного воздуха не даёт ни одной грани, и меширование
        /// его — это тридцать тысяч запросов вокселя впустую. Сплошной камень так отсеивать
        /// <b>нельзя</b>: его верхние грани видны, если сосед сверху — воздух.
        /// </remarks>
        public bool TryGetUniformType(int3 chunkCoordinate, out BlockType blockType)
        {
            if (_uniformChunks.TryGetValue(chunkCoordinate, out byte value))
            {
                blockType = (BlockType)value;

                return true;
            }

            blockType = BlockType.Air;

            return false;
        }

        /// <summary>
        /// Принимает результат генерации: распакованный массив типов блоков на весь чанк.
        /// </summary>
        /// <remarks>
        /// Генератор отдаёт простой массив, а палитру строит и упаковывает хранилище.
        /// Так вся битовая работа остаётся в одном месте, а генератор — простым.
        /// </remarks>
        public void StoreGenerated(int3 chunkCoordinate, NativeArray<byte> blocks)
        {
            Release(chunkCoordinate);

            if (IsUniform(blocks, out byte uniformType))
            {
                _uniformChunks.Add(chunkCoordinate, uniformType);

                return;
            }

            if (_freeSlots.Length == 0)
            {
                Debug.LogError(SlotsExhaustedMessage(chunkCoordinate));
                _uniformChunks.Add(chunkCoordinate, (byte)BlockType.Stone);

                return;
            }

            int slot = TakeFreeSlot();

            if (TryPack(slot, blocks) == false)
            {
                Debug.LogError(PaletteOverflowMessage(chunkCoordinate));
                _freeSlots.Add(slot);
                _uniformChunks.Add(chunkCoordinate, (byte)BlockType.Stone);

                return;
            }

            _slotByChunk.Add(chunkCoordinate, slot);
        }

        public void Release(int3 chunkCoordinate)
        {
            if (_uniformChunks.Remove(chunkCoordinate))
                return;

            if (_slotByChunk.TryGetValue(chunkCoordinate, out int slot) == false)
                return;

            _slotByChunk.Remove(chunkCoordinate);
            _freeSlots.Add(slot);
        }

        /// <summary>
        /// Складывает координаты всех резидентных чанков в переданный список.
        /// </summary>
        /// <remarks>
        /// Нужно выгрузке: она обязана пройтись по тому, что лежит в хранилище, и сравнить
        /// с тем, что ещё нужно. Зовётся не каждый кадр, а только при пересчёте резидентности,
        /// поэтому временные массивы ключей здесь не на горячем пути.
        /// </remarks>
        public void CopyResidentCoordinates(List<int3> destination)
        {
            destination.Clear();

            CopyKeysTo(_slotByChunk.GetKeyArray(Allocator.Temp), destination);
            CopyKeysTo(_uniformChunks.GetKeyArray(Allocator.Temp), destination);
        }

        public ChunkStoreView CreateView()
        {
            return new ChunkStoreView(_packed, _palettes, _slotByChunk, _uniformChunks);
        }

        public void Dispose()
        {
            if (_packed.IsCreated)
                _packed.Dispose();

            if (_palettes.IsCreated)
                _palettes.Dispose();

            if (_paletteSizes.IsCreated)
                _paletteSizes.Dispose();

            if (_slotByChunk.IsCreated)
                _slotByChunk.Dispose();

            if (_uniformChunks.IsCreated)
                _uniformChunks.Dispose();

            if (_freeSlots.IsCreated)
                _freeSlots.Dispose();
        }

        private static void CopyKeysTo(NativeArray<int3> keys, List<int3> destination)
        {
            for (int i = 0; i < keys.Length; i++)
                destination.Add(keys[i]);

            keys.Dispose();
        }

        private static bool IsUniform(NativeArray<byte> blocks, out byte uniformType)
        {
            uniformType = blocks[0];

            for (int i = 1; i < WorldConstants.CHUNK_VOLUME; i++)
            {
                if (blocks[i] != uniformType)
                    return false;
            }

            return true;
        }

        private string SlotsExhaustedMessage(int3 chunkCoordinate)
        {
            return $"Свободных слотов чанков не осталось, ёмкость хранилища — {_slotCapacity}. Чанк {chunkCoordinate} положен как сплошной камень.";
        }

        private static string PaletteOverflowMessage(int3 chunkCoordinate)
        {
            int maximum = WorldConstants.MAX_PALETTE_SIZE;

            return $"В чанке {chunkCoordinate} больше {maximum} типов блоков, палитра не вмещает их. Чанк положен как сплошной камень.";
        }

        private int TakeFreeSlot()
        {
            int lastIndex = _freeSlots.Length - 1;
            int slot = _freeSlots[lastIndex];
            _freeSlots.RemoveAt(lastIndex);

            return slot;
        }

        private bool TryPack(int slot, NativeArray<byte> blocks)
        {
            Span<byte> paletteIndexByType = stackalloc byte[BLOCK_TYPE_VALUE_COUNT];
            paletteIndexByType.Fill(NOT_IN_PALETTE);

            int paletteOffset = slot * WorldConstants.MAX_PALETTE_SIZE;
            int packedOffset = slot * WorldConstants.PACKED_BYTES_PER_CHUNK;
            int paletteSize = 0;

            for (int i = 0; i < WorldConstants.CHUNK_VOLUME; i++)
            {
                byte blockType = blocks[i];
                byte paletteIndex = paletteIndexByType[blockType];

                if (paletteIndex == NOT_IN_PALETTE)
                {
                    if (paletteSize == WorldConstants.MAX_PALETTE_SIZE)
                        return false;

                    paletteIndex = (byte)paletteSize;
                    paletteIndexByType[blockType] = paletteIndex;
                    _palettes[paletteOffset + paletteSize] = blockType;
                    paletteSize++;
                }

                PackedVoxels.Write(_packed, packedOffset, i, paletteIndex);
            }

            _paletteSizes[slot] = (byte)paletteSize;

            return true;
        }
    }
}
