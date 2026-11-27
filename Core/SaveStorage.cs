using System;
using System.IO;

namespace CatchOrDie
{
    // все сохранения лежат в Документы/storage
    public static class SaveStorage
    {
        public static string StorageDir
        {
            get
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string dir = Path.Combine(docs, "storage");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string InfoPath
        {
            get { return Path.Combine(StorageDir, "info.txt"); }
        }

        public static string RecordsPath
        {
            get { return Path.Combine(StorageDir, "records.txt"); }
        }
    }
}
