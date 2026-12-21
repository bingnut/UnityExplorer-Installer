using System.IO.Compression;
using System.Text;
namespace UnityExplorerInstaller;
enum Backend { None, Mono, IL2CPP }
record GameInfo(bool IsUnity, Backend Backend, bool Is64Bit, string GameDir, string Reason);

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var f = new MainForm(); Application.Run(f);
    }
}

static class Detector
{
    static string[] unityFiles = new string[] { "globalgamemanagers", "data.unity3d", "mainData" };
    static string[] monoDirs = { "MonoBleedingEdge", "Mono" };

    static bool Has(string a, string b, bool dir = false)
    {
        string x = Path.Combine(a, b);
        if (dir == true) { return Directory.Exists(x); } else { return File.Exists(x); }
    }

    public static GameInfo Detect(string exePath)
    {
        string dir = Path.GetDirectoryName(exePath)!;
        string name = Path.GetFileNameWithoutExtension(exePath);
        string dataDir = Path.Combine(dir, name + "_Data");
        bool is64 = Is64BitExe(exePath);
        bool unity = false;
        bool dataExists = Directory.Exists(dataDir);

        if (dataExists)
        {
            foreach (var f in unityFiles)
            {
                if (Has(dataDir, f)) { unity = true; break; }
            }
        }
        if (unity == false)
        {
            if (Has(dir, "UnityPlayer.dll")) unity = true; else unity = false;
        }

        if (!unity)
        {
            return new GameInfo(false, Backend.None, is64, dir, "No UnityPlayer.dll or _Data folder.");
        }
        else
        {
            bool il2 = false;
            if (Has(dir, "GameAssembly.dll")) il2 = true;
            else if (Has(dataDir, "il2cpp_data", true)) il2 = true;

            if (il2) return new GameInfo(true, Backend.IL2CPP, is64, dir, "found GameAssembly.dll / il2cpp_data");

            bool mono = Has(dataDir, "Managed", true);
            if (!mono)
            {
                foreach (var m in monoDirs) { if (Has(dir, m, true)) mono = true; }
            }
            if (mono)
            {
                return new GameInfo(true, Backend.Mono, is64, dir, "found Managed/Mono folder");
            }
            return new GameInfo(true, Backend.None, is64, dir, "Unity game but cant tell if mono or il2cpp");
        }
    }

    static bool Is64BitExe(string path)
    {
        bool result = true;
        try
        {
            using (var fs = File.OpenRead(path))
            {
                var br = new BinaryReader(fs);
                fs.Position = 0x3C;
                int pe = br.ReadInt32();
                fs.Position = pe + 4;
                ushort machine = br.ReadUInt16();
                if (machine == 0x8664) result = true; else result = false;
            }
        }
        catch (Exception) { result = true; }  // whatever
        return result;
    }
}

static class Installer
{
    const string Manifest = "BepInEx_installer_manifest.txt";
    public static bool IsInstalled(string gameDir) { return File.Exists(Path.Combine(gameDir, Manifest)); }
    static string PickBep(bool il2, bool x64)
    {
        string arch = x64 ? "x64" : "x86";
        var sb = new StringBuilder();
        if (il2) { sb.Append("BepInEx-Unity.IL2CPP-win-"); sb.Append(arch); sb.Append("-6.0.0-pre.2.zip"); }
        else { sb.Append("BepInEx_win_"); sb.Append(arch); sb.Append("_5.4.23.6.zip"); }
        return sb.ToString();
    }

