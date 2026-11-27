using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace CatchOrDie
{
    // кэш картинок из Images, чтоб не читать png с диска каждый кадр
    public static class Art
    {
        static Dictionary<string, Image> cache = new Dictionary<string, Image>();

        public static Image Get(string fileName)
        {
            if (!cache.ContainsKey(fileName))
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", fileName);
                cache[fileName] = Image.FromFile(path);
            }
            return cache[fileName];
        }

        // то же но без исключения, для картинок без которых игра проживет
        public static Image TryGet(string fileName)
        {
            try
            {
                if (!cache.ContainsKey(fileName))
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", fileName);
                    if (!File.Exists(path)) return null;
                    cache[fileName] = Image.FromFile(path);
                }
                return cache[fileName];
            }
            catch { return null; }
        }

        public static Image Background()
        {
            return Get(AppSettings.BgFiles[AppSettings.BgIndex]);
        }
    }
}
