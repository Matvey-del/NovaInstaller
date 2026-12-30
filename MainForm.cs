using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace NovaInstaller {
    public class MainForm : Form {
        TextBox packageBox, targetBox, logBox;
        Button installButton, watchButton;
        CheckBox shortcutBox;
        ProgressBar progress;
        DownloadWatcher watcher;
        string downloads;

        public MainForm(string[] args) {
            downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Text = "Nova Installer 2.0"; Width = 790; Height = 610; MinimumSize = new Size(720, 550);
            StartPosition = FormStartPosition.CenterScreen; BackColor = Color.FromArgb(24, 27, 32);
            ForeColor = Color.White; Font = new Font("Segoe UI", 9F);
            BuildUi();
            watcher = new DownloadWatcher(downloads); watcher.PackageReady += OnPackageReady;
            if (args != null && args.Length > 0) packageBox.Text = args[0];
        }
        void BuildUi() {
            Controls.Add(new Label { Text = "NOVA INSTALLER", Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White, Left = 24, Top = 18, Width = 500, Height = 40 });
            Controls.Add(new Label { Text = "Менеджер установки и загрузок", ForeColor = Color.Silver,
                Left = 27, Top = 61, Width = 600, Height = 22 });
            Label("Файл пакета", 27, 102); packageBox = Box(27, 126, 620); Button("Обзор…", 657, 124, 95, 30, Browse);
            Label("Папка назначения для ZIP", 27, 169); targetBox = Box(27, 193, 620);
            targetBox.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NovaApps");
            Button("Папка…", 657, 191, 95, 30, BrowseFolder);
            shortcutBox = new CheckBox { Text = "Создать ярлык на рабочем столе (если найден EXE)", Left = 28, Top = 235,
                Width = 420, Checked = true, ForeColor = Color.Gainsboro, BackColor = BackColor }; Controls.Add(shortcutBox);
            installButton = Button("УСТАНОВИТЬ", 27, 270, 160, 38, Install);
            progress = new ProgressBar { Left = 202, Top = 278, Width = 550, Height = 22 }; Controls.Add(progress);
            watchButton = Button("Включить мониторинг загрузок", 27, 322, 250, 34, ToggleWatch);
            Button("Зарегистрировать MSI", 290, 322, 210, 34, RegisterMsi);
            Button("Открыть папку загрузок", 513, 322, 239, 34, () => Process.Start(downloads));
            Label("Журнал", 27, 371);
            logBox = new TextBox { Left = 27, Top = 395, Width = 725, Height = 150, Multiline = true,
                ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(13, 15, 18),
                ForeColor = Color.LightGray, BorderStyle = BorderStyle.FixedSingle };
            Controls.Add(logBox); Log("Nova готова. Автозапуск скачанных файлов отключён — каждое действие требует подтверждения.");
        }
        void Label(string t,int x,int y) { Controls.Add(new Label { Text=t, Left=x, Top=y, Width=600, Height=22, ForeColor=Color.Gainsboro }); }
        TextBox Box(int x,int y,int w) { var t=new TextBox { Left=x,Top=y,Width=w,BackColor=Color.FromArgb(39,42,48),ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle }; Controls.Add(t); return t; }
        Button Button(string t,int x,int y,int w,int h,Action a) {
            var b=new Button { Text=t,Left=x,Top=y,Width=w,Height=h,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(52,59,69),ForeColor=Color.White };
            b.FlatAppearance.BorderColor=Color.FromArgb(83,91,104); b.Click+=(s,e)=>a(); Controls.Add(b); return b;
        }
        void Browse() { using(var d=new OpenFileDialog()) { d.Filter="Пакеты|*.exe;*.msi;*.zip|Все файлы|*.*"; if(d.ShowDialog()==DialogResult.OK) packageBox.Text=d.FileName; } }
        void BrowseFolder() { using(var d=new FolderBrowserDialog()) if(d.ShowDialog()==DialogResult.OK) targetBox.Text=d.SelectedPath; }
        void Log(string s) { if(logBox!=null) logBox.AppendText("["+DateTime.Now.ToString("HH:mm:ss")+"] "+s+Environment.NewLine); }
        void Install() {
            string file=packageBox.Text.Trim(); if(!File.Exists(file)) { MessageBox.Show("Выберите существующий файл."); return; }
            installButton.Enabled=false; progress.Value=0;
            try {
                InstallerEngine.Install(file,targetBox.Text.Trim(),Path.GetFileNameWithoutExtension(file),Log,v=>{ if(v>=0&&v<=100) progress.Value=v; });
                progress.Value=100; Log("Готово.");
            } catch(Exception ex) { Log("ОШИБКА: "+ex.Message); MessageBox.Show(ex.Message,"Nova Installer",MessageBoxButtons.OK,MessageBoxIcon.Error); }
            finally { installButton.Enabled=true; }
        }
        void ToggleWatch() {
            if(watcher.Enabled) { watcher.Stop(); watchButton.Text="Включить мониторинг загрузок"; Log("Мониторинг остановлен."); }
            else { watcher.Start(); watchButton.Text="Остановить мониторинг загрузок"; Log("Мониторинг: "+downloads); }
        }
        void OnPackageReady(string path) {
            if(IsDisposed) return;
            BeginInvoke((Action)(() => {
                if(IsDisposed) return;
                string ext=Path.GetExtension(path).ToLowerInvariant();
                var result=MessageBox.Show("Найден новый файл:\r\n"+Path.GetFileName(path)+"\r\n\r\nОткрыть его через Nova Installer?","Новая загрузка",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Information);
                if(result==DialogResult.Yes) { packageBox.Text=path; if(ext==".zip") targetBox.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"NovaApps",Path.GetFileNameWithoutExtension(path)); }
                Log("Обнаружен файл: "+path+(result==DialogResult.Yes?" — добавлен в окно":" — пропущен"));
            }));
        }
        void RegisterMsi() {
            try { InstallerEngine.RegisterMsiVerb(Application.ExecutablePath); Log("Добавлен пункт «Install with Nova» в контекстное меню MSI для текущего пользователя."); }
            catch(Exception ex) { MessageBox.Show(ex.Message); }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { if(watcher!=null) watcher.Dispose(); base.OnFormClosed(e); }
    }
}
