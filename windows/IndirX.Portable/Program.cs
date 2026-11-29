using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version!.ToString(3);
            var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IndirX", "Portable");
            var directory = Path.Combine(cache, version + "-" + assembly.ManifestModule.ModuleVersionId.ToString("N"));
            var executable = Path.Combine(directory, "IndirX.exe");

            if (!File.Exists(executable))
            {
                Directory.CreateDirectory(cache);
                // Stage on the destination volume so publishing the directory is atomic.
                var pending = Path.Combine(cache, Guid.NewGuid().ToString("N"));
                try
                {
                    using var payload = assembly.GetManifestResourceStream("IndirX.Payload.zip")
                        ?? throw new InvalidOperationException("Uygulama dosyaları bulunamadı.");
                    using var archive = new ZipArchive(payload, ZipArchiveMode.Read);
                    archive.ExtractToDirectory(pending);
                    try { Directory.Move(pending, directory); }
                    catch (IOException) when (File.Exists(executable)) { }
                }
                finally
                {
                    if (Directory.Exists(pending)) Directory.Delete(pending, recursive: true);
                }
            }

            var start = new ProcessStartInfo(executable) { WorkingDirectory = directory };
            foreach (var argument in args) start.ArgumentList.Add(argument);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("İndirX başlatılamadı.");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Exception error)
        {
            MessageBox(0, "İndirX başlatılamadı. " + error.Message, "İndirX Portable", 0x10);
            return 1;
        }
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBox(nint window, string text, string caption, uint type);
}
