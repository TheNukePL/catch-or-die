using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;

namespace CatchOrDie
{
    // пиксельный шрифт. Minecraftia лежит в Resources, если файла нет — перебираю системные
    public static class UiFont
    {
        static PrivateFontCollection pfc = new PrivateFontCollection();
        static string loadedFamily = null;
        static bool triedLoad = false;

        static void EnsureLoaded()
        {
            if (triedLoad) return;
            triedLoad = true;

            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Minecraftia.ttf");
                if (File.Exists(path))
                {
                    pfc.AddFontFile(path);
                    if (pfc.Families.Length > 0)
                        loadedFamily = pfc.Families[0].Name;
                }
            }
            catch { }

            if (loadedFamily == null)
            {
                foreach (string name in new[] { "Press Start 2P", "Minecraft", "Minecraftia", "Silkscreen", "Courier New", "Consolas" })
                {
                    try
                    {
                        using (Font test = new Font(name, 10))
                        {
                            if (test.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                            {
                                loadedFamily = name;
                                return;
                            }
                        }
                    }
                    catch { }
                }
                loadedFamily = "Consolas";
            }
        }

        // все размеры шрифта задаю в пикселях
        public static Font Pixel(float size, FontStyle style = FontStyle.Regular)
        {
            EnsureLoaded();
            if (pfc.Families.Length > 0)
            {
                try { return new Font(pfc.Families[0], size, style, GraphicsUnit.Pixel); }
                catch { }
            }
            return new Font(loadedFamily, size, style, GraphicsUnit.Pixel);
        }
    }
}
