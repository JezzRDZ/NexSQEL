<p align="center">
  <img src="assets/logo.png" alt="NexSQEL Logo" width="128" />
</p>

<h1 align="center">NexSQEL</h1>

**A modern, lightweight SQL Server client engineered to bridge legacy SQL Server (7.0 / 2000 / 2005) and modern SQL Server instances — with cross-server querying in a single script.**

![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?style=flat-square&logo=windows)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet)
![SQL Server](https://img.shields.io/badge/SQL%20Server-7.0%20to%202022%2B-CC2927?style=flat-square&logo=microsoftsqlserver)

---

## Why NexSQEL?

Most modern database tools have dropped support for legacy SQL Server engines (SQL Server 7.0, 2000, 2005), forcing teams that maintain mission-critical legacy systems alongside modern databases to juggle outdated tools, manual exports, or fragile DBA-configured Linked Servers.

**NexSQEL** solves this by combining **OLE-DB / `.udl` legacy connectivity** and **modern `Microsoft.Data.SqlClient`** inside a fast, sleek interface — and introducing **`@import`**, a lightweight cross-server directive that lets you query and join data across different SQL Server versions in one script.

---

## Cross-Server Queries with `@import`

Need to join a table from a **SQL Server 7.0** instance with a **SQL Server 2019/2022** database without configuring Linked Servers or MSDTC?

NexSQEL's `@import` directive fetches the remote result set from any saved connection and materializes it as a local temporary table (`#TempTable`) on the active server before running your main query:

```sql
-- Pull data from a legacy or remote server into a local #temp table (with optional in-memory cache)
-- @import #RemoteData FROM [LegacyServer7] [OldDB] CACHE 10m
-- SELECT ID, Code, Description FROM LegacyTable WHERE Active = 1
-- @endimport

-- Join seamlessly with your active modern SQL Server database
SELECT
    m.OrderID,
    r.Code,
    r.Description,
    m.Total
FROM dbo.ModernOrders m
INNER JOIN #RemoteData r ON r.ID = m.LegacyID
ORDER BY m.OrderID DESC;
```

- Works across **different SQL Server versions** (e.g., SQL 7.0 ↔ SQL 2019/2022).
- Optional **`CACHE <n><s|m|h>`** directive reuses remote results in memory across re-runs without hitting the remote server again.
- Requires **zero server-side Linked Server setup** (and also supports native **Linked Servers** in the schema tree with autocomplete).

---

## Key Features

- **Legacy & Modern Connectivity:** Connect via standard SQL Server credentials (`SqlClient`) or `.udl` (OLE-DB) files, with custom aliases, default databases, and quick editing of saved connections.
- **Per-Tab Connection & Database Memory:** Each query tab remembers its own server and database. Switch freely between tabs targeting different servers/databases without re-selecting them manually.
- **Modern SQL Editor (Monaco):** T-SQL syntax highlighting, schema-aware autocomplete (tables, views, columns, and Linked Servers), adjustable font size, drag & drop tab reordering, and independent result-pane resizing per tab.
- **Fast Results & Large Dataset Handling:** Paginated/safe result rendering to prevent memory overflows, global `Ctrl + F` search across all result sets, one-click **Open in Excel**, **Copy / Export** menu (TSV, SQL `INSERT`, JSON, CSV), and **Cell Inspector** (double-click any cell for formatted JSON/XML/full text).
- **Instant Charts & Result Diff:** Visualize query results directly as **Bar, Line, or Pie** charts with PNG export, or right-click results to **Compare Results (Diff)** between two tabs side by side.
- **Schema Explorer:** Browse Tables, Views, System Tables, System Views, and Linked Servers with instant filtering, Collapse All, and right-click quick queries (`TOP 100`, `COUNT(*)`, `All Columns`, `Excel`).
- **Built-in AI SQL Assistant:** Supports Gemini, Claude, and a free out-of-the-box provider. Automatically adapts SQL suggestions to the active SQL Server version, renders rich Markdown, streams responses, and saves conversation history with AI-generated titles.
- **Customizable UI & Auto-Updates:** **Light**, **Dark**, and **Monokai** themes, dynamic Accent Colors, matching Windows title bar (DWM), automatic window size/position persistence, and built-in **GitHub Releases auto-updater**.

---

## Tech Stack

- **Backend:** C# / .NET 8 (WinForms + `Microsoft.Data.SqlClient` + `System.Data.OleDb`)
- **Frontend:** WebView2 + Monaco Editor + Tabulator
- **Packaging:** Self-contained `win-x86` Windows build + Inno Setup installer

---

## Building from Source

```powershell
# Build Release
dotnet build NexSQEL.csproj -c Release

# Publish self-contained win-x86
dotnet publish NexSQEL.csproj -c Release -r win-x86 --self-contained true
```

To compile the Windows installer (`installer/output/NexSQEL-Setup.exe`), open or compile `installer/NexSQEL.iss` with **Inno Setup 6**.
