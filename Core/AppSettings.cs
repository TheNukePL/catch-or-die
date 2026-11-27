using System;
using System.Drawing;
using System.IO;

namespace CatchOrDie
{
    // настройки из info.txt и цвета интерфейса под выбранный фон
    public static class AppSettings
    {
        // поле всегда 960 в ширину, а высота подстраивается под пропорции окна,
        // поэтому на 4:3 игра занимает весь экран без чёрных полос
        public const int GameWidth = 960;
        public static int GameHeight { get; private set; } = 540;

        public static string PlayerName = "Игрок";
        public static int BgIndex = 0;                 // 0 день, 1 ночь, 2 пещера
        public static int DifficultyIndex = 1;         // 0 Easy, 1 Normal, 2 Hard
        public static bool Fullscreen = true;
        public static bool MusicOn = true;             // музыка, галочка в настройках
        public static bool SoundOn = true;             // звуковые эффекты, галочка в настройках

        // размер окна в оконном режиме, выбирается из режимов монитора
        public static int WindowWidth = 1280;
        public static int WindowHeight = 720;

        public static readonly string[] BgFiles = { "bg_day.png", "bg_night.png", "bg_cave.png" };

        // сложность влияет на скорость падения и на тик игры
        public static int BaseFallSpeed { get { return 3 + DifficultyIndex * 2; } }
        public static int TimerInterval { get { return 30 - DifficultyIndex * 5; } }

        // пересчитать высоту поля под пропорции окна: 16:9 даёт 540, 4:3 даёт 720
        public static void UpdateFieldHeight(int windowWidth, int windowHeight)
        {
            if (windowWidth <= 0 || windowHeight <= 0) return;
            int h = (int)Math.Round((float)GameWidth * windowHeight / windowWidth);
            GameHeight = Math.Max(540, Math.Min(1440, h));
        }

        // цвета подстраиваются под выбранный фон, чтоб текст был виден
        public static Color UiBack
        {
            get
            {
                switch (BgIndex)
                {
                    case 1: return Color.FromArgb(235, 235, 240);
                    case 2: return Color.FromArgb(40, 28, 56);
                    default: return Color.FromArgb(30, 32, 44);
                }
            }
        }

        public static Color UiText
        {
            get
            {
                switch (BgIndex)
                {
                    case 1: return Color.FromArgb(20, 20, 28);
                    case 2: return Color.FromArgb(255, 230, 150);
                    default: return Color.FromArgb(240, 240, 245);
                }
            }
        }

        public static Color UiAccent
        {
            get
            {
                switch (BgIndex)
                {
                    case 1: return Color.FromArgb(70, 120, 220);
                    case 2: return Color.FromArgb(200, 140, 255);
                    default: return Color.FromArgb(255, 200, 80);
                }
            }
        }

        // info.txt построчно, формат "ключ=значение"
        public static void Load()
        {
            try
            {
                string path = SaveStorage.InfoPath;
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    switch (key)
                    {
                        case "name": PlayerName = val; break;
                        case "difficulty": int.TryParse(val, out DifficultyIndex); break;
                        case "bg": int.TryParse(val, out BgIndex); break;
                        case "fullscreen": Fullscreen = val == "1"; break;
                        case "music": MusicOn = val == "1"; break;
                        case "sound": SoundOn = val == "1"; break;
                        case "winwidth": int.TryParse(val, out WindowWidth); break;
                        case "winheight": int.TryParse(val, out WindowHeight); break;
                        case "resolution":
                            // старый формат настроек: индекс масштаба окна, переводим в пиксели
                            if (int.TryParse(val, out int oldIdx) && oldIdx >= 0 && oldIdx < 3)
                            {
                                WindowWidth = new[] { 960, 1440, 1920 }[oldIdx];
                                WindowHeight = new[] { 540, 810, 1080 }[oldIdx];
                            }
                            break;
                    }
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                string[] lines =
                {
                    "name=" + PlayerName,
                    "difficulty=" + DifficultyIndex,
                    "bg=" + BgIndex,
                    "fullscreen=" + (Fullscreen ? "1" : "0"),
                    "music=" + (MusicOn ? "1" : "0"),
                    "sound=" + (SoundOn ? "1" : "0"),
                    "winwidth=" + WindowWidth,
                    "winheight=" + WindowHeight,
                };
                File.WriteAllLines(SaveStorage.InfoPath, lines);
            }
            catch { }
        }
    }
}
