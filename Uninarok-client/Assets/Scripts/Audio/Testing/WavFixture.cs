using System;
using System.IO;
using UnityEditor;

namespace Uninarok.Audio.Testing
{
    // SPEC-0013 FR-10, plan 4.11. Writes synthetic 16-bit PCM wavs for import tests; never reads a file.
    public static class WavFixture
    {
        public const string Folder = "Assets/Audio/__soundtests";

        // Writes a silent-ish PCM wav at "Assets/Audio/__soundtests/<relativePath>" (relativePath ends in .wav) and returns its asset path.
        // The caller imports it (AssetDatabase.ImportAsset) when it wants the importer to see it.
        public static string Write(string relativePath, double seconds, int sampleRate = 22050, int channels = 1)
        {
            string assetPath = Folder + "/" + relativePath.Replace('\\', '/');
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            int frames = (int)Math.Round(seconds * sampleRate);
            int dataBytes = frames * channels * 2;
            using (var fs = new FileStream(assetPath, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)channels);
                w.Write(sampleRate);
                w.Write(sampleRate * channels * 2);
                w.Write((short)(channels * 2));
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                for (int i = 0; i < frames; i++)
                {
                    short s = (short)(Math.Sin(i * 2.0 * Math.PI * 440.0 / sampleRate) * 3000);
                    for (int c = 0; c < channels; c++) w.Write(s);
                }
            }
            return assetPath;
        }

        // Deletes the whole fixture folder (and its .meta) from the project.
        public static void DeleteAll()
        {
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            else if (Directory.Exists(Folder)) { Directory.Delete(Folder, true); if (File.Exists(Folder + ".meta")) File.Delete(Folder + ".meta"); }
            AssetDatabase.Refresh();
        }
    }
}
