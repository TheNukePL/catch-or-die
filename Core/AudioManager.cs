using System;
using System.IO;
using NAudio.Wave;

namespace CatchOrDie
{
    public static class AudioManager
    {
        private static WaveOutEvent bgmPlayer;
        private static AudioFileReader bgmReader;
        private static string audioPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio");
        private static LoopStream bgmLoop;
        private static string currentBgmFile;   // трек, который должен играть сейчас

        public static void PlayBgm(string fileName)
        {
            currentBgmFile = fileName;   // помню трек даже когда музыка выключена
            try
            {
                if (!AppSettings.MusicOn) return;   // музыка отключена галочкой в настройках

                string path = Path.Combine(audioPath, fileName);
                if (!File.Exists(path)) return;

                StopBgm();

                bgmReader = new AudioFileReader(path);
                bgmLoop = new LoopStream(bgmReader);
                bgmPlayer = new WaveOutEvent();
                bgmPlayer.Init(bgmLoop);
                bgmPlayer.Play();
            }
            catch { }
        }

        public static void StopBgm()
        {
            try
            {
                if (bgmPlayer != null)
                {
                    bgmPlayer.Stop();
                    bgmPlayer.Dispose();
                    bgmPlayer = null;
                }
                if (bgmLoop != null) { bgmLoop.Dispose(); bgmLoop = null; }
                if (bgmReader != null) { bgmReader.Dispose(); bgmReader = null; }
            }
            catch { }
        }

        // вызывается при переключении галочки музыки: глушит или возобновляет текущий трек
        public static void ApplyAudioSettings()
        {
            if (AppSettings.MusicOn)
            {
                if (currentBgmFile != null && bgmPlayer == null)
                    PlayBgm(currentBgmFile);
            }
            else if (bgmPlayer != null)
            {
                StopBgm();
            }
        }

        // каждый эффект играет в своем плеере, чтоб звуки накладывались
        public static void PlaySfx(string fileName)
        {
            if (!AppSettings.SoundOn) return;   // звук отключен галочкой в настройках

            try
            {
                string path = Path.Combine(audioPath, fileName);
                if (!File.Exists(path)) return;

                var sfxReader = new AudioFileReader(path);
                var sfxPlayer = new WaveOutEvent();
                sfxPlayer.Init(sfxReader);
                sfxPlayer.Play();

                sfxPlayer.PlaybackStopped += (s, a) =>
                {
                    sfxPlayer.Dispose();
                    sfxReader.Dispose();
                };
            }
            catch { }
        }
    }

    // WaveStream который читает поток по кругу, кончился — идем с начала
    public class LoopStream : WaveStream
    {
        private readonly WaveStream sourceStream;

        public LoopStream(WaveStream sourceStream)
        {
            this.sourceStream = sourceStream;
        }

        public override WaveFormat WaveFormat => sourceStream.WaveFormat;
        public override long Length => long.MaxValue;

        public override long Position
        {
            get => sourceStream.Position;
            set => sourceStream.Position = value;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int totalBytesRead = 0;
            while (totalBytesRead < count)
            {
                int bytesRead = sourceStream.Read(buffer, offset + totalBytesRead, count - totalBytesRead);
                if (bytesRead == 0)
                {
                    if (sourceStream.Position == 0) break;
                    sourceStream.Position = 0;
                }
                totalBytesRead += bytesRead;
            }
            return totalBytesRead;
        }
    }
}
