using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal static class ShaderConfig
{
    static string FileAt(string instance)
    {
        string dir = Path.Combine(instance, "config"), path = Path.Combine(dir, "iris.properties");
        if ((Directory.Exists(dir) && File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) ||
            (File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)))
            throw new IOException("Проверь папку настроек Iris. Ссылки не поддерживаются.");
        return path;
    }
    static string Encode(string name) => string.Concat(name.Select(c => c < '!' || c > '~' || "\\#=:!".Contains(c) ? "\\u" + ((int)c).ToString("X4") : c.ToString()));
    static string Decode(string name) => Regex.Replace(name, @"\\u([0-9A-Fa-f]{4})|\\(.)", m => m.Groups[1].Success ? ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString() : m.Groups[2].Value);
    static string[] Lines(string path) => File.Exists(path) ? File.ReadAllLines(path, Encoding.Latin1) : [];
    public static string Current(string instance)
    {
        string name = "";
        bool enabled = true;
        foreach (var line in Lines(FileAt(instance)))
        {
            if (line.StartsWith("enableShaders="))
                enabled = line != "enableShaders=false";
            if (line.StartsWith("shaderPack="))
                name = Decode(line["shaderPack=".Length..]);
        }
        return enabled ? name : "";
    }
    public static void Select(string instance, string name)
    {
        if (name.Length != 0 && (Path.GetFileName(name) != name || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(Path.Combine(instance, "shaderpacks", name))))
            throw new InvalidDataException("Пакет шейдеров не найден.");
        var file = FileAt(instance);
        var keep = Lines(file).Where(s => !Regex.IsMatch(s, @"^\s*(enableShaders|shaderPack)(?:\s|:|=)")).ToList();
        keep.Add("enableShaders=" + (name.Length > 0 ? "true" : "false"));
        keep.Add("shaderPack=" + Encode(name));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string tmp = file + "." + Guid.NewGuid().ToString("N") + ".new";
        try
        {
            if (File.Exists(file) && !File.Exists(file + ".8to1.bak"))
                File.Copy(file, file + ".8to1.bak");
            File.WriteAllLines(tmp, keep, Encoding.Latin1);
            File.Move(tmp, file, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}
