// BevelPro 中文转接程序（放在 BevelData 里替换 BevelPro.exe，原程序改名为 BevelPro_original.exe）
// ZBrush 2025 的 BevelPro 插件启动时在命令行最后传语言参数（EN），这里改成 ZH 后转给原程序。
// 编译：csc /target:exe /out:BevelPro.exe BevelProZh.cs
using System;
using System.Diagnostics;
using System.IO;
using System.Text;

static class BevelProZh
{
    static readonly string[] Langs = { "EN", "FR", "JA", "ES", "DE", "ZH", "KO" };

    static string Quote(string a)
    {
        if (a.Length > 0 && a.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0) return a;
        return "\"" + a.Replace("\"", "\\\"") + "\"";
    }

    static int Main(string[] args)
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string real = Path.Combine(dir, "BevelPro_original.exe");
        if (!File.Exists(real))
        {
            Console.Error.WriteLine("BevelPro_original.exe not found");
            return 1;
        }
        StringBuilder cmd = new StringBuilder();
        bool replaced = false;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            // the language code is the last argument
            if (i == args.Length - 1 && Array.IndexOf(Langs, a.ToUpperInvariant()) >= 0) { a = "ZH"; replaced = true; }
            if (cmd.Length > 0) cmd.Append(' ');
            cmd.Append(Quote(a));
        }
        if (!replaced && args.Length > 0) cmd.Append(" ZH");
        ProcessStartInfo psi = new ProcessStartInfo(real, cmd.ToString());
        psi.UseShellExecute = false;
        psi.WorkingDirectory = Environment.CurrentDirectory;
        using (Process p = Process.Start(psi))
        {
            p.WaitForExit();
            return p.ExitCode;
        }
    }
}
