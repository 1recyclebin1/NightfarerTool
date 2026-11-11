// 

using static NightfarerTool.Enums.GameVersion;

namespace NightfarerTool.Memory;

public static class OriginalBytesByPatch
{
    public static class AttackInfo
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_3_3 => [0xF3, 0x0F, 0x59, 0x74, 0x24, 0x20],
            _ => [0]
        };
    }


    public static class InfinitePoise
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            _ => [0x4C, 0x8B, 0xC7, 0x41, 0x0F, 0xB6, 0xD7]
        };
    }

    public static class GetForceActIdx
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_3_3 => [0x0F, 0xBE, 0x80, 0x51, 0xE9, 0x00, 0x00],
            _ => [0]
        };
    }
}