using LegacySqlClient.Models;
using LegacySqlClient.Services;

namespace LegacySqlClient;

public sealed class AiSettingsDialog : Form
{
    private readonly ComboBox _cmbProvider;
    private readonly TextBox _txtGeminiKey;
    private readonly TextBox _txtGeminiModel;
    private readonly TextBox _txtClaudeKey;
    private readonly TextBox _txtClaudeModel;

    public string SelectedProvider => _cmbProvider.SelectedIndex == 1 ? "claude" : "gemini";
    public string GeminiApiKey => _txtGeminiKey.Text.Trim();
    public string GeminiModel => string.IsNullOrWhiteSpace(_txtGeminiModel.Text) ? "gemini-2.5-flash" : _txtGeminiModel.Text.Trim();
    public string ClaudeApiKey => _txtClaudeKey.Text.Trim();
    public string ClaudeModel => string.IsNullOrWhiteSpace(_txtClaudeModel.Text) ? "claude-sonnet-4-20250514" : _txtClaudeModel.Text.Trim();

    public AiSettingsDialog(AppConfig config, string theme)
    {
        bool isLight = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
        bool isMonokai = string.Equals(theme, "monokai", StringComparison.OrdinalIgnoreCase);

        Color bg = isMonokai ? Color.FromArgb(39, 40, 34) : isLight ? Color.White : Color.FromArgb(19, 22, 30);
        Color fg = isLight ? Color.FromArgb(15, 23, 42) : Color.FromArgb(236, 240, 245);
        Color inputBg = isMonokai ? Color.FromArgb(47, 48, 42) : isLight ? Color.FromArgb(248, 250, 252) : Color.FromArgb(29, 34, 48);
        Color muted = isLight ? Color.FromArgb(100, 116, 139) : Color.FromArgb(148, 163, 184);

        Text = "AI Settings (Gemini & Claude)";
        Size = new Size(480, 370);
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
            RowCount = 7
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            ForeColor = fg,
            Margin = new Padding(0, 8, 8, 4)
        };

        TextBox MakeInput(string value, bool isPassword = false) => new()
        {
            Text = value,
            Dock = DockStyle.Fill,
            BackColor = inputBg,
            ForeColor = fg,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = isPassword,
            Margin = new Padding(0, 6, 0, 6)
        };

        _cmbProvider = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            BackColor = inputBg,
            ForeColor = fg,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 6, 0, 6)
        };
        _cmbProvider.Items.AddRange(new object[] { "Google Gemini", "Anthropic Claude" });
        _cmbProvider.SelectedIndex = string.Equals(config.AiProvider, "claude", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        _txtGeminiKey = MakeInput(SecretProtector.Unprotect(config.GeminiApiKeyEncrypted), isPassword: true);
        _txtGeminiModel = MakeInput(string.IsNullOrWhiteSpace(config.GeminiModel) ? "gemini-2.5-flash" : config.GeminiModel);
        _txtClaudeKey = MakeInput(SecretProtector.Unprotect(config.ClaudeApiKeyEncrypted), isPassword: true);
        _txtClaudeModel = MakeInput(string.IsNullOrWhiteSpace(config.ClaudeModel) ? "claude-sonnet-4-20250514" : config.ClaudeModel);

        var note = new Label
        {
            Text = "Tokens are encrypted locally with Windows DPAPI (CurrentUser).",
            AutoSize = true,
            ForeColor = muted,
            Font = new Font("Segoe UI", 8.25f),
            Margin = new Padding(0, 8, 0, 10)
        };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 0)
        };

        var btnSave = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.OK,
            Width = 90,
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(59, 130, 246),
            ForeColor = Color.White
        };
        btnSave.FlatAppearance.BorderSize = 0;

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

        layout.Controls.Add(MakeLabel("Active Provider"), 0, 0);
        layout.Controls.Add(_cmbProvider, 1, 0);
        layout.Controls.Add(MakeLabel("Gemini API Token"), 0, 1);
        layout.Controls.Add(_txtGeminiKey, 1, 1);
        layout.Controls.Add(MakeLabel("Gemini Model"), 0, 2);
        layout.Controls.Add(_txtGeminiModel, 1, 2);
        layout.Controls.Add(MakeLabel("Claude API Token"), 0, 3);
        layout.Controls.Add(_txtClaudeKey, 1, 3);
        layout.Controls.Add(MakeLabel("Claude Model"), 0, 4);
        layout.Controls.Add(_txtClaudeModel, 1, 4);
        layout.Controls.Add(note, 0, 5);
        layout.SetColumnSpan(note, 2);
        layout.Controls.Add(buttons, 0, 6);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }
}
