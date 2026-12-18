using System.Drawing.Drawing2D;
using System.Drawing.Text;
using LegacySqlClient.Models;
using LegacySqlClient.Services;

namespace LegacySqlClient;

/// <summary>
/// Theme-aware modal dialog to configure and test a Microsoft.Data.SqlClient connection
/// for modern SQL Server instances (2005+).
/// </summary>
public sealed class SqlConnectionDialog : Form
{
    private readonly SqlService _sqlService;
    private readonly bool _isDark;
    private readonly bool _isMonokai;
    private readonly Color _accentColor;
    private readonly string? _editingId;

    private readonly TextBox _txtName;
    private readonly TextBox _txtServer;
    private readonly TextBox _txtDatabase;
    private readonly CheckBox _chkIntegratedSecurity;
    private readonly TextBox _txtUser;
    private readonly TextBox _txtPassword;
    private readonly ModernInputContainer _userContainer;
    private readonly ModernInputContainer _passwordContainer;
    private readonly CheckBox _chkTrustCert;
    private readonly CheckBox _chkEncrypt;
    private readonly Panel _statusBanner;
    private readonly Label _lblTestStatus;
    private readonly MainForm.ModernIconButton _btnTest;
    private readonly MainForm.ModernIconButton _btnConnect;
    private readonly MainForm.ModernIconButton _btnCancel;

    public ConnectionProfile? ResultProfile { get; private set; }

    public SqlConnectionDialog(SqlService sqlService, ConnectionProfile? initialProfile = null, bool isDark = true, bool isEditing = false, bool isMonokai = false, Color? accentColor = null)
    {
        _sqlService = sqlService;
        _isDark = isDark;
        _isMonokai = isMonokai;
        _editingId = isEditing ? initialProfile?.Id : null;

        Color bg = isMonokai ? Color.FromArgb(39, 40, 34) : _isDark ? Color.FromArgb(20, 23, 32) : Color.FromArgb(248, 250, 252);
        Color headerBg = isMonokai ? Color.FromArgb(30, 31, 28) : _isDark ? Color.FromArgb(24, 28, 40) : Color.White;
        Color border = isMonokai ? Color.FromArgb(62, 61, 50) : _isDark ? Color.FromArgb(38, 44, 61) : Color.FromArgb(226, 232, 240);
        Color fg = isMonokai ? Color.FromArgb(241, 241, 235) : _isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42);
        Color mutedFg = isMonokai ? Color.FromArgb(156, 155, 138) : _isDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
        Color accent = accentColor ?? (_isDark ? Color.FromArgb(59, 130, 246) : Color.FromArgb(37, 99, 235));
        _accentColor = accent;
        Color accentBorder = ControlPaint.Light(accent, 0.15f);
        Color neutralBg = isMonokai ? Color.FromArgb(47, 48, 42) : _isDark ? Color.FromArgb(29, 34, 48) : Color.White;
        Color neutralBorder = isMonokai ? Color.FromArgb(74, 73, 60) : _isDark ? Color.FromArgb(53, 61, 82) : Color.FromArgb(203, 213, 225);

        Text = isEditing ? "Edit SQL Server Connection" : "SQL Server Connection";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(476, 466);
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
        DoubleBuffered = true;

