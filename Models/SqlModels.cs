using System.Text.Json;

namespace LegacySqlClient.Models;

public sealed record ColumnSchema(string Name, string DataType, int MaxLength);

public sealed record TableSchema(string SchemaName, string Name, string ObjectType, List<ColumnSchema> Columns);

public sealed record DatabaseListResult(List<string> Databases, string CurrentDatabase);

public sealed record SchemaResult(string Database, List<TableSchema> Tables, long ElapsedMs);

public sealed record LinkedServerInfo(string Name, string Provider, string DataSource, string Catalog);

public sealed record QueryColumn(string Name, string Field, string DataType);

public sealed record ResultSetData(
    int Index,
    List<QueryColumn> Columns,
    List<Dictionary<string, object?>> Rows,
    int RowCount);

public sealed record QueryResult(
    List<ResultSetData> ResultSets,
    int TotalRowCount,
    int RowsAffected,
    long ElapsedMs,
    bool IsNonQuery);

public sealed record OleDbErrorDetail(
    string Message,
    string SqlState,
    int NativeError,
    string Source);

public sealed record QueryError(
    string Message,
    List<OleDbErrorDetail> Errors,
    long ElapsedMs);

public sealed record SavedQueryInfo(
    string Name,
    string Sql,
    string UpdatedAt,
    string? ConnectionId,
    string? ConnectionLabel,
    string? ConnectionKind);

public sealed class WebMessage
{
    public string Type { get; set; } = string.Empty;
    public JsonElement? Payload { get; set; }
}


public sealed record TableEditMetadata(
    string SchemaName,
    string TableName,
    List<string> PrimaryKeys,
    List<string> IdentityColumns);

public sealed class TableEditRowChange
{
    public string Action { get; set; } = string.Empty; // "update" | "insert" | "delete"
    public Dictionary<string, JsonElement> OriginalValues { get; set; } = new();
    public Dictionary<string, JsonElement> NewValues { get; set; } = new();
}

public sealed class TableEditRequest
{
    public string SchemaName { get; set; } = "dbo";
    public string TableName { get; set; } = string.Empty;
    public List<string> PrimaryKeys { get; set; } = new();
    public List<string> IdentityColumns { get; set; } = new();
    public List<TableEditRowChange> Changes { get; set; } = new();
}

public sealed record TableEditResult(bool Success, int RowsAffected, string? Error);
