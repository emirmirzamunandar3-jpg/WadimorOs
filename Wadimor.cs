using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

class Wadimor : Form {
  ComboBox os = Combo("Windows resmi", "Mod Ghost Spectre");
  ComboBox ver = Combo("Windows 10 22H2", "Windows 10 21H2 / LTSC");
  ComboBox ed = Combo("Superlight", "Compact", "Superlight No Defender", "Compact No Defender");
  CheckedListBox list = new CheckedListBox();
  Button go = new Button();
  string log = Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + @"\wadimor-log.txt";

  static ComboBox Combo(params string[] items) {
    ComboBox c = new ComboBox();
    c.DropDownStyle = ComboBoxStyle.DropDownList;
    c.Items.AddRange(items);
    c.SelectedIndex = 0;
    c.Dock = DockStyle.Top;
    return c;
  }

  Wadimor() {
    Text = "OS Wadimor";
    ClientSize = new Size(420, 480);
    StartPosition = FormStartPosition.CenterScreen;
    list.Dock = DockStyle.Fill;
    list.CheckOnClick = true;
    list.Items.AddRange(new object[] {
      "Dock ala macOS + taskbar di atas", "Hapus Microsoft Store", "Hapus aplikasi bawaan (Xbox, Berita, dll)",
      "Matikan hibernasi", "Matikan SysMain dan telemetri", "Matikan efek transparan",
      "Matikan Windows Update (BERISIKO)", "Matikan Defender (BERISIKO)", "Beri nama Wadimor" });
    foreach (int i in new int[] { 0, 2, 3, 5, 8 }) list.SetItemChecked(i, true);
    go.Text = "Pasang";
    go.Height = 40;
    go.Dock = DockStyle.Bottom;
    go.Click += delegate { Install(); };
    os.SelectedIndexChanged += delegate { Sync(); };
    ed.SelectedIndexChanged += delegate { Sync(); };
    list.ItemCheck += delegate(object s, ItemCheckEventArgs e) {
      if (e.Index == 7 && NoDefender()) e.NewValue = CheckState.Unchecked;
    };
    Controls.AddRange(new Control[] { list, ed, ver, os, go });
    Sync();
  }

  bool NoDefender() { return os.SelectedIndex == 1 && ed.SelectedIndex >= 2; }

  void Sync() {
    ed.Enabled = os.SelectedIndex == 1;
    if (NoDefender()) list.SetItemChecked(7, false);
  }

  bool Run(string exe, string args) {
    ProcessStartInfo p = new ProcessStartInfo(exe, args);
    p.UseShellExecute = false;
    p.CreateNoWindow = true;
    p.RedirectStandardOutput = true;
    using (Process x = Process.Start(p)) {
      string output = x.StandardOutput.ReadToEnd();
      x.WaitForExit();
      File.AppendAllText(log, "> " + exe + " " + args + "\r\n" + output + "kode: " + x.ExitCode + "\r\n");
      return x.ExitCode == 0;
    }
  }

