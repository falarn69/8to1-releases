using System.IO;
using System.IO.Compression;
namespace LauncherLab;

public partial class MainWindow
{
    void ChooseRestore(Pack p, FileInfo file)
    {
        var d = Dialog("Восстановить миры?");
        d.Children.Add(Explain("Все миры из архива от " + file.LastWriteTime.ToString("dd.MM.yyyy HH:mm") + " появятся в сборке отдельными копиями. Текущие миры сохранятся."));
        d.Children.Add(Gap(Line(ActionButton("Восстановить", () => Work("Восстановление  /  " + p.Name,
            (progress, ct) => Task.Run(() => RestoreWorlds(p, file.FullName, progress, ct), ct)), true), Gap(ActionButton("Отмена", Dismiss), 8)), 0, 20));
    }
    static async Task<string> RestoreWorlds(Pack p, string archive, IProgress<(string Text, double Percent)> progress, CancellationToken ct)
    {
        ValidateFolder(p);
        if (!string.Equals(Path.GetDirectoryName(archive), BackupDir(p), StringComparison.OrdinalIgnoreCase)) throw new IOException("Неизвестный архив.");
        NoLink(archive);
        using var zip = ZipFile.OpenRead(archive);
        var saves = Path.Combine(p.Folder, "saves");
        var temp = Path.Combine(p.Folder, ".restore-" + Guid.NewGuid().ToString("N"));
        var worlds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var staged = new List<(string Source, string Target)>();
        long total = 0;
        var entries = zip.Entries.Where(e => e.Name.Length > 0).ToArray();
        if (entries.Length > 500000) throw new IOException("Слишком много файлов.");
        foreach (var e in entries)
        {
            PackArchive.Safe(temp, e.FullName);
            if (!e.FullName.Contains('/') || ((e.ExternalAttributes >> 16) & 0xf000) == 0xa000)
                throw new InvalidDataException("Недопустимый файл в копии мира.");
            worlds.Add(e.FullName.Split('/')[0]);
            total = checked(total + e.Length);
        }
        if (worlds.Count == 0 || worlds.Any(name => zip.GetEntry(name + "/level.dat") == null))
            throw new InvalidDataException("В архиве отсутствует level.dat.");
        if (total >= new DriveInfo(Path.GetPathRoot(p.Folder)!).AvailableFreeSpace) throw new IOException("Недостаточно места для восстановления.");
        Directory.CreateDirectory(saves); NoLink(saves);
        Directory.CreateDirectory(temp);
        try
        {
            int done = 0;
            foreach (var entry in entries)
            {
                ct.ThrowIfCancellationRequested();
                await PackArchive.Extract(entry, PackArchive.Safe(temp, entry.FullName), ct);
                if (++done % 20 == 0) progress.Report(($"Восстановление  /  {done} из {entries.Length}", 100d * done / entries.Length));
            }
            ct.ThrowIfCancellationRequested();
            foreach (var name in worlds)
            {
                string source = PackArchive.Safe(temp, name);
                string target = Path.Combine(saves, name + " - копия " + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..4]);
                NoLink(saves);
                Directory.Move(source, target);
                staged.Add((source, target));
            }
            return "Восстановлено миров: " + staged.Count + ". Исходные папки сохранены.";
        }
        catch
        {
            foreach (var pair in staged) Directory.Move(pair.Target, pair.Source);
            throw;
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
}
