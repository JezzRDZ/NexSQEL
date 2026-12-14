using System.Data;
using System.Data.Common;
using System.Data.OleDb;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using LegacySqlClient.Models;
using Microsoft.Data.SqlClient;

namespace LegacySqlClient.Services;

/// <summary>
/// Provides asynchronous connectivity and metadata/query execution for both SQL Server 7.0 (OLE-DB .udl)
/// and modern SQL Server instances (Microsoft.Data.SqlClient).
/// </summary>
public sealed class SqlService
{
    private const string DatabasesQuerySql = "SELECT name FROM master.dbo.sysdatabases ORDER BY name";

    private const string ModernSchemaQuerySql = """
        SELECT SchemaName, TableName, ObjectType, ColumnName, DataType, MaxLength
        FROM (
            SELECT s.name AS SchemaName,
                   o.name AS TableName,
                   CASE
                       WHEN o.type = 'S' OR (o.type = 'U' AND o.is_ms_shipped = 1) THEN 'S'
                       WHEN o.type = 'V' AND o.is_ms_shipped = 1 THEN 'SV'
                       WHEN o.type = 'V' THEN 'V'
                       ELSE 'U'
                   END AS ObjectType,
                   c.name AS ColumnName,
                   t.name AS DataType,
                   CAST(c.max_length AS int) AS MaxLength,
                   c.column_id AS ColOrder
            FROM sys.objects o
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            INNER JOIN sys.columns c ON o.object_id = c.object_id
            INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
            WHERE o.type IN ('U', 'V', 'S')

            UNION ALL

            SELECT s.name AS SchemaName,
                   o.name AS TableName,
                   'P' AS ObjectType,
                   ISNULL(p.name, '') AS ColumnName,
                   ISNULL(t.name, '') AS DataType,
                   CAST(ISNULL(p.max_length, 0) AS int) AS MaxLength,
                   ISNULL(p.parameter_id, 0) AS ColOrder
            FROM sys.objects o
            INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
            LEFT JOIN sys.parameters p ON o.object_id = p.object_id AND p.parameter_id > 0
            LEFT JOIN sys.types t ON p.user_type_id = t.user_type_id
            WHERE o.type = 'P' AND o.is_ms_shipped = 0
        ) q
        ORDER BY SchemaName, TableName, ColOrder
        """;

    private const string LegacySchemaQuerySql = """
        SELECT SchemaName, TableName, ObjectType, ColumnName, DataType, MaxLength
        FROM (
            SELECT ISNULL(USER_NAME(o.uid), 'dbo') AS SchemaName,
                   o.name AS TableName,
                   CASE
                       WHEN o.xtype = 'S' OR (o.xtype = 'U' AND ISNULL(OBJECTPROPERTY(o.id, 'IsMSShipped'), 0) = 1) THEN 'S'
                       WHEN o.xtype = 'V' AND ISNULL(OBJECTPROPERTY(o.id, 'IsMSShipped'), 0) = 1 THEN 'SV'
                       WHEN o.xtype = 'V' THEN 'V'
                       ELSE 'U'
                   END AS ObjectType,
                   c.name AS ColumnName,
                   t.name AS DataType,
                   c.length AS MaxLength,
                   c.colorder AS ColOrder
            FROM sysobjects o
            INNER JOIN syscolumns c ON o.id = c.id
            INNER JOIN systypes t ON c.xusertype = t.xusertype
            WHERE o.xtype IN ('U', 'V', 'S')

            UNION ALL

            SELECT ISNULL(USER_NAME(o.uid), 'dbo') AS SchemaName,
                   o.name AS TableName,
                   'P' AS ObjectType,
                   ISNULL(c.name, '') AS ColumnName,
                   ISNULL(t.name, '') AS DataType,
                   ISNULL(c.length, 0) AS MaxLength,
                   ISNULL(c.colorder, 0) AS ColOrder
            FROM sysobjects o
            LEFT JOIN syscolumns c ON o.id = c.id
            LEFT JOIN systypes t ON c.xusertype = t.xusertype
            WHERE o.xtype = 'P' AND ISNULL(OBJECTPROPERTY(o.id, 'IsMSShipped'), 0) = 0
        ) q
        ORDER BY SchemaName, TableName, ColOrder
        """;

    private readonly object _commandLock = new();
    private DbCommand? _activeCommand;

    public static string BuildConnectionString(string udlPath)
    {
        if (HasUtf16LeBom(udlPath))
        {
            return $"File Name={udlPath};";
        }

        string? initString = TryReadUdlInitString(udlPath);
        return !string.IsNullOrWhiteSpace(initString)
            ? initString
            : $"File Name={udlPath};";
    }

