using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using Microsoft.Win32;

namespace NovaInstaller {
    public static class InstallerEngine {
        public static string Install(string file, string destination, string appName, Action<string> log, Action<int> progress) {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext == ".zip") {
                Directory.CreateDirectory(destination);
                using (var archive = ZipFile.OpenRead(file)) {
                    int total = Math.Max(1, archive.Entries.Count), count = 0;
                    string root = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    foreach (var entry in archive.Entries) {
                        string output = Path.GetFullPath(Path.Combine(destination, entry.FullName));
                        if (!output.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Архив содержит выходящий за папку путь: " + entry.FullName);
                        if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\")) Directory.CreateDirectory(output);
                        else {
                            Directory.CreateDirectory(Path.GetDirectoryName(output));
                            entry.ExtractToFile(output, true);
                        }
                        count++; progress(Math.Min(95, count * 95 / total));
                    }
                }
                log("Архив распакован. Для ZIP-пакетов это и есть базовая установка; дополнительные действия зависят от содержимого.");
                return destination;
            }
            if (ext == ".msi") {
                log("Передача MSI системному Windows Installer (msiexec).");
                Run("msiexec.exe", "/i \"" + file + "\" /passive", log);
                return file;
            }
            if (ext == ".exe") {
                log("Запуск EXE. Параметры установки определяются автором конкретного установщика.");
                Run(file, "", log);
                return file;
            }
            throw new NotSupportedException("Поддерживаются только EXE, MSI и ZIP.");
        }
        static void Run(string exe, string args, Action<string> log) {
            var psi = new ProcessStartInfo { FileName = exe, Arguments = args, UseShellExecute = true };
            using (var p = Process.Start(psi)) {
                if (p != null) { p.WaitForExit(); log("Код завершения: " + p.ExitCode); if (p.ExitCode != 0) throw new Exception("Установщик завершился с кодом " + p.ExitCode); }
            }
        }
        public static void RegisterMsiVerb(string appPath) {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\\Classes\\Msi.Package\\shell\\Install with Nova\\command")) {
                key.SetValue("", "\"" + appPath + "\" \"%1\"");
            }
        }
    }
}
