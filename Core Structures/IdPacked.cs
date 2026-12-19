using CORE.Runtime.Player;

namespace ACTION.Runtime.Core
{
    public static class IdPacked
    {
        private const int IndexBits = 27;
        private const int TypeBits = 2;
        private const int PlayerBits = 3;

        private const int IndexMask = (1 << IndexBits) - 1;   // 0x07FFFFFF
        private const int TypeMask = (1 << TypeBits) - 1;    // 0x3
        private const int PlayerMask = (1 << PlayerBits) - 1;  // 0x7

        private const int TypeShift = IndexBits;                 // 27
        private const int PlayerShift = IndexBits + TypeBits;      // 29

        // Pack into int
        public static int Pack(int index, EntityType type, PlayerIndex player)
        {
            return (index & IndexMask)
                  | (((int)type & TypeMask) << TypeShift)
                  | (((int)player & PlayerMask) << PlayerShift);
        }

        // Unpack index
        public static int GetIndex(int id)
        {
            return id & IndexMask;
        }

        // Unpack type
        public static EntityType GetType(int id)
        {
            return (EntityType)((id >> TypeShift) & TypeMask);
        }

        // Unpack player
        public static PlayerIndex GetPlayer(int id)
        {
            return (PlayerIndex)((id >> PlayerShift) & PlayerMask);
        }
    }
}