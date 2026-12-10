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
