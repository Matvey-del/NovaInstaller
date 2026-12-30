using System;
using System.Collections.Generic;
using System.IO;

namespace NovaInstaller {
    public sealed class DownloadWatcher : IDisposable {
        readonly FileSystemWatcher watcher;
        readonly HashSet<string> pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly System.Windows.Forms.Timer timer;
        public event Action<string> PackageReady;
        public bool Enabled { get { return watcher.EnableRaisingEvents; } }

        public DownloadWatcher(string folder) {
            Directory.CreateDirectory(folder);
            watcher = new FileSystemWatcher(folder);
            watcher.IncludeSubdirectories = false;
            watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite;
            watcher.Created += OnChanged; watcher.Changed += OnChanged; watcher.Renamed += OnRenamed;
            timer = new System.Windows.Forms.Timer(); timer.Interval = 1200; timer.Tick += CheckPending;
        }
        public void Start() { watcher.EnableRaisingEvents = true; timer.Start(); }
        public void Stop() { watcher.EnableRaisingEvents = false; timer.Stop(); }
        void OnChanged(object s, FileSystemEventArgs e) {
            string ext = Path.GetExtension(e.FullPath).ToLowerInvariant();
            if (ext == ".exe" || ext == ".msi" || ext == ".zip") lock (pending) pending.Add(e.FullPath);
        }
        void OnRenamed(object s, RenamedEventArgs e) { OnChanged(s, e); }
        void CheckPending(object sender, EventArgs e) {
            string[] paths;
            lock (pending) { paths = new string[pending.Count]; pending.CopyTo(paths); }
            foreach (string path in paths) {
                if (!File.Exists(path)) { lock (pending) pending.Remove(path); continue; }
                try {
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None)) {
                        stream.Close();
                        lock (pending) pending.Remove(path);
                        var handler = PackageReady; if (handler != null) handler(path);
                    }
                } catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        public void Dispose() { Stop(); watcher.Dispose(); timer.Dispose(); }
    }
}
