using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;

[assembly: AssemblyVersion("2026.12.10.0")]
[assembly: AssemblyProduct("Inner Circle for Windows")]

internal static class Portable {
    [STAThread]
    static int Main(string[] args) {
        bool smoke = args.Length == 1 && args[0] == "--smoke-test";
        bool checkDpi = args.Length == 1 && args[0] == "--check-dpi";
        string folder = Path.Combine(Path.GetTempPath(), "InnerCircle-" + Guid.NewGuid().ToString("N"));
        var files = new List<string>();
        try {
            Directory.CreateDirectory(folder);
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Client.zip"))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read)) {
                foreach (var entry in archive.Entries) {
                    if (entry.FullName != Path.GetFileName(entry.FullName) || entry.FullName.Contains(":"))
                        throw new InvalidDataException();
                    string file = Path.Combine(folder,entry.FullName);
                    using (var input = entry.Open())
                    using (var output = new FileStream(file,FileMode.CreateNew,FileAccess.Write)) {
                        files.Add(file);
                        input.CopyTo(output);
                    }
                }
            }
            var start = new ProcessStartInfo(Path.Combine(folder,"InnerCircle.exe")) {
                WorkingDirectory = folder, UseShellExecute = false,
                Arguments = checkDpi ? "--check-dpi" : smoke ? "--smoke-test" : ""
            };
            using (var child = Process.Start(start)) {
                child.WaitForExit();
                return child.ExitCode;
            }
        } catch (Exception) {
            if (!smoke && !checkDpi) MessageBox.Show(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru"
                ? "Не удалось открыть приложение. Распакуйте ZIP из этого выпуска и запустите InnerCircle.exe."
                : "Unable to open the app. Extract the ZIP from this release and run InnerCircle.exe.",
                "Inner Circle",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        } finally {
            foreach (var file in files) {
                try { File.Delete(file); } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
            try { Directory.Delete(folder); } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
    }
}
