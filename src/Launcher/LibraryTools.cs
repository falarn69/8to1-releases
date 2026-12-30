using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using Path = System.IO.Path;

namespace LauncherLab;

public sealed class PlayStats
{
    public long Seconds { get; set; }
    public int Runs { get; set; }
    public DateTime Last { get; set; }
    public int? ExitCode { get; set; }
    public int Failures { get; set; }
    public DateTime Success { get; set; }
    public Dictionary<string,string>? Working { get; set; }
    public Dictionary<string,string>? Seen { get; set; }
    public List<string> Changes { get; set; } = [];
    public string? RestoreId { get; set; }
}

public partial class MainWindow
{
    PlayStats? session;
    readonly Stopwatch watch = new();
    long counted;
    long TotalPlayed => cfg.History.Values.Sum(x => x.Seconds);
    static string PlayTime(long seconds) => seconds < 60 ? seconds + " сек" : seconds < 3600 ? seconds / 60 + " мин" : $"{seconds / 3600} ч {seconds % 3600 / 60} мин";
    void StartTracking(Pack pack)
    {
        if (!cfg.History.TryGetValue(pack.Id, out session)) cfg.History[pack.Id] = session = new();
        session.Last = DateTime.Now;
        session.Runs++;
        session.ExitCode = null;
        counted = 0;
        foxHappy=Environment.TickCount64+4500;
        watch.Restart();
        Save();
    }
    void TrackTime(bool completed = false, int? code = null)
    {
        if (session == null) return;
        long elapsed = watch.ElapsedMilliseconds / 1000;
        if(cfg.Fox.Earn(elapsed-counted))Notify("Лиса принесла подарок","Открой домик на главной.");
        session.Seconds += elapsed - counted;
        counted = elapsed;
        if (completed)
        {
            if(code==0)RememberSession(elapsed);
            session.ExitCode = code;
            if(code==0){session.Success=DateTime.Now;session.Working=session.Seen;session.Failures=0;}
            else session.Failures++;
            watch.Stop();
            session = null;
        }
        Save();
        if (IsLoaded && !waitingClose && popup == null && (current == 7 || current == 0 && completed) && operation == null) Go(current);
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool GetPhysicallyInstalledSystemMemory(out ulong kib);
    static int RamGB => GetPhysicallyInstalledSystemMemory(out var ram) ? (int)Math.Round(ram / 1048576d) : Math.Max(1, (int)(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824));
    static int SuggestedMemory => !Environment.Is64BitOperatingSystem ? 1 : RamGB >= 16 ? 6 : RamGB >= 8 ? 3 : RamGB >= 5 ? 2 : 1;
    void Statistics()
    {
        var s = Screen("Статистика", ActionButton("Мои сборки", () => Go(3)));
        var tiles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        void Tile(string mark, string title, string value)
        {
            var group = new StackPanel();
            group.Children.Add(Line(Mark(mark, brandColor), Gap(Text(title, 16, muted), 12)));
            group.Children.Add(Gap(Type(value, 24), 0, 13));
            tiles.Children.Add(Gap(Box(group), 0, 0, 10));
        }
        Tile("clock", "В игре", PlayTime(TotalPlayed));
        Tile("stats", "Запусков", cfg.History.Values.Sum(x => x.Runs).ToString());
        Tile("cog", "Компьютер", $"{RamGB} ГБ  /  CPU {Environment.ProcessorCount}");
        s.Children.Add(tiles);
        s.Children.Add(Gap(Text("Последние запуски через 8to1", 24), 0, 22, 0, 10));
        var list = List(s, 236);
        foreach (var p in cfg.Packs.Where(p => cfg.History.GetValueOrDefault(p.Id)?.Runs>0).OrderByDescending(p => cfg.History[p.Id].Last))
        {
            var h = cfg.History[p.Id];
            var note = h == session ? "В игре" : h.ExitCode is null ? "Сеанс прерван" : h.ExitCode == 0 ? "Завершено" : "Код выхода " + h.ExitCode;
            list.Children.Add(Item("grass", p.Name, $"{h.Last:dd.MM.yyyy HH:mm}    /    {PlayTime(h.Seconds)}    /    {note}", "Диагностика", () => Diagnostics(p)));
        }
        if (list.Children.Count == 0) list.Children.Add(Gap(Explain("Здесь появятся сборки после первого запуска через 8to1."), 0, 12));
        s.Children.Add(Text("Учитывается время процесса игры, пока открыт 8to1. Официальный лаунчер ведёт свои данные.", 16, muted));
    }
    void Diagnostics(Pack p)
    {
        var body = Dialog("Диагностика сборки", 760);
        try
        {
            ValidateFolder(p);
            var (min, max) = GameEngine.Memory(p.Args);
            var volume = new DriveInfo(Path.GetPathRoot(p.Folder)!);
            var log = Path.Combine(p.Folder, "logs", "latest.log");
            string status = Installed(p) ? "Игра установлена" : "Нужно установить или проверить игру";
            body.Children.Add(Explain($"{p.Name}   /   {p.Version}   /   {Loader(p)}\n\n{status}\nПамять Java до {max} МБ из {RamGB} ГБ ОЗУ\nНа диске свободно {volume.AvailableFreeSpace / 1073741824d:0.0} ГБ\n" + (auth.Current is { IsValid: true } ? "Microsoft  /  Вход выполнен" : "Запуск без входа  /  ник " + cfg.Nickname)));
            if (max > RamGB * 768) body.Children.Add(Gap(Explain("Игре выделено больше 75% памяти. Попробуй уменьшить лимит.", brandColor), 0, 14));
            if (cfg.History.TryGetValue(p.Id, out var stats) && stats.ExitCode != null) body.Children.Add(Gap(Text("Последний код выхода  /  " + stats.ExitCode), 0, 14));
            var buttons = Line(ActionButton("Проверить файлы", () => RunGame(p, false), true));
            if (File.Exists(log)) buttons.Children.Add(Gap(ActionButton("Журнал игры", () =>
            {
                try { var pi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")); pi.ArgumentList.Add(log); Process.Start(pi); }
                catch (Exception e) { Notice("Журнал", SafeMessage(e)); }
            }), 10));
            buttons.Children.Add(Gap(ActionButton("Отчёт",()=>ExportReport(p)),8));
            buttons.Children.Add(Gap(ActionButton("Закрыть", Dismiss), 10));
            body.Children.Add(Gap(buttons, 0, 22));
            body.Children.Add(Gap(ActionButton("Разобрать ошибки",()=>Diagnose(p)),0,10));
        }
        catch (Exception e) { Notice("Ошибка диагностики", SafeMessage(e)); }
    }

    static string BackupDir(Pack p)
    {
        ValidateFolder(p);
        var parent = Path.Combine(Library(p), "backups");
        var folder = Path.Combine(parent, p.Id);
        foreach (string path in new[] { parent, folder })
        {
            Directory.CreateDirectory(path);
            NoLink(path);
        }
        return folder;
    }
    static void NoLink(string path)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Ссылка в папке мира или архивов. Копирование остановлено.");
    }
    static async Task<string> Snapshot(Pack p, IProgress<(string Text, double Percent)> progress, CancellationToken cancel)
    {
        ValidateFolder(p);
        string root = Path.Combine(p.Folder, "saves");
        if (!Directory.Exists(root)) throw new InvalidOperationException("В сборке пока нет миров.");
        NoLink(root);
        var files = new List<FileInfo>();
        void Visit(DirectoryInfo folder)
        {
            NoLink(folder.FullName);
            foreach (var entry in folder.EnumerateFileSystemInfos())
            {
                cancel.ThrowIfCancellationRequested();
                NoLink(entry.FullName);
                if (entry is DirectoryInfo sub) Visit(sub);
                else if (entry is FileInfo f && f.Name != "session.lock") files.Add(f);
            }
        }
        foreach (var folder in new DirectoryInfo(root).EnumerateDirectories())
        {
            NoLink(folder.FullName);
            if (File.Exists(Path.Combine(folder.FullName, "level.dat"))) Visit(folder);
        }
        if (files.Count == 0) throw new InvalidOperationException("Не найдено миров с level.dat.");
        string name = Path.Combine(BackupDir(p), $"worlds-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}.zip");
        string temp = name + ".part";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
            {
                for (int i = 0; i < files.Count; i++)
                {
                    cancel.ThrowIfCancellationRequested();
                    var f = files[i];
                    if (i % 20 == 0) progress.Report(($"Миры  /  {i + 1} из {files.Count}", 100d * i / files.Count));
                    NoLink(f.FullName);
                    using var input = f.Open(FileMode.Open, FileAccess.Read, FileShare.Read);
                    var entry = archive.CreateEntry(Path.GetRelativePath(root, f.FullName).Replace('\\', '/'), CompressionLevel.Fastest);
                    using var dest = entry.Open();
                    await input.CopyToAsync(dest, cancel).ConfigureAwait(false);
                }
            }
            cancel.ThrowIfCancellationRequested();
            File.Move(temp, name);
            return "Копия миров сохранена.\n" + name;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    void Backups(Pack p)
    {
        var d = Dialog("Резервные копии миров", 736);
        d.Children.Add(Explain("Закрой игру перед копированием. В ZIP войдут все миры этой сборки. При восстановлении каждый мир получит отдельную папку."));
        var list = List(d, 190);
        void OpenDir()
        {
            try { Process.Start(new ProcessStartInfo(BackupDir(p)) { UseShellExecute = true }); }
            catch (Exception e) { Notice("Архивы", SafeMessage(e)); }
        }
        try
        {
            foreach (var f in new DirectoryInfo(BackupDir(p)).EnumerateFiles("worlds-*.zip").OrderByDescending(f => f.LastWriteTime))
                list.Children.Add(Item("chest", f.LastWriteTime.ToString("dd.MM.yyyy  HH:mm:ss"), $"{f.Length / 1048576d:0.00} МБ", "Восстановить", () => ChooseRestore(p, f)));
            if (list.Children.Count == 0) list.Children.Add(Gap(Text("Копий пока нет.", 16, muted), 0, 24));
        }
        catch (Exception e) { Notice("Архивы", SafeMessage(e)); return; }
        d.Children.Add(Line(ActionButton("Создать ZIP", () => Work("Миры  /  " + p.Name, (progress, ct) => Task.Run(() => Snapshot(p, progress, ct), ct)), true), Gap(ActionButton("Папка архивов", OpenDir), 10), Gap(ActionButton("Закрыть", Dismiss), 10)));
    }
}
