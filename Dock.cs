using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;

public class Dock : Form {
  const int Cell = 64;
  List<string> paths = new List<string>();
  List<string> names = new List<string>();
  List<Bitmap> icons = new List<Bitmap>();
  int hover = -1;
  ToolTip tip = new ToolTip();
  Timer timer = new Timer();

  public Dock() {
    string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
    string x86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)";
    Add("File", win + @"\explorer.exe");
    Add("Edge", x86 + @"\Microsoft\Edge\Application\msedge.exe");
    Add("Notepad", win + @"\System32\notepad.exe");
    Add("Paint", win + @"\System32\mspaint.exe");
    Add("Kalkulator", win + @"\System32\calc.exe");
    Add("Pengaturan", win + @"\System32\control.exe");
    FormBorderStyle = FormBorderStyle.None;
    ShowInTaskbar = false;
    TopMost = true;
    DoubleBuffered = true;
    BackColor = Color.FromArgb(235, 235, 240);
    Opacity = 0.92;
    StartPosition = FormStartPosition.Manual;
    Size = new Size(paths.Count * Cell + 16, 72);
    Rectangle s = Screen.PrimaryScreen.Bounds;
    Location = new Point(s.Left + (s.Width - Width) / 2, s.Bottom - Height - 6);
    GraphicsPath g = new GraphicsPath();
    int r = 28;
    g.AddArc(0, 0, r, r, 180, 90);
    g.AddArc(Width - r, 0, r, r, 270, 90);
    g.AddArc(Width - r, Height - r, r, r, 0, 90);
    g.AddArc(0, Height - r, r, r, 90, 90);
    g.CloseFigure();
    Region = new Region(g);
    ContextMenu = new ContextMenu(new MenuItem[] { new MenuItem("Tutup Dock", delegate { Close(); }) });
    timer.Interval = 150;
    timer.Tick += delegate {
      Point p = Cursor.Position;
      bool edge = p.Y >= s.Bottom - 2 && p.X >= Left && p.X <= Right;
      if (edge) Show();
      else if (Visible && !Bounds.Contains(p) && p.Y < Top - 10) Hide();
    };
    timer.Start();
  }

  void Add(string name, string path) {
    if (!File.Exists(path)) return;
    names.Add(name);
    paths.Add(path);
    icons.Add(Icon.ExtractAssociatedIcon(path).ToBitmap());
  }

  int Index(int x) {
    int i = (x - 8) / Cell;
    return (x >= 8 && i < paths.Count) ? i : -1;
  }

  protected override void OnPaint(PaintEventArgs e) {
    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
    for (int i = 0; i < icons.Count; i++) {
      int size = i == hover ? 56 : 42;
      e.Graphics.DrawImage(icons[i], 8 + i * Cell + (Cell - size) / 2, (Height - size) / 2, size, size);
    }
  }

  protected override void OnMouseMove(MouseEventArgs e) {
    int i = Index(e.X);
    if (i == hover) return;
    hover = i;
    tip.SetToolTip(this, i < 0 ? "" : names[i]);
    Invalidate();
  }

  protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }

  protected override void OnMouseClick(MouseEventArgs e) {
    int i = Index(e.X);
    if (e.Button != MouseButtons.Left || i < 0) return;
    try { Process.Start(paths[i]); } catch (Exception ex) { MessageBox.Show(ex.Message); }
  }

}
