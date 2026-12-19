using System;
using System.IO;
using System.Security.Cryptography;

namespace Darklight
{
    // Private local installation only. No commercial audio is embedded in Assets
    // or a distributable build. Playback uses the existing campaign event source.
    public static class DarklightLuciusMusicTrack
    {
        public const string FileName="LuciusBoss.mp3";
        public const string Sha256="f276067f7d821f4d71fd45f335f714605fd1f5a1e38784666c17bf9301f7d2ae";
        public static string LocalPath(string persistentRoot)=>Path.Combine(persistentRoot,"PrivateMusic",FileName);
        public static bool Select(bool lucius,bool opponentAlive,bool resolved,bool playerAlive,bool loading,bool frontEnd)
            =>lucius&&opponentAlive&&!resolved&&playerAlive&&!loading&&!frontEnd;
        public static bool CanPlay(bool active,bool silent)=>active&&!silent;
        public static bool MatchesSuppliedFile(string path)
        {
            if(!File.Exists(path))return false;
            using(var input=File.OpenRead(path))using(var hash=SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(input)).Replace("-","").ToLowerInvariant()==Sha256;
        }
    }

    public sealed partial class DarklightCampaign
    {
        public bool LuciusBossMusicHasPriority => false;
        public void EvaluateLuciusBossMusic(float dt) { }
        public void ReleaseLuciusBossMusic() { }
    }
}
