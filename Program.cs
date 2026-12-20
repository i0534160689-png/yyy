using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;
using System.Drawing;

ApplicationConfiguration.Initialize();
Application.Run(new Kiosk());

public class Settings
{
    public string Title { get; set; } = "עמדת לימוד תורנית";
    public int Minutes { get; set; } = 45;
    public string Salt { get; set; } = "";
    public string Hash { get; set; } = "";
    public List<AppEntry> Apps { get; set; } = new();
}
public class AppEntry
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
}
public class Kiosk : Form
{
    static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TorahKiosk", "settings.json");
    readonly Color dark = Color.FromArgb(14, 22, 38), panelColor = Color.FromArgb(30, 44, 68);
    Settings config = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    DateTime started = DateTime.UtcNow;
    Label time = new();
    FlowLayoutPanel appPanel = new();
    bool allowClose;

    public Kiosk()
    {
        try { if (File.Exists(ConfigPath)) config = JsonSerializer.Deserialize<Settings>(File.ReadAllText(ConfigPath)) ?? new(); }
        catch (Exception ex) { MessageBox.Show("תקלה בקריאת הגדרות: " + ex.Message); }
        Text = "Torah Kiosk"; WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(750, 500);
        BackColor = dark; ForeColor = Color.White;
        Font = new Font("Segoe UI", 12);
        RightToLeft = RightToLeft.Yes; RightToLeftLayout = true; KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F8) OpenAdmin(); };
        FormClosing += (_, e) => { if (!allowClose) { e.Cancel = true; OpenAdmin(); } };
        if (string.IsNullOrEmpty(config.Hash))
        {
            if (!AskPassword("קביעת סיסמה ראשונית (8 תווים לפחות)", true, out string initial))
            { allowClose = true; Shown += (_, _) => Close(); return; }
            SetPassword(initial); Save();
        }
        Draw();
        timer.Tick += (_, _) => UpdateTime();
        timer.Start();
        UpdateTime();
    }

    void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
        string tmp = ConfigPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, ConfigPath, true);
    }

    void SetPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        config.Salt = Convert.ToBase64String(salt);
        config.Hash = Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 200000, HashAlgorithmName.SHA256, 32));
    }

    bool Verify(string password)
    {
        try {
            byte[] salt = Convert.FromBase64String(config.Salt);
            byte[] expected = Convert.FromBase64String(config.Hash);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 200000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        } catch { return false; }
    }

    bool AskPassword(string caption, bool newPassword, out string password)
    {
        password = "";
        using var dialog = new Form {
            Text = caption, Size = new Size(450, newPassword ? 270 : 215),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, RightToLeft = RightToLeft.Yes, RightToLeftLayout = true
        };
        var layout = new FlowLayoutPanel {
            Dock = DockStyle.Fill, Padding = new Padding(22), FlowDirection = FlowDirection.TopDown, WrapContents = false
        };
        var field = new TextBox { Width = 340, UseSystemPasswordChar = true, Font = new Font("Segoe UI", 13) };
        var check = new TextBox { Width = 340, UseSystemPasswordChar = true, Font = new Font("Segoe UI", 13) };
        var ok = new Button { Text = "אישור", Width = 340, Height = 40 };
        layout.Controls.Add(new Label { Text = caption, Width = 340, Height = 30 });
        layout.Controls.Add(field);
        if (newPassword) {
            layout.Controls.Add(new Label { Text = "הקלידו שוב לאימות", Width = 340, Height = 28 });
            layout.Controls.Add(check);
        }
        layout.Controls.Add(ok);
        ok.Click += (_, _) => {
            if (newPassword && (field.Text.Length < 8 || field.Text != check.Text))
                MessageBox.Show("הסיסמה חייבת לכלול 8 תווים לפחות ולהתאים לאימות.");
            else { dialog.DialogResult = DialogResult.OK; dialog.Close(); }
        };
        dialog.Controls.Add(layout); dialog.AcceptButton = ok;
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        password = field.Text; return true;
    }

    Button MakeButton(string caption, int width = 200, int height = 58)
    {
        var b = new Button {
            Text = caption, Width = width, Height = height, FlatStyle = FlatStyle.Flat,
            BackColor = panelColor, ForeColor = Color.White,
            Font = new Font("Segoe UI", 12, FontStyle.Bold), Margin = new Padding(10)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }
    void Draw()
    {
        Controls.Clear();
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(36), RowCount = 3 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 125));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        var head = new Label {
            Text = "✦  TORAH KIOSK\n" + config.Title,
            Dock = DockStyle.Fill, ForeColor = Color.FromArgb(60, 220, 177),
            Font = new Font("Segoe UI", 25, FontStyle.Bold)
        };
        root.Controls.Add(head, 0, 0);
        appPanel = new FlowLayoutPanel {
            Dock = DockStyle.Fill, AutoScroll = true, BackColor = panelColor,
            Padding = new Padding(22), RightToLeft = RightToLeft.Yes
        };
        root.Controls.Add(appPanel, 0, 1);
        var footer = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        time = new Label { Width = 300, Height = 56, ForeColor = Color.FromArgb(60, 220, 177), Font = new Font("Segoe UI", 14, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
        footer.Controls.Add(time);
        var admin = MakeButton("⚙ ניהול עמדה");
        admin.Click += (_, _) => OpenAdmin(); footer.Controls.Add(admin);
        footer.Controls.Add(new Label { Text = "F8 לפתיחת ניהול", AutoSize = true, ForeColor = Color.LightGray, Padding = new Padding(15) });
        root.Controls.Add(footer, 0, 2);
        Controls.Add(root);
        if (config.Apps.Count == 0) {
            appPanel.Controls.Add(new Label {
                Text = "אין תוכנות ברשימה. היכנסו לניהול כדי להוסיף תוכנות מורשות.",
                AutoSize = true, ForeColor = Color.White, Padding = new Padding(15)
            });
        }
        foreach (var app in config.Apps) {
            var b = MakeButton("◈\n\n" + app.Name, 230, 175);
            b.Click += (_, _) => Launch(app);
            appPanel.Controls.Add(b);
        }
    }
    void UpdateTime()
    {
        var remaining = TimeSpan.FromMinutes(config.Minutes) - (DateTime.UtcNow - started);
        time.Text = remaining <= TimeSpan.Zero ? "זמן השימוש הסתיים" : "זמן נותר: " + remaining.ToString(@"hh\:mm\:ss");
    }
    void Launch(AppEntry app)
    {
        if (DateTime.UtcNow - started >= TimeSpan.FromMinutes(config.Minutes)) {
            MessageBox.Show("זמן השימוש הסתיים. פנו למנהל."); return;
        }
        try {
            if (!File.Exists(app.Path) || !app.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                throw new FileNotFoundException("לא נמצא קובץ EXE מתאים", app.Path);
            Process.Start(new ProcessStartInfo(app.Path) {
                WorkingDirectory = Path.GetDirectoryName(app.Path)!, UseShellExecute = false
            });
        } catch (Exception ex) { MessageBox.Show("לא ניתן להפעיל: " + ex.Message); }
    }
    void OpenAdmin()
    {
        if (!AskPassword("סיסמת מנהל", false, out string input)) return;
        if (!Verify(input)) { MessageBox.Show("סיסמה שגויה"); return; }
        using var dialog = new Form {
            Text = "הגדרות ניהול", Size = new Size(700, 740),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = dark, ForeColor = Color.White,
            Font = new Font("Segoe UI", 11),
            RightToLeft = RightToLeft.Yes, RightToLeftLayout = true
        };
        var layout = new FlowLayoutPanel {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, Padding = new Padding(24)
        };
        layout.Controls.Add(new Label { Text = "הגדרות הקיוסק", Width = 540, Height = 45, Font = new Font("Segoe UI", 20, FontStyle.Bold) });
        var osInfo = MakeButton("בדיקת תאימות ואבטחת עמדה", 300);
        osInfo.Click += (_, _) => MessageBox.Show(StationDiagnostics.Report(), "בדיקת עמדה");
        layout.Controls.Add(osInfo);
        layout.Controls.Add(new Label { Text = "כותרת העמדה", AutoSize = true });
        var title = new TextBox { Text = config.Title, Width = 500 };
        layout.Controls.Add(title);
        layout.Controls.Add(new Label { Text = "זמן שימוש בדקות", AutoSize = true });
        var minutes = new NumericUpDown { Minimum = 1, Maximum = 1440, Value = Math.Clamp(config.Minutes, 1, 1440), Width = 140 };
        layout.Controls.Add(minutes);
        layout.Controls.Add(new Label { Text = "תוכנות מורשות", AutoSize = true });
        var list = new ListBox { Width = 525, Height = 175 };
        void Populate() { list.Items.Clear(); foreach (var a in config.Apps) list.Items.Add(a.Name + " — " + a.Path); }
        Populate(); layout.Controls.Add(list);
        var add = MakeButton("+ הוספת תוכנה", 260);
        add.Click += (_, _) => {
            using var browse = new OpenFileDialog { Filter = "קובץ EXE|*.exe" };
            if (browse.ShowDialog(dialog) != DialogResult.OK) return;
            if (config.Apps.Any(a => string.Equals(a.Path, browse.FileName, StringComparison.OrdinalIgnoreCase))) return;
            config.Apps.Add(new AppEntry { Name = Path.GetFileNameWithoutExtension(browse.FileName), Path = browse.FileName });
            Populate();
        };
        layout.Controls.Add(add);
        var remove = MakeButton("הסרת תוכנה נבחרת", 260);
        remove.Click += (_, _) => { int i = list.SelectedIndex; if (i >= 0) { config.Apps.RemoveAt(i); Populate(); } };
        layout.Controls.Add(remove);
        var changePassword = MakeButton("שינוי סיסמת מנהל", 260);
        changePassword.Click += (_, _) => {
            if (AskPassword("סיסמת מנהל חדשה", true, out string next)) { SetPassword(next); Save(); }
        };
        layout.Controls.Add(changePassword);
        var save = MakeButton("✓ שמירה וחזרה", 260);
        save.Click += (_, _) => {
            config.Title = title.Text.Trim();
            config.Minutes = (int)minutes.Value;
            Save(); started = DateTime.UtcNow; Draw(); UpdateTime(); dialog.Close();
        };
        layout.Controls.Add(save);
        var exit = MakeButton("יציאה מהקיוסק", 260);
        exit.Click += (_, _) => {
            if (MessageBox.Show("לסגור את הקיוסק?", "יציאה", MessageBoxButtons.YesNo) == DialogResult.Yes) {
                allowClose = true; dialog.Close(); Close();
            }
        };
        layout.Controls.Add(exit);
        dialog.Controls.Add(layout);
        dialog.ShowDialog(this);
    }
}
