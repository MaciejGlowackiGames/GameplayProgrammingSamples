using System.Runtime.CompilerServices;

namespace CLIENT.Runtime.Presentation
{
    public static class RenderDataPacker
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint PackUshorts(ushort a, ushort b)
            => ((uint)b << 16) | a;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint PackByteByteUshort(byte a, byte b, ushort c)
            => ((uint)c << 16) | ((uint)b << 8) | a;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint Pack4Bytes(byte a, byte b, byte c, byte d)
            => ((uint)d << 24) | ((uint)c << 16) | ((uint)b << 8) | a;
        
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetRotByte(uint pack, byte value)
    => (pack & 0xFFFFFF00) | value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetHealthByte(uint pack, byte value)
    => (pack & 0xFFFF00FF) | ((uint)value << 8);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetVAnimBytes(uint pack, byte value)
    => (pack & 0xFF00FFFF) | ((uint)value << 16);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static uint SetSAnimBytes(uint pack, byte value)
    => (pack & 0x00FFFFFF) | ((uint)value << 24);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ushort PackXPos(UnityEngine.Vector2 pos)
            => (ushort)(pos.x * 100f);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ushort PackYPos(UnityEngine.Vector2 pos)
    => (ushort)(pos.y * 100f);
    }
}