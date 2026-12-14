using System.IO;
using System.Text;
using System.Threading;

namespace AuroraRgb.Profiles.EliteDangerous.Helpers;

public class FileWatcher
{
    public enum ReadMode {
        TAIL, TAIL_END, FULL
    }
        
    public delegate void FileReadCallback(int lineNumber, string lineValue);
        
    private readonly int READ_DELAY = 3;
    private Thread? watcherThread;
    private string filename;
    private ReadMode readMode;
    private FileReadCallback readCallback;
    private long lastFileWrite;
    private bool running;
        
    public FileWatcher(string filename, ReadMode readMode, FileReadCallback readCallback)
    {
        this.filename = filename;
        this.readMode = readMode;
        this.readCallback = readCallback;
    }

    private void TailFile()
    {
        var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var reader = new StreamReader(stream, Encoding.UTF8);
        try
        {
            var currentLineNumber = 0;
            if (readMode == ReadMode.TAIL_END)
            {
                reader.ReadToEnd();
            }
            while  (running)
            {
                if(readMode == ReadMode.FULL) {
                    var writeTime = File.GetLastWriteTime(filename).Ticks;
                    if (lastFileWrite != writeTime)
                    {
                        stream.Position = 0;
                        reader.DiscardBufferedData();
                        lastFileWrite = writeTime;
                            
                        readCallback(currentLineNumber, reader.ReadToEnd());
                    }
                }
                else
                {
                    while (reader.ReadLine() is { } line)
                    {
                        readCallback(currentLineNumber++, line);
                    }
                }

                Thread.Sleep(READ_DELAY);
            }
        }
        finally
        {
            reader.Close();
        }
    }

    public static void ReadFileLines(string filename, FileReadCallback readCallback)
    {
        var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var reader = new StreamReader(stream, Encoding.UTF8);
            
        try
        {
            var currentLineNumber = 0;
            while (reader.ReadLine() is { } line)
            {
                readCallback(currentLineNumber++, line);
            }
        }
        finally
        {
            reader.Close();
        }
    }

    public bool Start()
    {
        if (!File.Exists(filename))
        {
            return false;
        }

        if (watcherThread != null) return false;
        watcherThread = new Thread(TailFile);
        watcherThread.Name = "Elite Dangerous File Watcher";
        running = true;
        watcherThread.Start();
        return true;

    }

    public bool Stop()
    {
        if (watcherThread == null) return false;
        running = false;
        watcherThread.Join();
        watcherThread = null;

        return true;

    }
}