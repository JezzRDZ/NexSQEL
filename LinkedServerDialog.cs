namespace LegacySqlClient;

public sealed class LinkedServerDialog : Form
{
    private readonly TextBox _txtName;
    private readonly ComboBox _cmbProvider;
    private readonly TextBox _txtDataSource;
    private readonly TextBox _txtCatalog;
    private readonly TextBox _txtUser;
    private readonly TextBox _txtPassword;

    public string LinkedServerName => _txtName.Text.Trim();
    public string Provider => string.IsNullOrWhiteSpace(_cmbProvider.Text) ? "SQLOLEDB" : _cmbProvider.Text.Trim();
    public string DataSource => _txtDataSource.Text.Trim();
    public string? Catalog => string.IsNullOrWhiteSpace(_txtCatalog.Text) ? null : _txtCatalog.Text.Trim();
    public string? RemoteUser => string.IsNullOrWhiteSpace(_txtUser.Text) ? null : _txtUser.Text.Trim();
    public string? RemotePassword => string.IsNullOrWhiteSpace(_txtUser.Text) ? null : _txtPassword.Text;

    public LinkedServerDialog(string theme)
    {
        bool isLight = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
        bool isMonokai = string.Equals(theme, "monokai", StringComparison.OrdinalIgnoreCase);

        Color bg = isMonokai ? Color.FromArgb(39, 40, 34) : isLight ? Color.White : Color.FromArgb(19, 22, 30);
        Color fg = isLight ? Color.FromArgb(15, 23, 42) : Color.FromArgb(236, 240, 245);
        Color inputBg = isMonokai ? Color.FromArgb(47, 48, 42) : isLight ? Color.FromArgb(248, 250, 252) : Color.FromArgb(29, 34, 48);
        Color muted = isLight ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184);

        Text = "Add Linked Server";
        Size = new Size(470, 365);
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
            ColumnCount = 2,
            RowCount = 8
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = fg,
            Margin = new Padding(0, 7, 8, 4)
        };

        TextBox MakeInput(string value = "", bool isPassword = false) => new()
        {
            Text = value,
            Dock = DockStyle.Fill,
            BackColor = inputBg,
            ForeColor = fg,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = isPassword,
            Margin = new Padding(0, 5, 0, 5)
        };

        _txtName = MakeInput();
        _cmbProvider = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            Dock = DockStyle.Fill,
            BackColor = inputBg,
            ForeColor = fg,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 5, 0, 5)
        };
        _cmbProvider.Items.AddRange(new object[] { "SQLOLEDB", "MSOLEDBSQL", "SQLNCLI11", "MSDASQL" });
        _cmbProvider.SelectedIndex = 0;

        _txtDataSource = MakeInput();
        _txtCatalog = MakeInput();
        _txtUser = MakeInput();
        _txtPassword = MakeInput(isPassword: true);

        var note = new Label
        {
            Text = "Leave User blank to use the current login's security context. Use SQLOLEDB or MSDASQL (ODBC) for SQL 7/2000.",
            AutoSize = true,
            MaximumSize = new Size(420, 0),
            ForeColor = muted,
            Font = new Font("Segoe UI", 8f),
            Margin = new Padding(0, 6, 0, 8)
        };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = new Padding(0, 6, 0, 0)
        };

        var btnSave = new Button
        {
            Text = "Create",
            Width = 90,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text) || string.IsNullOrWhiteSpace(_txtDataSource.Text))
            {
                MessageBox.Show(this, "Please enter Linked Server Name and Data Source.", "NexSQEL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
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

        layout.Controls.Add(MakeLabel("Linked Server Name"), 0, 0);
        layout.Controls.Add(_txtName, 1, 0);
        layout.Controls.Add(MakeLabel("Provider"), 0, 1);
        layout.Controls.Add(_cmbProvider, 1, 1);
        layout.Controls.Add(MakeLabel("Data Source / IP"), 0, 2);
        layout.Controls.Add(_txtDataSource, 1, 2);
        layout.Controls.Add(MakeLabel("Default Catalog"), 0, 3);
        layout.Controls.Add(_txtCatalog, 1, 3);
        layout.Controls.Add(MakeLabel("Remote User"), 0, 4);
        layout.Controls.Add(_txtUser, 1, 4);
        layout.Controls.Add(MakeLabel("Remote Password"), 0, 5);
        layout.Controls.Add(_txtPassword, 1, 5);
        layout.Controls.Add(note, 0, 6);
        layout.SetColumnSpan(note, 2);
        layout.Controls.Add(buttons, 0, 7);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }
}