    static string PickUE(bool il2) { return il2 ? "UnityExplorer.BepInEx.IL2CPP.zip" : "UnityExplorer.BepInEx5.Mono.zip"; }
    static string? UEMap(string e)
    {
        int i = e.IndexOf("plugins/", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        else return "BepInEx/" + e.Substring(i);
    }

    public static void Install(GameInfo g)
    {
        bool il2 = g.Backend == Backend.IL2CPP;
        string bepZip = PickBep(il2, g.Is64Bit);
        string ueZip = PickUE(il2);

        var installed = new List<string>();
        string root = Path.GetFullPath(g.GameDir) + Path.DirectorySeparatorChar;

        // bepinex first then unityexplorer into BepInEx/plugins
        var jobs = new List<(string, Func<string, string?>)>();
        jobs.Add((bepZip, e => e));
        jobs.Add((ueZip, UEMap));
        foreach (var j in jobs)
        {
            Extract(j.Item1, g.GameDir, root, installed, j.Item2);
        }

        Directory.CreateDirectory(Path.Combine(g.GameDir, "BepInEx", "plugins"));
        File.WriteAllLines(Path.Combine(g.GameDir, Manifest), installed);
    }

    static void Extract(string resName, string gameDir, string root, List<string> log, Func<string, string?> map)
    {
        var asm = typeof(Installer).Assembly;
        var stream = asm.GetManifestResourceStream(resName);
        if (stream == null) { throw new FileNotFoundException("Embedded file missing: " + resName); }
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        for (int i = 0; i < zip.Entries.Count; i++)
        {
            var entry = zip.Entries[i];
            if (entry.FullName.EndsWith("/")) continue;
            string? rel = map(entry.FullName);
            if (rel != null)
            {
                string dest = Path.GetFullPath(Path.Combine(gameDir, rel));
                if (dest.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    entry.ExtractToFile(dest, true);
                    log.Add(rel.Replace('/', '\\'));
                }
            }
        }
    }

    public static void Uninstall(string gameDir)
    {
        string manifest = Path.Combine(gameDir, Manifest);
        if (File.Exists(manifest))
        {
            var lines = File.ReadAllLines(manifest);
            foreach (var rel in lines)
            {
                if (rel.Trim() == "") continue;
                string p = Path.Combine(gameDir, rel);
                if (File.Exists(p)) { File.Delete(p); }
            }
            File.Delete(manifest);
        }
        string bep = Path.Combine(gameDir, "BepInEx");
        if (Directory.Exists(bep)) Directory.Delete(bep, true);

        string dn = Path.Combine(gameDir, "dotnet");
        if (Directory.Exists(dn)) RemoveEmpty(dn);
    }

    static void RemoveEmpty(string dir)
    {
        foreach (var d in Directory.GetDirectories(dir)) RemoveEmpty(d);
        if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
    }
}

class MainForm : Form
{
    TextBox pathBox = new TextBox() { ReadOnly = true, Left = 10, Top = 40, Width = 460 };
    Label info = new Label() { Left = 10, Top = 75, Width = 460, Height = 60, Text = "No game selected." };
    Button selectBtn = new Button() { Text = "Select Game", Left = 10, Top = 8, Width = 110 };
    Button installBtn = new Button() { Text = "Install", Left = 10, Top = 145, Width = 110, Enabled = false };
    Button uninstallBtn = new Button() { Text = "Uninstall", Left = 130, Top = 145, Width = 110, Enabled = false };
    GameInfo? game = null;

    public MainForm()
    {
        Text = "UnityExplorer Installer";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(485, 185);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        foreach (Control c in new Control[] { selectBtn, pathBox, info, installBtn, uninstallBtn }) Controls.Add(c);
        selectBtn.Click += OnSelect;
        installBtn.Click += (s, e) => Run(() => Installer.Install(game!), "Installed BepInEx + UnityExplorer.");
        uninstallBtn.Click += (s, e) => { Run(() => Installer.Uninstall(game!.GameDir), "Uninstalled."); };
    }

    void OnSelect(object? sender, EventArgs e) { SelectGame(); }

    void SelectGame()
    {
        var dlg = new OpenFileDialog();
        dlg.Title = "Select the game's .exe";
        dlg.Filter = "Game executable (*.exe)|*.exe";
        var res = dlg.ShowDialog();
        if (res == DialogResult.OK)
        {
            pathBox.Text = dlg.FileName;
            game = Detector.Detect(dlg.FileName);
            UpdateUi();
        }
    }

    void SetButtons(bool inst, bool uninst) { installBtn.Enabled = inst; uninstallBtn.Enabled = uninst; }

    void UpdateUi()
    {
        if (game == null) return;
        if (game.IsUnity == false)
        {
            info.Text = "Not a Unity game.\n" + game.Reason;
            SetButtons(false, false);
        }
        else
        {
            string type = "Unknown";
            if (game.Backend != Backend.None) type = game.Backend.ToString();
            bool installed = Installer.IsInstalled(game.GameDir);
            string arch = game.Is64Bit ? "x64" : "x86";
            string status = installed ? "BepInEx installed" : "Not installed";
            info.Text = "Unity game detected.\nType: " + type + "   Arch: " + arch + "\nStatus: " + status;
            SetButtons(game.Backend != Backend.None, installed);
        }
    }

    void Run(Action a, string done)
    {
        try { a(); MessageBox.Show(done, Text); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        UpdateUi();
    }
}
//note: this is lowk my first time writing a proper C# program
