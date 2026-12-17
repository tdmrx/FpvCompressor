using System.Diagnostics;

namespace FpvCompressor;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        // Hidden CLI: FpvCompressor.exe --print-args <input> <output> [start] [end]
        if (args.Length >= 3 && args[0] == "--print-args")
        {
            var s = AppSettings.Load();
            var list = args.ToList();
            int gi = list.IndexOf("--gpu"); // --gpu <preset number 1-9>
            if (gi >= 0 && gi + 1 < list.Count)
            {
                int n = int.Parse(list[gi + 1]);
                FfmpegArgs.ApplyGpuPreset(s, FfmpegArgs.GpuPresets[n - 1]);
                list.RemoveRange(gi, 2);
                args = list.ToArray();
            }
            if (args.Length > 3) s.Start = args[3];
            if (args.Length > 4) s.End = args[4];
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            // WinExe has no console; write to file next to output instead
            var line = string.Join(" ", FfmpegArgs.Build(s, args[1], args[2], false).Select(FfmpegArgs.Quote));
            File.WriteAllText(args[2] + ".args.txt", line);
            return 0;
        }
        ApplicationConfiguration.Initialize();
        // Files passed on the command line (or dropped onto the exe) go straight to the queue
        Application.Run(new MainForm(args.Where(a => File.Exists(a) || Directory.Exists(a)).ToArray()));
        return 0;
    }
}
