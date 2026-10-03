// 

using static NightfarerTool.Enums.GameVersion;

namespace NightfarerTool.Memory;

public static class OriginalBytesByPatch
{
    public static class AttackInfo
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {

            _ => [0]
        };
    }

    public static class NoRunesFromEnemies
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            _ => [0]
        };
    }
    

    public static class InfinitePoise
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            _ => [0]
        };
    }

    public static class GetForceActIdx
    {
        public static byte[] GetOriginal() => Offsets.Version switch
        {
            
            _ => [0]
        };
    }
}