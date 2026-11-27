using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;

namespace CatchOrDie
{
    // список разрешений, которые монитор реально поддерживает.
    // WinForms сам такого списка не даёт, поэтому зовём win32 EnumDisplaySettings
    public static class DisplayModes
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE dm);

        // уникальные горизонтальные режимы, от больших к меньшим
        public static List<Size> Modes()
        {
            var result = new List<Size>();
            var seen = new HashSet<long>();

            DEVMODE dm = new DEVMODE();
            dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

            for (int i = 0; EnumDisplaySettings(null, i, ref dm); i++)
            {
                if (dm.dmPelsWidth < 640 || dm.dmPelsHeight < 480) continue;
                if (dm.dmPelsWidth < dm.dmPelsHeight) continue;   // вертикальные пропускаем

                long key = dm.dmPelsWidth * 100000L + dm.dmPelsHeight;   // один режим = одна пара ШxВ
                if (!seen.Add(key)) continue;

                result.Add(new Size(dm.dmPelsWidth, dm.dmPelsHeight));
            }

            result.Sort((a, b) =>
            {
                long areaA = (long)a.Width * a.Height;
                long areaB = (long)b.Width * b.Height;
                if (areaA != areaB) return areaB.CompareTo(areaA);
                return a.Width.CompareTo(b.Width);
            });
            return result;
        }
    }
}
