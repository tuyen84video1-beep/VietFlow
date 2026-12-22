namespace VietFlow;

public sealed class MainForm : Form
{
    private readonly KeyboardHook _hook;
    private readonly NotifyIcon _tray;
    private readonly Label _status;
    private readonly Button _toggle;

    public MainForm()
    {
        Text = "VietFlow – Bộ gõ tiếng Việt thử nghiệm";
        Width = 560;
        Height = 470;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        _hook = new KeyboardHook();
        _hook.EnabledChanged += UpdateStatus;

        var title = new Label
        {
            Text = "VietFlow",
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(24, 20)
        };
        var subtitle = new Label
        {
            Text = "Bộ gõ tiếng Việt thử nghiệm · Windows 10/11",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Location = new Point(27, 62)
        };
        _status = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Location = new Point(28, 112)
        };
        _toggle = new Button
        {
            Text = "Tắt VietFlow",
            Location = new Point(28, 145),
            Size = new Size(150, 38)
        };
        _toggle.Click += (_, _) => _hook.SetEnabled(!_hook.Enabled);

        var info = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = SystemColors.Control,
            Location = new Point(28, 205),
            Size = new Size(490, 190),
            Font = new Font("Segoe UI", 10),
            Text =
@"BẢNG PHÍM V1 (THỬ NGHIỆM)

Nguyên âm:
aa = â     aw = ă     ee = ê
oo = ô     ow = ơ     uw = ư     dd = đ

Dấu thanh:
J = sắc    K = huyền    L = hỏi
; = ngã    ' = nặng

Ví dụ:
ban + J       → bán
duwowng + K   → đường
tieeng + J    → tiếng

Phím tắt Ctrl + Shift + F12: bật/tắt VietFlow.
Nhấn Space hoặc Enter để hoàn tất từ.

LƯU Ý:
Đây là prototype kỹ thuật. Hãy thử trong Notepad trước.
Không dùng để nhập dữ liệu quan trọng cho đến khi đã kiểm thử.
"
        };

        Controls.AddRange(new Control[] { title, subtitle, _status, _toggle, info });

        var menu = new ContextMenuStrip();
        menu.Items.Add("Mở VietFlow", null, (_, _) => ShowWindow());
        menu.Items.Add("Bật / Tắt", null, (_, _) => _hook.SetEnabled(!_hook.Enabled));
        menu.Items.Add("Thoát", null, (_, _) => Close());

        _tray = new NotifyIcon
        {
            Text = "VietFlow",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.DoubleClick += (_, _) => ShowWindow();

        UpdateStatus(_hook.Enabled);
        FormClosing += (_, _) =>
        {
            _tray.Visible = false;
            _tray.Dispose();
            _hook.Dispose();
        };
    }

    private void UpdateStatus(bool enabled)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => UpdateStatus(enabled));
            return;
        }
        _status.Text = enabled ? "● VietFlow đang bật" : "○ VietFlow đang tắt";
        _status.ForeColor = enabled ? Color.DarkGreen : Color.DarkRed;
        _toggle.Text = enabled ? "Tắt VietFlow" : "Bật VietFlow";
    }

    private void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
            Hide();
    }
}
