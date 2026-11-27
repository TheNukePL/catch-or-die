using System;
using System.Windows.Forms;

namespace CatchOrDie
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            AppSettings.Load();   // настройки читаем из info.txt до всего остального
            Application.Run(new FormMenu());
        }
    }
}
