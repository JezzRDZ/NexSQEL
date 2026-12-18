using System.Data.OleDb;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using LegacySqlClient.Models;
using LegacySqlClient.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace LegacySqlClient;

public sealed class MainForm : Form
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly SqlService _sqlService = new();
    private readonly AiService _aiService = new();
    private string? _activeServerVersion;
    private string? _activeServerVersionProfileId;
    private readonly QueryStore _queryStore = new();
    private AppConfig _config;
    private ConnectionProfile? _activeProfile;
    private CancellationTokenSource? _activeCts;
    private bool _webViewReady;
    private bool _suppressConnectionChange;
    private bool _isExecuting;
    private string? _selectedDatabase;
    private string? _lastExecutedSql;

    private readonly Panel _toolbar;
    private readonly Panel _toolbarBottomBorder;
    private readonly Panel _toolbarDivider1;
    private readonly Panel _toolbarDivider2;
    private readonly ModernConnectionComboBox _cmbConnections;
    private readonly ModernIconButton _btnAddConnection;
    private readonly ContextMenuStrip _addConnectionMenu;
    private readonly ModernIconButton _btnEditConnection;
    private readonly ModernIconButton _btnRemoveConnection;
    private readonly ModernIconButton _btnPlayStop;
    private readonly ModernIconButton _btnThemeToggle;
    private readonly ContextMenuStrip _settingsMenu;
    private readonly ToolStripMenuItem _themeLightItem;
    private readonly ToolStripMenuItem _themeDarkItem;
    private readonly ToolStripMenuItem _themeMonokaiItem;
    private readonly Dictionary<string, ToolStripMenuItem> _accentMenuItems = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, ToolStripMenuItem> _fontSizeMenuItems = new();
    private readonly ModernStatusPill _connectionPill;
    private readonly Label _lblStatus;
    private readonly ToolTip _toolTip;
    private readonly WebView2 _webView;
    private readonly System.Windows.Forms.Timer _pulseTimer;
    private float _pulsePhase;
    private readonly UpdateService _updateService = new();
    private bool _isCheckingUpdates;

    public MainForm()
    {
        _config = AppConfig.Load();
        _activeProfile = _config.GetActiveConnection();

        Text = "NexSQEL — SQL Server (OLE-DB / SqlClient)";
        Width = 1360;
        Height = 860;
        MinimumSize = new Size(960, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(15, 17, 23);
        ForeColor = Color.FromArgb(230, 234, 242);
        DoubleBuffered = true;
        LoadAppIcon();

        _toolTip = new ToolTip
        {
            InitialDelay = 350,
            ReshowDelay = 120,
            AutoPopDelay = 5000
        };

        _pulseTimer = new System.Windows.Forms.Timer { Interval = 45 };
        _pulseTimer.Tick += (_, _) =>
        {
            _pulsePhase = (_pulsePhase + 0.14f) % (float)(Math.PI * 2);
            if (_connectionPill is not null)
            {
                _connectionPill.PulseAlpha = _isExecuting ? (0.45f + 0.55f * (float)((Math.Sin(_pulsePhase) + 1) * 0.5)) : 1f;
                _connectionPill.Invalidate();
            }
        };

        _toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Color.FromArgb(19, 22, 30),
            Padding = new Padding(12, 0, 12, 0)
        };

        _toolbarBottomBorder = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1,
            BackColor = Color.FromArgb(38, 44, 61)
        };
        _toolbar.Controls.Add(_toolbarBottomBorder);

        var leftControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0)
        };

        var rightControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0)
        };

        var statusPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(8, 0, 8, 0)
        };

        _cmbConnections = new ModernConnectionComboBox
        {
            Width = 250,
            Height = 32,
            Margin = new Padding(0, 0, 6, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular)
        };
        _cmbConnections.SelectedIndexChanged += async (_, _) => await OnConnectionComboChangedAsync();

        _addConnectionMenu = new ContextMenuStrip
        {
            ShowImageMargin = true,
            ImageScalingSize = new Size(16, 16),
            Padding = new Padding(4),
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular)
        };

        var itemOpenUdl = new ToolStripMenuItem("Open .udl file...")
        {
            Tag = ModernButtonIcon.Folder,
            Padding = new Padding(4, 6, 12, 6)
        };
        itemOpenUdl.Click += async (_, _) => await OpenUdlDialogAsync();

        var itemNewSql = new ToolStripMenuItem("New SQL Server connection...")
        {
            Tag = ModernButtonIcon.Database,
            Padding = new Padding(4, 6, 12, 6)
        };
        itemNewSql.Click += async (_, _) => await OpenSqlConnectionDialogAsync();

        _addConnectionMenu.Items.Add(itemOpenUdl);
        _addConnectionMenu.Items.Add(itemNewSql);

        _btnAddConnection = CreateToolbarIconButton(
            ModernButtonIcon.Plus,
            string.Empty,
            32,
            32,
            Color.FromArgb(59, 130, 246),
            Color.White);
        _btnAddConnection.Margin = new Padding(0, 0, 5, 0);
        _btnAddConnection.Click += (_, _) => _addConnectionMenu.Show(_btnAddConnection, new Point(0, _btnAddConnection.Height + 4));
        _toolTip.SetToolTip(_btnAddConnection, "Add connection (.udl or SQL Server)");

        _btnEditConnection = CreateToolbarIconButton(
            ModernButtonIcon.Edit,
            string.Empty,
            32,
            32,
            Color.FromArgb(29, 34, 48),
            Color.FromArgb(180, 190, 210));
        _btnEditConnection.Margin = new Padding(0, 0, 5, 0);
        _btnEditConnection.Click += async (_, _) => await EditSelectedConnectionAsync();
        _toolTip.SetToolTip(_btnEditConnection, "Edit selected connection (Alias / Default DB)");

        _btnRemoveConnection = CreateToolbarIconButton(
            ModernButtonIcon.Trash,
            string.Empty,
            32,
            32,
            Color.FromArgb(29, 34, 48),
            Color.FromArgb(180, 190, 210));
        _btnRemoveConnection.Margin = new Padding(0, 0, 8, 0);
        _btnRemoveConnection.Click += async (_, _) => await RemoveSelectedConnectionAsync();
        _toolTip.SetToolTip(_btnRemoveConnection, "Remove selected connection from history");

        _toolbarDivider1 = CreateToolbarDivider();

        _btnPlayStop = CreateToolbarIconButton(
            ModernButtonIcon.Play,
            "Run",
            82,
            32,
            Color.FromArgb(16, 185, 129),
            Color.White);
        _btnPlayStop.Margin = new Padding(0, 0, 8, 0);
        _btnPlayStop.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        _btnPlayStop.Enabled = false;
        _btnPlayStop.Click += (_, _) =>
        {
            if (_isExecuting)
            {
                CancelActiveOperation();
            }
            else
            {
                PostMessage("triggerExecute", null);
            }
        };
        _toolTip.SetToolTip(_btnPlayStop, "Execute query (F5 / Ctrl+Enter)");

        _toolbarDivider2 = CreateToolbarDivider();

        _connectionPill = new ModernStatusPill
        {
            Height = 30,
            Margin = new Padding(0, 1, 6, 0),
            Text = "No connection",
            Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Regular)
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            ForeColor = Color.FromArgb(154, 164, 184),
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
            Text = "Ready",
            Padding = new Padding(4, 0, 4, 1)
        };
        statusPanel.Controls.Add(_lblStatus);

        _settingsMenu = new ContextMenuStrip
        {
            ShowImageMargin = true,
            Font = new Font("Segoe UI", 9f)
        };
        var themeSubMenu = new ToolStripMenuItem("Theme");
        _themeLightItem = new ToolStripMenuItem("Light", null, (_, _) => SetTheme("light"));
        _themeDarkItem = new ToolStripMenuItem("Dark", null, (_, _) => SetTheme("dark"));
        _themeMonokaiItem = new ToolStripMenuItem("Monokai", null, (_, _) => SetTheme("monokai"));
        themeSubMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            _themeLightItem,
            _themeDarkItem,
            _themeMonokaiItem
        });

        var accentSubMenu = new ToolStripMenuItem("Accent Color");
        foreach (var (key, label) in new[]
        {
            ("default", "Default"),
            ("blue", "Blue"),
            ("red", "Red"),
            ("emerald", "Emerald"),
            ("violet", "Violet"),
            ("amber", "Amber"),
            ("rose", "Rose"),
            ("cyan", "Cyan")
        })
        {
            string accentKey = key;
            var item = new ToolStripMenuItem(label, null, (_, _) => SetAccentColor(accentKey));
            _accentMenuItems[accentKey] = item;
            accentSubMenu.DropDownItems.Add(item);
        }

        var fontSizeSubMenu = new ToolStripMenuItem("Editor Font Size");
        foreach (int size in new[] { 11, 12, 13, 14, 15, 16, 18, 20, 22, 24 })
        {
            int targetSize = size;
            var item = new ToolStripMenuItem($"{size} px", null, (_, _) => SetEditorFontSize(targetSize));
            _fontSizeMenuItems[targetSize] = item;
            fontSizeSubMenu.DropDownItems.Add(item);
        }

        _settingsMenu.Items.Add(themeSubMenu);
        _settingsMenu.Items.Add(accentSubMenu);
        _settingsMenu.Items.Add(fontSizeSubMenu);
        _settingsMenu.Items.Add(new ToolStripSeparator());
        _settingsMenu.Items.Add(new ToolStripMenuItem("AI Settings...", null, (_, _) => OpenAiSettingsDialog()));
        _settingsMenu.Items.Add(new ToolStripMenuItem($"Check for Updates... (v{UpdateService.GetCurrentVersionString()})", null, async (_, _) => await CheckForUpdatesAsync(silent: false)));

        _btnThemeToggle = CreateToolbarIconButton(
            ModernButtonIcon.Cog,
            string.Empty,
            32,
            32,
            Color.FromArgb(29, 34, 48),
            Color.FromArgb(215, 222, 236));
        _btnThemeToggle.Margin = new Padding(4, 0, 0, 0);
        _btnThemeToggle.Click += (_, _) => _settingsMenu.Show(_btnThemeToggle, new Point(_btnThemeToggle.Width - _settingsMenu.Width, _btnThemeToggle.Height + 2));

        leftControls.Controls.Add(_cmbConnections);
        leftControls.Controls.Add(_btnAddConnection);
        leftControls.Controls.Add(_btnEditConnection);
        leftControls.Controls.Add(_btnRemoveConnection);
        leftControls.Controls.Add(_toolbarDivider1);
        leftControls.Controls.Add(_btnPlayStop);
        leftControls.Controls.Add(_toolbarDivider2);
        leftControls.Controls.Add(_connectionPill);

        rightControls.Controls.Add(_btnThemeToggle);

        _toolbar.Controls.Add(statusPanel);
        _toolbar.Controls.Add(rightControls);
        _toolbar.Controls.Add(leftControls);

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(15, 17, 23)
        };

        Controls.Add(_webView);
        Controls.Add(_toolbar);

        RefreshConnectionsCombo();
        UpdateConnectionToolbarDisplay();
        ApplyTheme(notifyWebView: false);
        RestoreWindowState();

        Load += async (_, _) => await InitializeWebViewAsync();
        FormClosing += (_, _) =>
        {
            _pulseTimer.Stop();
            _pulseTimer.Dispose();
            SaveWindowState();
            CancelActiveOperation();
            _activeCts?.Dispose();
        };
    }

    private static Panel CreateToolbarDivider()
    {
        return new Panel
        {
            Width = 1,
            Height = 20,
            Margin = new Padding(2, 6, 10, 0),
            BackColor = Color.FromArgb(46, 54, 74)
        };
    }

    private static ModernIconButton CreateToolbarIconButton(
        ModernButtonIcon icon,
        string text,
        int width,
        int height,
        Color backColor,
        Color foreColor)
    {
        return new ModernIconButton
        {
            IconKind = icon,
            Text = text,
            AutoSize = false,
            Width = width,
            Height = height,
            Padding = new Padding(0),
            Margin = new Padding(0, 0, 6, 0),
            BackColor = backColor,
            ForeColor = foreColor,
            BorderColor = Color.FromArgb(53, 61, 82),
            CornerRadius = 8,
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Regular),
            Cursor = Cursors.Hand
        };
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            string userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LegacySqlClient",
                "WebView2");
            Directory.CreateDirectory(userDataFolder);

            var environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await _webView.EnsureCoreWebView2Async(environment);

            _webView.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false;
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;

            string wwwrootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "app.local",
                wwwrootPath,
                CoreWebView2HostResourceAccessKind.Allow);

            _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            _webView.CoreWebView2.Navigate("https://app.local/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Error initializing WebView2: {ex.Message}",
                "NexSQEL",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var message = JsonSerializer.Deserialize<WebMessage>(e.WebMessageAsJson, JsonOptions);
            if (message is null || string.IsNullOrWhiteSpace(message.Type))
            {
                return;
            }

            switch (message.Type)
            {
                case "ready":
                    _webViewReady = true;
                    UpdateConnectionToolbarDisplay();
                    PostMessage("themeChanged", new { theme = NormalizedTheme, accent = NormalizedAccent });
                    PostMessage("editorFontSizeChanged", new { fontSize = NormalizedEditorFontSize });
                    NotifyAiConfig();
                    PostMessage("queriesLoaded", _queryStore.ListQueries());
                    if (IsActiveProfileValid())
                    {
                        NotifyActiveConnectionChanged();
                        await LoadDatabasesAndSchemaAsync();
                    }
                    else
                    {
                        PostMessage("udlChanged", new { path = (string?)null, fileName = (string?)null });
                    }
                    _ = CheckForUpdatesDelayedAsync();
                    break;

                case "saveQuery":
                    if (message.Payload.HasValue)
                    {
                        string queryName = message.Payload.Value.TryGetProperty("name", out var nameProp)
                            ? (nameProp.GetString() ?? string.Empty)
                            : string.Empty;
                        string querySql = message.Payload.Value.TryGetProperty("sql", out var qSqlProp)
                            ? (qSqlProp.GetString() ?? string.Empty)
                            : string.Empty;
                        string? connId = message.Payload.Value.TryGetProperty("connectionId", out var cidProp)
                            ? cidProp.GetString()
                            : _activeProfile?.Id;
                        string? connLabel = message.Payload.Value.TryGetProperty("connectionLabel", out var clblProp)
                            ? clblProp.GetString()
                            : _activeProfile?.DisplayLabel;
                        string? connKind = message.Payload.Value.TryGetProperty("connectionKind", out var ckindProp)
                            ? ckindProp.GetString()
                            : _activeProfile?.Kind.ToString();

                        if (string.IsNullOrWhiteSpace(connLabel) && _activeProfile is not null)
                        {
                            connId = _activeProfile.Id;
                            connLabel = _activeProfile.DisplayLabel;
                            connKind = _activeProfile.Kind.ToString();
                        }

                        SavedQueryInfo saved = _queryStore.SaveQuery(
                            queryName,
                            querySql,
                            connId,
                            connLabel,
                            connKind);
                        PostMessage("queriesLoaded", _queryStore.ListQueries());
                        PostMessage("querySaved", new { name = saved.Name });
                        SetStatus($"Query saved: {saved.Name}", SuccessStatusColor);
                    }
                    break;

                case "deleteQuery":
                    if (message.Payload.HasValue &&
                        message.Payload.Value.TryGetProperty("name", out var delNameProp))
                    {
                        string queryName = delNameProp.GetString() ?? string.Empty;
                        if (!string.IsNullOrWhiteSpace(queryName) &&
                            MessageBox.Show(
                                this,
                                $"Delete query \"{queryName}\"?",
                                "My Queries",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            if (_queryStore.DeleteQuery(queryName))
                            {
                                PostMessage("queriesLoaded", _queryStore.ListQueries());
                                PostMessage("queryDeleted", new { name = queryName });
                                SetStatus($"Query deleted: {queryName}", WarningStatusColor);
                            }
                        }
                    }
                    break;

                case "openUdl":
                    await OpenUdlDialogAsync();
                    break;

                case "openSqlDialog":
                    await OpenSqlConnectionDialogAsync();
                    break;

                case "refreshSchema":
                    await LoadSchemaAsync();
                    break;

                case "selectDatabase":
                    if (message.Payload.HasValue &&
                        message.Payload.Value.TryGetProperty("database", out JsonElement dbProp))
                    {
                        _selectedDatabase = dbProp.GetString();
                        await LoadSchemaAsync();
                    }
                    break;

                case "switchTabContext":
                    if (message.Payload.HasValue)
                    {
                        string? tabConnId = message.Payload.Value.TryGetProperty("connectionId", out JsonElement tcProp)
                            ? tcProp.GetString()
                            : null;
                        string? tabDb = message.Payload.Value.TryGetProperty("database", out JsonElement tdProp)
                            ? tdProp.GetString()
                            : null;

                        bool connChanged = !string.IsNullOrWhiteSpace(tabConnId) &&
                            !string.Equals(_activeProfile?.Id, tabConnId, StringComparison.OrdinalIgnoreCase);

                        if (connChanged)
                        {
                            var matchedProfile = _config.RecentConnections.FirstOrDefault(
                                c => string.Equals(c.Id, tabConnId, StringComparison.OrdinalIgnoreCase));
                            if (matchedProfile is not null)
                            {
                                await ActivateProfileAsync(matchedProfile, tabDb, fromTabSwitch: true);
                            }
                        }
                        else if (!string.IsNullOrWhiteSpace(tabDb) &&
                            !string.Equals(_selectedDatabase, tabDb, StringComparison.OrdinalIgnoreCase))
                        {
                            _selectedDatabase = tabDb;
                            await LoadSchemaAsync();
                        }
                    }
                    break;

                case "executeQuery":
                    string sql = string.Empty;
                    if (message.Payload.HasValue)
                    {
                        if (message.Payload.Value.TryGetProperty("sql", out JsonElement sqlProp))
                        {
                            sql = sqlProp.GetString() ?? string.Empty;
                        }
                        if (message.Payload.Value.TryGetProperty("database", out JsonElement qDbProp))
                        {
                            string? qDb = qDbProp.GetString();
                            if (!string.IsNullOrWhiteSpace(qDb))
                            {
                                _selectedDatabase = qDb;
                            }
                        }
                    }
                    await ExecuteQueryAsync(sql);
                    break;

                case "cancelQuery":
                    CancelActiveOperation();
                    break;

                case "copyToClipboard":
                    if (message.Payload.HasValue &&
                        message.Payload.Value.TryGetProperty("text", out JsonElement clipProp))
                    {
                        string clipText = clipProp.GetString() ?? string.Empty;
                        if (clipText.Length > 0)
                        {
                            Clipboard.SetText(clipText);
                            SetStatus("Copied to clipboard", SuccessStatusColor);
                        }
                    }
                    break;

                case "exportCsv":
                    if (message.Payload.HasValue)
                    {
                        string fileName = message.Payload.Value.TryGetProperty("defaultFileName", out var fnProp)
                            ? (fnProp.GetString() ?? "resultados.csv")
                            : "resultados.csv";
                        string csvContent = message.Payload.Value.TryGetProperty("csvContent", out var csvProp)
                            ? (csvProp.GetString() ?? string.Empty)
                            : string.Empty;
                        ExportCsv(fileName, csvContent);
                    }
                    break;

                case "openInExcel":
                    if (message.Payload.HasValue)
                    {
                        string excelSql = message.Payload.Value.TryGetProperty("sql", out var exSqlProp)
                            ? (exSqlProp.GetString() ?? string.Empty)
                            : string.Empty;
                        string label = message.Payload.Value.TryGetProperty("label", out var exLblProp)
                            ? (exLblProp.GetString() ?? "export")
                            : "export";
                        await OpenQueryInExcelAsync(excelSql, label);
                    }
                    break;

                case "viewAllRowsInGrid":
                    if (message.Payload.HasValue)
                    {
                        int rsIdx = message.Payload.Value.TryGetProperty("resultSetIndex", out var rsIdxProp)
                            ? rsIdxProp.GetInt32()
                            : 1;
                        await ViewAllRowsInGridAsync(rsIdx);
                    }
                    break;

                case "openInExcelAllRows":
                    if (message.Payload.HasValue)
                    {
                        int rsIdx = message.Payload.Value.TryGetProperty("resultSetIndex", out var rsIdxProp)
                            ? rsIdxProp.GetInt32()
                            : 1;
                        await OpenAllRowsInExcelAsync(rsIdx);
                    }
                    break;

                case "goToObjectDefinition":
                    if (message.Payload.HasValue && IsActiveProfileValid() && _activeProfile is not null)
                    {
                        string identifier = message.Payload.Value.TryGetProperty("identifier", out var idProp)
                            ? (idProp.GetString() ?? string.Empty)
                            : string.Empty;
                        if (!string.IsNullOrWhiteSpace(identifier))
                        {
                            try
                            {
                                var def = await _sqlService.GetAnyObjectDefinitionAsync(_activeProfile, _selectedDatabase, identifier);
                                PostMessage("objectDefinitionLoaded", new
                                {
                                    schema = def.SchemaName,
                                    name = def.ObjectName,
                                    objectType = def.ObjectType,
                                    sql = def.Sql
                                });
                            }
                            catch (Exception ex)
                            {
                                PostMessage("objectDefinitionLoaded", new { name = identifier, error = ex.Message });
                            }
                        }
                    }
                    break;

                case "getObjectDefinition":
                    if (message.Payload.HasValue && IsActiveProfileValid() && _activeProfile is not null)
                    {
                        string schema = message.Payload.Value.TryGetProperty("schema", out var schProp)
                            ? (schProp.GetString() ?? "dbo")
                            : "dbo";
                        string name = message.Payload.Value.TryGetProperty("name", out var nameProp)
                            ? (nameProp.GetString() ?? string.Empty)
                            : string.Empty;
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            try
                            {
                                string sqlDef = await _sqlService.GetObjectDefinitionAsync(_activeProfile, _selectedDatabase, schema, name);
                                PostMessage("objectDefinitionLoaded", new { schema, name, sql = sqlDef });
                            }
                            catch (Exception ex)
                            {
                                PostMessage("objectDefinitionLoaded", new { schema, name, error = ex.Message });
                            }
                        }
                    }
                    break;

                case "getTableEditMetadata":
                    if (message.Payload.HasValue && IsActiveProfileValid() && _activeProfile is not null)
                    {
                        string schema = message.Payload.Value.TryGetProperty("schema", out var schProp)
                            ? (schProp.GetString() ?? "dbo")
                            : "dbo";
                        string table = message.Payload.Value.TryGetProperty("table", out var tblProp)
                            ? (tblProp.GetString() ?? string.Empty)
                            : string.Empty;
                        if (!string.IsNullOrWhiteSpace(table))
                        {
                            try
                            {
                                var meta = await _sqlService.GetTableEditMetadataAsync(_activeProfile, _selectedDatabase, schema, table);
                                PostMessage("tableEditMetadataLoaded", meta);
                            }
                            catch (Exception ex)
                            {
                                PostMessage("tableEditError", new { error = ex.Message });
                            }
                        }
                    }
                    break;

                case "applyTableEdits":
                    if (message.Payload.HasValue && IsActiveProfileValid() && _activeProfile is not null)
                    {
                        var editReq = JsonSerializer.Deserialize<TableEditRequest>(message.Payload.Value.GetRawText(), JsonOptions);
                        if (editReq is not null)
                        {
                            CancellationToken ct = BeginOperation("Saving table edits...");
                            try
                            {
                                var editRes = await _sqlService.ApplyTableEditsAsync(_activeProfile, _selectedDatabase, editReq, ct);
                                if (editRes.Success)
                                {
                                    SetStatus($"Saved changes ({editRes.RowsAffected} rows affected)", SuccessStatusColor);
                                }
                                else
                                {
                                    SetStatus("Error saving changes", ErrorStatusColor);
                                }
                                PostMessage("tableEditsApplied", editRes);
                            }
                            catch (Exception ex)
                            {
                                SetStatus("Error saving changes", ErrorStatusColor);
                                PostMessage("tableEditsApplied", new TableEditResult(false, 0, ex.Message));
                            }
                            finally
                            {
                                EndOperation();
                            }
                        }
                    }
                    break;

                case "openAiSettings":
                    OpenAiSettingsDialog();
                    break;

                case "aiChat":
                    if (message.Payload.HasValue)
                    {
                        await HandleAiChatAsync(message.Payload.Value);
                    }
                    break;

                case "aiGenerateTitle":
                    if (message.Payload.HasValue)
                    {
                        _ = HandleAiGenerateTitleAsync(message.Payload.Value);
                    }
                    break;

                case "openAddLinkedServer":
                    await OpenAddLinkedServerDialogAsync();
                    break;

                case "dropLinkedServer":
                    if (message.Payload.HasValue && message.Payload.Value.TryGetProperty("name", out var lsNameProp))
                    {
                        string lsName = lsNameProp.GetString() ?? string.Empty;
                        if (!string.IsNullOrWhiteSpace(lsName))
                        {
                            await DropLinkedServerAsync(lsName);
                        }
                    }
                    break;

                case "loadLinkedServerTables":
                    if (message.Payload.HasValue && message.Payload.Value.TryGetProperty("name", out var lsTblProp))
                    {
                        string lsName = lsTblProp.GetString() ?? string.Empty;
                        if (!string.IsNullOrWhiteSpace(lsName))
                        {
                            await LoadLinkedServerTablesSafeAsync(lsName);
                        }
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Error de comunicación: {ex.Message}", ErrorStatusColor);
        }
    }

    private Color SuccessStatusColor => IsDarkTheme ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);
    private Color WarningStatusColor => IsDarkTheme ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9);
    private Color ErrorStatusColor => IsDarkTheme ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38);
    private Color MutedStatusColor => IsDarkTheme ? Color.FromArgb(154, 164, 184) : Color.FromArgb(100, 116, 139);

    private async Task OpenUdlDialogAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select Universal Data Link (.udl) File",
            Filter = "UDL Files (*.udl)|*.udl|All Files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        string? initialUdl = _activeProfile?.Kind == ConnectionKind.OleDbUdl
            ? _activeProfile.UdlPath
            : _config.LastUdlPath;

        if (!string.IsNullOrWhiteSpace(initialUdl))
        {
            string? dir = Path.GetDirectoryName(initialUdl);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                dialog.InitialDirectory = dir;
            }
        }

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        ConnectionProfile seed = AppConfig.CreateUdlProfile(dialog.FileName);
        using var udlDialog = new UdlConnectionDialog(seed, NormalizedTheme, isEditing: false);
        if (udlDialog.ShowDialog(this) != DialogResult.OK || udlDialog.ResultProfile is null)
        {
            return;
        }

        await ActivateProfileAsync(udlDialog.ResultProfile);
    }

    private async Task EditSelectedConnectionAsync()
    {
        if (_activeProfile is null)
        {
            return;
        }

        if (_activeProfile.Kind == ConnectionKind.SqlClient)
        {
            bool isMonokai = string.Equals(NormalizedTheme, "monokai", StringComparison.OrdinalIgnoreCase);
            var (accentBg, _) = GetAccentColors(NormalizedTheme, NormalizedAccent);
            using var dialog = new SqlConnectionDialog(_sqlService, _activeProfile, IsDarkTheme, isEditing: true, isMonokai: isMonokai, accentColor: accentBg);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultProfile is null)
            {
                return;
            }

            await ActivateProfileAsync(dialog.ResultProfile);
            return;
        }

        using var udlDialog = new UdlConnectionDialog(_activeProfile, NormalizedTheme, isEditing: true);
        if (udlDialog.ShowDialog(this) != DialogResult.OK || udlDialog.ResultProfile is null)
        {
            return;
        }

        await ActivateProfileAsync(udlDialog.ResultProfile);
    }

    private async Task OpenSqlConnectionDialogAsync()
    {
        ConnectionProfile? seed = _activeProfile?.Kind == ConnectionKind.SqlClient
            ? _activeProfile
            : null;

        bool isMonokai = string.Equals(NormalizedTheme, "monokai", StringComparison.OrdinalIgnoreCase);
        var (accentBg, _) = GetAccentColors(NormalizedTheme, NormalizedAccent);
        using var dialog = new SqlConnectionDialog(_sqlService, seed, IsDarkTheme, isEditing: false, isMonokai: isMonokai, accentColor: accentBg);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultProfile is null)
        {
            return;
        }

        await ActivateProfileAsync(dialog.ResultProfile);
    }

    private async Task ActivateProfileAsync(ConnectionProfile profile, string? targetDatabase = null, bool fromTabSwitch = false)
    {
        _activeProfile = _config.UpsertRecentConnection(profile);
        AppConfig.Save(_config);
        RefreshConnectionsCombo();
        UpdateConnectionToolbarDisplay();
        ApplyTheme(notifyWebView: false);
        NotifyActiveConnectionChanged(fromTabSwitch);

        await LoadDatabasesAndSchemaAsync(targetDatabase, fromTabSwitch);
    }

    private async Task OnConnectionComboChangedAsync()
    {
        if (_suppressConnectionChange)
        {
            return;
        }

        if (_cmbConnections.SelectedItem is not ConnectionItem item)
        {
            return;
        }

        await ActivateProfileAsync(item.Profile);
    }

    private async Task RemoveSelectedConnectionAsync()
    {
        if (_activeProfile is null)
        {
            return;
        }

        if (MessageBox.Show(
                this,
                $"Remove \"{_activeProfile.DisplayLabel}\" from recent connections?",
                "Recent Connections",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        _config.RecentConnections.RemoveAll(
            c => string.Equals(c.Id, _activeProfile.Id, StringComparison.OrdinalIgnoreCase));

        _activeProfile = _config.RecentConnections.FirstOrDefault();
        _config.LastConnectionId = _activeProfile?.Id;
        _config.LastUdlPath = _activeProfile?.Kind == ConnectionKind.OleDbUdl
            ? _activeProfile.UdlPath
            : _config.RecentConnections.FirstOrDefault(c => c.Kind == ConnectionKind.OleDbUdl)?.UdlPath;

        AppConfig.Save(_config);
        RefreshConnectionsCombo();
        UpdateConnectionToolbarDisplay();
        ApplyTheme(notifyWebView: false);
        NotifyActiveConnectionChanged();

        if (IsActiveProfileValid())
        {
            await LoadDatabasesAndSchemaAsync();
        }
        else
        {
            PostMessage("schemaLoaded", new SchemaResult(string.Empty, new List<TableSchema>(), 0));
            SetStatus("Ready", MutedStatusColor);
        }
    }

    private void RefreshConnectionsCombo()
    {
        _suppressConnectionChange = true;
        try
        {
            _cmbConnections.Items.Clear();
            int selectedIdx = -1;

            for (int i = 0; i < _config.RecentConnections.Count; i++)
            {
                ConnectionProfile profile = _config.RecentConnections[i];
                _cmbConnections.Items.Add(new ConnectionItem(profile));
                if (_activeProfile is not null &&
                    string.Equals(profile.Id, _activeProfile.Id, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIdx = i;
                }
            }

            if (selectedIdx >= 0)
            {
                _cmbConnections.SelectedIndex = selectedIdx;
            }
            else if (_cmbConnections.Items.Count > 0)
            {
                _cmbConnections.SelectedIndex = 0;
                _activeProfile = ((ConnectionItem)_cmbConnections.Items[0]!).Profile;
            }

            _btnRemoveConnection.Enabled = _cmbConnections.Items.Count > 0;
            _cmbConnections.Invalidate();
        }
        finally
        {
            _suppressConnectionChange = false;
        }
    }

    private void NotifyActiveConnectionChanged(bool fromTabSwitch = false)
    {
        if (!IsActiveProfileValid() || _activeProfile is null)
        {
            PostMessage("udlChanged", new
            {
                id = (string?)null,
                kind = (string?)null,
                label = (string?)null,
                path = (string?)null,
                fileName = (string?)null,
                fromTabSwitch
            });
            return;
        }

        PostMessage("udlChanged", new
        {
            id = _activeProfile.Id,
            kind = _activeProfile.Kind.ToString(),
            label = _activeProfile.DisplayLabel,
            path = _activeProfile.DetailSummary,
            fileName = _activeProfile.DisplayLabel,
            fromTabSwitch
        });
    }

    private bool IsActiveProfileValid()
    {
        if (_activeProfile is null)
        {
            return false;
        }

        return _activeProfile.Kind == ConnectionKind.SqlClient
            ? !string.IsNullOrWhiteSpace(_activeProfile.Server)
            : !string.IsNullOrWhiteSpace(_activeProfile.UdlPath) && File.Exists(_activeProfile.UdlPath);
    }

    private async Task LoadDatabasesAndSchemaAsync(string? targetDatabase = null, bool fromTabSwitch = false)
    {
        if (!IsActiveProfileValid() || _activeProfile is null)
        {
            SetStatus("Invalid connection or .udl file not found", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                "No valid connection or .udl file selected.",
                new List<OleDbErrorDetail>(),
                0));
            return;
        }

        _selectedDatabase = null;
        CancellationToken ct = BeginOperation("Loading databases...");
        PostMessage("schemaLoading", null);

        bool loaded = false;
        try
        {
            DatabaseListResult dbResult = await _sqlService.LoadDatabasesAsync(_activeProfile, ct);
            string resolvedDb = dbResult.CurrentDatabase;
            if (!string.IsNullOrWhiteSpace(targetDatabase))
            {
                string? matched = dbResult.Databases.FirstOrDefault(
                    d => string.Equals(d, targetDatabase, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(matched))
                {
                    resolvedDb = matched;
                }
            }
            _selectedDatabase = resolvedDb;
            PostMessage("databasesLoaded", new
            {
                databases = dbResult.Databases,
                currentDatabase = resolvedDb,
                fromTabSwitch
            });
            loaded = true;
        }
        catch (OperationCanceledException)
        {
            SetStatus("Database loading canceled", WarningStatusColor);
            PostMessage("schemaError", new QueryError("Database loading was canceled by the user.", new(), 0));
        }
        catch (SqlException ex)
        {
            SetStatus("Error listing databases", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                ex.Message,
                SqlService.ExtractSqlErrors(ex),
                0));
        }
        catch (OleDbException ex)
        {
            SetStatus("Error listing databases", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                ex.Message,
                SqlService.ExtractOleDbErrors(ex),
                0));
        }
        catch (Exception ex)
        {
            SetStatus("Error listing databases", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(ex.Message, new List<OleDbErrorDetail>(), 0));
        }
        finally
        {
            EndOperation();
        }

        if (loaded)
        {
            await LoadSchemaAsync();
        }
    }

    private async Task LoadSchemaAsync()
    {
        if (!IsActiveProfileValid() || _activeProfile is null)
        {
            SetStatus("Invalid connection or .udl file not found", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                "No valid connection or .udl file selected.",
                new List<OleDbErrorDetail>(),
                0));
            return;
        }

        CancellationToken ct = BeginOperation("Loading schema...");
        PostMessage("schemaLoading", null);

        try
        {
            SchemaResult schema = await _sqlService.LoadSchemaAsync(_activeProfile, _selectedDatabase, ct);
            _selectedDatabase = schema.Database;
            PostMessage("schemaLoaded", schema);
            _ = LoadLinkedServersSafeAsync();
            SetStatus(
                $"Connected [{schema.Database}] ({schema.Tables.Count} objects · {schema.ElapsedMs} ms)",
                SuccessStatusColor);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Schema loading canceled", WarningStatusColor);
            PostMessage("schemaError", new QueryError("Schema loading was canceled by the user.", new(), 0));
        }
        catch (SqlException ex)
        {
            SetStatus("Error loading schema", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                ex.Message,
                SqlService.ExtractSqlErrors(ex),
                0));
        }
        catch (OleDbException ex)
        {
            SetStatus("Error loading schema", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(
                ex.Message,
                SqlService.ExtractOleDbErrors(ex),
                0));
        }
        catch (Exception ex)
        {
            SetStatus("Error loading schema", ErrorStatusColor);
            PostMessage("schemaError", new QueryError(ex.Message, new List<OleDbErrorDetail>(), 0));
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task ViewAllRowsInGridAsync(int resultSetIndex)
    {
        if (_activeProfile is null || string.IsNullOrWhiteSpace(_lastExecutedSql))
        {
            return;
        }

        CancellationToken ct = BeginOperation("Loading all rows into virtual grid...");
        try
        {
            var (columns, rows) = await _sqlService.ExecuteAllRowsCompactAsync(
                _activeProfile, _lastExecutedSql, _selectedDatabase, resultSetIndex, ct, _config.RecentConnections);

            if (columns.Count == 0)
            {
                SetStatus("No columns to display", WarningStatusColor);
                return;
            }

            SetStatus($"Loaded {rows.Count:N0} rows in virtual grid", SuccessStatusColor);

            bool isDark = IsDarkTheme;
            bool isMonokai = string.Equals(NormalizedTheme, "monokai", StringComparison.OrdinalIgnoreCase);
            var (accentBg, _) = GetAccentColors(NormalizedTheme, NormalizedAccent);
            Color bg = isMonokai ? Color.FromArgb(39, 40, 34) : isDark ? Color.FromArgb(15, 17, 23) : Color.White;
            Color altBg = isMonokai ? Color.FromArgb(45, 46, 39) : isDark ? Color.FromArgb(20, 23, 32) : Color.FromArgb(248, 250, 252);
            Color fg = isMonokai ? Color.FromArgb(241, 241, 235) : isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42);
            Color headerBg = isMonokai ? Color.FromArgb(30, 31, 28) : isDark ? Color.FromArgb(23, 27, 38) : Color.FromArgb(241, 245, 249);
            Color gridColor = isMonokai ? Color.FromArgb(62, 61, 50) : isDark ? Color.FromArgb(38, 44, 61) : Color.FromArgb(226, 232, 240);
            Color barBg = isMonokai ? Color.FromArgb(34, 35, 30) : isDark ? Color.FromArgb(19, 22, 30) : Color.FromArgb(244, 246, 250);
            Color mutedFg = isMonokai ? Color.FromArgb(156, 155, 138) : isDark ? Color.FromArgb(154, 164, 184) : Color.FromArgb(71, 85, 105);
            Color selBg = isDark
                ? Color.FromArgb(
                    (int)(bg.R + (accentBg.R - bg.R) * 0.35),
                    (int)(bg.G + (accentBg.G - bg.G) * 0.35),
                    (int)(bg.B + (accentBg.B - bg.B) * 0.35))
                : Color.FromArgb(219, 234, 254);

            var gridForm = new Form
            {
                Text = $"All Rows · Result #{resultSetIndex} ({rows.Count:N0} rows)",
                Size = new Size(1160, 720),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = bg,
                ForeColor = fg
            };
            gridForm.HandleCreated += (_, _) => ApplyTitleBarTheme(gridForm.Handle, isDark);

            var infoBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = barBg,
                Padding = new Padding(14, 0, 14, 0)
            };
            var infoBorder = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = gridColor
            };
            var infoLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = mutedFg,
                Font = new Font("Segoe UI Semibold", 9f),
                Text = $"Result #{resultSetIndex}  ·  {rows.Count:N0} rows  ·  {columns.Count} columns  (Virtual Grid)"
            };
            infoBar.Controls.Add(infoLabel);
            infoBar.Controls.Add(infoBorder);

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                VirtualMode = true,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToOrderColumns = true,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 32,
                RowTemplate = { Height = 28 },
                BackgroundColor = bg,
                GridColor = gridColor,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
                EnableHeadersVisualStyles = false,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = bg,
                    ForeColor = fg,
                    Padding = new Padding(8, 2, 8, 2),
                    SelectionBackColor = selBg,
                    SelectionForeColor = isDark ? Color.White : Color.FromArgb(15, 23, 42),
                    Font = new Font("Cascadia Code", 9f)
                },
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = altBg
                },
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = headerBg,
                    ForeColor = fg,
                    Padding = new Padding(8, 4, 8, 4),
                    Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold)
                }
            };

            foreach (var col in columns)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    Name = col.Field,
                    HeaderText = col.Name,
                    Width = 150
                });
            }

            grid.RowCount = rows.Count;
            grid.CellValueNeeded += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < rows.Count && e.ColumnIndex >= 0 && e.ColumnIndex < columns.Count)
                {
                    e.Value = rows[e.RowIndex][e.ColumnIndex] ?? string.Empty;
                }
            };

            gridForm.Controls.Add(grid);
            gridForm.Controls.Add(infoBar);
            gridForm.Show(this);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Loading canceled", WarningStatusColor);
        }
        catch (Exception ex)
        {
            SetStatus($"Error: {ex.Message}", ErrorStatusColor);
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task OpenAllRowsInExcelAsync(int resultSetIndex)
    {
        if (_activeProfile is null || string.IsNullOrWhiteSpace(_lastExecutedSql))
        {
            return;
        }

        CancellationToken ct = BeginOperation("Exporting all rows to Excel...");
        try
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"NexSQEL_AllRows_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

            int count = await _sqlService.ExportAllRowsToCsvAsync(
                _activeProfile, _lastExecutedSql, _selectedDatabase, resultSetIndex, filePath, ct, _config.RecentConnections);

            SetStatus($"Exported {count:N0} rows to Excel", SuccessStatusColor);
            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }
        catch (OperationCanceledException)
        {
            SetStatus("Export canceled", WarningStatusColor);
        }
        catch (Exception ex)
        {
            SetStatus($"Export error: {ex.Message}", ErrorStatusColor);
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task ExecuteQueryAsync(string sql)
    {
        if (!IsActiveProfileValid() || _activeProfile is null)
        {
            PostMessage("queryError", new QueryError(
                "Please select a valid SQL connection or .udl file before executing queries.",
                new List<OleDbErrorDetail>(),
                0));
            return;
        }

        if (string.IsNullOrWhiteSpace(sql))
        {
            PostMessage("queryError", new QueryError(
                "No hay SQL para ejecutar.",
                new List<OleDbErrorDetail>(),
                0));
            return;
        }

        _lastExecutedSql = sql;
        CancellationToken ct = BeginOperation("Executing query...");
        PostMessage("queryStarted", null);

        try
        {
            QueryResult result = await _sqlService.ExecuteQueryAsync(_activeProfile, sql, _selectedDatabase, ct, _config.RecentConnections);
            PostMessage("queryResult", result);
            string summary = result.IsNonQuery
                ? $"Completed ({result.RowsAffected} rows affected · {result.ElapsedMs} ms)"
                : result.ResultSets.Count > 1
                    ? $"Completed ({result.ResultSets.Count} results · {result.TotalRowCount:N0} rows · {result.ElapsedMs} ms)"
                    : $"Completed ({result.TotalRowCount:N0} rows · {result.ElapsedMs} ms)";
            SetStatus(summary, SuccessStatusColor);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Query canceled", WarningStatusColor);
            PostMessage("queryError", new QueryError(
                "Query execution was canceled by the user.",
                new List<OleDbErrorDetail>(),
                0));
        }
        catch (SqlException ex)
        {
            SetStatus("Error SQL (SqlClient)", ErrorStatusColor);
            PostMessage("queryError", new QueryError(
                ex.Message,
                SqlService.ExtractSqlErrors(ex),
                0));
        }
        catch (OleDbException ex)
        {
            SetStatus("Error SQL / OLE-DB", ErrorStatusColor);
            PostMessage("queryError", new QueryError(
                ex.Message,
                SqlService.ExtractOleDbErrors(ex),
                0));
        }
        catch (Exception ex)
        {
            SetStatus("Execution error", ErrorStatusColor);
            PostMessage("queryError", new QueryError(ex.Message, new List<OleDbErrorDetail>(), 0));
        }
        finally
        {
            EndOperation();
        }
    }

    private async Task OpenQueryInExcelAsync(string sql, string label)
    {
        if (!IsActiveProfileValid() || _activeProfile is null || string.IsNullOrWhiteSpace(sql))
        {
            return;
        }

        CancellationToken ct = BeginOperation($"Exporting {label} to Excel...");
        try
        {
            QueryResult result = await _sqlService.ExecuteQueryAsync(_activeProfile, sql, _selectedDatabase, ct, _config.RecentConnections);
            if (result.IsNonQuery || result.ResultSets.Count == 0)
            {
                SetStatus("No rows to export to Excel", WarningStatusColor);
                return;
            }

            ResultSetData rs = result.ResultSets[0];
            string csv = BuildCsvFromResultSet(rs);

            string tempDir = Path.Combine(Path.GetTempPath(), "NexSQEL");
            Directory.CreateDirectory(tempDir);

            string safeLabel = string.Concat(label.Select(ch =>
                Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)).Trim();
            if (string.IsNullOrWhiteSpace(safeLabel))
            {
                safeLabel = "export";
            }

            string filePath = Path.Combine(tempDir, $"{safeLabel}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            File.WriteAllText(filePath, csv, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            SetStatus($"Opened in Excel ({rs.RowCount:N0} rows · {result.ElapsedMs} ms)", SuccessStatusColor);
        }
        catch (OperationCanceledException)
        {
            SetStatus("Excel export canceled", WarningStatusColor);
        }
        catch (SqlException ex)
        {
            SetStatus("SQL Error (Excel export)", ErrorStatusColor);
            PostMessage("queryError", new QueryError(ex.Message, SqlService.ExtractSqlErrors(ex), 0));
        }
        catch (OleDbException ex)
        {
            SetStatus("OLE-DB Error (Excel export)", ErrorStatusColor);
            PostMessage("queryError", new QueryError(ex.Message, SqlService.ExtractOleDbErrors(ex), 0));
        }
        catch (Exception ex)
        {
            SetStatus($"Excel export error: {ex.Message}", ErrorStatusColor);
        }
        finally
        {
            EndOperation();
        }
    }

    private static string BuildCsvFromResultSet(ResultSetData rs)
    {
        static string EscapeCsv(object? value)
        {
            if (value is null) return string.Empty;
            string s = Convert.ToString(value) ?? string.Empty;
            if (s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return $"\"{s.Replace("\"", "\"\"")}\"";
            }
            return s;
        }

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", rs.Columns.Select(c => EscapeCsv(c.Name))));
        foreach (var row in rs.Rows)
        {
            sb.AppendLine(string.Join(",", rs.Columns.Select(c =>
                EscapeCsv(row.TryGetValue(c.Field, out object? val) ? val : null))));
        }
        return sb.ToString();
    }

    private void ExportCsv(string defaultFileName, string csvContent)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export Results to CSV",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            FileName = defaultFileName,
            DefaultExt = "csv",
            AddExtension = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            PostMessage("exportResult", new { saved = false, cancelled = true });
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, csvContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            SetStatus($"CSV exported: {Path.GetFileName(dialog.FileName)}", SuccessStatusColor);
            PostMessage("exportResult", new { saved = true, path = dialog.FileName });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Could not save CSV file: {ex.Message}",
                "NexSQEL",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            PostMessage("exportResult", new { saved = false, error = ex.Message });
        }
    }

    private CancellationToken BeginOperation(string statusText)
    {
        _activeCts?.Cancel();
        _activeCts?.Dispose();
        _activeCts = new CancellationTokenSource();

        _isExecuting = true;
        _cmbConnections.Enabled = false;
        _btnAddConnection.Enabled = false;
        _btnRemoveConnection.Enabled = false;
        _pulseTimer.Start();
        UpdatePlayStopButton();
        SetStatus(statusText, WarningStatusColor);

        return _activeCts.Token;
    }

    private void EndOperation()
    {
        _isExecuting = false;
        _pulseTimer.Stop();
        _connectionPill.PulseAlpha = 1f;
        _connectionPill.Invalidate();
        _cmbConnections.Enabled = true;
        _btnAddConnection.Enabled = true;
        _btnRemoveConnection.Enabled = _cmbConnections.Items.Count > 0;
        UpdatePlayStopButton();
    }

    private void UpdatePlayStopButton()
    {
        if (_isExecuting)
        {
            _btnPlayStop.IconKind = ModernButtonIcon.Stop;
            _btnPlayStop.Text = "Stop";
            _btnPlayStop.BackColor = Color.FromArgb(220, 38, 38);
            _btnPlayStop.BorderColor = Color.FromArgb(239, 68, 68);
            _btnPlayStop.Enabled = true;
            _toolTip.SetToolTip(_btnPlayStop, "Stop query");
        }
        else
        {
            _btnPlayStop.IconKind = ModernButtonIcon.Play;
            _btnPlayStop.Text = "Run";
            _btnPlayStop.BackColor = IsDarkTheme ? Color.FromArgb(16, 185, 129) : Color.FromArgb(5, 150, 105);
            _btnPlayStop.BorderColor = IsDarkTheme ? Color.FromArgb(52, 211, 153) : Color.FromArgb(4, 120, 87);
            _btnPlayStop.Enabled = IsActiveProfileValid();
            _toolTip.SetToolTip(_btnPlayStop, "Execute query (F5 / Ctrl+Enter)");
        }
        _btnPlayStop.Invalidate();
    }

    private void CancelActiveOperation()
    {
        try
        {
            _activeCts?.Cancel();
            _sqlService.CancelCurrentQuery();
        }
        catch
        {
            // Ignore cancellation errors.
        }
    }

    private void UpdateConnectionToolbarDisplay()
    {
        bool dark = IsDarkTheme;
        if (_activeProfile is null)
        {
            _connectionPill.Text = "No connection";
            _connectionPill.DotColor = dark ? Color.FromArgb(108, 118, 140) : Color.FromArgb(148, 163, 184);
            _connectionPill.ForeColor = dark ? Color.FromArgb(154, 164, 184) : Color.FromArgb(100, 116, 139);
            _toolTip.SetToolTip(_connectionPill, string.Empty);
            UpdatePlayStopButton();
            return;
        }

        if (IsActiveProfileValid())
        {
            _connectionPill.Text = _activeProfile.Kind == ConnectionKind.OleDbUdl
                ? $"UDL · {_activeProfile.Name}"
                : $"SQL · {_activeProfile.Server}";
            _connectionPill.DotColor = dark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);
            _connectionPill.ForeColor = dark ? Color.FromArgb(224, 232, 246) : Color.FromArgb(15, 23, 42);
            _toolTip.SetToolTip(_connectionPill, _activeProfile.DetailSummary);
        }
        else
        {
            _connectionPill.Text = $"Missing · {_activeProfile.Name}";
            _connectionPill.DotColor = ErrorStatusColor;
            _connectionPill.ForeColor = ErrorStatusColor;
            _toolTip.SetToolTip(_connectionPill, _activeProfile.DetailSummary);
        }

        _connectionPill.Invalidate();
        UpdatePlayStopButton();
    }

    private void SetStatus(string text, Color color)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => SetStatus(text, color));
            return;
        }

        _lblStatus.Text = text;
        _lblStatus.ForeColor = color;
    }

    private void PostMessage(string type, object? payload)
    {
        if (!_webViewReady || _webView.CoreWebView2 is null)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => PostMessage(type, payload));
            return;
        }

        string json = JsonSerializer.Serialize(new { type, payload }, JsonOptions);
        _webView.CoreWebView2.PostWebMessageAsJson(json);
    }

    private void LoadAppIcon()
    {
        try
        {
            string icoPath = Path.Combine(AppContext.BaseDirectory, "app.ico");
            if (File.Exists(icoPath))
            {
                Icon = new Icon(icoPath);
                return;
            }

            Icon? exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (exeIcon is not null)
            {
                Icon = exeIcon;
            }
        }
        catch
        {
            // Ignore icon loading errors and keep default window icon.
        }
    }

    private void RestoreWindowState()
    {
        if (_config.WindowWidth is int w && w >= MinimumSize.Width &&
            _config.WindowHeight is int h && h >= MinimumSize.Height)
        {
            Size = new Size(w, h);
        }

        if (_config.WindowX is int x && _config.WindowY is int y)
        {
            var targetRect = new Rectangle(x, y, Width, Height);
            bool visibleOnAnyScreen = Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(targetRect));
            if (visibleOnAnyScreen)
            {
                StartPosition = FormStartPosition.Manual;
                Location = new Point(x, y);
            }
        }

        if (_config.WindowMaximized)
        {
            WindowState = FormWindowState.Maximized;
        }
    }

    private void SaveWindowState()
    {
        Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        if (bounds.Width >= MinimumSize.Width && bounds.Height >= MinimumSize.Height)
        {
            _config.WindowWidth = bounds.Width;
            _config.WindowHeight = bounds.Height;
            _config.WindowX = bounds.X;
            _config.WindowY = bounds.Y;
        }

        _config.WindowMaximized = WindowState == FormWindowState.Maximized;
        AppConfig.Save(_config);
    }

    private async Task LoadLinkedServersSafeAsync()
    {
        if (_activeProfile is null)
        {
            PostMessage("linkedServersLoaded", Array.Empty<LinkedServerInfo>());
            return;
        }

        try
        {
            var list = await _sqlService.LoadLinkedServersAsync(_activeProfile);
            PostMessage("linkedServersLoaded", list);
        }
        catch
        {
            PostMessage("linkedServersLoaded", Array.Empty<LinkedServerInfo>());
        }
    }

    private async Task OpenAddLinkedServerDialogAsync()
    {
        if (_activeProfile is null) return;

        using var dlg = new LinkedServerDialog(NormalizedTheme);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            SetStatus($"Creating linked server '{dlg.LinkedServerName}'...", WarningStatusColor);
            await _sqlService.AddLinkedServerAsync(
                _activeProfile,
                dlg.LinkedServerName,
                dlg.Provider,
                dlg.DataSource,
                dlg.Catalog,
                dlg.RemoteUser,
                dlg.RemotePassword);
            SetStatus($"Linked server '{dlg.LinkedServerName}' created", SuccessStatusColor);
            await LoadLinkedServersSafeAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"Linked server error: {ex.Message}", ErrorStatusColor);
            MessageBox.Show(this, ex.Message, "NexSQEL — Linked Server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task DropLinkedServerAsync(string serverName)
    {
        if (_activeProfile is null) return;

        if (MessageBox.Show(
                this,
                $"Drop linked server \"{serverName}\" from {_activeProfile.Name}?",
                "NexSQEL — Linked Server",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            await _sqlService.DropLinkedServerAsync(_activeProfile, serverName);
            SetStatus($"Linked server '{serverName}' dropped", SuccessStatusColor);
            await LoadLinkedServersSafeAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"Drop linked server error: {ex.Message}", ErrorStatusColor);
            MessageBox.Show(this, ex.Message, "NexSQEL — Linked Server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LoadLinkedServerTablesSafeAsync(string serverName)
    {
        if (_activeProfile is null)
        {
            PostMessage("linkedServerTablesLoaded", new { server = serverName, tables = Array.Empty<object>() });
            return;
        }

        try
        {
            var tables = await _sqlService.LoadLinkedServerTablesAsync(_activeProfile, serverName);
            PostMessage("linkedServerTablesLoaded", new { server = serverName, tables });
        }
        catch (Exception ex)
        {
            PostMessage("linkedServerTablesLoaded", new { server = serverName, tables = Array.Empty<object>(), error = ex.Message });
        }
    }

    private void OpenAiSettingsDialog()
    {
        using var dlg = new AiSettingsDialog(_config, NormalizedTheme);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _config.AiProvider = dlg.SelectedProvider;
            _config.GeminiModel = dlg.GeminiModel;
            _config.ClaudeModel = dlg.ClaudeModel;
            _config.GeminiApiKeyEncrypted = SecretProtector.Protect(dlg.GeminiApiKey);
            _config.ClaudeApiKeyEncrypted = SecretProtector.Protect(dlg.ClaudeApiKey);
            AppConfig.Save(_config);
            NotifyAiConfig();
        }
    }

    private async Task CheckForUpdatesDelayedAsync()
    {
        try
        {
            await Task.Delay(3000);
            if (!IsDisposed && IsHandleCreated)
            {
                await CheckForUpdatesAsync(silent: true);
            }
        }
        catch
        {
            // Ignore background startup check failures
        }
    }

    private async Task CheckForUpdatesAsync(bool silent)
    {
        if (_isCheckingUpdates)
        {
            return;
        }

        _isCheckingUpdates = true;
        try
        {
            if (!silent)
            {
                SetStatus("Checking for updates...", WarningStatusColor);
            }

            UpdateCheckResult result = await _updateService.CheckForUpdateAsync();

            if (!string.IsNullOrWhiteSpace(result.Error))
            {
                if (!silent)
                {
                    SetStatus("Update check failed", MutedStatusColor);
                    MessageBox.Show(
                        this,
                        result.Error,
                        "NexSQEL Updates",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            if (!result.UpdateAvailable)
            {
                if (!silent)
                {
                    SetStatus($"Up to date (v{result.CurrentVersion})", SuccessStatusColor);
                    MessageBox.Show(
                        this,
                        $"You are using the latest version of NexSQEL (v{result.CurrentVersion}).",
                        "NexSQEL Updates",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                return;
            }

            string prompt = $"A new version of NexSQEL is available!\n\n" +
                            $"Current version: v{result.CurrentVersion}\n" +
                            $"Latest version:  v{result.LatestVersion}\n\n" +
                            $"Would you like to download and install it now?";

            if (MessageBox.Show(
                    this,
                    prompt,
                    "NexSQEL Update Available",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information) != DialogResult.Yes)
            {
                SetStatus($"Update v{result.LatestVersion} available", WarningStatusColor);
                return;
            }

            if (string.IsNullOrWhiteSpace(result.DownloadUrl))
            {
                if (!string.IsNullOrWhiteSpace(result.ReleaseUrl))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = result.ReleaseUrl,
                        UseShellExecute = true
                    });
                }
                return;
            }

            var progress = new Progress<int>(percent =>
            {
                SetStatus($"Downloading update v{result.LatestVersion}... {percent}%", WarningStatusColor);
            });

            SetStatus($"Downloading update v{result.LatestVersion}...", WarningStatusColor);
            string installerPath = await _updateService.DownloadInstallerAsync(
                result.DownloadUrl,
                result.LatestVersion,
                progress);

            SetStatus("Installing update...", SuccessStatusColor);
            UpdateService.LaunchInstallerAndExit(installerPath);
            Application.Exit();
        }
        catch (Exception ex)
        {
            if (!silent)
            {
                SetStatus("Update failed", ErrorStatusColor);
                MessageBox.Show(
                    this,
                    $"Could not complete update:\n{ex.Message}",
                    "NexSQEL Updates",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        finally
        {
            _isCheckingUpdates = false;
        }
    }

    private void NotifyAiConfig()
    {
        bool isClaude = string.Equals(_config.AiProvider, "claude", StringComparison.OrdinalIgnoreCase);
        string provider = isClaude ? "claude" : "gemini";
        string model = isClaude
            ? (string.IsNullOrWhiteSpace(_config.ClaudeModel) ? "claude-sonnet-4-20250514" : _config.ClaudeModel)
            : (string.IsNullOrWhiteSpace(_config.GeminiModel) ? "gemini-2.5-flash" : _config.GeminiModel);
        string key = isClaude
            ? SecretProtector.Unprotect(_config.ClaudeApiKeyEncrypted)
            : SecretProtector.Unprotect(_config.GeminiApiKeyEncrypted);

        PostMessage("aiConfigChanged", new
        {
            provider,
            model,
            configured = !string.IsNullOrWhiteSpace(key)
        });
    }

    private async Task HandleAiChatAsync(JsonElement payload)
    {
        bool isClaude = string.Equals(_config.AiProvider, "claude", StringComparison.OrdinalIgnoreCase);
        string provider = isClaude ? "claude" : "gemini";
        string model = isClaude
            ? (string.IsNullOrWhiteSpace(_config.ClaudeModel) ? "claude-sonnet-4-20250514" : _config.ClaudeModel)
            : (string.IsNullOrWhiteSpace(_config.GeminiModel) ? "gemini-2.5-flash" : _config.GeminiModel);
        string apiKey = isClaude
            ? SecretProtector.Unprotect(_config.ClaudeApiKeyEncrypted)
            : SecretProtector.Unprotect(_config.GeminiApiKeyEncrypted);

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            PostMessage("aiResponse", new
            {
                error = $"No API token configured for {(isClaude ? "Claude" : "Gemini")}. Click the gear icon to configure your token."
            });
            return;
        }

        string schemaContext = payload.TryGetProperty("schemaContext", out var scProp)
            ? (scProp.GetString() ?? string.Empty)
            : string.Empty;
        string currentSql = payload.TryGetProperty("currentSql", out var sqlProp)
            ? (sqlProp.GetString() ?? string.Empty)
            : string.Empty;

        var messages = new List<AiChatMessage>();
        if (payload.TryGetProperty("messages", out var msgsProp) && msgsProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in msgsProp.EnumerateArray())
            {
                string role = item.TryGetProperty("role", out var rProp) ? (rProp.GetString() ?? "user") : "user";
                string content = item.TryGetProperty("content", out var cProp) ? (cProp.GetString() ?? string.Empty) : string.Empty;
                if (!string.IsNullOrWhiteSpace(content))
                {
                    messages.Add(new AiChatMessage(role, content));
                }
            }
        }

        if (messages.Count == 0)
        {
            PostMessage("aiResponse", new { error = "Empty message." });
            return;
        }

        if (_activeProfile is not null &&
            !string.Equals(_activeServerVersionProfileId, _activeProfile.Id, StringComparison.Ordinal))
        {
            try
            {
                _activeServerVersion = await _sqlService.GetServerVersionAsync(_activeProfile, _selectedDatabase);
                _activeServerVersionProfileId = _activeProfile.Id;
            }
            catch
            {
                _activeServerVersion = null;
            }
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("You are an expert SQL Server (T-SQL) assistant embedded inside NexSQEL.");
        sb.AppendLine("Answer concisely in the user's language (Spanish or English).");
        sb.AppendLine("Whenever you provide SQL queries or fixes, always wrap the executable T-SQL inside a ```sql ... ``` fenced code block so the user can insert or replace it in one click.");
        if (!string.IsNullOrWhiteSpace(_activeServerVersion))
        {
            sb.AppendLine($"Target SQL Server version: {_activeServerVersion}");
            sb.AppendLine("IMPORTANT: Strictly use T-SQL syntax, functions, and features compatible with this exact SQL Server version (e.g., on SQL Server 2000 avoid CTEs, ROW_NUMBER, TRY_CAST, STRING_AGG, OFFSET/FETCH, or VARCHAR(MAX)).");
        }
        if (!string.IsNullOrWhiteSpace(_selectedDatabase))
        {
            sb.AppendLine($"Active database: {_selectedDatabase}");
        }
        if (!string.IsNullOrWhiteSpace(schemaContext))
        {
            sb.AppendLine("Database schema context (tables/views/columns):");
            sb.AppendLine(schemaContext);
        }
        if (!string.IsNullOrWhiteSpace(currentSql))
        {
            sb.AppendLine("Current SQL in the active editor tab:");
            sb.AppendLine("```sql");
            sb.AppendLine(currentSql.Length > 6000 ? currentSql[..6000] : currentSql);
            sb.AppendLine("```");
        }

        try
        {
            string reply = await _aiService.SendChatAsync(provider, apiKey, model, sb.ToString(), messages);
            PostMessage("aiResponse", new { text = reply });
        }
        catch (Exception ex)
        {
            PostMessage("aiResponse", new { error = ex.Message });
        }
    }

    private async Task HandleAiGenerateTitleAsync(JsonElement payload)
    {
        string chatId = payload.TryGetProperty("chatId", out var idProp) ? (idProp.GetString() ?? string.Empty) : string.Empty;
        string userMsg = payload.TryGetProperty("userMessage", out var uProp) ? (uProp.GetString() ?? string.Empty) : string.Empty;
        string assistantMsg = payload.TryGetProperty("assistantReply", out var aProp) ? (aProp.GetString() ?? string.Empty) : string.Empty;
        if (string.IsNullOrWhiteSpace(chatId) || string.IsNullOrWhiteSpace(userMsg)) return;

        bool isClaude = string.Equals(_config.AiProvider, "claude", StringComparison.OrdinalIgnoreCase);
        string provider = isClaude ? "claude" : "gemini";
        string model = isClaude
            ? (string.IsNullOrWhiteSpace(_config.ClaudeModel) ? "claude-sonnet-4-20250514" : _config.ClaudeModel)
            : (string.IsNullOrWhiteSpace(_config.GeminiModel) ? "gemini-2.5-flash" : _config.GeminiModel);
        string apiKey = isClaude
            ? SecretProtector.Unprotect(_config.ClaudeApiKeyEncrypted)
            : SecretProtector.Unprotect(_config.GeminiApiKeyEncrypted);

        if (string.IsNullOrWhiteSpace(apiKey)) return;

        string snippet = $"User: {(userMsg.Length > 400 ? userMsg[..400] : userMsg)}\nAssistant: {(assistantMsg.Length > 400 ? assistantMsg[..400] : assistantMsg)}";
        try
        {
            string rawTitle = await _aiService.SendChatAsync(
                provider,
                apiKey,
                model,
                "Generate a very short, descriptive title (3 to 6 words) in the user's language for this SQL conversation. Return ONLY the plain title with no quotes, markdown, or trailing period.",
                new[] { new AiChatMessage("user", snippet) });

            string clean = rawTitle.Trim().Trim('"', '\'', '.', '*', '#').Replace("\r", " ").Replace("\n", " ").Trim();
            if (clean.Length > 60) clean = clean[..60].Trim();
            if (!string.IsNullOrWhiteSpace(clean))
            {
                PostMessage("aiTitleGenerated", new { chatId, title = clean });
            }
        }
        catch
        {
            // Keep fallback title if title generation fails.
        }
    }

    private string NormalizedTheme => _config.Theme?.ToLowerInvariant() switch
    {
        "light" => "light",
        "monokai" => "monokai",
        _ => "dark"
    };

    private string NormalizedAccent => _config.AccentColor?.ToLowerInvariant() switch
    {
        "blue" or "red" or "emerald" or "violet" or "amber" or "rose" or "cyan" => _config.AccentColor.ToLowerInvariant(),
        _ => "default"
    };

    private bool IsDarkTheme => NormalizedTheme != "light";

    private void SetTheme(string theme)
    {
        _config.Theme = theme.ToLowerInvariant() switch
        {
            "light" => "light",
            "monokai" => "monokai",
            _ => "dark"
        };
        AppConfig.Save(_config);
        ApplyTheme(notifyWebView: true);
    }

    private int NormalizedEditorFontSize => Math.Clamp(_config.EditorFontSize <= 0 ? 14 : _config.EditorFontSize, 10, 32);

    private void SetEditorFontSize(int size)
    {
        _config.EditorFontSize = Math.Clamp(size, 10, 32);
        AppConfig.Save(_config);
        UpdateFontSizeMenuChecks();
        PostMessage("editorFontSizeChanged", new { fontSize = NormalizedEditorFontSize });
    }

    private void UpdateFontSizeMenuChecks()
    {
        int current = NormalizedEditorFontSize;
        foreach (var kv in _fontSizeMenuItems)
        {
            kv.Value.Checked = kv.Key == current;
        }
    }

    private void SetAccentColor(string accent)
    {
        _config.AccentColor = accent.ToLowerInvariant() switch
        {
            "blue" or "red" or "emerald" or "violet" or "amber" or "rose" or "cyan" => accent.ToLowerInvariant(),
            _ => "default"
        };
        AppConfig.Save(_config);
        ApplyTheme(notifyWebView: true);
    }

    private static (Color Bg, Color Border) GetAccentColors(string theme, string accent)
    {
        bool dark = theme != "light";
        return accent switch
        {
            "blue" => dark ? (Color.FromArgb(59, 130, 246), Color.FromArgb(96, 165, 250)) : (Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216)),
            "red" => dark ? (Color.FromArgb(220, 38, 38), Color.FromArgb(248, 113, 113)) : (Color.FromArgb(220, 38, 38), Color.FromArgb(185, 28, 28)),
            "emerald" => dark ? (Color.FromArgb(16, 185, 129), Color.FromArgb(52, 211, 153)) : (Color.FromArgb(5, 150, 105), Color.FromArgb(4, 120, 87)),
            "violet" => dark ? (Color.FromArgb(139, 92, 246), Color.FromArgb(167, 139, 250)) : (Color.FromArgb(124, 58, 237), Color.FromArgb(109, 40, 217)),
            "amber" => dark ? (Color.FromArgb(217, 119, 6), Color.FromArgb(245, 158, 11)) : (Color.FromArgb(217, 119, 6), Color.FromArgb(180, 83, 9)),
            "rose" => dark ? (Color.FromArgb(244, 63, 94), Color.FromArgb(251, 113, 133)) : (Color.FromArgb(225, 29, 72), Color.FromArgb(190, 18, 60)),
            "cyan" => dark ? (Color.FromArgb(6, 182, 212), Color.FromArgb(34, 211, 238)) : (Color.FromArgb(8, 145, 178), Color.FromArgb(14, 116, 144)),
            _ => theme == "monokai-red"
                ? (Color.FromArgb(220, 38, 38), Color.FromArgb(248, 113, 113))
                : theme == "monokai"
                    ? (Color.FromArgb(134, 168, 86), Color.FromArgb(158, 192, 108))
                    : dark
                        ? (Color.FromArgb(59, 130, 246), Color.FromArgb(96, 165, 250))
                        : (Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216))
        };
    }

    private void ApplyTheme(bool notifyWebView)
    {
        string theme = NormalizedTheme;
        bool dark = theme != "light";
        bool monokai = theme == "monokai";
        bool monokaiRed = theme == "monokai-red";

        BackColor = monokaiRed
            ? Color.FromArgb(28, 29, 24)
            : monokai ? Color.FromArgb(39, 40, 34)
            : dark ? Color.FromArgb(15, 17, 23) : Color.White;
        ForeColor = (monokai || monokaiRed)
            ? Color.FromArgb(241, 241, 235)
            : dark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42);
        _toolbar.BackColor = monokaiRed
            ? Color.FromArgb(23, 24, 20)
            : monokai ? Color.FromArgb(34, 35, 30)
            : dark ? Color.FromArgb(19, 22, 30) : Color.FromArgb(244, 246, 250);
        _toolbarBottomBorder.BackColor = monokaiRed
            ? Color.FromArgb(68, 42, 42)
            : monokai ? Color.FromArgb(62, 61, 50)
            : dark ? Color.FromArgb(38, 44, 61) : Color.FromArgb(226, 232, 240);

        Color dividerColor = monokaiRed
            ? Color.FromArgb(62, 52, 50)
            : monokai ? Color.FromArgb(70, 69, 57)
            : dark ? Color.FromArgb(46, 54, 74) : Color.FromArgb(203, 213, 225);
        _toolbarDivider1.BackColor = dividerColor;
        _toolbarDivider2.BackColor = dividerColor;

        string accent = NormalizedAccent;
        var (accentBg, accentBorder) = GetAccentColors(theme, accent);

        _cmbConnections.ApplyTheme(dark, accentBg, monokai || monokaiRed);

        _btnAddConnection.BackColor = accentBg;
        _btnAddConnection.BorderColor = accentBorder;
        _btnAddConnection.ForeColor = Color.White;

        Color neutralBtnBg = monokaiRed
            ? Color.FromArgb(36, 37, 32)
            : monokai ? Color.FromArgb(47, 48, 42)
            : dark ? Color.FromArgb(29, 34, 48) : Color.White;
        Color neutralBtnFg = (monokai || monokaiRed)
            ? Color.FromArgb(214, 213, 200)
            : dark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(51, 65, 85);
        Color neutralBorder = monokaiRed
            ? Color.FromArgb(78, 52, 52)
            : monokai ? Color.FromArgb(72, 71, 60)
            : dark ? Color.FromArgb(53, 61, 82) : Color.FromArgb(203, 213, 225);

        _btnEditConnection.BackColor = neutralBtnBg;
        _btnEditConnection.ForeColor = neutralBtnFg;
        _btnEditConnection.BorderColor = neutralBorder;
        _btnEditConnection.Enabled = _activeProfile is not null;

        _btnRemoveConnection.BackColor = neutralBtnBg;
        _btnRemoveConnection.ForeColor = neutralBtnFg;
        _btnRemoveConnection.BorderColor = neutralBorder;
        _btnRemoveConnection.Enabled = _activeProfile is not null;

        _btnThemeToggle.BackColor = neutralBtnBg;
        _btnThemeToggle.ForeColor = neutralBtnFg;
        _btnThemeToggle.BorderColor = neutralBorder;
        _btnThemeToggle.IconKind = ModernButtonIcon.Cog;
        _toolTip.SetToolTip(_btnThemeToggle, "Settings");

        _connectionPill.PillBackColor = monokai
            ? Color.FromArgb(43, 44, 38)
            : dark ? Color.FromArgb(26, 31, 44) : Color.White;
        _connectionPill.PillBorderColor = monokai
            ? Color.FromArgb(66, 65, 54)
            : dark ? Color.FromArgb(46, 54, 74) : Color.FromArgb(226, 232, 240);
        UpdateConnectionToolbarDisplay();

        Color menuBg = monokai
            ? Color.FromArgb(43, 44, 38)
            : dark ? Color.FromArgb(23, 27, 38) : Color.White;
        Color menuFg = monokai
            ? Color.FromArgb(241, 241, 235)
            : dark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42);

        _addConnectionMenu.Renderer = new ModernToolStripRenderer(dark, monokai || monokaiRed, accentBg);
        _addConnectionMenu.BackColor = menuBg;
        _addConnectionMenu.ForeColor = menuFg;
        foreach (ToolStripItem item in _addConnectionMenu.Items)
        {
            item.ForeColor = menuFg;
        }

        _settingsMenu.Renderer = new ModernToolStripRenderer(dark, monokai || monokaiRed, accentBg);
        _settingsMenu.BackColor = menuBg;
        _settingsMenu.ForeColor = menuFg;
        foreach (ToolStripItem item in _settingsMenu.Items)
        {
            item.ForeColor = menuFg;
            if (item is ToolStripMenuItem menuItem && menuItem.HasDropDownItems)
            {
                menuItem.DropDown.BackColor = menuBg;
                menuItem.DropDown.ForeColor = menuFg;
                foreach (ToolStripItem subItem in menuItem.DropDownItems)
                {
                    subItem.ForeColor = menuFg;
                }
            }
        }
        _themeLightItem.Checked = theme == "light";
        _themeDarkItem.Checked = theme == "dark";
        _themeMonokaiItem.Checked = theme == "monokai";
        foreach (var kv in _accentMenuItems)
        {
            kv.Value.Checked = string.Equals(kv.Key, accent, StringComparison.OrdinalIgnoreCase);
        }
        UpdateFontSizeMenuChecks();

        _webView.DefaultBackgroundColor = monokai
            ? Color.FromArgb(39, 40, 34)
            : dark ? Color.FromArgb(15, 17, 23) : Color.White;
        if (!_isExecuting)
        {
            _lblStatus.ForeColor = MutedStatusColor;
        }

        _btnAddConnection.Invalidate();
        _btnPlayStop.Invalidate();
        _btnEditConnection.Invalidate();
        _btnRemoveConnection.Invalidate();
        _btnThemeToggle.Invalidate();

        if (IsHandleCreated)
        {
            ApplyTitleBarTheme(Handle, theme);
        }

        if (notifyWebView)
        {
            PostMessage("themeChanged", new { theme, accent });
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyTitleBarTheme(Handle, NormalizedTheme);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    internal static void ApplyDarkTitleBar(IntPtr handle) => ApplyTitleBarTheme(handle, "dark");

    internal static void ApplyTitleBarTheme(IntPtr handle, bool isDark) =>
        ApplyTitleBarTheme(handle, isDark ? "dark" : "light");

    internal static void ApplyTitleBarTheme(IntPtr handle, string theme)
    {
        try
        {
            const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
            const int DWMWA_CAPTION_COLOR = 35;
            const int DWMWA_TEXT_COLOR = 36;

            bool isLight = string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
            bool isMonokai = string.Equals(theme, "monokai", StringComparison.OrdinalIgnoreCase);
            bool isMonokaiRed = string.Equals(theme, "monokai-red", StringComparison.OrdinalIgnoreCase);

            int darkMode = isLight ? 0 : 1;
            DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            // COLORREF (0x00BBGGRR): #171814 (monokai-red), #22231E (monokai), #13161E (dark), #F4F6FA (light)
            int captionColor = isMonokaiRed ? 0x00141817 : isMonokai ? 0x001E2322 : isLight ? 0x00FAF6F4 : 0x001E1613;
            DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

            // COLORREF (0x00BBGGRR): #F1F1EB (monokai/monokai-red), #E6EAF2 (dark), #0F172A (light)
            int textColor = (isMonokai || isMonokaiRed) ? 0x00EBF1F1 : isLight ? 0x002A170F : 0x00F2EAE6;
            DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));
        }
        catch
        {
            // Ignore on older Windows versions that do not support DWM caption coloring.
        }
    }

    internal static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (d <= 0.1f)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static Color LerpColor(Color from, Color to, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(from.A + (to.A - from.A) * t),
            (int)(from.R + (to.R - from.R) * t),
            (int)(from.G + (to.G - from.G) * t),
            (int)(from.B + (to.B - from.B) * t));
    }

    internal static void DrawVectorIcon(Graphics g, ModernButtonIcon icon, RectangleF bounds, Color color)
    {
        if (icon == ModernButtonIcon.None) return;

        float cx = bounds.X + bounds.Width / 2f;
        float cy = bounds.Y + bounds.Height / 2f;
        float s = Math.Min(bounds.Width, bounds.Height);

        using var pen = new Pen(color, 1.7f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new SolidBrush(color);

        switch (icon)
        {
            case ModernButtonIcon.Plus:
            {
                float r = s * 0.38f;
                g.DrawLine(pen, cx - r, cy, cx + r, cy);
                g.DrawLine(pen, cx, cy - r, cx, cy + r);
                break;
            }
            case ModernButtonIcon.Trash:
            {
                float w = s * 0.72f;
                float h = s * 0.78f;
                float left = cx - w / 2f;
                float top = cy - h / 2f;
                // Lid line
                g.DrawLine(pen, left - 1f, top + 2.5f, left + w + 1f, top + 2.5f);
                // Handle
                g.DrawLine(pen, cx - 2.2f, top + 0.3f, cx + 2.2f, top + 0.3f);
                // Bin body
                using var bodyPath = new GraphicsPath();
                bodyPath.AddLine(left + 1.2f, top + 2.8f, left + 2.1f, top + h);
                bodyPath.AddLine(left + 2.1f, top + h, left + w - 2.1f, top + h);
                bodyPath.AddLine(left + w - 2.1f, top + h, left + w - 1.2f, top + 2.8f);
                g.DrawPath(pen, bodyPath);
                // Inner vertical lines
                using var thinPen = new Pen(color, 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(thinPen, cx - 1.7f, top + 5.3f, cx - 1.5f, top + h - 2.2f);
                g.DrawLine(thinPen, cx + 1.7f, top + 5.3f, cx + 1.5f, top + h - 2.2f);
                break;
            }
            case ModernButtonIcon.Play:
            {
                float r = s * 0.38f;
                PointF[] pts =
                {
                    new(cx - r * 0.65f + 0.8f, cy - r),
                    new(cx + r * 0.95f + 0.8f, cy),
                    new(cx - r * 0.65f + 0.8f, cy + r)
                };
                g.FillPolygon(brush, pts);
                using var joinPen = new Pen(color, 1.2f) { LineJoin = LineJoin.Round };
                g.DrawPolygon(joinPen, pts);
                break;
            }
            case ModernButtonIcon.Stop:
            {
                float side = s * 0.56f;
                using var path = CreateRoundedRectPath(new RectangleF(cx - side / 2f, cy - side / 2f, side, side), 2.2f);
                g.FillPath(brush, path);
                break;
            }
            case ModernButtonIcon.Sun:
            {
                float r = s * 0.22f;
                g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
                float inner = r + 2.3f;
                float outer = r + 3.8f;
                using var rayPen = new Pen(color, 1.55f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float cos = (float)Math.Cos(angle);
                    float sin = (float)Math.Sin(angle);
                    g.DrawLine(rayPen, cx + cos * inner, cy + sin * inner, cx + cos * outer, cy + sin * outer);
                }
                break;
            }
            case ModernButtonIcon.Moon:
            {
                float r = s * 0.38f;
                using var moonPath = new GraphicsPath();
                moonPath.AddArc(cx - r, cy - r, r * 2f, r * 2f, 45, 250);
                moonPath.AddArc(cx - r * 0.35f, cy - r * 1.05f, r * 1.55f, r * 1.55f, 225, -145);
                moonPath.CloseFigure();
                g.DrawPath(pen, moonPath);
                break;
            }
            case ModernButtonIcon.Database:
            {
                float w = s * 0.72f;
                float h = s * 0.78f;
                float left = cx - w / 2f;
                float top = cy - h / 2f;
                float eh = h * 0.30f;
                g.DrawEllipse(pen, left, top, w, eh);
                g.DrawLine(pen, left, top + eh / 2f, left, top + h - eh / 2f);
                g.DrawLine(pen, left + w, top + eh / 2f, left + w, top + h - eh / 2f);
                g.DrawArc(pen, left, top + h - eh, w, eh, 0, 180);
                g.DrawArc(pen, left, top + h * 0.36f, w, eh, 12, 156);
                break;
            }
            case ModernButtonIcon.Folder:
            {
                float w = s * 0.80f;
                float h = s * 0.66f;
                float left = cx - w / 2f;
                float top = cy - h / 2f;
                using var folderPath = new GraphicsPath();
                folderPath.AddLine(left, top + 2f, left, top + h);
                folderPath.AddLine(left, top + h, left + w, top + h);
                folderPath.AddLine(left + w, top + h, left + w, top + 2.4f);
                folderPath.AddLine(left + w, top + 2.4f, left + w * 0.48f, top + 2.4f);
                folderPath.AddLine(left + w * 0.48f, top + 2.4f, left + w * 0.36f, top);
                folderPath.AddLine(left + w * 0.36f, top, left + 1.2f, top);
                folderPath.CloseFigure();
                g.DrawPath(pen, folderPath);
                break;
            }
            case ModernButtonIcon.Check:
            {
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - s * 0.32f, cy + s * 0.02f),
                    new PointF(cx - s * 0.08f, cy + s * 0.26f),
                    new PointF(cx + s * 0.34f, cy - s * 0.24f)
                });
                break;
            }
            case ModernButtonIcon.Plug:
            {
                float r = s * 0.34f;
                g.DrawEllipse(pen, cx - r, cy - r, r * 2f, r * 2f);
                g.DrawLine(pen, cx, cy - r * 0.45f, cx, cy + r * 0.45f);
                g.DrawLine(pen, cx - r * 0.45f, cy, cx + r * 0.45f, cy);
                break;
            }
            case ModernButtonIcon.Cog:
            {
                float innerR = s * 0.17f;
                float midR = s * 0.31f;
                float outerR = s * 0.45f;
                g.DrawEllipse(pen, cx - innerR, cy - innerR, innerR * 2f, innerR * 2f);
                g.DrawEllipse(pen, cx - midR, cy - midR, midR * 2f, midR * 2f);
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float x1 = cx + (float)Math.Cos(angle) * midR;
                    float y1 = cy + (float)Math.Sin(angle) * midR;
                    float x2 = cx + (float)Math.Cos(angle) * outerR;
                    float y2 = cy + (float)Math.Sin(angle) * outerR;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
                break;
            }
            case ModernButtonIcon.Edit:
            {
                float d = s * 0.34f;
                g.DrawLine(pen, cx - d, cy + d, cx + d * 0.65f, cy - d * 0.65f);
                g.DrawLine(pen, cx - d, cy + d, cx - d * 0.95f, cy + d * 0.45f);
                g.DrawLine(pen, cx - d, cy + d, cx - d * 0.45f, cy + d * 0.95f);
                g.DrawLine(pen, cx + d * 0.35f, cy - d * 0.95f, cx + d * 0.95f, cy - d * 0.35f);
                break;
            }
        }
    }

    internal enum ModernButtonIcon
    {
        None,
        Plus,
        Trash,
        Play,
        Stop,
        Sun,
        Moon,
        Database,
        Folder,
        Check,
        Plug,
        Cog,
        Edit
    }

    private sealed class ConnectionItem(ConnectionProfile profile)
    {
        public ConnectionProfile Profile { get; } = profile;
        public override string ToString() => Profile.DisplayLabel;
    }

    private sealed class ModernStatusPill : Control
    {
        public Color PillBackColor { get; set; } = Color.FromArgb(26, 31, 44);
        public Color PillBorderColor { get; set; } = Color.FromArgb(46, 54, 74);
        public Color DotColor { get; set; } = Color.FromArgb(108, 118, 140);
        public float PulseAlpha { get; set; } = 1f;

        public ModernStatusPill()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
        }

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string Text
        {
            get => base.Text;
            set
            {
                base.Text = value ?? string.Empty;
                UpdateAutoWidth();
                Invalidate();
            }
        }

        private void UpdateAutoWidth()
        {
            Size measured = TextRenderer.MeasureText(Text ?? string.Empty, Font);
            int targetWidth = Math.Clamp(measured.Width + 36, 92, 260);
            if (Width != targetWidth)
            {
                Width = targetWidth;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color parentBg = Parent?.BackColor ?? Color.FromArgb(19, 22, 30);
            if (parentBg == Color.Transparent) parentBg = Parent?.Parent?.BackColor ?? Color.FromArgb(19, 22, 30);
            g.Clear(parentBg);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = CreateRoundedRectPath(rect, Height / 2f - 1f);
            using (var bgBrush = new SolidBrush(PillBackColor))
            {
                g.FillPath(bgBrush, path);
            }
            using (var borderPen = new Pen(PillBorderColor, 1f))
            {
                g.DrawPath(borderPen, path);
            }

            // Status dot with soft outer halo
            float dotSize = 7f;
            float dotX = 11f;
            float dotY = (Height - dotSize) / 2f;
            int haloAlpha = (int)(55 * PulseAlpha);
            using (var haloBrush = new SolidBrush(Color.FromArgb(haloAlpha, DotColor)))
            {
                g.FillEllipse(haloBrush, dotX - 2.5f, dotY - 2.5f, dotSize + 5f, dotSize + 5f);
            }
            using (var dotBrush = new SolidBrush(Color.FromArgb((int)(255 * Math.Clamp(PulseAlpha, 0.4f, 1f)), DotColor)))
            {
                g.FillEllipse(dotBrush, dotX, dotY, dotSize, dotSize);
            }

            var textRect = new Rectangle(24, 0, Width - 32, Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    private sealed class ModernConnectionComboBox : ComboBox
    {
        private const int WM_PAINT = 0x000F;
        private bool _isDark = true;
        private bool _hovered;

        public ModernConnectionComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            ItemHeight = 26;
            MaxDropDownItems = 12;
            Cursor = Cursors.Hand;
        }

        private bool _isMonokai;
        private Color _accentColor = Color.FromArgb(59, 130, 246);

        public void ApplyTheme(bool isDark, Color? accentColor = null, bool isMonokai = false)
        {
            _isDark = isDark;
            _isMonokai = isMonokai;
            if (accentColor.HasValue)
            {
                _accentColor = accentColor.Value;
            }
            BackColor = isMonokai ? Color.FromArgb(43, 44, 38) : isDark ? Color.FromArgb(29, 34, 48) : Color.White;
            ForeColor = isMonokai ? Color.FromArgb(241, 241, 235) : isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42);
            Invalidate();
        }

        private static Color BlendAccent(Color baseColor, Color accent, float amount)
        {
            int r = (int)Math.Round(baseColor.R + (accent.R - baseColor.R) * amount);
            int g = (int)Math.Round(baseColor.G + (accent.G - baseColor.G) * amount);
            int b = (int)Math.Round(baseColor.B + (accent.B - baseColor.B) * amount);
            return Color.FromArgb(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnDropDown(EventArgs e)
        {
            base.OnDropDown(e);
            Invalidate();
        }

        protected override void OnDropDownClosed(EventArgs e)
        {
            base.OnDropDownClosed(e);
            Invalidate();
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color baseBg = _isMonokai ? Color.FromArgb(43, 44, 38) : _isDark ? Color.FromArgb(23, 27, 38) : Color.White;
            Color bg = isSelected
                ? BlendAccent(baseBg, _accentColor, _isDark ? 0.36f : 0.16f)
                : baseBg;
            Color fg = isSelected
                ? (_isDark ? Color.White : Color.FromArgb(15, 23, 42))
                : (_isDark ? Color.FromArgb(224, 230, 242) : Color.FromArgb(30, 41, 59));

            using (var bgBrush = new SolidBrush(bg))
            {
                g.FillRectangle(bgBrush, e.Bounds);
            }

            if (e.Index < 0 || e.Index >= Items.Count)
            {
                return;
            }

            if (Items[e.Index] is ConnectionItem item)
            {
                DrawConnectionBadgeAndLabel(g, item.Profile, e.Bounds, fg, _isDark);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    Items[e.Index]?.ToString() ?? string.Empty,
                    Font,
                    new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height),
                    fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private void DrawConnectionBadgeAndLabel(Graphics g, ConnectionProfile profile, Rectangle bounds, Color textColor, bool dark)
        {
            bool isUdl = profile.Kind == ConnectionKind.OleDbUdl;
            string badgeText = isUdl ? "UDL" : "SQL";
            Color badgeBg = isUdl
                ? (dark ? Color.FromArgb(54, 45, 24) : Color.FromArgb(254, 243, 199))
                : BlendAccent(dark ? Color.FromArgb(23, 27, 38) : Color.White, _accentColor, dark ? 0.22f : 0.14f);
            Color badgeFg = isUdl
                ? (dark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9))
                : (dark ? BlendAccent(_accentColor, Color.White, 0.35f) : _accentColor);

            var badgeRect = new RectangleF(bounds.X + 8, bounds.Y + (bounds.Height - 17) / 2f, 32, 17);
            using (var badgePath = CreateRoundedRectPath(badgeRect, 4.5f))
            using (var badgeBrush = new SolidBrush(badgeBg))
            {
                g.FillPath(badgeBrush, badgePath);
            }

            using var badgeFont = new Font("Segoe UI Semibold", 7.25f, FontStyle.Bold);
            using var badgeFgBrush = new SolidBrush(badgeFg);
            using var badgeFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap
            };
            g.DrawString(badgeText, badgeFont, badgeFgBrush, badgeRect, badgeFormat);

            var labelRect = new RectangleF(bounds.X + 46, bounds.Y, Math.Max(10, bounds.Width - 52), bounds.Height);
            using var labelBrush = new SolidBrush(textColor);
            using var labelFormat = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            g.DrawString(profile.Name, Font, labelBrush, labelRect, labelFormat);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT)
            {
                PaintModernSurface();
            }
        }

        private void PaintModernSurface()
        {
            if (Width <= 0 || Height <= 0) return;

            using var buffer = new Bitmap(Width, Height);
            using (var g = Graphics.FromImage(buffer))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                Color parentBg = Parent?.BackColor ?? (_isDark ? Color.FromArgb(19, 22, 30) : Color.FromArgb(244, 246, 250));
                if (parentBg == Color.Transparent) parentBg = Parent?.Parent?.BackColor ?? parentBg;
                g.Clear(parentBg);

                Color fill = !Enabled
                    ? (_isMonokai ? Color.FromArgb(34, 35, 30) : _isDark ? Color.FromArgb(22, 26, 36) : Color.FromArgb(241, 245, 249))
                    : (_hovered || DroppedDown
                        ? (_isMonokai ? Color.FromArgb(52, 53, 45) : _isDark ? Color.FromArgb(35, 41, 58) : Color.FromArgb(248, 250, 252))
                        : (_isMonokai ? Color.FromArgb(43, 44, 38) : _isDark ? Color.FromArgb(29, 34, 48) : Color.White));

                Color border = (Focused || DroppedDown)
                    ? _accentColor
                    : (_hovered
                        ? (_isMonokai ? Color.FromArgb(95, 94, 78) : _isDark ? Color.FromArgb(78, 90, 118) : Color.FromArgb(148, 163, 184))
                        : (_isMonokai ? Color.FromArgb(74, 73, 60) : _isDark ? Color.FromArgb(53, 61, 82) : Color.FromArgb(203, 213, 225)));

                var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
                using var path = CreateRoundedRectPath(rect, 8f);
                using (var bgBrush = new SolidBrush(fill))
                {
                    g.FillPath(bgBrush, path);
                }
                using (var borderPen = new Pen(border, 1f))
                {
                    g.DrawPath(borderPen, path);
                }

                // Content area (leave space for chevron on right)
                var contentBounds = new Rectangle(0, 0, Width - 26, Height);
                if (SelectedItem is ConnectionItem item)
                {
                    Color textColor = Enabled
                        ? (_isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42))
                        : (_isDark ? Color.FromArgb(110, 120, 140) : Color.FromArgb(148, 163, 184));
                    DrawConnectionBadgeAndLabel(g, item.Profile, contentBounds, textColor, _isDark);
                }
                else
                {
                    Color placeholderColor = _isDark ? Color.FromArgb(120, 130, 152) : Color.FromArgb(148, 163, 184);
                    TextRenderer.DrawText(
                        g,
                        "Select or add a connection...",
                        Font,
                        new Rectangle(10, 0, Width - 34, Height),
                        placeholderColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }

                // Crisp chevron icon
                Color chevronColor = _isDark ? Color.FromArgb(154, 164, 184) : Color.FromArgb(100, 116, 139);
                float cx = Width - 15f;
                float cy = Height / 2f;
                using var chevronPen = new Pen(chevronColor, 1.6f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                g.DrawLines(chevronPen, new[]
                {
                    new PointF(cx - 3.6f, cy - 1.5f),
                    new PointF(cx, cy + 2.2f),
                    new PointF(cx + 3.6f, cy - 1.5f)
                });
            }

            using var screenG = Graphics.FromHwnd(Handle);
            screenG.DrawImageUnscaled(buffer, 0, 0);
        }
    }

    private sealed class ModernToolStripRenderer : ToolStripProfessionalRenderer
    {
        private readonly bool _isDark;
        private readonly bool _isMonokai;
        private readonly Color _accent;

        public ModernToolStripRenderer(bool isDark, bool isMonokai = false, Color? accent = null)
        {
            _isDark = isDark;
            _isMonokai = isMonokai;
            _accent = accent ?? Color.FromArgb(59, 130, 246);
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Color bg = _isMonokai ? Color.FromArgb(43, 44, 38) : _isDark ? Color.FromArgb(23, 27, 38) : Color.White;
            using var brush = new SolidBrush(bg);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Color border = _isMonokai ? Color.FromArgb(74, 73, 60) : _isDark ? Color.FromArgb(53, 61, 82) : Color.FromArgb(203, 213, 225);
            using var pen = new Pen(border, 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            // Keep unified surface background.
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(4, 1, e.Item.Width - 8, e.Item.Height - 2);
            if (e.Item.Selected && e.Item.Enabled)
            {
                Color baseBg = _isMonokai ? Color.FromArgb(43, 44, 38) : _isDark ? Color.FromArgb(23, 27, 38) : Color.White;
                Color hoverBg = Color.FromArgb(
                    (int)(baseBg.R + (_accent.R - baseBg.R) * (_isDark ? 0.34 : 0.16)),
                    (int)(baseBg.G + (_accent.G - baseBg.G) * (_isDark ? 0.34 : 0.16)),
                    (int)(baseBg.B + (_accent.B - baseBg.B) * (_isDark ? 0.34 : 0.16)));
                using var path = CreateRoundedRectPath(rect, 6f);
                using var brush = new SolidBrush(hoverBg);
                g.FillPath(brush, path);
            }

            if (e.Item.Tag is ModernButtonIcon icon)
            {
                Color iconColor = e.Item.Selected
                    ? (_isDark ? Color.White : Color.FromArgb(29, 78, 216))
                    : (_isDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(71, 85, 105));
                var iconBounds = new RectangleF(10, (e.Item.Height - 15) / 2f, 15, 15);
                DrawVectorIcon(g, icon, iconBounds, iconColor);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected
                ? (_isDark ? Color.White : Color.FromArgb(15, 23, 42))
                : (_isDark ? Color.FromArgb(230, 234, 242) : Color.FromArgb(15, 23, 42));
            base.OnRenderItemText(e);
        }
    }

    internal sealed class ModernIconButton : Button
    {
        private bool _hovered;
        private bool _pressed;
        private float _hoverProgress;
        private float _pressProgress;
        private readonly System.Windows.Forms.Timer _animTimer;

        public ModernButtonIcon IconKind { get; set; } = ModernButtonIcon.None;
        public int CornerRadius { get; set; } = 8;
        public Color BorderColor { get; set; } = Color.FromArgb(53, 61, 82);

        public ModernIconButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _animTimer.Tick += (_, _) =>
            {
                float targetHover = _hovered && Enabled ? 1f : 0f;
                float targetPress = _pressed && Enabled ? 1f : 0f;

                _hoverProgress = MoveTowards(_hoverProgress, targetHover, 0.22f);
                _pressProgress = MoveTowards(_pressProgress, targetPress, 0.30f);

                Invalidate();

                if (Math.Abs(_hoverProgress - targetHover) < 0.01f &&
                    Math.Abs(_pressProgress - targetPress) < 0.01f)
                {
                    _hoverProgress = targetHover;
                    _pressProgress = targetPress;
                    _animTimer.Stop();
                }
            };
        }

        private static float MoveTowards(float current, float target, float delta)
        {
            if (Math.Abs(target - current) <= delta) return target;
            return current + Math.Sign(target - current) * delta;
        }

        private void KickAnimation()
        {
            if (!_animTimer.Enabled)
            {
                _animTimer.Start();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            KickAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            KickAnimation();
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            base.OnMouseDown(mevent);
            _pressed = true;
            KickAnimation();
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            base.OnMouseUp(mevent);
            _pressed = false;
            KickAnimation();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled)
            {
                _hovered = false;
                _pressed = false;
                _hoverProgress = 0f;
                _pressProgress = 0f;
                _animTimer.Stop();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color parentBg = Color.FromArgb(19, 22, 30);
            Control? current = Parent;
            while (current is not null)
            {
                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                {
                    parentBg = current.BackColor;
                    break;
                }
                current = current.Parent;
            }
            g.Clear(parentBg);

            Color fill = BackColor;
            Color border = BorderColor;
            if (!Enabled)
            {
                fill = LerpColor(BackColor, parentBg, 0.5f);
                border = LerpColor(BorderColor, parentBg, 0.5f);
            }
            else
            {
                bool lightSurface = BackColor.GetBrightness() > 0.7f;
                Color hoverTarget = lightSurface
                    ? Color.FromArgb(241, 245, 249)
                    : ControlPaint.Light(BackColor, 0.14f);
                Color pressTarget = lightSurface
                    ? Color.FromArgb(226, 232, 240)
                    : ControlPaint.Dark(BackColor, 0.08f);

                fill = LerpColor(fill, hoverTarget, _hoverProgress);
                fill = LerpColor(fill, pressTarget, _pressProgress);

                Color borderHover = lightSurface
                    ? Color.FromArgb(148, 163, 184)
                    : ControlPaint.Light(BorderColor, 0.22f);
                border = LerpColor(border, borderHover, _hoverProgress);
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = CreateRoundedRectPath(rect, CornerRadius);
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }
            using (var pen = new Pen(border, 1f))
            {
                g.DrawPath(pen, path);
            }

            Color contentColor = Enabled ? ForeColor : LerpColor(ForeColor, parentBg, 0.55f);
            bool hasIcon = IconKind != ModernButtonIcon.None;
            bool hasText = !string.IsNullOrEmpty(Text);
            float yOffset = _pressProgress * 0.6f;

            if (hasIcon && hasText)
            {
                float iconSize = 14f;
                float gap = 5f;
                Size textSize = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                float totalW = iconSize + gap + textSize.Width;
                float startX = (Width - totalW) / 2f;

                var iconRect = new RectangleF(startX, (Height - iconSize) / 2f + yOffset, iconSize, iconSize);
                DrawVectorIcon(g, IconKind, iconRect, contentColor);

                var textRect = new Rectangle(
                    (int)Math.Round(startX + iconSize + gap),
                    (int)Math.Round(yOffset),
                    textSize.Width + 4,
                    Height);
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    contentColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            else if (hasIcon)
            {
                float iconSize = 15f;
                var iconRect = new RectangleF(
                    (Width - iconSize) / 2f,
                    (Height - iconSize) / 2f + yOffset,
                    iconSize,
                    iconSize);
                DrawVectorIcon(g, IconKind, iconRect, contentColor);
            }
            else if (hasText)
            {
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    new Rectangle(0, (int)Math.Round(yOffset), Width, Height),
                    contentColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
