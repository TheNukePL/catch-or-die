using System;
using System.Collections.Generic;
using System.IO;

namespace CatchOrDie
{
    public class Record
    {
        public string Name;
        public int Score;
        public Record(string name, int score) { Name = name; Score = score; }
    }

    // рекорды хранятся в records.txt, одна строка = "имя;очки", держу топ-20
    public static class RecordsStorage
    {
        public static string FilePath
        {
            get { return SaveStorage.RecordsPath; }
        }

        public static List<Record> Load()
        {
            List<Record> list = new List<Record>();
            try
            {
                if (File.Exists(FilePath))
                {
                    string[] lines = File.ReadAllLines(FilePath);
                    foreach (string line in lines)
                    {
                        string[] parts = line.Split(';');
                        if (parts.Length == 2)
                        {
                            int score;
                            if (int.TryParse(parts[1], out score))
                                list.Add(new Record(parts[0], score));
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static void Add(string name, int score)
        {
            try
            {
                List<Record> list = Load();
                list.Add(new Record(name, score));
                list.Sort((a, b) => b.Score.CompareTo(a.Score));
                if (list.Count > 20) list.RemoveRange(20, list.Count - 20);

                List<string> lines = new List<string>();
                foreach (Record r in list)
                    lines.Add(r.Name + ";" + r.Score);
                File.WriteAllLines(FilePath, lines);
            }
            catch { }
        }
    }
}
