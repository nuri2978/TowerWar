using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace TowerWar.EditorTools
{
    /// <summary>.unitypackage (gzip + tar) icerigini Assets altina senkron olarak acar. Var olan dosyayi ezmez.</summary>
    internal static class UnityPackageExtractor
    {
        private const int Block = 512;

        internal static void Extract(string packagePath)
        {
            Dictionary<string, byte[]> entries = ReadTar(packagePath);
            foreach (KeyValuePair<string, byte[]> entry in entries)
            {
                if (!entry.Key.EndsWith("/pathname")) continue;
                string id = entry.Key.Substring(0, entry.Key.Length - "pathname".Length);
                string target = Encoding.UTF8.GetString(entry.Value).Split('\n')[0].Trim();
                if (!target.StartsWith("Assets/") || target.Contains("..")) continue;

                byte[] data;
                if (entries.TryGetValue(id + "asset", out data)) WriteIfMissing(target, data);
                else Directory.CreateDirectory(target);
                if (entries.TryGetValue(id + "asset.meta", out data)) WriteIfMissing(target + ".meta", data);
            }
        }

        private static void WriteIfMissing(string path, byte[] data)
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, data);
        }

        private static Dictionary<string, byte[]> ReadTar(string packagePath)
        {
            byte[] tar;
            using (FileStream file = File.OpenRead(packagePath))
            using (GZipStream gzip = new GZipStream(file, CompressionMode.Decompress))
            using (MemoryStream memory = new MemoryStream())
            {
                gzip.CopyTo(memory);
                tar = memory.ToArray();
            }

            Dictionary<string, byte[]> entries = new Dictionary<string, byte[]>();
            int offset = 0;
            while (offset + Block <= tar.Length && tar[offset] != 0)
            {
                string name = ReadString(tar, offset, 100);
                string sizeText = ReadString(tar, offset + 124, 12).Trim();
                int size = sizeText.Length == 0 ? 0 : Convert.ToInt32(sizeText, 8);
                char type = (char)tar[offset + 156];
                offset += Block;
                if (type == '0' || type == '\0')
                {
                    byte[] data = new byte[size];
                    Buffer.BlockCopy(tar, offset, data, 0, size);
                    entries[name.StartsWith("./") ? name.Substring(2) : name] = data;
                }
                offset += (size + Block - 1) / Block * Block;
            }
            return entries;
        }

        private static string ReadString(byte[] buffer, int start, int length)
        {
            int end = start;
            while (end < start + length && buffer[end] != 0) end++;
            return Encoding.ASCII.GetString(buffer, start, end - start);
        }
    }
}
