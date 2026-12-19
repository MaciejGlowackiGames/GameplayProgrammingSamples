namespace CORE.Runtime.Core
{
    /// <summary>
    /// Dense swap-back item pool for managed arrays
    /// </summary>
    public class ItemPool<T> where T : struct
    {
        private T[] Items;
        public int Count;
        public int Capacity;
        public int IncrementStep;

        public static ItemPool<T> Create(int initialCapacity = 1024, int incrementStep = 1024)
        {
            return new ItemPool<T>
            {
                Items = new T[initialCapacity],
                Count = 0,
                Capacity = initialCapacity,
                IncrementStep = incrementStep
            };
        }

        private void EnsureCapacity()
        {
            if (Count < Capacity) return;
            Capacity += IncrementStep;
            System.Array.Resize(ref Items, Capacity);
        }

        /// <summary>
        /// Spawn entity in pool and return safe handle
        /// </summary>
        public int Spawn(T value)
        {
            EnsureCapacity();
            int index = Count++;
            Items[index] = value;
            return index;
        }

        /// <summary>
        /// Kill entity by swapping last alive into removed slot
        /// </summary>
        public void Kill(int index)
        {
            int lastIndex = Count - 1;
            if (index != lastIndex)
            {
                Items[index] = Items[lastIndex];
            }
            Count--;
        }

        public void Clear()
        {
            Count = 0;
        }

        public bool Contains(int index)
        {
            return index >= 0 && index < Count;
        }

        /// <summary>
        /// Access ref to entity
        /// </summary>
        public ref T Ref(int index)
        {
            return ref Items[index];
        }        
    }
    /// <summary>
    /// Type-specific extensions for IsValid
    /// </summary>
    public static class NativeItemPoolExtensions
    {
        public static bool IsValid(this ItemPool<SERVER.Data.EntityStates.TroopStateServer> pool, int index, int packedEntityId)
        {
            if (index < 0 || index >= pool.Count) return false;
            return pool.Ref(index).PackedEntityId == packedEntityId;
        }

        public static bool IsValid(this ItemPool<SERVER.Data.EntityStates.ProjectileStateServer> pool, int index, int packedEntityId)
        {
            if (index < 0 || index >= pool.Count) return false;
            return pool.Ref(index).PackedEntityId == packedEntityId;
        }

        public static bool IsValid(this ItemPool<SERVER.Data.EntityStates.BuildingStateServer> pool, int index, int packedEntityId)
        {
            if (index < 0 || index >= pool.Count) return false;
            return pool.Ref(index).PackedEntityId == packedEntityId;
        }

        //public static bool IsValid(this in ItemPool<NetData> pool, EntityHandle handle)
        //{
        //    if (handle.poolIndex < 0 || handle.poolIndex >= pool.Count) return false;
        //    return pool.Items[handle.poolIndex].entityId == handle.entityId;
        //}
    }
}