    public static string BuildSqlClientConnectionString(ConnectionProfile profile, string? databaseName = null)
    {
        string? initialCatalog = !string.IsNullOrWhiteSpace(databaseName)
            ? databaseName
            : profile.Database;

        var builder = new SqlConnectionStringBuilder
        {
            DataSource = profile.Server?.Trim() ?? string.Empty,
            IntegratedSecurity = profile.IntegratedSecurity,
            TrustServerCertificate = profile.TrustServerCertificate,
            Encrypt = profile.Encrypt,
            ConnectTimeout = 15
        };

        if (!string.IsNullOrWhiteSpace(initialCatalog))
        {
            builder.InitialCatalog = initialCatalog.Trim();
        }

        if (!profile.IntegratedSecurity)
        {
            builder.UserID = profile.UserId?.Trim() ?? string.Empty;
            builder.Password = profile.Password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    private static bool HasUtf16LeBom(string udlPath)
    {
        try
        {
            Span<byte> bom = stackalloc byte[2];
            using var fs = File.OpenRead(udlPath);
            int read = fs.Read(bom);
            return read == 2 && bom[0] == 0xFF && bom[1] == 0xFE;
        }
        catch
        {
            return false;
        }
    }

    private static string? TryReadUdlInitString(string udlPath)
    {
        try
        {
            byte[] bytes = File.ReadAllBytes(udlPath);
            string content;
            try
            {
                var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                int offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
                content = utf8Strict.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException)
            {
                content = Encoding.Latin1.GetString(bytes);
            }

            using var reader = new StringReader(content);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0 ||
                    trimmed.StartsWith(';') ||
                    trimmed.Equals("[oledb]", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return trimmed;
            }
        }
        catch
        {
            // Fall back to File Name= if reading fails.
        }

        return null;
    }

    public void CancelCurrentQuery()
    {
        DbCommand? cmd;
        lock (_commandLock)
        {
            cmd = _activeCommand;
        }

        if (cmd is null)
        {
            return;
        }

        try
        {
            cmd.Cancel();
        }
        catch
        {
            // Ignore cancellation race if command already completed or disposed.
        }
    }

    private static DbConnection OpenConnection(ConnectionProfile profile, string? databaseName = null)
    {
        if (profile.Kind == ConnectionKind.SqlClient)
        {
            var sqlConnection = new SqlConnection(BuildSqlClientConnectionString(profile, databaseName));
            sqlConnection.Open();
            return sqlConnection;
        }

        if (string.IsNullOrWhiteSpace(profile.UdlPath))
        {
            throw new InvalidOperationException("No se especificó la ruta del archivo .udl.");
        }

        var oleDbConnection = new OleDbConnection(BuildConnectionString(profile.UdlPath));
        oleDbConnection.Open();
        string? targetDb = !string.IsNullOrWhiteSpace(databaseName) ? databaseName : profile.Database;
        if (!string.IsNullOrWhiteSpace(targetDb) &&
            !string.Equals(oleDbConnection.Database, targetDb, StringComparison.OrdinalIgnoreCase))
        {
            oleDbConnection.ChangeDatabase(targetDb);
        }

        return oleDbConnection;
    }

    private static bool IsModernSqlServer(ConnectionProfile profile, DbConnection connection)
    {
        if (profile.Kind == ConnectionKind.SqlClient)
        {
            return true;
        }

        try
        {
            string version = connection.ServerVersion ?? string.Empty;
            int dotIndex = version.IndexOf('.');
            string majorPart = dotIndex > 0 ? version[..dotIndex] : version;
            return int.TryParse(majorPart, out int major) && major >= 9;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(string ServerVersion, string Database)> TestConnectionAsync(
        ConnectionProfile profile,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile);
            ct.ThrowIfCancellationRequested();
            string version = string.Empty;
            try
            {
                version = connection.ServerVersion ?? string.Empty;
            }
            catch
            {
                // Some providers may not expose ServerVersion.
            }

            return (version, connection.Database ?? string.Empty);
        }, ct);
    }

    public async Task<DatabaseListResult> LoadDatabasesAsync(
        ConnectionProfile profile,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile);
            ct.ThrowIfCancellationRequested();

            string currentDb = connection.Database ?? string.Empty;

            using DbCommand command = connection.CreateCommand();
            command.CommandText = DatabasesQuerySql;
            command.CommandTimeout = 30;

            using var registration = ct.Register(() =>
            {
                try { command.Cancel(); } catch { }
            });

            using DbDataReader reader = command.ExecuteReader();
            var databases = new List<string>();
            while (reader.Read())
            {
                ct.ThrowIfCancellationRequested();
                string dbName = (Convert.ToString(reader["name"]) ?? string.Empty).Trim();
                if (dbName.Length > 0)
                {
                    databases.Add(dbName);
                }
            }

            string? canonicalCurrent = databases.FirstOrDefault(
                d => string.Equals(d, currentDb, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(canonicalCurrent))
            {
                currentDb = canonicalCurrent;
            }
            else if (string.IsNullOrWhiteSpace(currentDb) && databases.Count > 0)
            {
                currentDb = databases[0];
            }

            return new DatabaseListResult(databases, currentDb);
        }, ct);
    }

    public async Task<SchemaResult> LoadSchemaAsync(
        ConnectionProfile profile,
        string? databaseName = null,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var sw = Stopwatch.StartNew();

            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            string schemaQuery = IsModernSqlServer(profile, connection)
                ? ModernSchemaQuerySql
                : LegacySchemaQuerySql;

            using DbCommand command = connection.CreateCommand();
            command.CommandText = schemaQuery;
            command.CommandTimeout = 30;

            using var registration = ct.Register(() =>
            {
                try { command.Cancel(); } catch { }
            });

            using DbDataReader reader = command.ExecuteReader();

            var tablesByKey = new Dictionary<string, TableSchema>(StringComparer.OrdinalIgnoreCase);
            var orderedTables = new List<TableSchema>();

            while (reader.Read())
            {
                ct.ThrowIfCancellationRequested();

                string schemaName = (Convert.ToString(reader["SchemaName"]) ?? "dbo").Trim();
                if (schemaName.Length == 0)
                {
                    schemaName = "dbo";
                }

                string tableName = Convert.ToString(reader["TableName"]) ?? string.Empty;
                string objectType = (Convert.ToString(reader["ObjectType"]) ?? "U").Trim();
                string columnName = Convert.ToString(reader["ColumnName"]) ?? string.Empty;
                string dataType = Convert.ToString(reader["DataType"]) ?? string.Empty;
                int maxLength = reader["MaxLength"] == DBNull.Value ? 0 : Convert.ToInt32(reader["MaxLength"]);

                string tableKey = $"{objectType}:{schemaName}:{tableName}";
                if (!tablesByKey.TryGetValue(tableKey, out TableSchema? table))
                {
                    table = new TableSchema(schemaName, tableName, objectType, new List<ColumnSchema>());
                    tablesByKey[tableKey] = table;
                    orderedTables.Add(table);
                }

                if (!string.IsNullOrEmpty(columnName))
                {
                    table.Columns.Add(new ColumnSchema(columnName, dataType, maxLength));
                }
            }

            sw.Stop();
            string activeDb = !string.IsNullOrWhiteSpace(connection.Database)
                ? connection.Database
                : (databaseName ?? string.Empty);
            return new SchemaResult(activeDb, orderedTables, sw.ElapsedMilliseconds);
        }, ct);
    }

    public async Task<QueryResult> ExecuteQueryAsync(
        ConnectionProfile profile,
        string sql,
        string? databaseName = null,
        CancellationToken ct = default,
        IReadOnlyList<ConnectionProfile>? availableConnections = null)
    {
        return await Task.Run(() =>
        {
            var sw = Stopwatch.StartNew();

            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            string effectiveSql = ProcessCrossServerImports(connection, profile, sql, availableConnections, ct);

            using DbCommand command = connection.CreateCommand();
            command.CommandText = effectiveSql;
            command.CommandTimeout = 0;

            lock (_commandLock)
            {
                _activeCommand = command;
            }

            using var registration = ct.Register(() =>
            {
                try { command.Cancel(); } catch { }
            });

            try
            {
                using DbDataReader reader = command.ExecuteReader();
                var resultSets = new List<ResultSetData>();
                int totalRowCount = 0;

                do
                {
                    ct.ThrowIfCancellationRequested();

                    if (reader.FieldCount == 0)
                    {
                        continue;
                    }

                    var columns = new List<QueryColumn>(reader.FieldCount);
                    var usedFields = new HashSet<string>(StringComparer.Ordinal);

                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        string rawName = reader.GetName(i);
                        string displayName = string.IsNullOrEmpty(rawName) ? "(Sin nombre)" : rawName;
                        string field = MakeUniqueFieldName(displayName, usedFields);
                        string typeName = reader.GetFieldType(i)?.Name ?? "Object";
                        columns.Add(new QueryColumn(displayName, field, typeName));
                    }

                    const int MaxRowsPerResultSet = 1_000;
                    var rows = new List<Dictionary<string, object?>>();
                    int resultSetRowCount = 0;
                    while (reader.Read())
                    {
                        ct.ThrowIfCancellationRequested();
                        resultSetRowCount++;

                        if (rows.Count < MaxRowsPerResultSet)
                        {
                            var rowDict = new Dictionary<string, object?>(columns.Count);
                            for (int i = 0; i < columns.Count; i++)
                            {
                                object? val = reader.IsDBNull(i) ? DBNull.Value : reader.GetValue(i);
                                rowDict[columns[i].Field] = SanitizeCellValue(val);
                            }
                            rows.Add(rowDict);
                        }
                    }

                    totalRowCount += resultSetRowCount;
                    resultSets.Add(new ResultSetData(resultSets.Count + 1, columns, rows, resultSetRowCount));
                }
                while (reader.NextResult());

                int affected = reader.RecordsAffected;

                sw.Stop();
                bool isNonQuery = resultSets.Count == 0;
                return new QueryResult(
                    resultSets,
                    totalRowCount,
                    affected,
                    sw.ElapsedMilliseconds,
                    isNonQuery);
            }
            finally
            {
                lock (_commandLock)
                {
                    if (ReferenceEquals(_activeCommand, command))
                    {
                        _activeCommand = null;
                    }
                }
            }
        }, ct);
    }

    public async Task<(List<QueryColumn> Columns, List<object?[]> Rows)> ExecuteAllRowsCompactAsync(
        ConnectionProfile profile,
        string sql,
        string? databaseName,
        int resultSetIndex,
        CancellationToken ct = default,
        IReadOnlyList<ConnectionProfile>? availableConnections = null)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            string effectiveSql = ProcessCrossServerImports(connection, profile, sql, availableConnections, ct);

            using DbCommand command = connection.CreateCommand();
            command.CommandText = effectiveSql;
            command.CommandTimeout = 0;

            lock (_commandLock)
            {
                _activeCommand = command;
            }

            using var registration = ct.Register(() =>
            {
                try { command.Cancel(); } catch { }
            });

            try
            {
                using DbDataReader reader = command.ExecuteReader();
                int currentResultSet = 0;

                do
                {
                    ct.ThrowIfCancellationRequested();
                    if (reader.FieldCount == 0)
                    {
                        continue;
                    }

                    currentResultSet++;
                    if (currentResultSet < resultSetIndex)
                    {
                        continue;
                    }

                    var columns = new List<QueryColumn>(reader.FieldCount);
                    var usedFields = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        string rawName = reader.GetName(i);
                        string displayName = string.IsNullOrEmpty(rawName) ? "(Sin nombre)" : rawName;
                        string field = MakeUniqueFieldName(displayName, usedFields);
                        string typeName = reader.GetFieldType(i)?.Name ?? "Object";
                        columns.Add(new QueryColumn(displayName, field, typeName));
                    }

                    var rows = new List<object?[]>();
                    int colCount = columns.Count;
                    while (reader.Read())
                    {
                        ct.ThrowIfCancellationRequested();
                        var row = new object?[colCount];
                        for (int i = 0; i < colCount; i++)
                        {
                            row[i] = reader.IsDBNull(i) ? null : SanitizeCellValue(reader.GetValue(i));
                        }
                        rows.Add(row);
                    }

                    return (columns, rows);
                }
                while (reader.NextResult());

                return (new List<QueryColumn>(), new List<object?[]>());
            }
            finally
            {
                lock (_commandLock)
                {
                    if (ReferenceEquals(_activeCommand, command))
                    {
                        _activeCommand = null;
                    }
                }
            }
        }, ct);
    }

    public async Task<int> ExportAllRowsToCsvAsync(
        ConnectionProfile profile,
        string sql,
        string? databaseName,
        int resultSetIndex,
        string filePath,
        CancellationToken ct = default,
        IReadOnlyList<ConnectionProfile>? availableConnections = null)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            string effectiveSql = ProcessCrossServerImports(connection, profile, sql, availableConnections, ct);

            using DbCommand command = connection.CreateCommand();
            command.CommandText = effectiveSql;
            command.CommandTimeout = 0;

            lock (_commandLock)
            {
                _activeCommand = command;
            }

            using var registration = ct.Register(() =>
            {
                try { command.Cancel(); } catch { }
            });

            try
            {
                using DbDataReader reader = command.ExecuteReader();
                int currentResultSet = 0;

                do
                {
                    ct.ThrowIfCancellationRequested();
                    if (reader.FieldCount == 0)
                    {
                        continue;
                    }

                    currentResultSet++;
                    if (currentResultSet < resultSetIndex)
                    {
                        continue;
                    }

                    using var writer = new StreamWriter(filePath, false, new UTF8Encoding(true));
                    int colCount = reader.FieldCount;
                    var headers = new string[colCount];
                    for (int i = 0; i < colCount; i++)
                    {
                        string rawName = reader.GetName(i);
                        headers[i] = EscapeCsvField(string.IsNullOrEmpty(rawName) ? "(Sin nombre)" : rawName);
                    }
                    writer.WriteLine(string.Join(",", headers));

                    int rowCount = 0;
                    var cells = new string[colCount];
                    while (reader.Read())
                    {
                        ct.ThrowIfCancellationRequested();
                        for (int i = 0; i < colCount; i++)
                        {
                            object? val = reader.IsDBNull(i) ? null : SanitizeCellValue(reader.GetValue(i));
                            cells[i] = EscapeCsvField(val?.ToString() ?? string.Empty);
                        }
                        writer.WriteLine(string.Join(",", cells));
                        rowCount++;
                    }

                    return rowCount;
                }
                while (reader.NextResult());

                return 0;
            }
            finally
            {
                lock (_commandLock)
                {
                    if (ReferenceEquals(_activeCommand, command))
                    {
                        _activeCommand = null;
                    }
                }
            }
        }, ct);
    }

    private static string EscapeCsvField(string value)
    {
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }

    public async Task<string> GetServerVersionAsync(
        ConnectionProfile profile,
        string? databaseName = null,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT @@VERSION";
            command.CommandTimeout = 10;
            object? result = command.ExecuteScalar();
            string raw = result?.ToString() ?? string.Empty;
            int nl = raw.IndexOfAny(new[] { '\r', '\n' });
            return nl > 0 ? raw[..nl].Trim() : raw.Trim();
        }, ct);
    }

    public async Task<List<LinkedServerInfo>> LoadLinkedServersAsync(
        ConnectionProfile profile,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var list = new List<LinkedServerInfo>();
            using DbConnection connection = OpenConnection(profile);
            ct.ThrowIfCancellationRequested();

            using DbCommand command = connection.CreateCommand();
            command.CommandText = "EXEC sp_linkedservers";
            command.CommandTimeout = 15;

            using DbDataReader reader = command.ExecuteReader();
            int nameIdx = -1, provIdx = -1, dsIdx = -1, catIdx = -1;
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string col = reader.GetName(i);
                if (col.Equals("SRV_NAME", StringComparison.OrdinalIgnoreCase)) nameIdx = i;
                else if (col.Equals("SRV_PROVIDERNAME", StringComparison.OrdinalIgnoreCase)) provIdx = i;
                else if (col.Equals("SRV_DATASOURCE", StringComparison.OrdinalIgnoreCase)) dsIdx = i;
                else if (col.Equals("SRV_CAT", StringComparison.OrdinalIgnoreCase)) catIdx = i;
            }

            while (reader.Read())
            {
                ct.ThrowIfCancellationRequested();
                string name = nameIdx >= 0 && !reader.IsDBNull(nameIdx) ? reader.GetValue(nameIdx)?.ToString()?.Trim() ?? string.Empty : string.Empty;
                if (string.IsNullOrWhiteSpace(name)) continue;

                string provider = provIdx >= 0 && !reader.IsDBNull(provIdx) ? reader.GetValue(provIdx)?.ToString()?.Trim() ?? string.Empty : string.Empty;
                string dataSource = dsIdx >= 0 && !reader.IsDBNull(dsIdx) ? reader.GetValue(dsIdx)?.ToString()?.Trim() ?? string.Empty : string.Empty;
                string catalog = catIdx >= 0 && !reader.IsDBNull(catIdx) ? reader.GetValue(catIdx)?.ToString()?.Trim() ?? string.Empty : string.Empty;
                list.Add(new LinkedServerInfo(name, provider, dataSource, catalog));
            }

            return list;
        }, ct);
    }

    public async Task AddLinkedServerAsync(
        ConnectionProfile profile,
        string serverName,
        string provider,
        string dataSource,
        string? catalog,
        string? remoteUser,
        string? remotePassword,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, "master");
            ct.ThrowIfCancellationRequested();

            static string Q(string s) => $"N'{s.Replace("'", "''")}'";

            var sb = new StringBuilder();
            sb.Append($"EXEC sp_addlinkedserver @server = {Q(serverName)}, @srvproduct = N'', @provider = {Q(provider)}, @datasrc = {Q(dataSource)}");
            if (!string.IsNullOrWhiteSpace(catalog))
            {
                sb.Append($", @catalog = {Q(catalog)}");
            }
            sb.AppendLine(";");

            if (!string.IsNullOrWhiteSpace(remoteUser))
            {
                sb.AppendLine($"EXEC sp_addlinkedsrvlogin @rmtsrvname = {Q(serverName)}, @useself = N'FALSE', @rmtuser = {Q(remoteUser)}, @rmtpassword = {Q(remotePassword ?? string.Empty)};");
            }
            else
            {
                sb.AppendLine($"EXEC sp_addlinkedsrvlogin @rmtsrvname = {Q(serverName)}, @useself = N'TRUE';");
            }

            using DbCommand command = connection.CreateCommand();
            command.CommandText = sb.ToString();
            command.CommandTimeout = 30;
            command.ExecuteNonQuery();
        }, ct);
    }

    public async Task DropLinkedServerAsync(
        ConnectionProfile profile,
        string serverName,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, "master");
            ct.ThrowIfCancellationRequested();

            using DbCommand command = connection.CreateCommand();
            command.CommandText = $"EXEC sp_dropserver @server = N'{serverName.Replace("'", "''")}', @droplogins = 'droplogins';";
            command.CommandTimeout = 30;
            command.ExecuteNonQuery();
        }, ct);
    }

    public async Task<List<object>> LoadLinkedServerTablesAsync(
        ConnectionProfile profile,
        string linkedServerName,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var list = new List<object>();
            using DbConnection connection = OpenConnection(profile);
            ct.ThrowIfCancellationRequested();

            using DbCommand command = connection.CreateCommand();
            command.CommandText = $"EXEC sp_tables_ex @table_server = N'{linkedServerName.Replace("'", "''")}', @table_type = N'''TABLE'',''VIEW'''";
            command.CommandTimeout = 20;

            using DbDataReader reader = command.ExecuteReader();
            int catIdx = -1, schIdx = -1, nameIdx = -1, typeIdx = -1;
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string col = reader.GetName(i);
                if (col.Equals("TABLE_CAT", StringComparison.OrdinalIgnoreCase)) catIdx = i;
                else if (col.Equals("TABLE_SCHEM", StringComparison.OrdinalIgnoreCase)) schIdx = i;
                else if (col.Equals("TABLE_NAME", StringComparison.OrdinalIgnoreCase)) nameIdx = i;
                else if (col.Equals("TABLE_TYPE", StringComparison.OrdinalIgnoreCase)) typeIdx = i;
            }

            while (reader.Read() && list.Count < 400)
            {
                ct.ThrowIfCancellationRequested();
                string name = nameIdx >= 0 && !reader.IsDBNull(nameIdx) ? reader.GetValue(nameIdx)?.ToString()?.Trim() ?? "" : "";
                if (string.IsNullOrWhiteSpace(name)) continue;

                string cat = catIdx >= 0 && !reader.IsDBNull(catIdx) ? reader.GetValue(catIdx)?.ToString()?.Trim() ?? "" : "";
                string sch = schIdx >= 0 && !reader.IsDBNull(schIdx) ? reader.GetValue(schIdx)?.ToString()?.Trim() ?? "dbo" : "dbo";
                if (string.IsNullOrWhiteSpace(sch)) sch = "dbo";
                string type = typeIdx >= 0 && !reader.IsDBNull(typeIdx) ? reader.GetValue(typeIdx)?.ToString()?.Trim() ?? "TABLE" : "TABLE";

                list.Add(new { catalog = cat, schema = sch, name, tableType = type });
            }

            return list;
        }, ct);
    }

    private sealed record CachedImportEntry(DataTable Table, DateTime ExpiresAtUtc);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, CachedImportEntry> ImportCache = new();

    public static void ClearImportCache() => ImportCache.Clear();

    private static string ProcessCrossServerImports(
        DbConnection targetConnection,
        ConnectionProfile targetProfile,
        string sql,
        IReadOnlyList<ConnectionProfile>? availableConnections,
        CancellationToken ct)
    {
        if (availableConnections is null || !sql.Contains("@import", StringComparison.OrdinalIgnoreCase))
        {
            return sql;
        }

        var regex = new System.Text.RegularExpressions.Regex(
            @"^\s*--\s*@import\s+(#[A-Za-z0-9_]+)\s+FROM\s+\[([^\]]+)\](?:\s+\[([^\]]+)\])?(?:\s+CACHE\s+(\d+)\s*([smhSMH]))?\s*\r?\n([\s\S]*?)^\s*--\s*@endimport\s*$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Multiline);

        var matches = regex.Matches(sql);
        if (matches.Count == 0)
        {
            return sql;
        }

        bool targetIsModern = IsModernSqlServer(targetProfile, targetConnection);

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            ct.ThrowIfCancellationRequested();
            string tempTable = match.Groups[1].Value.Trim();
            string connAlias = match.Groups[2].Value.Trim();
            string? remoteDb = match.Groups[3].Success ? match.Groups[3].Value.Trim() : null;

            TimeSpan? cacheTtl = null;
            if (match.Groups[4].Success && int.TryParse(match.Groups[4].Value, out int cacheAmt) && cacheAmt > 0)
            {
                char unit = char.ToLowerInvariant(match.Groups[5].Value[0]);
                cacheTtl = unit switch
                {
                    's' => TimeSpan.FromSeconds(cacheAmt),
                    'h' => TimeSpan.FromHours(cacheAmt),
                    _ => TimeSpan.FromMinutes(cacheAmt)
                };
            }

            string rawRemoteSql = match.Groups[6].Value;

            // Strip optional leading "--" from each line inside the import block
            string remoteSql = string.Join(Environment.NewLine,
                rawRemoteSql.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                    .Select(line =>
                    {
                        string trimmed = line.TrimStart();
                        return trimmed.StartsWith("--", StringComparison.Ordinal) ? trimmed[2..].TrimStart() : line;
                    })).Trim();

            ConnectionProfile? sourceProfile = availableConnections.FirstOrDefault(
                c => string.Equals(c.Name, connAlias, StringComparison.OrdinalIgnoreCase));
            if (sourceProfile is null)
            {
                throw new InvalidOperationException($"Cross-server @import: connection alias '[{connAlias}]' not found in saved connections.");
            }

            string cacheKey = $"{sourceProfile.Id}|{remoteDb ?? string.Empty}|{remoteSql}";
            DataTable? dt = null;

            if (cacheTtl.HasValue &&
                ImportCache.TryGetValue(cacheKey, out CachedImportEntry? cached) &&
                cached.ExpiresAtUtc > DateTime.UtcNow)
            {
                dt = cached.Table;
            }

            if (dt is null)
            {
                using DbConnection sourceConn = OpenConnection(sourceProfile, remoteDb);
                using DbCommand sourceCmd = sourceConn.CreateCommand();
                sourceCmd.CommandText = remoteSql;
                sourceCmd.CommandTimeout = 0;

                using DbDataReader reader = sourceCmd.ExecuteReader();
                if (reader.FieldCount == 0)
                {
                    continue;
                }

                dt = new DataTable();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    string colName = string.IsNullOrWhiteSpace(reader.GetName(i)) ? $"Col{i + 1}" : reader.GetName(i);
                    Type colType = reader.GetFieldType(i) ?? typeof(string);
                    dt.Columns.Add(colName, colType);
                }

                while (reader.Read())
                {
                    ct.ThrowIfCancellationRequested();
                    var values = new object[reader.FieldCount];
                    reader.GetValues(values);
                    dt.Rows.Add(values);
                }

                if (cacheTtl.HasValue)
                {
                    ImportCache[cacheKey] = new CachedImportEntry(dt, DateTime.UtcNow.Add(cacheTtl.Value));
                }
            }

            var colDefs = new List<string>(dt.Columns.Count);
            var colNames = new List<string>(dt.Columns.Count);
            foreach (DataColumn col in dt.Columns)
            {
                string escaped = $"[{col.ColumnName.Replace("]", "]]")}]";
                colNames.Add(escaped);
                colDefs.Add($"{escaped} {MapClrTypeToSqlType(col.DataType, targetIsModern)} NULL");
            }

            // Create temp table on target connection
            using (DbCommand createCmd = targetConnection.CreateCommand())
            {
                createCmd.CommandText = $"IF OBJECT_ID('tempdb..{tempTable}') IS NOT NULL DROP TABLE {tempTable}; CREATE TABLE {tempTable} ({string.Join(", ", colDefs)});";
                createCmd.ExecuteNonQuery();
            }

            if (targetConnection is SqlConnection targetSqlConn)
            {
                if (dt.Rows.Count > 0)
                {
                    using var bulk = new SqlBulkCopy(targetSqlConn)
                    {
                        DestinationTableName = tempTable,
                        BulkCopyTimeout = 0
                    };
                    bulk.WriteToServer(dt);
                }
            }
            else
            {
                string colsJoined = string.Join(", ", colNames);
                var batch = new StringBuilder();
                int batchCount = 0;

                void FlushBatch()
                {
                    if (batchCount == 0) return;
                    using DbCommand insCmd = targetConnection.CreateCommand();
                    insCmd.CommandText = batch.ToString();
                    insCmd.CommandTimeout = 0;
                    insCmd.ExecuteNonQuery();
                    batch.Clear();
                    batchCount = 0;
                }

                foreach (DataRow row in dt.Rows)
                {
                    ct.ThrowIfCancellationRequested();
                    var vals = new string[dt.Columns.Count];
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        object val = row[i];
                        vals[i] = val is null || val == DBNull.Value ? "NULL" : FormatSqlLiteral(val);
                    }
                    batch.AppendLine($"INSERT INTO {tempTable} ({colsJoined}) VALUES ({string.Join(", ", vals)});");
                    batchCount++;
                    if (batchCount >= 100) FlushBatch();
                }
                FlushBatch();
            }
        }

        return regex.Replace(sql, string.Empty).Trim();
    }

    private static string MapClrTypeToSqlType(Type type, bool isModern)
    {
        if (type == typeof(int)) return "INT";
        if (type == typeof(long)) return "BIGINT";
        if (type == typeof(short)) return "SMALLINT";
        if (type == typeof(byte)) return "TINYINT";
        if (type == typeof(bool)) return "BIT";
        if (type == typeof(decimal)) return "DECIMAL(18, 4)";
        if (type == typeof(double) || type == typeof(float)) return "FLOAT";
        if (type == typeof(DateTime)) return "DATETIME";
        if (type == typeof(Guid)) return "UNIQUEIDENTIFIER";
        return isModern ? "NVARCHAR(MAX)" : "VARCHAR(4000)";
    }

    private static string FormatSqlLiteral(object val)
    {
        return val switch
        {
            bool b => b ? "1" : "0",
            byte or short or int or long or float or double or decimal => Convert.ToString(val, System.Globalization.CultureInfo.InvariantCulture) ?? "NULL",
            DateTime dt => $"'{dt:yyyy-MM-ddTHH:mm:ss.fff}'",
            _ => $"'{val.ToString()!.Replace("'", "''")}'"
        };
    }

    public static List<OleDbErrorDetail> ExtractOleDbErrors(OleDbException ex)
    {
        var list = new List<OleDbErrorDetail>(ex.Errors.Count);
        foreach (OleDbError err in ex.Errors)
        {
            list.Add(new OleDbErrorDetail(
                err.Message,
                err.SQLState ?? string.Empty,
                err.NativeError,
                err.Source ?? string.Empty));
        }

        if (list.Count == 0)
        {
            list.Add(new OleDbErrorDetail(ex.Message, string.Empty, ex.ErrorCode, ex.Source ?? string.Empty));
        }

        return list;
    }

    public static List<OleDbErrorDetail> ExtractSqlErrors(SqlException ex)
    {
        var list = new List<OleDbErrorDetail>(ex.Errors.Count);
        foreach (SqlError err in ex.Errors)
        {
            list.Add(new OleDbErrorDetail(
                err.Message,
                $"Class {err.Class}, State {err.State}, Line {err.LineNumber}",
                err.Number,
                err.Source ?? "Microsoft.Data.SqlClient"));
        }

        if (list.Count == 0)
        {
            list.Add(new OleDbErrorDetail(ex.Message, string.Empty, ex.Number, ex.Source ?? "Microsoft.Data.SqlClient"));
        }

        return list;
    }

    private static string MakeUniqueFieldName(string baseName, HashSet<string> usedFields)
    {
        string candidate = baseName;
        int suffix = 2;
        while (!usedFields.Add(candidate))
        {
            candidate = $"{baseName}_{suffix}";
            suffix++;
        }
        return candidate;
    }

    private static object? SanitizeCellValue(object? val)
    {
        if (val is null || val == DBNull.Value)
        {
            return null;
        }

        return val switch
        {
            byte[] bytes => "0x" + Convert.ToHexString(bytes),
            DateTime dt => dt.TimeOfDay == TimeSpan.Zero
                ? dt.ToString("yyyy-MM-dd")
                : dt.ToString("yyyy-MM-dd HH:mm:ss"),
            DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss zzz"),
            TimeSpan ts => ts.ToString(),
            double d when double.IsNaN(d) || double.IsInfinity(d) => d.ToString(),
            float f when float.IsNaN(f) || float.IsInfinity(f) => f.ToString(),
            Guid g => g.ToString(),
            _ => val
        };
    }

    public async Task<TableEditMetadata> GetTableEditMetadataAsync(
        ConnectionProfile profile,
        string? databaseName,
        string schemaName,
        string tableName,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            string safeSchema = string.IsNullOrWhiteSpace(schemaName) ? "dbo" : schemaName.Trim();
            string safeTable = tableName.Trim();
            string escSchema = safeSchema.Replace("'", "''");
            string escTable = safeTable.Replace("'", "''");

            var pks = new List<string>();
            var identities = new List<string>();

            // Primary keys (compatible with SQL Server 7.0 through 2022+)
            try
            {
                using DbCommand pkCmd = connection.CreateCommand();
                pkCmd.CommandText = $@"
SELECT kcu.COLUMN_NAME
FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kcu
    ON tc.CONSTRAINT_NAME = kcu.CONSTRAINT_NAME
   AND tc.TABLE_NAME = kcu.TABLE_NAME
   AND tc.TABLE_SCHEMA = kcu.TABLE_SCHEMA
WHERE tc.CONSTRAINT_TYPE = 'PRIMARY KEY'
  AND tc.TABLE_SCHEMA = '{escSchema}'
  AND tc.TABLE_NAME = '{escTable}'
ORDER BY kcu.ORDINAL_POSITION";
                using DbDataReader reader = pkCmd.ExecuteReader();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        pks.Add(reader.GetString(0));
                    }
                }
            }
            catch
            {
                // Fallback for very old SQL 7 schemas if INFORMATION_SCHEMA fails
            }

            // Identity / computed / timestamp columns (compatible with SQL Server 7.0+)
            try
            {
                using DbCommand idCmd = connection.CreateCommand();
                idCmd.CommandText = $@"
SELECT c.name
FROM syscolumns c
INNER JOIN sysobjects o ON c.id = o.id
WHERE o.name = '{escTable}'
  AND (COLUMNPROPERTY(o.id, c.name, 'IsIdentity') = 1
       OR COLUMNPROPERTY(o.id, c.name, 'IsComputed') = 1
       OR c.xtype = 189)";
                using DbDataReader reader = idCmd.ExecuteReader();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        identities.Add(reader.GetString(0));
                    }
                }
            }
            catch
            {
                // Ignore if metadata query fails
            }

            return new TableEditMetadata(safeSchema, safeTable, pks, identities);
        }, ct);
    }

    public async Task<TableEditResult> ApplyTableEditsAsync(
        ConnectionProfile profile,
        string? databaseName,
        TableEditRequest request,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            if (string.IsNullOrWhiteSpace(request.TableName) || request.Changes.Count == 0)
            {
                return new TableEditResult(true, 0, null);
            }

            using DbConnection connection = OpenConnection(profile, databaseName);
            ct.ThrowIfCancellationRequested();

            bool isSqlClient = connection is SqlConnection;
            string safeSchema = string.IsNullOrWhiteSpace(request.SchemaName) ? "dbo" : request.SchemaName.Trim();
            string qualifiedTable = $"[{safeSchema.Replace("]", "]]")}].[{request.TableName.Replace("]", "]]")}]";
            var identitySet = new HashSet<string>(request.IdentityColumns ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            var pkList = request.PrimaryKeys ?? new List<string>();

            using DbTransaction tx = connection.BeginTransaction();
            int totalAffected = 0;

            try
            {
                foreach (TableEditRowChange change in request.Changes)
                {
                    ct.ThrowIfCancellationRequested();
                    string action = (change.Action ?? string.Empty).Trim().ToLowerInvariant();
                    using DbCommand cmd = connection.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandTimeout = 0;
                    int paramIdx = 0;

                    string AddParam(object? val)
                    {
                        DbParameter p = cmd.CreateParameter();
                        string pName = isSqlClient ? $"@p{paramIdx}" : $"?";
                        p.ParameterName = isSqlClient ? pName : $"p{paramIdx}";
                        p.Value = val ?? DBNull.Value;
                        cmd.Parameters.Add(p);
                        paramIdx++;
                        return pName;
                    }

                    if (action == "insert")
                    {
                        var cols = new List<string>();
                        var vals = new List<string>();
                        foreach (var kv in change.NewValues)
                        {
                            if (identitySet.Contains(kv.Key)) continue;
                            cols.Add($"[{kv.Key.Replace("]", "]]")}]");
                            vals.Add(AddParam(ConvertJsonElement(kv.Value)));
                        }
                        if (cols.Count == 0) continue;
                        cmd.CommandText = $"INSERT INTO {qualifiedTable} ({string.Join(", ", cols)}) VALUES ({string.Join(", ", vals)});";
                        totalAffected += cmd.ExecuteNonQuery();
                    }
                    else if (action == "update")
                    {
                        var setClauses = new List<string>();
                        foreach (var kv in change.NewValues)
                        {
                            if (identitySet.Contains(kv.Key)) continue;
                            string colEsc = $"[{kv.Key.Replace("]", "]]")}]";
                            setClauses.Add($"{colEsc} = {AddParam(ConvertJsonElement(kv.Value))}");
                        }
                        if (setClauses.Count == 0) continue;

                        string whereClause = BuildWhereClause(pkList, change.OriginalValues, AddParam);
                        string prefix = pkList.Count == 0 ? "SET ROWCOUNT 1; " : string.Empty;
                        string suffix = pkList.Count == 0 ? "; SET ROWCOUNT 0;" : ";";
                        cmd.CommandText = $"{prefix}UPDATE {qualifiedTable} SET {string.Join(", ", setClauses)} WHERE {whereClause}{suffix}";
                        totalAffected += cmd.ExecuteNonQuery();
                    }
                    else if (action == "delete")
                    {
                        string whereClause = BuildWhereClause(pkList, change.OriginalValues, AddParam);
                        string prefix = pkList.Count == 0 ? "SET ROWCOUNT 1; " : string.Empty;
                        string suffix = pkList.Count == 0 ? "; SET ROWCOUNT 0;" : ";";
                        cmd.CommandText = $"{prefix}DELETE FROM {qualifiedTable} WHERE {whereClause}{suffix}";
                        totalAffected += cmd.ExecuteNonQuery();
                    }
                }

                tx.Commit();
                return new TableEditResult(true, totalAffected, null);
            }
            catch (Exception ex)
            {
                try { tx.Rollback(); } catch { /* ignore rollback error */ }
                return new TableEditResult(false, 0, ex.Message);
            }
        }, ct);
    }

    private static string BuildWhereClause(
        List<string> pkList,
        Dictionary<string, JsonElement> originalValues,
        Func<object?, string> addParam)
    {
        var keys = pkList.Count > 0
            ? pkList.Where(k => originalValues.ContainsKey(k)).ToList()
            : originalValues.Keys.ToList();

        if (keys.Count == 0)
        {
            throw new InvalidOperationException("Cannot build WHERE clause: no key or original values provided.");
        }

        var parts = new List<string>(keys.Count);
        foreach (string key in keys)
        {
            string colEsc = $"[{key.Replace("]", "]]")}]";
            object? val = ConvertJsonElement(originalValues[key]);
            if (val is null || val == DBNull.Value)
            {
                parts.Add($"{colEsc} IS NULL");
            }
            else
            {
                parts.Add($"{colEsc} = {addParam(val)}");
            }
        }
        return string.Join(" AND ", parts);
    }

    private static object? ConvertJsonElement(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number => el.TryGetInt64(out long l) ? l : el.GetDecimal(),
            JsonValueKind.String => el.GetString(),
            _ => el.GetRawText()
        };
    }

    public async Task<string> GetObjectDefinitionAsync(
        ConnectionProfile profile,
        string? databaseName,
        string schemaName,
        string objectName,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            using DbConnection connection = OpenConnection(profile, databaseName);
            string safeSchema = string.IsNullOrWhiteSpace(schemaName) ? "dbo" : schemaName.Trim();
            string safeName = objectName.Trim();
            string escapedFull = $"[{safeSchema.Replace("]", "]]")}].[{safeName.Replace("]", "]]")}]";

            string? definition = null;

            if (profile.Kind == ConnectionKind.SqlClient)
            {
                try
                {
                    using DbCommand cmd = connection.CreateCommand();
                    cmd.CommandText = $"SELECT OBJECT_DEFINITION(OBJECT_ID(N'{escapedFull.Replace("'", "''")}'))";
                    cmd.CommandTimeout = 30;
                    object? val = cmd.ExecuteScalar();
                    if (val is not null && val != DBNull.Value)
                    {
                        definition = Convert.ToString(val);
                    }
                }
                catch
                {
                    // Fall through to legacy syscomments query
                }
            }

            if (string.IsNullOrWhiteSpace(definition))
            {
                using DbCommand cmd = connection.CreateCommand();
                cmd.CommandText = $"""
                    SELECT c.text
                    FROM syscomments c
                    INNER JOIN sysobjects o ON c.id = o.id
                    WHERE o.name = N'{safeName.Replace("'", "''")}'
                      AND ISNULL(USER_NAME(o.uid), 'dbo') = N'{safeSchema.Replace("'", "''")}'
                    ORDER BY c.colid
                    """;
                cmd.CommandTimeout = 30;

                using DbDataReader reader = cmd.ExecuteReader();
                var sb = new StringBuilder();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        sb.Append(reader.GetString(0));
                    }
                }
                definition = sb.ToString();
            }

            if (string.IsNullOrWhiteSpace(definition))
            {
                throw new InvalidOperationException($"Could not retrieve definition for {escapedFull}. It may be encrypted or you may lack permissions.");
            }

            // Convert leading CREATE PROC/PROCEDURE to ALTER so it can be edited and executed directly
            var regex = new System.Text.RegularExpressions.Regex(@"\bCREATE(\s+(?:PROC|PROCEDURE)\b)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            definition = regex.Replace(definition, "ALTER$1", 1);

            return definition;
        }, ct);
    }

    public async Task<(string SchemaName, string ObjectName, string ObjectType, string Sql)> GetAnyObjectDefinitionAsync(
        ConnectionProfile profile,
        string? databaseName,
        string identifier,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            string raw = (identifier ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                throw new InvalidOperationException("No SQL object identifier specified.");
            }

            // Split schema.name or db.schema.name (strip brackets)
            var parts = raw.Split('.', StringSplitOptions.RemoveEmptyEntries)
                           .Select(p => p.Trim().Trim('[', ']'))
                           .Where(p => p.Length > 0)
                           .ToList();
            if (parts.Count == 0)
            {
                throw new InvalidOperationException("Invalid SQL object identifier.");
            }

            string? targetSchema = parts.Count >= 2 ? parts[^2] : null;
            string targetName = parts[^1];

            using DbConnection connection = OpenConnection(profile, databaseName);

            string resolvedSchema = targetSchema ?? "dbo";
            string resolvedName = targetName;
            string resolvedType = string.Empty;
            int? objectId = null;

            bool isModern = profile.Kind == ConnectionKind.SqlClient;
            if (isModern)
            {
                try
                {
                    using DbCommand findCmd = connection.CreateCommand();
                    findCmd.CommandTimeout = 30;
                    string schemaFilter = targetSchema is not null
                        ? $"AND s.name = N'{targetSchema.Replace("'", "''")}'"
                        : string.Empty;
                    findCmd.CommandText = $"""
                        SELECT TOP 1 o.object_id, s.name AS SchemaName, o.name AS ObjectName, RTRIM(o.type) AS ObjType
                        FROM sys.objects o
                        INNER JOIN sys.schemas s ON o.schema_id = s.schema_id
                        WHERE o.name = N'{targetName.Replace("'", "''")}'
                          {schemaFilter}
                          AND o.type IN ('U', 'S', 'V', 'P', 'FN', 'IF', 'TF', 'TR')
                        ORDER BY CASE WHEN s.name = 'dbo' THEN 0 ELSE 1 END, s.name
                        """;
                    using DbDataReader r = findCmd.ExecuteReader();
                    if (r.Read())
                    {
                        objectId = Convert.ToInt32(r["object_id"]);
                        resolvedSchema = Convert.ToString(r["SchemaName"]) ?? "dbo";
                        resolvedName = Convert.ToString(r["ObjectName"]) ?? targetName;
                        resolvedType = (Convert.ToString(r["ObjType"]) ?? string.Empty).Trim().ToUpperInvariant();
                    }
                }
                catch
                {
                    isModern = false;
                }
            }

            if (string.IsNullOrEmpty(resolvedType))
            {
                using DbCommand findCmd = connection.CreateCommand();
                findCmd.CommandTimeout = 30;
                string schemaFilter = targetSchema is not null
                    ? $"AND ISNULL(USER_NAME(o.uid), 'dbo') = N'{targetSchema.Replace("'", "''")}'"
                    : string.Empty;
                findCmd.CommandText = $"""
                    SELECT TOP 1 o.id, ISNULL(USER_NAME(o.uid), 'dbo') AS SchemaName, o.name AS ObjectName, RTRIM(o.xtype) AS ObjType
                    FROM sysobjects o
                    WHERE o.name = N'{targetName.Replace("'", "''")}'
                      {schemaFilter}
                      AND o.xtype IN ('U', 'S', 'V', 'P', 'FN', 'IF', 'TF', 'TR')
                    ORDER BY CASE WHEN ISNULL(USER_NAME(o.uid), 'dbo') = 'dbo' THEN 0 ELSE 1 END
                    """;
                using DbDataReader r = findCmd.ExecuteReader();
                if (r.Read())
                {
                    objectId = Convert.ToInt32(r["id"]);
                    resolvedSchema = Convert.ToString(r["SchemaName"]) ?? "dbo";
                    resolvedName = Convert.ToString(r["ObjectName"]) ?? targetName;
                    resolvedType = (Convert.ToString(r["ObjType"]) ?? string.Empty).Trim().ToUpperInvariant();
                }
            }

            if (string.IsNullOrEmpty(resolvedType) || !objectId.HasValue)
            {
                throw new InvalidOperationException($"Object '{raw}' was not found in the current database.");
            }

            if (resolvedType is "U" or "S")
            {
                string tableSql = BuildCreateTableScript(connection, isModern, objectId.Value, resolvedSchema, resolvedName);
                return (resolvedSchema, resolvedName, resolvedType, tableSql);
            }

            // Routine / View / Trigger
            string escapedFull = $"[{resolvedSchema.Replace("]", "]]")}].[{resolvedName.Replace("]", "]]")}]";
            string? definition = null;

            if (isModern)
            {
                try
                {
                    using DbCommand cmd = connection.CreateCommand();
                    cmd.CommandText = $"SELECT OBJECT_DEFINITION({objectId.Value})";
                    cmd.CommandTimeout = 30;
                    object? val = cmd.ExecuteScalar();
                    if (val is not null && val != DBNull.Value)
                    {
                        definition = Convert.ToString(val);
                    }
                }
                catch { }
            }

            if (string.IsNullOrWhiteSpace(definition))
            {
                using DbCommand cmd = connection.CreateCommand();
                cmd.CommandText = $"SELECT text FROM syscomments WHERE id = {objectId.Value} ORDER BY colid";
                cmd.CommandTimeout = 30;
                using DbDataReader reader = cmd.ExecuteReader();
                var sb = new StringBuilder();
                while (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        sb.Append(reader.GetString(0));
                    }
                }
                definition = sb.ToString();
            }

            if (string.IsNullOrWhiteSpace(definition))
            {
                throw new InvalidOperationException($"Could not retrieve definition for {escapedFull}. It may be encrypted or you may lack permissions.");
            }

            var regex = new System.Text.RegularExpressions.Regex(
                @"\bCREATE(\s+(?:PROC|PROCEDURE|VIEW|FUNCTION|TRIGGER)\b)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            definition = regex.Replace(definition, "ALTER$1", 1);

            return (resolvedSchema, resolvedName, resolvedType, definition);
        }, ct);
    }

    private static string BuildCreateTableScript(
        DbConnection connection,
        bool isModern,
        int objectId,
        string schemaName,
        string tableName)
    {
        var cols = new List<string>();
        string pkName = string.Empty;
        var pkCols = new List<string>();

        if (isModern)
        {
            using DbCommand colCmd = connection.CreateCommand();
            colCmd.CommandTimeout = 30;
            colCmd.CommandText = $"""
                SELECT c.name AS ColName,
                       t.name AS TypeName,
                       CAST(c.max_length AS int) AS MaxLength,
                       CAST(c.precision AS int) AS Prec,
                       CAST(c.scale AS int) AS Scale,
                       c.is_nullable AS IsNullable,
                       c.is_identity AS IsIdentity,
                       CAST(ic.seed_value AS varchar(30)) AS SeedVal,
                       CAST(ic.increment_value AS varchar(30)) AS IncVal,
                       dc.definition AS DefaultDef
                FROM sys.columns c
                INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
                LEFT JOIN sys.identity_columns ic ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                LEFT JOIN sys.default_constraints dc ON c.default_object_id = dc.object_id
                WHERE c.object_id = {objectId}
                ORDER BY c.column_id
                """;
            using DbDataReader r = colCmd.ExecuteReader();
            while (r.Read())
            {
                string colName = Convert.ToString(r["ColName"]) ?? string.Empty;
                string typeName = (Convert.ToString(r["TypeName"]) ?? string.Empty).ToLowerInvariant();
                int maxLen = r["MaxLength"] == DBNull.Value ? 0 : Convert.ToInt32(r["MaxLength"]);
                int prec = r["Prec"] == DBNull.Value ? 0 : Convert.ToInt32(r["Prec"]);
                int scale = r["Scale"] == DBNull.Value ? 0 : Convert.ToInt32(r["Scale"]);
                bool isNullable = r["IsNullable"] != DBNull.Value && Convert.ToBoolean(r["IsNullable"]);
                bool isIdentity = r["IsIdentity"] != DBNull.Value && Convert.ToBoolean(r["IsIdentity"]);
                string? seed = r["SeedVal"] == DBNull.Value ? null : Convert.ToString(r["SeedVal"]);
                string? inc = r["IncVal"] == DBNull.Value ? null : Convert.ToString(r["IncVal"]);
                string? defVal = r["DefaultDef"] == DBNull.Value ? null : Convert.ToString(r["DefaultDef"]);

                cols.Add(FormatColumnDdl(colName, typeName, maxLen, prec, scale, isNullable, isIdentity, seed, inc, defVal));
            }

            try
            {
                using DbCommand pkCmd = connection.CreateCommand();
                pkCmd.CommandTimeout = 30;
                pkCmd.CommandText = $"""
                    SELECT i.name AS PkName, c.name AS ColName
                    FROM sys.indexes i
                    INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                    INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
                    WHERE i.object_id = {objectId} AND i.is_primary_key = 1
                    ORDER BY ic.key_ordinal
                    """;
                using DbDataReader pkr = pkCmd.ExecuteReader();
                while (pkr.Read())
                {
                    if (pkName.Length == 0) pkName = Convert.ToString(pkr["PkName"]) ?? string.Empty;
                    string c = Convert.ToString(pkr["ColName"]) ?? string.Empty;
                    if (c.Length > 0) pkCols.Add($"[{c.Replace("]", "]]")}]");
                }
            }
            catch { }
        }
        else
        {
            using DbCommand colCmd = connection.CreateCommand();
            colCmd.CommandTimeout = 30;
            colCmd.CommandText = $"""
                SELECT c.name AS ColName,
                       t.name AS TypeName,
                       CAST(c.length AS int) AS MaxLength,
                       CAST(ISNULL(c.xprec, 0) AS int) AS Prec,
                       CAST(ISNULL(c.xscale, 0) AS int) AS Scale,
                       c.isnullable AS IsNullable,
                       COLUMNPROPERTY(c.id, c.name, 'IsIdentity') AS IsIdentity,
                       dc.text AS DefaultDef
                FROM syscolumns c
                INNER JOIN systypes t ON c.xusertype = t.xusertype
                LEFT JOIN syscomments dc ON c.cdefault = dc.id AND dc.colid = 1
                WHERE c.id = {objectId}
                ORDER BY c.colorder
                """;
            using DbDataReader r = colCmd.ExecuteReader();
            while (r.Read())
            {
                string colName = Convert.ToString(r["ColName"]) ?? string.Empty;
                string typeName = (Convert.ToString(r["TypeName"]) ?? string.Empty).ToLowerInvariant();
                int maxLen = r["MaxLength"] == DBNull.Value ? 0 : Convert.ToInt32(r["MaxLength"]);
                int prec = r["Prec"] == DBNull.Value ? 0 : Convert.ToInt32(r["Prec"]);
                int scale = r["Scale"] == DBNull.Value ? 0 : Convert.ToInt32(r["Scale"]);
                bool isNullable = r["IsNullable"] != DBNull.Value && Convert.ToInt32(r["IsNullable"]) != 0;
                bool isIdentity = r["IsIdentity"] != DBNull.Value && Convert.ToInt32(r["IsIdentity"]) == 1;
                string? defVal = r["DefaultDef"] == DBNull.Value ? null : Convert.ToString(r["DefaultDef"]);

                cols.Add(FormatColumnDdl(colName, typeName, maxLen, prec, scale, isNullable, isIdentity, "1", "1", defVal));
            }

            try
            {
                using DbCommand pkCmd = connection.CreateCommand();
                pkCmd.CommandTimeout = 30;
                pkCmd.CommandText = $"""
                    SELECT i.name AS PkName, c.name AS ColName
                    FROM sysindexes i
                    INNER JOIN sysindexkeys ik ON i.id = ik.id AND i.indid = ik.indid
                    INNER JOIN syscolumns c ON ik.id = c.id AND ik.colid = c.colid
                    WHERE i.id = {objectId} AND (i.status & 2048) <> 0
                    ORDER BY ik.keyno
                    """;
                using DbDataReader pkr = pkCmd.ExecuteReader();
                while (pkr.Read())
                {
                    if (pkName.Length == 0) pkName = Convert.ToString(pkr["PkName"]) ?? string.Empty;
                    string c = Convert.ToString(pkr["ColName"]) ?? string.Empty;
                    if (c.Length > 0) pkCols.Add($"[{c.Replace("]", "]]")}]");
                }
            }
            catch { }
        }

        var sb = new StringBuilder();
        sb.AppendLine($"CREATE TABLE [{schemaName.Replace("]", "]]")}].[{tableName.Replace("]", "]]")}] (");
        for (int i = 0; i < cols.Count; i++)
        {
            bool isLast = (i == cols.Count - 1) && pkCols.Count == 0;
            sb.Append("    ").Append(cols[i]).AppendLine(isLast ? string.Empty : ",");
        }
        if (pkCols.Count > 0)
        {
            string pkConstraint = string.IsNullOrWhiteSpace(pkName)
                ? $"PK_{tableName}"
                : pkName;
            sb.AppendLine($"    CONSTRAINT [{pkConstraint.Replace("]", "]]")}] PRIMARY KEY ({string.Join(", ", pkCols)})");
        }
        sb.AppendLine(");");
        return sb.ToString();
    }

    private static string FormatColumnDdl(
        string colName,
        string typeName,
        int maxLen,
        int prec,
        int scale,
        bool isNullable,
        bool isIdentity,
        string? seed,
        string? inc,
        string? defaultDef)
    {
        string typeSpec = typeName switch
        {
            "nvarchar" or "nchar" => maxLen < 0 ? $"{typeName}(MAX)" : $"{typeName}({Math.Max(1, maxLen / 2)})",
            "varchar" or "char" or "varbinary" or "binary" => maxLen < 0 ? $"{typeName}(MAX)" : $"{typeName}({maxLen})",
            "decimal" or "numeric" => $"{typeName}({prec}, {scale})",
            "datetime2" or "datetimeoffset" or "time" => $"{typeName}({scale})",
            _ => typeName
        };

        var sb = new StringBuilder();
        sb.Append('[').Append(colName.Replace("]", "]]")).Append("] ").Append(typeSpec);
        if (isIdentity)
        {
            sb.Append($" IDENTITY({seed ?? "1"}, {inc ?? "1"})");
        }
        sb.Append(isNullable ? " NULL" : " NOT NULL");
        if (!string.IsNullOrWhiteSpace(defaultDef))
        {
            sb.Append(" DEFAULT ").Append(defaultDef.Trim());
        }
        return sb.ToString();
    }
}
