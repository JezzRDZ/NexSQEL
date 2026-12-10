using LegacySqlClient.Models;

namespace LegacySqlClient;

public sealed class UdlConnectionDialog : Form
{
    private readonly TextBox _txtUdlPath;
    private readonly TextBox _txtAlias;
    private readonly TextBox _txtDatabase;
    private readonly string? _editingId;

    public ConnectionProfile? ResultProfile { get; private set; }

    public UdlConnectionDialog(ConnectionProfile? initialProfile, string theme, bool isEditing = false)
    {
        _editingId = isEditing ? initialProfile?.Id : null;

        bool isLight = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
        bool isMonokai = string.Equals(theme, "monokai", StringComparison.OrdinalIgnoreCase);

        Color bg = isMonokai ? Color.FromArgb(39, 40, 34) : isLight ? Color.White : Color.FromArgb(19, 22, 30);
        Color fg = isLight ? Color.FromArgb(15, 23, 42) : Color.FromArgb(236, 240, 245);
        Color inputBg = isMonokai ? Color.FromArgb(47, 48, 42) : isLight ? Color.FromArgb(248, 250, 252) : Color.FromArgb(29, 34, 48);
        Color muted = isLight ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184);

        Text = isEditing ? "Edit .UDL Connection" : "New .UDL Connection";
        Size = new Size(490, 255);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = bg;
        ForeColor = fg;
        Font = new Font("Segoe UI", 9f);

        HandleCreated += (_, _) => MainForm.ApplyTitleBarTheme(Handle, theme);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 3,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));

        Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = fg,
            Margin = new Padding(0, 8, 8, 4)
        };

        TextBox MakeInput(string value) => new()
        {
            Text = value,
            Dock = DockStyle.Fill,
            BackColor = inputBg,
            ForeColor = fg,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 6, 0, 6)
        };

        string udlPath = initialProfile?.UdlPath ?? string.Empty;
        string defaultAlias = !string.IsNullOrWhiteSpace(initialProfile?.Name)
            ? initialProfile.Name
            : Path.GetFileNameWithoutExtension(udlPath);

        _txtUdlPath = MakeInput(udlPath);
        _txtAlias = MakeInput(defaultAlias);
        _txtDatabase = MakeInput(initialProfile?.Database ?? string.Empty);

        var btnBrowse = new Button
        {
            Text = "Browse...",
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            BackColor = inputBg,
            ForeColor = fg,
            Margin = new Padding(6, 5, 0, 5)
        };
        btnBrowse.FlatAppearance.BorderColor = muted;
        btnBrowse.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog
            {
                Title = "Select Universal Data Link (.udl) File",
                Filter = "UDL Files (*.udl)|*.udl|All Files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (!string.IsNullOrWhiteSpace(_txtUdlPath.Text))
            {
                string? dir = Path.GetDirectoryName(_txtUdlPath.Text);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                {
                    dlg.InitialDirectory = dir;
                }
            }
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _txtUdlPath.Text = dlg.FileName;
                if (string.IsNullOrWhiteSpace(_txtAlias.Text))
                {
                    _txtAlias.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
                }
            }
        };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = new Padding(0, 14, 0, 0)
        };

        var btnSave = new Button
        {
            Text = isEditing ? "Save" : "Connect",
            Width = 92,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (_, _) =>
        {
            string path = _txtUdlPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, "Please select an existing .udl file.", "NexSQEL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string alias = _txtAlias.Text.Trim();
            if (string.IsNullOrWhiteSpace(alias))
            {
                alias = Path.GetFileName(path);
            }

            string db = _txtDatabase.Text.Trim();
            ResultProfile = new ConnectionProfile
            {
                Id = string.IsNullOrWhiteSpace(_editingId) ? Guid.NewGuid().ToString("N") : _editingId,
                Name = alias,
                Kind = ConnectionKind.OleDbUdl,
                UdlPath = path,
                Database = string.IsNullOrWhiteSpace(db) ? null : db,
                LastUsedUtc = DateTime.UtcNow
            };
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Width = 90,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = inputBg,
            ForeColor = fg
        };
        btnCancel.FlatAppearance.BorderColor = muted;

        buttons.Controls.Add(btnSave);
        buttons.Controls.Add(btnCancel);

        layout.Controls.Add(MakeLabel(".UDL File"), 0, 0);
        layout.Controls.Add(_txtUdlPath, 1, 0);
        layout.Controls.Add(btnBrowse, 2, 0);

        layout.Controls.Add(MakeLabel("Alias"), 0, 1);
        layout.Controls.Add(_txtAlias, 1, 1);
        layout.SetColumnSpan(_txtAlias, 2);

        layout.Controls.Add(MakeLabel("Default Database"), 0, 2);
        layout.Controls.Add(_txtDatabase, 1, 2);
        layout.SetColumnSpan(_txtDatabase, 2);

        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 3);

        Controls.Add(layout);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }
}