  bool PS(string script) {
    string full = "$ProgressPreference='SilentlyContinue'; " + script;
    return Run("powershell.exe", "-NoProfile -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(full)));
  }

  void Reg(string key, string name, string type, string value) {
    Run("reg.exe", "add \"" + key + "\" /v \"" + name + "\" /t " + type + " /d \"" + value + "\" /f");
  }

  void Service(string name) {
    Run("sc.exe", "stop " + name);
    Run("sc.exe", "config " + name + " start= disabled");
  }

  void Remove(string patterns) {
    PS("foreach($b in " + patterns + "){ Get-AppxPackage -AllUsers $b | Remove-AppxPackage -AllUsers -EA SilentlyContinue; " +
       "Get-AppxProvisionedPackage -Online | ? DisplayName -like $b | Remove-AppxProvisionedPackage -Online -EA SilentlyContinue }");
  }

  bool Ask(string text) {
    return MessageBox.Show(text, "Wadimor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
  }

  void Install() {
    if ((list.GetItemChecked(6) || list.GetItemChecked(7)) && !Ask("Laptop jadi rentan virus. Tetap lanjut?")) return;
    if (list.GetItemChecked(7) && PS("if((Get-MpComputerStatus).IsTamperProtected){exit 0}else{exit 1}")) {
      MessageBox.Show("Matikan Tamper Protection di Windows Security dulu."); return;
    }
    go.Enabled = false;
    go.Text = "Memasang... jangan ditutup";
    Refresh();
    try {
      Reg(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore", "SystemRestorePointCreationFrequency", "REG_DWORD", "0");
      bool saved = PS("try{Enable-ComputerRestore \"$env:SystemDrive\\\"; Checkpoint-Computer 'Sebelum Wadimor' -EA Stop}catch{exit 1}");
      if (!saved && !Ask("Restore point gagal dibuat. Tetap lanjut tanpa cadangan?")) return;
      File.AppendAllText(log, os.Text + " | " + ver.Text + " | " + (ed.Enabled ? ed.Text : "-") + "\r\n");
      string cv = @"HKCU\Software\Microsoft\Windows\CurrentVersion";
      if (list.GetItemChecked(0)) {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + @"\Wadimor";
        Directory.CreateDirectory(dir);
        string target = dir + @"\Wadimor.exe";
        if (!string.Equals(target, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase))
          File.Copy(Application.ExecutablePath, target, true);
        Reg(cv + @"\Run", "WadimorDock", "REG_SZ", "\\\"" + target + "\\\" /dock");
        PS("$k='HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StuckRects3'; $b=(gp $k).Settings; $b[12]=1; sp $k Settings $b");
      }
      if (list.GetItemChecked(1)) Remove("'*WindowsStore*','*StorePurchaseApp*'");
      if (list.GetItemChecked(2)) Remove("'*Xbox*','*Zune*','*BingWeather*','*BingNews*','*SkypeApp*','*SolitaireCollection*','*WindowsMaps*','*3DViewer*','*OfficeHub*'");
      if (list.GetItemChecked(3)) Run("powercfg.exe", "/hibernate off");
      if (list.GetItemChecked(4)) { Service("SysMain"); Service("DiagTrack"); }
      if (list.GetItemChecked(5)) Reg(cv + @"\Themes\Personalize", "EnableTransparency", "REG_DWORD", "0");
      if (list.GetItemChecked(6)) {
        Reg(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoUpdate", "REG_DWORD", "1");
        Service("wuauserv"); Service("UsoSvc");
      }
      if (list.GetItemChecked(7)) {
        string d = @"HKLM\SOFTWARE\Policies\Microsoft\Windows Defender";
        Reg(d, "DisableAntiSpyware", "REG_DWORD", "1");
        Reg(d + @"\Real-Time Protection", "DisableRealtimeMonitoring", "REG_DWORD", "1");
      }
      if (list.GetItemChecked(8)) {
        string oem = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OEMInformation";
        Reg(oem, "Manufacturer", "REG_SZ", "OS Wadimor");
        Reg(oem, "Model", "REG_SZ", "Wadimor - Asus X441SA");
      }
      MessageBox.Show("Selesai. Restart laptop. Catatan ada di wadimor-log.txt di Desktop.");
    } catch (Exception ex) {
      MessageBox.Show("Gagal: " + ex.Message);
    } finally {
      go.Enabled = true;
      go.Text = "Pasang";
    }
  }

  [STAThread]
  static void Main(string[] args) {
    Application.EnableVisualStyles();
    if (args.Length > 0 && args[0] == "/dock") { Application.Run(new Dock()); return; }
    if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)) {
      ProcessStartInfo p = new ProcessStartInfo(Application.ExecutablePath);
      p.Verb = "runas";
      try { Process.Start(p); } catch (Exception) { }
      return;
    }
    Application.Run(new Wadimor());
  }
}
