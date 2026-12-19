using System.Runtime.InteropServices;

namespace CLIENT.Data.Presentation
{
    [StructLayout(LayoutKind.Sequential)]
    public struct EntityRenderData
    {
        //mutable
        public uint pos; // posX(ushort), posY(ushort)
        public uint rotHealthAnims; // rot(byte), health(byte), vAnim(byte), sAnim(byte)
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct EntityRenderConfig
    {
        //const
        public uint colScaleTex; // color(byte), scale(byte), texIndex(ushort)
    }
}