using System;
using System.IO;
using System.Threading;
using System.Text;

class FileTransferApp
{
    static ManualResetEvent pauseEvent = new ManualResetEvent(true);
    static bool cancelRequested = false;

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;


        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var fileList = Directory.GetFiles(desktop);

        if (fileList.Length == 0)
        {
            Console.WriteLine("Masaüstündə heç bir fayl tapılmadı.");
            return;
        }

        Console.WriteLine("Masaüstündəki fayllar:");
        foreach (string file in fileList)
        {
            Console.WriteLine(" - " + Path.GetFileName(file));
        }

        string sourceFile;
        while (true)
        {
            Console.Write("\nKöçürmək istədiyiniz faylın adını yazın: ");
            string input = Console.ReadLine();
            sourceFile = Path.Combine(desktop, input);

            if (File.Exists(sourceFile))
                break;

            Console.WriteLine("⚠ Belə bir fayl masaüstündə yoxdur, yenidən yoxlayın.");
        }

        Console.Write("Yeni fayl adı (boş qoysanız eyni olacaq): ");
        string newName = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(newName))
            newName = Path.GetFileName(sourceFile);

        string targetFile = Path.Combine(desktop, newName);

        Thread worker = new Thread(() => StartCopying(sourceFile, targetFile));
        worker.Start();

        Console.WriteLine("\n[İdarəetmə düymələri]  P = dayandır, R = davam et, X = ləğv et\n");

        while (!cancelRequested)
        {
            var key = Console.ReadKey(true).Key;
            if (key == ConsoleKey.P)
            {
                pauseEvent.Reset();
                Console.WriteLine("\n⏸ Köçürmə dayandırıldı.");
            }
            else if (key == ConsoleKey.R)
            {
                pauseEvent.Set();
                Console.WriteLine("\n▶ Köçürmə davam edir...");
            }
            else if (key == ConsoleKey.X)
            {
                cancelRequested = true;
                pauseEvent.Set();
                Console.WriteLine("\n⛔ Köçürmə dayandırıldı (Abort).");
            }
        }

        worker.Join();
        Console.WriteLine("\nƏməliyyat bitdi.");
    }

    static void StartCopying(string src, string dst)
    {
        try
        {
            using var reader = new FileStream(src, FileMode.Open, FileAccess.Read);
            using var writer = new FileStream(dst, FileMode.Create, FileAccess.Write);

            long total = reader.Length;
            long copied = 0;
            byte[] buffer = new byte[1024];
            int prevPercent = -1;

            int readBytes;
            while ((readBytes = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                pauseEvent.WaitOne();
                if (cancelRequested) break;

                writer.Write(buffer, 0, readBytes);
                copied += readBytes;

                int percent = (int)((copied * 100) / total);
                if (percent != prevPercent)
                {
                    DrawProgressBar(percent);
                    prevPercent = percent;
                }

                Thread.Sleep(200);
            }

            if (!cancelRequested)
                Console.WriteLine($"\n✔ Fayl uğurla köçürüldü: {dst}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nXəta baş verdi: {ex.Message}");
        }
    }

    static void DrawProgressBar(int percent)
    {
        int totalBlocks = 20;
        int filledBlocks = (percent * totalBlocks) / 100;
        string bar = new string('█', filledBlocks) + new string('░', totalBlocks - filledBlocks);
        Console.Write($"\r[{bar}] {percent}%");
    }
}
