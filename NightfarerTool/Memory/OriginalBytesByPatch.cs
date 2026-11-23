// 

using static NightfarerTool.Enums.GameVersion;

namespace NightfarerTool.Memory;

public static class OriginalBytesByPatch
{
    public static class AttackInfo
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_1_5 or Version1_3_3 => [0xF3, 0x0F, 0x59, 0x74, 0x24, 0x20],
            _ => [0]
        };
    }

    public static class NoGrab
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_1_5 => [0x8B, 0x56, 0x44, 0xC7, 0x45, 0xB0, 0xFF, 0xFF, 0xFF, 0xFF],
            Version1_3_3 => [0x8B, 0x56, 0x44, 0xC7, 0x45, 0xBF, 0xFF, 0xFF, 0xFF, 0xFF],
            _ => [0]
        };
    }

    public static class DamageApply
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_1_5 => [0x41, 0x8B, 0x96, 0x58, 0x02, 0x00, 0x00],
            Version1_3_3 => [0x41, 0x8B, 0x96, 0x80, 0x02, 0x00, 0x00],
            _ => [0]
        };
    }

    public static class PoiseDamageApply
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_1_5 => [0xF3, 0x41, 0x0F, 0x59, 0xF3],
            Version1_3_3 => [0xF3, 0x41, 0x0F, 0x59, 0xF2],
            _ => [0]
        };
    }

    public static class ProcessNearbyRestore
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            Version1_1_5 => [0x90, 0x48, 0x89, 0x7D, 0xC7],
            Version1_3_3 => [0x90, 0x48, 0x89, 0x5D, 0xD7],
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