        // Top Header Banner
        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = headerBg
        };
        headerPanel.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var iconBox = new RectangleF(20, 16, 36, 36);
            using (var iconPath = MainForm.CreateRoundedRectPath(iconBox, 9f))
            using (var iconBg = new SolidBrush(Color.FromArgb(_isDark ? 42 : 24, accent)))
            {
                g.FillPath(iconBg, iconPath);
            }
            MainForm.DrawVectorIcon(
                g,
                MainForm.ModernButtonIcon.Database,
                new RectangleF(29, 25, 18, 18),
                accent);

            using var titleFont = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            TextRenderer.DrawText(g, isEditing ? "Edit SQL Server Connection" : "New SQL Server Connection", titleFont, new Point(66, 15), fg);
            TextRenderer.DrawText(g, "Direct SqlClient profile for SQL Server 2005 and newer", subFont, new Point(66, 37), mutedFg);

            using var sepPen = new Pen(border, 1f);
            g.DrawLine(sepPen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
        };
        Controls.Add(headerPanel);

        // Form Fields
        int labelX = 22;
        int inputX = 148;
        int inputWidth = 304;
        int y = 86;
        int rowGap = 38;

        AddLabel("Alias (optional)", labelX, y + 6, mutedFg);
        (_, _txtName) = AddModernInput(inputX, y, inputWidth, initialProfile?.Name ?? string.Empty, "e.g. Production ERP");

        y += rowGap;
        AddLabel("Server", labelX, y + 6, mutedFg);
        (_, _txtServer) = AddModernInput(inputX, y, inputWidth, initialProfile?.Server ?? "(local)", "localhost\\SQLEXPRESS or IP");

        y += rowGap;
        AddLabel("Database", labelX, y + 6, mutedFg);
        (_, _txtDatabase) = AddModernInput(inputX, y, inputWidth, initialProfile?.Database ?? string.Empty, "Optional default database");

        y += rowGap;
        _chkIntegratedSecurity = new CheckBox
        {
            Text = "Use Windows Authentication",
            Location = new Point(inputX, y + 4),
            AutoSize = true,
            ForeColor = fg,
            Checked = initialProfile?.IntegratedSecurity ?? true
        };
        _chkIntegratedSecurity.CheckedChanged += (_, _) => UpdateAuthFieldsState();
        Controls.Add(_chkIntegratedSecurity);

        y += 32;
        AddLabel("SQL User", labelX, y + 6, mutedFg);
        (_userContainer, _txtUser) = AddModernInput(inputX, y, inputWidth, initialProfile?.UserId ?? string.Empty, "sa");

        y += rowGap;
        AddLabel("Password", labelX, y + 6, mutedFg);
        (_passwordContainer, _txtPassword) = AddModernInput(inputX, y, inputWidth, initialProfile?.Password ?? string.Empty, "••••••••");
        _txtPassword.UseSystemPasswordChar = true;

        y += rowGap;
        _chkTrustCert = new CheckBox
        {
            Text = "Trust Server Certificate",
            Location = new Point(inputX, y + 3),
            AutoSize = true,
            ForeColor = fg,
            Checked = initialProfile?.TrustServerCertificate ?? true
        };
        Controls.Add(_chkTrustCert);

        _chkEncrypt = new CheckBox
        {
            Text = "Encrypt",
            Location = new Point(inputX + 190, y + 3),
            AutoSize = true,
            ForeColor = fg,
            Checked = initialProfile?.Encrypt ?? false
        };
        Controls.Add(_chkEncrypt);

        // Status callout banner
        y += 34;
        _statusBanner = new Panel
        {
            Location = new Point(labelX, y),
            Size = new Size(430, 44),
            BackColor = isMonokai ? Color.FromArgb(47, 48, 42) : _isDark ? Color.FromArgb(26, 31, 44) : Color.FromArgb(241, 245, 249),
            Padding = new Padding(12, 6, 12, 6)
        };
        _statusBanner.Paint += (_, e) =>
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = MainForm.CreateRoundedRectPath(
                new RectangleF(0.5f, 0.5f, _statusBanner.Width - 1.5f, _statusBanner.Height - 1.5f),
                8f);
            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);
        };

        _lblTestStatus = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = mutedFg,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Examples: (local), localhost\\SQLEXPRESS, 192.168.3.31"
        };
        _statusBanner.Controls.Add(_lblTestStatus);
        Controls.Add(_statusBanner);

        // Bottom Footer Bar
        var footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 60,
            BackColor = headerBg
        };
        footerPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(border, 1f);
            e.Graphics.DrawLine(pen, 0, 0, footerPanel.Width, 0);
        };

        _btnTest = new MainForm.ModernIconButton
        {
            IconKind = MainForm.ModernButtonIcon.Plug,
            Text = "Test Connection",
            Location = new Point(22, 13),
            Size = new Size(146, 34),
            BackColor = neutralBg,
            ForeColor = fg,
            BorderColor = neutralBorder,
            CornerRadius = 8,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand
        };
        _btnTest.Click += async (_, _) => await TestConnectionAsync();

        _btnCancel = new MainForm.ModernIconButton
        {
            Text = "Cancel",
            Location = new Point(260, 13),
            Size = new Size(86, 34),
            BackColor = neutralBg,
            ForeColor = fg,
            BorderColor = neutralBorder,
            CornerRadius = 8,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand,
            DialogResult = DialogResult.Cancel
        };

        _btnConnect = new MainForm.ModernIconButton
        {
            IconKind = MainForm.ModernButtonIcon.Check,
            Text = "Connect",
            Location = new Point(354, 13),
            Size = new Size(100, 34),
            BackColor = accent,
            ForeColor = Color.White,
            BorderColor = accentBorder,
            CornerRadius = 8,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnConnect.Click += (_, _) => ConfirmAndClose();

        footerPanel.Controls.Add(_btnTest);
        footerPanel.Controls.Add(_btnCancel);
        footerPanel.Controls.Add(_btnConnect);
        Controls.Add(footerPanel);

        AcceptButton = _btnConnect;
        CancelButton = _btnCancel;

        UpdateAuthFieldsState();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        MainForm.ApplyTitleBarTheme(Handle, _isDark);
    }

    private void AddLabel(string text, int x, int y, Color color)
    {
        Controls.Add(new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = color,
            Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Regular)
        });
    }

    private (ModernInputContainer container, TextBox textBox) AddModernInput(
        int x,
        int y,
        int width,
        string initialValue,
        string placeholder)
    {
        var container = new ModernInputContainer(_isDark, _isMonokai, _accentColor)
        {
            Location = new Point(x, y),
            Size = new Size(width, 30)
        };
        var box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            BackColor = container.InputBackColor,
            ForeColor = _isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42),
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
            Text = initialValue,
            PlaceholderText = placeholder
        };
        box.Enter += (_, _) => container.SetFocused(true);
        box.Leave += (_, _) => container.SetFocused(false);

        container.Controls.Add(box);
        Controls.Add(container);
        return (container, box);
    }

    private void UpdateAuthFieldsState()
    {
        bool sqlAuth = !_chkIntegratedSecurity.Checked;
        _txtUser.Enabled = sqlAuth;
        _txtPassword.Enabled = sqlAuth;
        _userContainer.SetInputEnabled(sqlAuth);
        _passwordContainer.SetInputEnabled(sqlAuth);
    }

    private ConnectionProfile BuildProfile()
    {
        string server = _txtServer.Text.Trim();
        string database = _txtDatabase.Text.Trim();
        string alias = _txtName.Text.Trim();

        string displayName = !string.IsNullOrWhiteSpace(alias)
            ? alias
            : (string.IsNullOrWhiteSpace(database) ? server : $"{server} ({database})");

        return new ConnectionProfile
        {
            Id = string.IsNullOrWhiteSpace(_editingId) ? Guid.NewGuid().ToString("N") : _editingId,
            Name = displayName,
            Kind = ConnectionKind.SqlClient,
            Server = server,
            Database = string.IsNullOrWhiteSpace(database) ? null : database,
            IntegratedSecurity = _chkIntegratedSecurity.Checked,
            UserId = _chkIntegratedSecurity.Checked ? null : _txtUser.Text.Trim(),
            Password = _chkIntegratedSecurity.Checked ? null : _txtPassword.Text,
            TrustServerCertificate = _chkTrustCert.Checked,
            Encrypt = _chkEncrypt.Checked
        };
    }

    private async Task TestConnectionAsync()
    {
        Color errorColor = _isDark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38);
        Color warningColor = _isDark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);
        Color successColor = _isDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);

        if (string.IsNullOrWhiteSpace(_txtServer.Text))
        {
            _lblTestStatus.ForeColor = errorColor;
            _lblTestStatus.Text = "Please enter the server name or IP address.";
            _txtServer.Focus();
            return;
        }

        _btnTest.Enabled = false;
        _btnConnect.Enabled = false;
        _lblTestStatus.ForeColor = warningColor;
        _lblTestStatus.Text = "Testing connection...";

        try
        {
            ConnectionProfile profile = BuildProfile();
            var (version, db) = await _sqlService.TestConnectionAsync(profile);
            _lblTestStatus.ForeColor = successColor;
            string verText = string.IsNullOrWhiteSpace(version) ? "OK" : $"SQL {version}";
            _lblTestStatus.Text = $"Connection succeeded ({verText} · DB: {db})";
        }
        catch (Exception ex)
        {
            _lblTestStatus.ForeColor = errorColor;
            _lblTestStatus.Text = ex.Message;
        }
        finally
        {
            _btnTest.Enabled = true;
            _btnConnect.Enabled = true;
        }
    }

    private void ConfirmAndClose()
    {
        if (string.IsNullOrWhiteSpace(_txtServer.Text))
        {
            _lblTestStatus.ForeColor = _isDark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38);
            _lblTestStatus.Text = "Please enter the server name or IP address.";
            _txtServer.Focus();
            return;
        }

        ResultProfile = BuildProfile();
        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed class ModernInputContainer : Panel
    {
        private readonly bool _isDark;
        private readonly bool _isMonokai;
        private readonly Color _accentColor;
        private bool _focused;
        private bool _inputEnabled = true;

        public Color InputBackColor => _inputEnabled
            ? (_isMonokai ? Color.FromArgb(43, 44, 38) : _isDark ? Color.FromArgb(29, 34, 48) : Color.White)
            : (_isMonokai ? Color.FromArgb(34, 35, 30) : _isDark ? Color.FromArgb(22, 26, 36) : Color.FromArgb(241, 245, 249));

        public ModernInputContainer(bool isDark, bool isMonokai = false, Color? accentColor = null)
        {
            _isDark = isDark;
            _isMonokai = isMonokai;
            _accentColor = accentColor ?? (isDark ? Color.FromArgb(59, 130, 246) : Color.FromArgb(37, 99, 235));
            Padding = new Padding(9, 6, 9, 5);
            BackColor = InputBackColor;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
        }

        public void SetFocused(bool focused)
        {
            _focused = focused;
            Invalidate();
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            BackColor = InputBackColor;
            foreach (Control child in Controls)
            {
                child.BackColor = InputBackColor;
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBg = Parent?.BackColor ?? (_isDark ? Color.FromArgb(20, 23, 32) : Color.FromArgb(248, 250, 252));
            g.Clear(parentBg);

            Color border = _focused
                ? _accentColor
                : (_isMonokai ? Color.FromArgb(74, 73, 60) : _isDark ? Color.FromArgb(53, 61, 82) : Color.FromArgb(203, 213, 225));

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = MainForm.CreateRoundedRectPath(rect, 7f);
            using (var bgBrush = new SolidBrush(InputBackColor))
            {
                g.FillPath(bgBrush, path);
            }
            using (var pen = new Pen(border, _focused ? 1.4f : 1f))
            {
                g.DrawPath(pen, path);
            }
        }
    }
}
