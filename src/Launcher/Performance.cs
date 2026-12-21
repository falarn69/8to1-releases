using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace LauncherLab;

public partial class MainWindow
{
    static string ProcessorName()
    {
        try { return Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null)?.ToString()?.Trim() ?? "Процессор не определён"; }
        catch { return "Процессор не определён"; }
    }
    static string GraphicsName()
    {
        try
        {
            using var drivers = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (drivers != null)
            {
                var cards = new List<string>();
                foreach (string key in drivers.GetSubKeyNames().Where(s => s.Length == 4 && s.All(char.IsDigit)))
                {
                    using var driver = drivers.OpenSubKey(key);
                    if (driver?.GetValue("DriverDesc") is string card && !cards.Contains(card)) cards.Add(card);
                }
                if (cards.Count > 0) return string.Join(", ", cards);
            }
        }
        catch { }
        return "Видеокарта не определена";
    }
    static string UndoPath(Pack p) => Path.Combine(p.Folder, ".8to1-options-backup.json");
    sealed record Original(string Memory, Dictionary<string, string?> Values,bool MemoryChanged=true,bool HadFile=true);
    static void WriteOptions(string path, string text)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try { File.WriteAllText(temp, text, new UTF8Encoding(false)); File.Move(temp, path, true); }
        finally { File.Delete(temp); }
    }
    static bool Modern(Pack p) => System.Version.TryParse(p.Version, out var v) && v >= new System.Version(1, 18);
    static bool GraphicsSupported(Pack p)=>!GameEngine.IsHistorical(p.Version) && Version.TryParse(p.Version,out var v) && v>=new Version(1,8);
    static Dictionary<string, string?> GraphicsSettings(int chunks) => new()
    {
        ["renderDistance"] = chunks.ToString(),
        ["simulationDistance"] = Math.Max(5, chunks / 2).ToString(),
        ["entityShadows"] = chunks >= 12 ? "true" : "false"
    };
    static Pack Adjust(Pack p, int chunks, int memory, bool undo, bool tuneMemory=true)
    {
        ValidateFolder(p);
        Directory.CreateDirectory(p.Folder);
        string file = Path.Combine(p.Folder, "options.txt"), backup = UndoPath(p);
        foreach (var path in new[] { file, backup }) if (File.Exists(path))
        {
            NoLink(path);
            if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Слишком большой файл параметров.");
        }
        var lines = File.Exists(file) ? File.ReadAllLines(file, new UTF8Encoding(false, true)).ToList() : new List<string>();
        var next = (chunks>0||undo) && GraphicsSupported(p) ? GraphicsSettings(chunks) : new Dictionary<string, string?>();
        if(!Modern(p))next.Remove("simulationDistance");
        string args = tuneMemory?$"-Xmx{memory}G":p.Args;
        bool hadFile=File.Exists(file);
        if (undo)
        {
            var original = JsonSerializer.Deserialize<Original>(File.ReadAllText(backup)) ?? throw new InvalidDataException("Нет копии настроек.");
            args = original.MemoryChanged?original.Memory:p.Args;
            hadFile=original.HadFile;
            GameEngine.Memory(args);
            foreach (string key in next.Keys.ToArray())
                if(original.Values.TryGetValue(key,out var value))next[key]=value;else next.Remove(key);
        }
        else
        {
            var first=File.Exists(backup)?JsonSerializer.Deserialize<Original>(File.ReadAllText(backup))??throw new InvalidDataException("Нет копии настроек."):new Original(p.Args,new(),false,hadFile);
            if(tuneMemory && !first.MemoryChanged)first=first with{Memory=p.Args,MemoryChanged=true};
            if(next.Count>0 && first.Values.Count==0)first=first with{HadFile=hadFile};
            foreach(var k in next.Keys)first.Values.TryAdd(k,lines.LastOrDefault(s=>s.StartsWith(k+":",StringComparison.Ordinal))?[(k.Length+1)..]);
            WriteOptions(backup,JsonSerializer.Serialize(first));
        }
        foreach (var pair in next)
        {
            lines.RemoveAll(x => x.StartsWith(pair.Key + ":", StringComparison.Ordinal));
            if (pair.Value != null) lines.Add(pair.Key + ":" + pair.Value);
        }
        if(undo && next.Count!=0 && !hadFile && lines.Count==0 && File.Exists(file))File.Delete(file);
        else if (next.Count != 0) WriteOptions(file, string.Join(Environment.NewLine, lines) + (lines.Count == 0 ? "" : Environment.NewLine));
        if (undo) File.Delete(backup);
        return p with { Args = args };
    }
}

