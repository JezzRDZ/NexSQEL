(() => {
  const MONACO_CDN_BASE = "https://cdnjs.cloudflare.com/ajax/libs/monaco-editor/0.52.2/min/vs";

  const SQL_KEYWORDS = [
    "SELECT", "DISTINCT", "TOP", "FROM", "WHERE", "AND", "OR", "NOT", "IN", "BETWEEN",
    "LIKE", "IS", "NULL", "AS", "INNER", "LEFT", "RIGHT", "FULL", "CROSS", "OUTER",
    "JOIN", "ON", "GROUP", "BY", "HAVING", "ORDER", "ASC", "DESC", "UNION", "ALL",
    "INSERT", "INTO", "VALUES", "UPDATE", "SET", "DELETE", "EXEC", "EXECUTE",
    "COUNT", "SUM", "AVG", "MIN", "MAX", "CAST", "CONVERT", "COALESCE", "ISNULL",
    "CASE", "WHEN", "THEN", "ELSE", "END", "NOLOCK", "WITH", "EXISTS", "BEGIN", "TRAN"
  ];

  const ALIAS_STOP_WORDS = new Set([
    "WHERE", "ON", "INNER", "LEFT", "RIGHT", "FULL", "CROSS", "OUTER", "JOIN",
    "SET", "ORDER", "GROUP", "HAVING", "UNION", "NOLOCK", "WITH", "AS", "AND",
    "OR", "VALUES", "SELECT", "FROM", "TOP", "INTO", "WHEN", "THEN", "ELSE", "END"
  ]);

  const ICONS = {
    chevronRight: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="m9 18 6-6-6-6"></path></svg>',
    table: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><rect width="18" height="18" x="3" y="3" rx="2"></rect><path d="M3 9h18M3 15h18M9 3v18"></path></svg>',
    view: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0"></path><circle cx="12" cy="12" r="3"></circle></svg>',
    proc: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><polyline points="16 18 22 12 16 6"></polyline><polyline points="8 6 2 12 8 18"></polyline></svg>',
    sysTable: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z"></path><circle cx="12" cy="12" r="3"></circle></svg>',
    sysView: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="m12.83 2.18a2 2 0 0 0-1.66 0L2.6 6.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0l8.58-3.9a1 1 0 0 0 0-1.83Z"></path><path d="m22 17.65-9.17 4.16a2 2 0 0 1-1.66 0L2 17.65"></path><path d="m22 12.65-9.17 4.16a2 2 0 0 1-1.66 0L2 12.65"></path></svg>',
    fileCode: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M15 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7Z"></path><path d="M14 2v4a2 2 0 0 0 2 2h4"></path><path d="m10 13-2 2 2 2"></path><path d="m14 17 2-2-2-2"></path></svg>',
    close: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M18 6 6 18"></path><path d="m6 6 12 12"></path></svg>',
    trash: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M3 6h18"></path><path d="M19 6v14c0 1-1 2-2 2H7c-1 0-2-1-2-2V6"></path><path d="M8 6V4c0-1 1-2 2-2h4c1 0 2 1 2 2v2"></path></svg>',
    copy: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><rect width="14" height="14" x="8" y="8" rx="2"></rect><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"></path></svg>',
    clipboardList: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><rect width="8" height="4" x="8" y="2" rx="1"></rect><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2"></path><path d="M12 11h4M12 16h4M8 11h.01M8 16h.01"></path></svg>',
    download: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="7 10 12 15 17 10"></polyline><line x1="12" x2="12" y1="15" y2="3"></line></svg>',
    check: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M20 6 9 17l-5-5"></path></svg>',
    alertCircle: '<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="10"></circle><line x1="12" x2="12" y1="8" y2="12"></line><line x1="12" x2="12.01" y1="16" y2="16"></line></svg>',
    terminalLg: '<svg class="ui-icon ui-icon-lg" viewBox="0 0 24 24" aria-hidden="true"><polyline points="4 17 10 11 4 5"></polyline><line x1="12" x2="20" y1="19" y2="19"></line></svg>',
    checkCircleLg: '<svg class="ui-icon ui-icon-lg" viewBox="0 0 24 24" aria-hidden="true"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"></path><path d="m9 11 3 3L22 4"></path></svg>',
    databaseLg: '<svg class="ui-icon ui-icon-lg" viewBox="0 0 24 24" aria-hidden="true"><ellipse cx="12" cy="5" rx="9" ry="3"></ellipse><path d="M3 5v14c0 1.66 4 3 9 3s9-1.34 9-3V5"></path><path d="M3 12c0 1.66 4 3 9 3s9-1.34 9-3"></path></svg>',
    plus: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 5v14M5 12h14"></path></svg>',
    folder: '<svg class="ui-icon ui-icon-sm" viewBox="0 0 24 24" aria-hidden="true"><path d="M20 20a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.9a2 2 0 0 1-1.69-.9L9.6 3.9A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2Z"></path></svg>'
  };

  const SCHEMA_GROUPS = [
    { type: "U", label: "Tables", badge: "T", badgeClass: "table", icon: ICONS.table, detailLabel: "Table" },
    { type: "V", label: "Views", badge: "V", badgeClass: "view", icon: ICONS.view, detailLabel: "View" },
    { type: "P", label: "Stored Procedures", badge: "SP", badgeClass: "proc", icon: ICONS.proc, detailLabel: "Stored Procedure" },
    { type: "S", label: "System Tables", badge: "ST", badgeClass: "sys-table", icon: ICONS.sysTable, detailLabel: "System Table" },
    { type: "SV", label: "System Views", badge: "SV", badgeClass: "sys-view", icon: ICONS.sysView, detailLabel: "System View" }
  ];

  const SCHEMA_GROUP_BY_TYPE = new Map(SCHEMA_GROUPS.map(g => [g.type, g]));

  let editor = null;
  let tabs = [];
  let activeTabId = null;
  let runningTabId = null;
  let tabCounter = 1;
  let tabulatorInstances = [];
  let activeResultSetIndex = 0;
  let schemaTables = [];
  let linkedServers = [];
  let linkedServerTables = {};
  const expandedLinkedServers = new Set();
  let tableMapByLower = new Map();
  let expandedGroups = new Set(["U"]);
  let availableDatabases = [];
  let currentDatabase = "";
  let lastQueryResult = null;
  let isQueryRunning = false;
  let wordWrapEnabled = localStorage.getItem("legacySqlClient.wordWrap") === "on";
  let resultsMode = localStorage.getItem("legacySqlClient.resultsMode") === "text" ? "text" : "grid";
  let currentTheme = localStorage.getItem("legacySqlClient.theme") === "light" ? "light" : "dark";
  let editorFontSize = Number(localStorage.getItem("legacySqlClient.editorFontSize")) || 14;
  let allRowsSelectedSet = new Set();
  let savedQueries = [];
  let activeQueryName = null;
  let activeConnection = { id: null, label: null, kind: null };
  let collapsedQueryGroups = new Set();
  let contextMenuTable = null;

  const dom = {
    sidebar: document.getElementById("sidebar"),
    schemaSection: document.getElementById("schema-section"),
    resizerSidebar: document.getElementById("resizer-sidebar"),
    myQueriesSection: document.getElementById("my-queries-section"),
    myQueriesCount: document.getElementById("my-queries-count"),
    myQueriesList: document.getElementById("my-queries-list"),
    btnNewQuery: document.getElementById("btn-new-query"),
    btnSaveQuerySidebar: document.getElementById("btn-save-query-sidebar"),
    resizerV: document.getElementById("resizer-v"),
    resizerH: document.getElementById("resizer-h"),
    editorPane: document.getElementById("editor-pane"),
    resultsPane: document.getElementById("results-pane"),
    btnToggleResultsCollapse: document.getElementById("btn-toggle-results-collapse"),
    tabsList: document.getElementById("tabs-list"),
    btnTabsScrollLeft: document.getElementById("btn-tabs-scroll-left"),
    btnTabsScrollRight: document.getElementById("btn-tabs-scroll-right"),
    btnAddTab: document.getElementById("btn-add-tab"),
    dbSelect: document.getElementById("db-select"),
    schemaSearch: document.getElementById("schema-search"),
    btnClearSearch: document.getElementById("btn-clear-search"),
    schemaSummary: document.getElementById("schema-summary"),
    schemaTree: document.getElementById("schema-tree"),
    btnCollapseSchema: document.getElementById("btn-collapse-schema"),
    btnRefreshSchema: document.getElementById("btn-refresh-schema"),
    btnOpenSqlInline: document.getElementById("btn-open-sql-inline"),
    btnOpenUdlInline: document.getElementById("btn-open-udl-inline"),
    activeQueryBadge: document.getElementById("active-query-badge"),
    btnSaveQuery: document.getElementById("btn-save-query"),
    btnSaveQueryAs: document.getElementById("btn-save-query-as"),
    btnWordWrap: document.getElementById("btn-word-wrap"),
    btnClearEditor: document.getElementById("btn-clear-editor"),
    udlIndicator: document.getElementById("udl-indicator"),
    resultStatusBadge: document.getElementById("result-status-badge"),
    resultRows: document.getElementById("result-rows"),
    resultTime: document.getElementById("result-time"),
    btnModeGrid: document.getElementById("btn-mode-grid"),
    btnModeText: document.getElementById("btn-mode-text"),
    btnModeChart: document.getElementById("btn-mode-chart"),
    btnToggleEditMode: document.getElementById("btn-toggle-edit-mode"),
    editModeBar: document.getElementById("edit-mode-bar"),
    editModeInfo: document.getElementById("edit-mode-info"),
    btnEditAddRow: document.getElementById("btn-edit-add-row"),
    btnEditDelRow: document.getElementById("btn-edit-del-row"),
    btnEditPreview: document.getElementById("btn-edit-preview"),
    btnEditSave: document.getElementById("btn-edit-save"),
    btnEditDiscard: document.getElementById("btn-edit-discard"),
    btnEditExit: document.getElementById("btn-edit-exit"),
    tctxEdit200: document.getElementById("tctx-edit-200"),
    editSqlPreviewModal: document.getElementById("edit-sql-preview-modal"),
    editSqlPreviewContent: document.getElementById("edit-sql-preview-content"),
    btnEditPreviewClose: document.getElementById("btn-edit-preview-close"),
    btnDiffResults: document.getElementById("ctx-diff-results"),
    ctxViewInCharts: document.getElementById("ctx-view-in-charts"),
    btnResultsExportMenu: document.getElementById("btn-results-export-menu"),
    resultsExportDropdown: document.getElementById("results-export-dropdown"),
    btnCopyNoHeaders: document.getElementById("btn-copy-no-headers"),
    btnCopyWithHeaders: document.getElementById("btn-copy-with-headers"),
    btnCopyInsert: document.getElementById("btn-copy-insert"),
    btnCopyJson: document.getElementById("btn-copy-json"),
    btnExportCsv: document.getElementById("btn-export-csv"),
    emptyResults: document.getElementById("empty-results"),
    resultsGrid: document.getElementById("results-grid"),
    resultsText: document.getElementById("results-text"),
    resultsChart: document.getElementById("results-chart"),
    chartTypeSelect: document.getElementById("chart-type-select"),
    chartXSelect: document.getElementById("chart-x-select"),
    btnChartYSelect: document.getElementById("btn-chart-y-select"),
    chartYPopover: document.getElementById("chart-y-popover"),
    chartAggSelect: document.getElementById("chart-agg-select"),
    btnChartOptions: document.getElementById("btn-chart-options"),
    chartOptionsPopover: document.getElementById("chart-options-popover"),
    chartSortSelect: document.getElementById("chart-sort-select"),
    chartTopNSelect: document.getElementById("chart-topn-select"),
    chartOptLabels: document.getElementById("chart-opt-labels"),
    chartOptAvg: document.getElementById("chart-opt-avg"),
    chartOptCompact: document.getElementById("chart-opt-compact"),
    btnChartCopy: document.getElementById("btn-chart-copy"),
    btnChartDownload: document.getElementById("btn-chart-download"),
    chartLegend: document.getElementById("chart-legend"),
    chartCanvas: document.getElementById("results-chart-canvas"),
    chartTooltip: document.getElementById("chart-tooltip"),
    diffModal: document.getElementById("diff-modal"),
    btnDiffClose: document.getElementById("btn-diff-close"),
    diffTabA: document.getElementById("diff-tab-a"),
    diffTabB: document.getElementById("diff-tab-b"),
    diffKeyCol: document.getElementById("diff-key-col"),
    diffOnlyChanges: document.getElementById("diff-only-changes"),
    btnDiffRun: document.getElementById("btn-diff-run"),
    diffSummary: document.getElementById("diff-summary"),
    diffTableWrap: document.getElementById("diff-table-wrap"),
    cellInspectorPopover: document.getElementById("cell-inspector-popover"),
    cellInspectorTitle: document.getElementById("cell-inspector-title"),
    cellInspectorMeta: document.getElementById("cell-inspector-meta"),
    cellInspectorContent: document.getElementById("cell-inspector-content"),
    btnCellCopy: document.getElementById("btn-cell-copy"),
    btnCellClose: document.getElementById("btn-cell-close"),
    errorPanel: document.getElementById("error-panel"),
    gridContextMenu: document.getElementById("grid-context-menu"),
    ctxCopyNoHeaders: document.getElementById("ctx-copy-no-headers"),
    ctxCopyWithHeaders: document.getElementById("ctx-copy-with-headers"),
    ctxSelectAll: document.getElementById("ctx-select-all"),
    ctxViewAllGrid: document.getElementById("ctx-view-all-grid"),
    ctxOpenExcelAll: document.getElementById("ctx-open-excel-all"),
    tableContextMenu: document.getElementById("table-context-menu"),
    tctxExec: document.getElementById("tctx-exec"),
    tctxSpHelptext: document.getElementById("tctx-sp-helptext"),
    tctxTop100: document.getElementById("tctx-top-100"),
    tctxTop1000: document.getElementById("tctx-top-1000"),
    tctxCount: document.getElementById("tctx-count"),
    tctxWhere: document.getElementById("tctx-where"),
    tctxOrderDesc: document.getElementById("tctx-order-desc"),
    tctxAllCols: document.getElementById("tctx-all-cols"),
    tctxExcel1000: document.getElementById("tctx-excel-1000"),
    tctxExcel50000: document.getElementById("tctx-excel-50000"),
    saveQueryModal: document.getElementById("save-query-modal"),
    saveModalConnection: document.getElementById("save-modal-connection"),
    saveQueryName: document.getElementById("save-query-name"),
    btnModalCancel: document.getElementById("btn-modal-cancel"),
    btnModalSave: document.getElementById("btn-modal-save"),
    toastContainer: document.getElementById("toast-container")
  };

  function showToast(message, variant = "success") {
    if (!dom.toastContainer || !message) return;
    const toast = document.createElement("div");
    toast.className = `toast toast-${variant}`;
    const iconHtml = variant === "info" ? ICONS.fileCode : ICONS.check;
    toast.innerHTML = `${iconHtml}<span>${escapeHtml(message)}</span>`;
    dom.toastContainer.appendChild(toast);

    setTimeout(() => {
      toast.classList.add("toast-leaving");
      setTimeout(() => toast.remove(), 220);
    }, 2200);
  }

  function postToHost(type, payload = null) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ type, payload });
    }
  }

  function escapeHtml(value) {
    return String(value)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function formatColumnType(col) {
    const typeLower = (col.dataType || "").toLowerCase();
    const typesWithLength = new Set([
      "varchar", "nvarchar", "char", "nchar", "varbinary", "binary"
    ]);
    if (typesWithLength.has(typeLower)) {
      if (col.maxLength === -1) {
        return `${col.dataType}(MAX)`;
      }
      if (col.maxLength > 0) {
        return `${col.dataType}(${col.maxLength})`;
      }
    }
    return col.dataType || "";
  }

  function formatQualifiedTable(table) {
    return table.schemaName
      ? `[${table.schemaName}].[${table.name}]`
      : `[${table.name}]`;
  }

  function formatDisplayTableName(table) {
    return table.schemaName
      ? `${table.schemaName}.${table.name}`
      : table.name;
  }

  function getObjectMeta(objectType) {
    const normalized = (objectType || "U").toUpperCase();
    return SCHEMA_GROUP_BY_TYPE.get(normalized) || SCHEMA_GROUP_BY_TYPE.get("U");
  }

  function isUserObject(objectType) {
    const t = (objectType || "U").toUpperCase();
    return t === "U" || t === "V";
  }

  function shouldPreferTable(candidate, existing) {
    if (!existing) return true;
    const candUser = isUserObject(candidate.objectType);
    const existUser = isUserObject(existing.objectType);
    if (candUser !== existUser) return candUser;

    const candDbo = (candidate.schemaName || "").toLowerCase() === "dbo";
    const existDbo = (existing.schemaName || "").toLowerCase() === "dbo";
    if (candDbo !== existDbo) return candDbo;

    return false;
  }

  function setSchemaData(tables) {
    schemaTables = Array.isArray(tables) ? tables : [];
    tableMapByLower = new Map();
    for (const table of schemaTables) {
      const nameKey = table.name.toLowerCase();
      if (shouldPreferTable(table, tableMapByLower.get(nameKey))) {
        tableMapByLower.set(nameKey, table);
      }

      if (table.schemaName) {
        const qualifiedKey = `${table.schemaName.toLowerCase()}.${nameKey}`;
        if (shouldPreferTable(table, tableMapByLower.get(qualifiedKey))) {
          tableMapByLower.set(qualifiedKey, table);
        }
      }
    }
  }

  function stripBrackets(identifier) {
    return identifier.replace(/^\[|\]$/g, "");
  }

  function resolveTableByName(rawName) {
    if (!rawName) return null;
    const cleaned = rawName
      .split(".")
      .map(part => stripBrackets(part.trim()))
      .filter(Boolean);
    if (cleaned.length === 0) return null;

    if (cleaned.length >= 2) {
      const qualifiedKey = `${cleaned[cleaned.length - 2].toLowerCase()}.${cleaned[cleaned.length - 1].toLowerCase()}`;
      if (tableMapByLower.has(qualifiedKey)) {
        return tableMapByLower.get(qualifiedKey);
      }
    }

    const lastPart = cleaned[cleaned.length - 1].toLowerCase();
    return tableMapByLower.get(lastPart) || null;
  }

  function getCurrentStatementText(model, position) {
    const fullText = model.getValue();
    const cursorOffset = model.getOffsetAt(position);
    const prevSemi = fullText.lastIndexOf(";", Math.max(0, cursorOffset - 1));
    const nextSemi = fullText.indexOf(";", cursorOffset);
    const start = prevSemi >= 0 ? prevSemi + 1 : 0;
    const end = nextSemi >= 0 ? nextSemi : fullText.length;
    return fullText.slice(start, end);
  }

  function isNonSystemTable(table) {
    if (!table || !isUserObject(table.objectType)) {
      return false;
    }
    const schemaLower = (table.schemaName || "").toLowerCase();
    return schemaLower !== "sys" && schemaLower !== "information_schema";
  }

  function analyzeQueryTables(sqlText) {
    const aliases = new Map();
    const referencedTables = [];
    const seenKeys = new Set();

    const pattern = /\b(?:FROM|JOIN|UPDATE|INTO)\s+((?:\[[^\]]+\]|[A-Za-z_][\w]*)(?:\s*\.\s*(?:\[[^\]]+\]|[A-Za-z_][\w]*))?)(?:\s+(?:AS\s+)?([A-Za-z_][\w]*))?/gi;
    let match;
    while ((match = pattern.exec(sqlText)) !== null) {
      const tableRef = match[1];
      const candidateAlias = match[2];
      const resolvedTable = resolveTableByName(tableRef);
      if (!resolvedTable) continue;

      const uniqueKey = `${(resolvedTable.schemaName || "").toLowerCase()}.${resolvedTable.name.toLowerCase()}`;
      if (!seenKeys.has(uniqueKey)) {
        seenKeys.add(uniqueKey);
        referencedTables.push(resolvedTable);
      }

      aliases.set(resolvedTable.name.toLowerCase(), resolvedTable);
      if (resolvedTable.schemaName) {
        aliases.set(`${resolvedTable.schemaName.toLowerCase()}.${resolvedTable.name.toLowerCase()}`, resolvedTable);
      }

      if (candidateAlias) {
        const upperAlias = candidateAlias.toUpperCase();
        if (!ALIAS_STOP_WORDS.has(upperAlias)) {
          aliases.set(candidateAlias.toLowerCase(), resolvedTable);
        }
      }
    }

    return { referencedTables, aliases };
  }

  function extractDeclaredVariables(fullSqlText) {
    const varsByLower = new Map();
    const declareBlockRegex = /\bDECLARE\b([\s\S]*?)(?=;|\b(?:SELECT|SET|INSERT|UPDATE|DELETE|IF|WHILE|BEGIN|EXEC|EXECUTE|DECLARE|PRINT|RETURN|WITH|GO)\b|$)/gi;
    const varDeclRegex = /(@[A-Za-z_][\w]*)\s+(?:AS\s+)?([A-Za-z_][\w]*(?:\s*\(\s*(?:\d+|MAX)(?:\s*,\s*\d+)?\s*\))?)/gi;

    let blockMatch;
    while ((blockMatch = declareBlockRegex.exec(fullSqlText)) !== null) {
      const block = blockMatch[1];
      let varMatch;
      varDeclRegex.lastIndex = 0;
      while ((varMatch = varDeclRegex.exec(block)) !== null) {
        const varName = varMatch[1];
        const dataType = varMatch[2].replace(/\s+/g, "");
        const key = varName.toLowerCase();
        if (!varsByLower.has(key)) {
          varsByLower.set(key, { name: varName, dataType });
        }
      }
    }

    return Array.from(varsByLower.values());
  }

  function initMonaco() {
    return new Promise((resolve) => {
      window.MonacoEnvironment = {
        getWorkerUrl: function () {
          const workerSource = `
            self.MonacoEnvironment = { baseUrl: '${MONACO_CDN_BASE.replace(/\/vs$/, "/")}' };
            importScripts('${MONACO_CDN_BASE}/base/worker/workerMain.js');
          `;
          return URL.createObjectURL(new Blob([workerSource], { type: "text/javascript" }));
        }
      };

      window.require.config({ paths: { vs: MONACO_CDN_BASE } });
      window.require(["vs/editor/editor.main"], () => {
        monaco.languages.registerCompletionItemProvider("sql", {
          triggerCharacters: [".", "@"],
          provideCompletionItems: (model, position) => {
            const linePrefix = model.getValueInRange({
              startLineNumber: position.lineNumber,
              startColumn: 1,
              endLineNumber: position.lineNumber,
              endColumn: position.column
            });

            const varMatch = linePrefix.match(/(@[\w]*)$/);
            if (varMatch) {
              const varRange = {
                startLineNumber: position.lineNumber,
                endLineNumber: position.lineNumber,
                startColumn: position.column - varMatch[1].length,
                endColumn: position.column
              };
              const declaredVars = extractDeclaredVariables(model.getValue());
              const varSuggestions = declaredVars.map((v, idx) => ({
                label: v.name,
                kind: monaco.languages.CompletionItemKind.Variable,
                detail: `Variable · ${v.dataType}`,
                insertText: v.name,
                sortText: String(idx).padStart(5, "0"),
                range: varRange
              }));
              return { suggestions: varSuggestions };
            }

            const wordInfo = model.getWordUntilPosition(position);
            const range = {
              startLineNumber: position.lineNumber,
              endLineNumber: position.lineNumber,
              startColumn: wordInfo.startColumn,
              endColumn: wordInfo.endColumn
            };

            const statementText = getCurrentStatementText(model, position);
            const { referencedTables, aliases } = analyzeQueryTables(statementText);

            const dotMatch = linePrefix.match(/((?:(?:\[[^\]]+\]|[A-Za-z_][\w]*)\s*\.\s*)?(?:\[[^\]]+\]|[A-Za-z_][\w]*))\.\s*([A-Za-z_\w]*)$/);
            if (dotMatch) {
              const rawPrefix = dotMatch[1];
              const prefixIdent = stripBrackets(rawPrefix).toLowerCase();

              const matchedLs = linkedServers.find(ls => ls.name.toLowerCase() === prefixIdent);
              if (matchedLs) {
                const lsSug = [];
                if (matchedLs.catalog) {
                  lsSug.push({
                    label: `${matchedLs.catalog}.dbo.`,
                    kind: monaco.languages.CompletionItemKind.Module,
                    detail: `Linked Server Catalog · ${matchedLs.name}`,
                    insertText: `[${matchedLs.catalog}].[dbo].`,
                    sortText: "0_" + matchedLs.catalog,
                    range
                  });
                }
                const cachedTables = linkedServerTables[matchedLs.name] || [];
                for (const rt of cachedTables) {
                  const full = rt.catalog ? `[${rt.catalog}].[${rt.schema}].[${rt.name}]` : `[${rt.schema}].[${rt.name}]`;
                  lsSug.push({
                    label: `${rt.schema}.${rt.name}`,
                    kind: monaco.languages.CompletionItemKind.Class,
                    detail: `Linked Table · ${matchedLs.name}`,
                    insertText: full,
                    sortText: "1_" + rt.name,
                    range
                  });
                }
                return { suggestions: lsSug };
              }

              const targetTable = aliases.get(prefixIdent) || resolveTableByName(rawPrefix);

              if (targetTable) {
                const displayName = formatDisplayTableName(targetTable);
                const colSuggestions = targetTable.columns.map((col, idx) => ({
                  label: col.name,
                  kind: monaco.languages.CompletionItemKind.Field,
                  detail: `${formatColumnType(col)} — ${displayName}`,
                  insertText: col.name,
                  sortText: String(idx).padStart(5, "0"),
                  range
                }));
                return { suggestions: colSuggestions };
              }
              return { suggestions: [] };
            }

            const suggestions = [];
            const isTableClause = /\b(?:FROM|JOIN|UPDATE|INTO)\s+(?:[\w\[\]]+\s*\.\s*)?[\w\[\]]*$/i.test(linePrefix);

            if (isTableClause) {
              for (const table of schemaTables) {
                if (!isNonSystemTable(table)) continue;
                const objType = (table.objectType || "U").toUpperCase();
                const meta = getObjectMeta(objType);
                const isViewLike = objType === "V";
                const displayName = formatDisplayTableName(table);
                const qualifiedInsert = formatQualifiedTable(table);

                suggestions.push({
                  label: displayName,
                  kind: isViewLike
                    ? monaco.languages.CompletionItemKind.Interface
                    : monaco.languages.CompletionItemKind.Class,
                  detail: `${meta.detailLabel} · ${table.columns.length} cols`,
                  insertText: qualifiedInsert,
                  sortText: "1_" + displayName,
                  range
                });
              }

              for (const ls of linkedServers) {
                const baseInsert = ls.catalog
                  ? `[${ls.name}].[${ls.catalog}].[dbo].`
                  : `[${ls.name}].`;
                suggestions.push({
                  label: ls.name,
                  kind: monaco.languages.CompletionItemKind.Reference,
                  detail: `Linked Server · ${ls.provider || "OLE-DB"}${ls.catalog ? " · " + ls.catalog : ""}`,
                  insertText: baseInsert,
                  sortText: "2_" + ls.name,
                  range
                });
                suggestions.push({
                  label: `OPENQUERY(${ls.name})`,
                  kind: monaco.languages.CompletionItemKind.Snippet,
                  detail: `OPENQUERY on ${ls.name}`,
                  insertText: `OPENQUERY([${ls.name}], 'SELECT TOP 100 * FROM dbo.')`,
                  sortText: "2_OPENQUERY_" + ls.name,
                  range
                });
                const cachedTables = linkedServerTables[ls.name] || [];
                for (const rt of cachedTables) {
                  const full = rt.catalog
                    ? `[${ls.name}].[${rt.catalog}].[${rt.schema}].[${rt.name}]`
                    : `[${ls.name}]..[${rt.schema}].[${rt.name}]`;
                  suggestions.push({
                    label: `${ls.name}.${rt.schema}.${rt.name}`,
                    kind: monaco.languages.CompletionItemKind.Class,
                    detail: `Linked Table · ${ls.name}`,
                    insertText: full,
                    sortText: "2_" + ls.name + "_" + rt.name,
                    range
                  });
                }
              }
              return { suggestions };
            }

            for (const table of referencedTables) {
              const displayName = formatDisplayTableName(table);
              for (const col of table.columns) {
                suggestions.push({
                  label: col.name,
                  kind: monaco.languages.CompletionItemKind.Field,
                  detail: `${displayName} · ${formatColumnType(col)}`,
                  insertText: col.name,
                  sortText: "1_" + col.name + "_" + displayName,
                  range
                });
              }
            }

            for (const kw of SQL_KEYWORDS) {
              suggestions.push({
                label: kw,
                kind: monaco.languages.CompletionItemKind.Keyword,
                detail: "SQL",
                insertText: kw,
                sortText: "2_" + kw,
                range
              });
            }

            return { suggestions };
          }
        });

        monaco.editor.defineTheme("modern-dark", {
          base: "vs-dark",
          inherit: true,
          rules: [
            { token: "keyword", foreground: "60A5FA", fontStyle: "bold" },
            { token: "string.sql", foreground: "34D399" },
            { token: "number", foreground: "FBBF24" },
            { token: "comment", foreground: "64748B", fontStyle: "italic" },
            { token: "operator.sql", foreground: "94A3B8" }
          ],
          colors: {
            "editor.background": "#0F1117",
            "editor.foreground": "#E6EAF2",
            "editor.lineHighlightBackground": "#171B26",
            "editor.selectionBackground": "#25447A",
            "editor.inactiveSelectionBackground": "#1D2E4F",
            "editorCursor.foreground": "#60A5FA",
            "editorLineNumber.foreground": "#475569",
            "editorLineNumber.activeForeground": "#94A3B8",
            "editorGutter.background": "#0F1117",
            "editorWidget.background": "#171B26",
            "editorWidget.border": "#2A3248",
            "editorSuggestWidget.background": "#171B26",
            "editorSuggestWidget.border": "#2A3248",
            "editorSuggestWidget.selectedBackground": "#25447A"
          }
        });

        monaco.editor.defineTheme("modern-light", {
          base: "vs",
          inherit: true,
          rules: [
            { token: "keyword", foreground: "2563EB", fontStyle: "bold" },
            { token: "string.sql", foreground: "059669" },
            { token: "number", foreground: "D97706" },
            { token: "comment", foreground: "94A3B8", fontStyle: "italic" }
          ],
          colors: {
            "editor.background": "#FFFFFF",
            "editor.foreground": "#0F172A",
            "editor.lineHighlightBackground": "#F8FAFC",
            "editor.selectionBackground": "#DBEAFE",
            "editorCursor.foreground": "#2563EB",
            "editorLineNumber.foreground": "#94A3B8",
            "editorLineNumber.activeForeground": "#334155",
            "editorGutter.background": "#FFFFFF"
          }
        });

        monaco.editor.defineTheme("modern-monokai", {
          base: "vs-dark",
          inherit: true,
          rules: [
            { token: "keyword", foreground: "E65C7B", fontStyle: "bold" },
            { token: "string.sql", foreground: "D8CE7E" },
            { token: "number", foreground: "B392F0" },
            { token: "comment", foreground: "7E7D71", fontStyle: "italic" },
            { token: "operator", foreground: "E65C7B" },
            { token: "identifier", foreground: "F1F1EB" }
          ],
          colors: {
            "editor.background": "#272822",
            "editor.foreground": "#F1F1EB",
            "editor.lineHighlightBackground": "#2F302A",
            "editor.selectionBackground": "#49483E",
            "editorCursor.foreground": "#E69F66",
            "editorLineNumber.foreground": "#75715E",
            "editorLineNumber.activeForeground": "#CFCFC2",
            "editorGutter.background": "#272822"
          }
        });

        monaco.editor.defineTheme("modern-monokai-red", {
          base: "vs-dark",
          inherit: true,
          rules: [
            { token: "keyword", foreground: "EF4444", fontStyle: "bold" },
            { token: "string.sql", foreground: "D8CE7E" },
            { token: "number", foreground: "F87171" },
            { token: "comment", foreground: "75715E", fontStyle: "italic" },
            { token: "operator", foreground: "EF4444" },
            { token: "identifier", foreground: "F1F1EB" }
          ],
          colors: {
            "editor.background": "#1C1D18",
            "editor.foreground": "#F1F1EB",
            "editor.lineHighlightBackground": "#24251F",
            "editor.selectionBackground": "#462226",
            "editorCursor.foreground": "#EF4444",
            "editorLineNumber.foreground": "#6E6C60",
            "editorLineNumber.activeForeground": "#F87171",
            "editorGutter.background": "#1C1D18"
          }
        });

        editor = monaco.editor.create(document.getElementById("monaco-container"), {
          model: null,
          language: "sql",
          theme: currentTheme === "light" ? "modern-light"
            : currentTheme === "monokai" ? "modern-monokai"
            : currentTheme === "monokai-red" ? "modern-monokai-red"
            : "modern-dark",
          automaticLayout: true,
          fontSize: editorFontSize,
          lineHeight: Math.round(editorFontSize * 1.55),
          mouseWheelZoom: true,
          fontFamily: "'Cascadia Code', 'JetBrains Mono', Consolas, 'Courier New', monospace",
          fontLigatures: true,
          minimap: { enabled: false },
          scrollBeyondLastLine: false,
          smoothScrolling: true,
          cursorSmoothCaretAnimation: "on",
          cursorBlinking: "smooth",
          roundedSelection: true,
          renderLineHighlight: "all",
          padding: { top: 10, bottom: 10 },
          bracketPairColorization: { enabled: true },
          scrollbar: {
            useShadows: false,
            verticalScrollbarSize: 10,
            horizontalScrollbarSize: 10
          },
          tabSize: 4,
          wordWrap: wordWrapEnabled ? "on" : "off",
          suggestOnTriggerCharacters: true,
          quickSuggestions: true,
          wordBasedSuggestions: "off"
        });

        // F5 is handled globally in window keydown to avoid double-execution.
        editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.Enter, () => executeCurrentSql());
        editor.addCommand(monaco.KeyMod.Alt | monaco.KeyCode.KeyZ, () => applyWordWrap(!wordWrapEnabled));
        editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.KeyS, () => saveCurrentQuery(false));

        // Ctrl + Hover hyperlink & Ctrl + Click -> Go to Definition (tables, views, SPs, functions)
        const SQL_NON_OBJECT_TOKENS = new Set([
          ...SQL_KEYWORDS,
          // T-SQL statements, clauses & control flow
          "DECLARE", "CURSOR", "FETCH", "NEXT", "PRIOR", "FIRST", "LAST", "ABSOLUTE", "RELATIVE",
          "OPEN", "CLOSE", "DEALLOCATE", "CREATE", "ALTER", "DROP", "TABLE", "VIEW", "PROC", "PROCEDURE",
          "FUNCTION", "TRIGGER", "INDEX", "CONSTRAINT", "PRIMARY", "FOREIGN", "KEY", "REFERENCES",
          "DEFAULT", "IDENTITY", "RETURNS", "RETURN", "IF", "ELSE", "WHILE", "BREAK", "CONTINUE",
          "GOTO", "TRY", "CATCH", "THROW", "RAISERROR", "PRINT", "COMMIT", "ROLLBACK", "TRANSACTION",
          "SAVE", "NOCOUNT", "ANSI_NULLS", "QUOTED_IDENTIFIER", "ANSI_PADDING", "ANSI_WARNINGS",
          "ARITHABORT", "CONCAT_NULL_YIELDS_NULL", "NUMERIC_ROUNDABORT", "XACT_ABORT", "GO", "USE",
          "OVER", "PARTITION", "ROWS", "RANGE", "UNBOUNDED", "PRECEDING", "FOLLOWING", "CURRENT",
          "OUTPUT", "INSERTED", "DELETED", "MERGE", "MATCHED", "USING", "PIVOT", "UNPIVOT", "APPLY",
          "PERCENT", "TIES", "OFFSET", "ONLY", "FOR", "READ", "FAST_FORWARD", "FORWARD_ONLY",
          "LOCAL", "GLOBAL", "STATIC", "DYNAMIC", "SCROLL", "INSENSITIVE", "KEYSET", "TYPE_WARNING",
          "OPTIMISTIC", "SCROLL_LOCKS", "READ_ONLY", "GRANT", "REVOKE", "DENY", "TRUNCATE", "BULK",
          "CHECK", "NOCHECK", "UNIQUE", "CLUSTERED", "NONCLUSTERED", "COLLATE", "ESCAPE", "SOME",
          "ANY", "INTERSECT", "EXCEPT", "WAITFOR", "DELAY", "OFF", "AFTER", "INSTEAD", "OF",
          "SCHEMABINDING", "ENCRYPTION", "RECOMPILE", "OPTION", "MAXDOP", "HASH", "LOOP", "FAST",
          "FORCE", "KEEP", "KEEPFIXED", "EXPAND", "VIEWS", "ROBUST", "PLAN", "NOEXPAND",
          "ROWLOCK", "PAGLOCK", "TABLOCK", "TABLOCKX", "UPDLOCK", "XLOCK", "HOLDLOCK", "READPAST",
          "READUNCOMMITTED", "READCOMMITTED", "REPEATABLEREAD", "SERIALIZABLE", "SNAPSHOT", "NOWAIT",
          "DBCC", "BACKUP", "RESTORE", "CHECKPOINT", "KILL", "SHUTDOWN", "RECONFIGURE", "WRITETEXT",
          "UPDATETEXT", "READTEXT", "TEXTSIZE", "STATISTICS", "IO", "PROFILE", "SHOWPLAN_ALL",
          "SHOWPLAN_TEXT", "SHOWPLAN_XML", "FMTONLY", "IMPLICIT_TRANSACTIONS", "ISOLATION", "LEVEL",
          "DEADLOCK_PRIORITY", "LOCK_TIMEOUT", "DATEFORMAT", "DATEFIRST", "LANGUAGE", "QUERY_GOVERNOR_COST_LIMIT",
          "ROWCOUNT", "CONTEXT_INFO", "NOEXEC", "PARSEONLY", "OFFSETS", "FIPS_FLAGGER", "FORCEPLAN",
          "OUT", "VARYING", "READONLY", "NULLS", "TRUE", "FALSE", "UNKNOWN",
          // Data types
          "INT", "INTEGER", "BIGINT", "SMALLINT", "TINYINT", "BIT", "DECIMAL", "DEC", "NUMERIC",
          "MONEY", "SMALLMONEY", "FLOAT", "REAL", "DATE", "TIME", "DATETIME", "DATETIME2",
          "SMALLDATETIME", "DATETIMEOFFSET", "CHAR", "CHARACTER", "VARCHAR", "TEXT", "NCHAR",
          "NVARCHAR", "NTEXT", "BINARY", "VARBINARY", "IMAGE", "UNIQUEIDENTIFIER", "XML",
          "SQL_VARIANT", "TIMESTAMP", "ROWVERSION", "HIERARCHYID", "GEOGRAPHY", "GEOMETRY", "SYSNAME",
          // Built-in string, date, math, system & aggregate functions
          "SUBSTRING", "ASCII", "UNICODE", "LEN", "LENGTH", "DATALENGTH", "LTRIM", "RTRIM", "TRIM",
          "UPPER", "LOWER", "REPLACE", "STUFF", "REPLICATE", "REVERSE", "SPACE", "STR", "CHARINDEX",
          "PATINDEX", "CONCAT", "CONCAT_WS", "STRING_AGG", "STRING_SPLIT", "STRING_ESCAPE", "FORMAT",
          "QUOTENAME", "SOUNDEX", "DIFFERENCE", "TRANSLATE", "GETDATE", "GETUTCDATE", "SYSDATETIME",
          "SYSUTCDATETIME", "SYSDATETIMEOFFSET", "CURRENT_TIMESTAMP", "DATEADD", "DATEDIFF",
          "DATEDIFF_BIG", "DATENAME", "DATEPART", "DAY", "MONTH", "YEAR", "EOMONTH", "ISDATE",
          "DATEFROMPARTS", "DATETIMEFROMPARTS", "DATETIME2FROMPARTS", "SMALLDATETIMEFROMPARTS",
          "TIMEFROMPARTS", "DATETIMEOFFSETFROMPARTS", "SWITCHOFFSET", "TODATETIMEOFFSET",
          "ABS", "CEILING", "FLOOR", "ROUND", "POWER", "SQRT", "SQUARE", "SIGN", "RAND", "PI",
          "EXP", "LOG", "LOG10", "SIN", "COS", "TAN", "ASIN", "ACOS", "ATAN", "ATN2", "COT",
          "DEGREES", "RADIANS", "NULLIF", "IIF", "CHOOSE", "TRY_CAST", "TRY_CONVERT", "PARSE",
          "TRY_PARSE", "ISNUMERIC", "ROW_NUMBER", "RANK", "DENSE_RANK", "NTILE", "LAG", "LEAD",
          "FIRST_VALUE", "LAST_VALUE", "PERCENT_RANK", "CUME_DIST", "PERCENTILE_CONT", "PERCENTILE_DISC",
          "COUNT_BIG", "STDEV", "STDEVP", "VAR", "VARP", "GROUPING", "GROUPING_ID", "CHECKSUM",
          "CHECKSUM_AGG", "BINARY_CHECKSUM", "HASHBYTES", "NEWID", "NEWSEQUENTIALID",
          "SCOPE_IDENTITY", "IDENT_CURRENT", "IDENT_INCR", "IDENT_SEED", "OBJECT_ID", "OBJECT_NAME",
          "OBJECT_DEFINITION", "OBJECT_SCHEMA_NAME", "OBJECTPROPERTY", "OBJECTPROPERTYEX",
          "COLUMNPROPERTY", "DATABASEPROPERTYEX", "SERVERPROPERTY", "TYPE_ID", "TYPE_NAME",
          "DB_ID", "DB_NAME", "SCHEMA_ID", "SCHEMA_NAME", "SUSER_SNAME", "SUSER_NAME", "SUSER_SID",
          "USER_NAME", "USER_ID", "SYSTEM_USER", "CURRENT_USER", "SESSION_USER", "ORIGINAL_LOGIN",
          "HOST_NAME", "HOST_ID", "APP_NAME", "ERROR_NUMBER", "ERROR_MESSAGE", "ERROR_SEVERITY",
          "ERROR_STATE", "ERROR_LINE", "ERROR_PROCEDURE", "XACT_STATE", "TRANCOUNT",
          "JSON_VALUE", "JSON_QUERY", "JSON_MODIFY", "ISJSON", "OPENJSON", "OPENQUERY", "OPENROWSET",
          "OPENDATASOURCE", "OPENXML", "SP_EXECUTESQL", "SP_HELPTEXT", "SP_HELP", "SP_COLUMNS",
          "SP_TABLES", "SP_WHO", "SP_WHO2", "SP_RENAME", "XP_CMDSHELL"
        ]);

        let gotoLinkDecorations = [];
        let lastMousePosition = null;
        let isCtrlPressed = false;
        const monacoEl = document.getElementById("monaco-container");

        function extractSqlIdentifierAtPosition(model, pos) {
          if (!model || !pos) return null;
          const line = model.getLineContent(pos.lineNumber);
          const colIdx = pos.column - 1;
          if (colIdx < 0 || colIdx > line.length) return null;
          const isIdentChar = (ch) => ch && /[A-Za-z0-9_@#$\[\]\.]/.test(ch);
          if (!isIdentChar(line[colIdx]) && !isIdentChar(line[colIdx - 1])) return null;
          let start = colIdx;
          let end = colIdx;
          while (start > 0 && isIdentChar(line[start - 1])) start--;
          while (end < line.length && isIdentChar(line[end])) end++;
          while (start < end && line[start] === ".") start++;
          while (end > start && line[end - 1] === ".") end--;
          const identifier = line.slice(start, end).trim();
          if (!identifier || /^\d+$/.test(identifier)) {
            return null;
          }
          // Ignore @variables, @@globals, and #temp tables
          if (identifier.startsWith("@") || identifier.startsWith("#")) {
            return null;
          }
          const bareUpper = identifier.replace(/^\[|\]$/g, "").toUpperCase();
          if (!identifier.includes(".") && SQL_NON_OBJECT_TOKENS.has(bareUpper)) {
            return null;
          }
          return {
            identifier,
            range: new monaco.Range(pos.lineNumber, start + 1, pos.lineNumber, end + 1)
          };
        }

        function clearGotoLinkHighlight() {
          if (gotoLinkDecorations.length > 0) {
            gotoLinkDecorations = editor.deltaDecorations(gotoLinkDecorations, []);
          }
          if (monacoEl) monacoEl.classList.remove("ctrl-hover-link");
        }

        function updateGotoLinkHighlight(pos) {
          if (!isCtrlPressed || !pos) {
            clearGotoLinkHighlight();
            return;
          }
          const hit = extractSqlIdentifierAtPosition(editor.getModel(), pos);
          if (!hit) {
            clearGotoLinkHighlight();
            return;
          }
          gotoLinkDecorations = editor.deltaDecorations(gotoLinkDecorations, [
            {
              range: hit.range,
              options: { inlineClassName: "sql-goto-link" }
            }
          ]);
          if (monacoEl) monacoEl.classList.add("ctrl-hover-link");
        }

        editor.onMouseMove((e) => {
          isCtrlPressed = Boolean(e.event && (e.event.ctrlKey || e.event.metaKey));
          lastMousePosition = (e.target && e.target.position) ? e.target.position : null;
          updateGotoLinkHighlight(lastMousePosition);
        });

        editor.onMouseLeave(() => {
          lastMousePosition = null;
          clearGotoLinkHighlight();
        });

        window.addEventListener("keydown", (e) => {
          if (e.key === "Control" || e.key === "Meta") {
            isCtrlPressed = true;
            if (lastMousePosition) updateGotoLinkHighlight(lastMousePosition);
          }
        });

        window.addEventListener("keyup", (e) => {
          if (e.key === "Control" || e.key === "Meta") {
            isCtrlPressed = false;
            clearGotoLinkHighlight();
          }
        });

        window.addEventListener("blur", () => {
          isCtrlPressed = false;
          clearGotoLinkHighlight();
        });

        editor.onMouseDown((e) => {
          if (!(e.event && (e.event.ctrlKey || e.event.metaKey))) return;
          if (!e.target || !e.target.position) return;
          const hit = extractSqlIdentifierAtPosition(editor.getModel(), e.target.position);
          if (hit) {
            e.event.preventDefault();
            e.event.stopPropagation();
            clearGotoLinkHighlight();
            postToHost("goToObjectDefinition", { identifier: hit.identifier });
          }
        });

        createTab({
          sql: "-- Write your T-SQL query here\nSELECT TOP 100 * FROM sysobjects WHERE xtype = 'U'\n"
        });

        applyWordWrap(wordWrapEnabled);
        resolve();
      });
    });
  }

  function getSqlToExecute() {
    if (!editor) return "";
    const selection = editor.getSelection();
    const selectedText = selection ? editor.getModel().getValueInRange(selection) : "";
    if (selectedText.trim().length > 0) {
      return selectedText;
    }
    return editor.getValue();
  }

  function executeCurrentSql() {
    if (isQueryRunning) return;
    const sql = getSqlToExecute();
    if (!sql.trim()) {
      showErrorView({
        message: "The editor has no SQL code to execute.",
        errors: [],
        elapsedMs: 0
      });
      return;
    }
    runningTabId = activeTabId;
    const activeTab = getActiveTab();
    if (activeTab) {
      activeTab.lastExecutedSql = sql;
      activeTab.connectionId = activeConnection.id || activeTab.connectionId;
      activeTab.connectionLabel = activeConnection.label || activeTab.connectionLabel;
      activeTab.database = currentDatabase || activeTab.database;
      const nextDetected = detectEditableTableFromSql(sql);
      if (activeTab.editState) {
        const sameTarget = Boolean(
          nextDetected &&
          nextDetected.table.toLowerCase() === (activeTab.editState.table || "").toLowerCase() &&
          (nextDetected.schema || "dbo").toLowerCase() === (activeTab.editState.schema || "dbo").toLowerCase()
        );
        if (!sameTarget) {
          activeTab.editState = null;
        } else {
          activeTab.editState.modifiedMap.clear();
          activeTab.editState.insertedRows.clear();
          activeTab.editState.deletedIds.clear();
          activeTab.editState.originalRowsById.clear();
        }
      }
      renderTabs();
    }
    postToHost("executeQuery", { sql, database: currentDatabase || "" });
  }

  function getActiveTab() {
    return tabs.find(t => t.id === activeTabId) || null;
  }

  let draggedTabId = null;

  function renderTabs() {
    const fragment = document.createDocumentFragment();
    for (const tab of tabs) {
      const el = document.createElement("div");
      el.className = "editor-tab" + (tab.id === activeTabId ? " active" : "");
      const ctxParts = [tab.connectionLabel, tab.database].filter(Boolean);
      el.title = ctxParts.length > 0 ? `${tab.title} (${ctxParts.join(" / ")})` : tab.title;
      el.draggable = true;
      el.dataset.tabId = tab.id;

      el.addEventListener("dragstart", (e) => {
        draggedTabId = tab.id;
        el.classList.add("dragging");
        if (e.dataTransfer) {
          e.dataTransfer.effectAllowed = "move";
          e.dataTransfer.setData("text/plain", tab.id);
        }
      });

      el.addEventListener("dragover", (e) => {
        if (!draggedTabId || draggedTabId === tab.id) return;
        e.preventDefault();
        if (e.dataTransfer) e.dataTransfer.dropEffect = "move";
        const rect = el.getBoundingClientRect();
        const isRight = (e.clientX - rect.left) > rect.width / 2;
        el.classList.toggle("drag-over-right", isRight);
        el.classList.toggle("drag-over-left", !isRight);
      });

      el.addEventListener("dragleave", () => {
        el.classList.remove("drag-over-left", "drag-over-right");
      });

      el.addEventListener("drop", (e) => {
        e.preventDefault();
        el.classList.remove("drag-over-left", "drag-over-right");
        if (!draggedTabId || draggedTabId === tab.id) return;
        const fromIdx = tabs.findIndex(t => t.id === draggedTabId);
        let toIdx = tabs.findIndex(t => t.id === tab.id);
        if (fromIdx < 0 || toIdx < 0) return;
        const rect = el.getBoundingClientRect();
        const isRight = (e.clientX - rect.left) > rect.width / 2;
        const [moved] = tabs.splice(fromIdx, 1);
        toIdx = tabs.findIndex(t => t.id === tab.id);
        tabs.splice(isRight ? toIdx + 1 : toIdx, 0, moved);
        draggedTabId = null;
        renderTabs();
      });

      el.addEventListener("dragend", () => {
        draggedTabId = null;
        document.querySelectorAll(".editor-tab.dragging, .editor-tab.drag-over-left, .editor-tab.drag-over-right")
          .forEach(node => node.classList.remove("dragging", "drag-over-left", "drag-over-right"));
      });

      const iconSpan = document.createElement("span");
      iconSpan.className = "editor-tab-icon";
      iconSpan.innerHTML = ICONS.fileCode;

      const titleSpan = document.createElement("span");
      titleSpan.className = "editor-tab-title";
      titleSpan.textContent = tab.title;

      const closeBtn = document.createElement("button");
      closeBtn.className = "editor-tab-close";
      closeBtn.innerHTML = ICONS.close;
      closeBtn.title = "Close tab";
      closeBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        closeTab(tab.id);
      });

      el.append(iconSpan, titleSpan, closeBtn);
      el.addEventListener("click", () => switchToTab(tab.id));
      el.addEventListener("auxclick", (e) => {
        if (e.button === 1) {
          e.preventDefault();
          closeTab(tab.id);
        }
      });

      fragment.appendChild(el);
    }

    dom.tabsList.innerHTML = "";
    dom.tabsList.appendChild(fragment);
    requestAnimationFrame(() => updateTabScrollButtons());
  }

  function showEmptyResultsView() {
    allRowsSelectedSet.clear();
    destroyAllTabulators();
    hideContextMenu();
    lastQueryResult = null;
    dom.errorPanel.classList.add("hidden");
    dom.errorPanel.innerHTML = "";
    dom.resultsGrid.classList.add("hidden");
    dom.resultsText.classList.add("hidden");
    if (dom.resultsChart) dom.resultsChart.classList.add("hidden");
    if (dom.editModeBar) dom.editModeBar.classList.add("hidden");
    if (dom.btnToggleEditMode) dom.btnToggleEditMode.classList.add("hidden");
    dom.resultsText.value = "";
    dom.emptyResults.classList.remove("hidden");
    dom.emptyResults.innerHTML = `
      <div class="empty-icon-ring">${ICONS.terminalLg}</div>
      <p class="empty-title">Ready to Run Queries</p>
      <p class="empty-desc">Press <kbd>F5</kbd> or <kbd>Ctrl+Enter</kbd> to execute the selected SQL or the full script.</p>
    `;
    dom.resultStatusBadge.textContent = "Ready";
    dom.resultStatusBadge.className = "badge badge-muted";
    dom.resultRows.textContent = "0 rows";
    dom.resultTime.textContent = "0 ms";
    setResultActionButtonsEnabled(false);
  }

  function createTab({ title = null, sql = "", savedQueryName = null, connectionId = null, connectionLabel = null, database = null } = {}) {
    if (!editor) return null;

    const id = `tab_${Date.now()}_${Math.random().toString(36).slice(2, 7)}`;
    const tabTitle = title || `Query ${tabCounter++}`;
    const model = monaco.editor.createModel(sql || "", "sql");

    const resolvedConnId = connectionId || activeConnection.id || null;
    const resolvedConnLabel = connectionLabel || (connectionId ? null : activeConnection.label) || null;
    const resolvedDb = database !== null
      ? database
      : (connectionId && connectionId !== activeConnection.id ? "" : (currentDatabase || ""));

    const tab = {
      id,
      title: tabTitle,
      savedQueryName: savedQueryName || null,
      model,
      viewState: null,
      lastResult: null,
      lastError: null,
      connectionId: resolvedConnId,
      connectionLabel: resolvedConnLabel,
      database: resolvedDb,
      resultsMode: resultsMode || "grid"
    };

    tabs.push(tab);
    switchToTab(id);
    return tab;
  }

  function switchToTab(tabId) {
    if (!editor) return;
    const target = tabs.find(t => t.id === tabId);
    if (!target) return;

    const current = getActiveTab();
    if (current && current.id !== target.id) {
      current.viewState = editor.saveViewState();
    }

    activeTabId = target.id;
    editor.setModel(target.model);
    if (target.viewState) {
      editor.restoreViewState(target.viewState);
    }

    setActiveQueryName(target.savedQueryName);
    resultsMode = target.resultsMode || "grid";
    applyResultsModeUi();
    renderTabs();

    // Restore this tab's saved connection and database if different from active context
    const targetConnId = target.connectionId || null;
    const targetDb = target.database || "";
    const connDiffers = Boolean(targetConnId && targetConnId !== activeConnection.id);
    const dbDiffers = Boolean(targetDb && targetDb !== currentDatabase);
    if (connDiffers || dbDiffers) {
      if (!connDiffers && availableDatabases.includes(targetDb)) {
        currentDatabase = targetDb;
        selectDatabaseOption(targetDb);
      }
      postToHost("switchTabContext", {
        connectionId: targetConnId || activeConnection.id || "",
        database: targetDb
      });
    }

    applyResultsCollapsedState(Boolean(target.resultsCollapsed), false);
    if (!target.resultsCollapsed) {
      if (typeof target.editorHeight === "number") {
        dom.editorPane.style.height = `${target.editorHeight}px`;
      } else {
        dom.editorPane.style.height = "";
      }
    }
    editor.layout();

    if (target.lastResult) {
      lastQueryResult = target.lastResult;
      dom.errorPanel.classList.add("hidden");
      dom.errorPanel.innerHTML = "";
      dom.resultTime.textContent = `${target.lastResult.elapsedMs} ms`;
      renderQueryResultView(target.lastResult);
    } else if (target.lastError) {
      renderErrorView(target.lastError);
    } else {
      showEmptyResultsView();
    }

    editor.focus();
  }

  function closeTab(tabId) {
    const idx = tabs.findIndex(t => t.id === tabId);
    if (idx < 0) return;

    const [removed] = tabs.splice(idx, 1);
    if (removed && removed.model) {
      removed.model.dispose();
    }

    if (tabs.length === 0) {
      activeTabId = null;
      createTab({ sql: "" });
      return;
    }

    if (tabId === activeTabId) {
      const nextTab = tabs[Math.min(idx, tabs.length - 1)];
      activeTabId = null;
      switchToTab(nextTab.id);
    } else {
      renderTabs();
    }
  }

  function insertTextAtCursor(text) {
    if (!editor) return;
    const selection = editor.getSelection();
    editor.executeEdits("schema-tree", [{
      range: selection,
      text,
      forceMoveMarkers: true
    }]);
    editor.focus();
  }

  function buildExecSqlForProc(proc) {
    const qualifiedName = formatQualifiedTable(proc);
    const params = Array.isArray(proc.columns) ? proc.columns.filter(c => c && c.name) : [];
    if (params.length === 0) {
      return `EXEC ${qualifiedName}\n`;
    }
    const paramLines = params.map(p => `    ${p.name} = NULL -- ${formatColumnType(p)}`);
    return `EXEC ${qualifiedName}\n${paramLines.join(",\n")}\n`;
  }

  function openProcedureInEditor(proc) {
    if (!proc) return;
    postToHost("getObjectDefinition", {
      schema: proc.schemaName || "dbo",
      name: proc.name
    });
  }

  function buildTableTreeNode(table, colsToRender, meta, isSearchExpanded) {
    const displayName = formatDisplayTableName(table);
    const qualifiedName = formatQualifiedTable(table);
    const isProc = meta.type === "P";

    const tableNode = document.createElement("div");
    tableNode.className = "tree-table" + (isSearchExpanded ? " expanded" : "");

    const row = document.createElement("div");
    row.className = "tree-table-row";
    row.title = isProc
      ? `${displayName} (${colsToRender.length} parameters) — Click to open script`
      : `${displayName} (${colsToRender.length} columns) — Double-click to insert`;

    const chevron = document.createElement("span");
    chevron.className = "tree-chevron";
    chevron.innerHTML = ICONS.chevronRight;
    if (isProc && colsToRender.length === 0) {
      chevron.style.visibility = "hidden";
    }
    if (isProc) {
      chevron.title = "Toggle parameters";
      chevron.addEventListener("click", (e) => {
        e.stopPropagation();
        tableNode.classList.toggle("expanded");
      });
    }

    const badge = document.createElement("span");
    badge.className = `obj-icon ${meta.badgeClass}`;
    badge.innerHTML = meta.icon;
    badge.title = meta.detailLabel;

    const nameEl = document.createElement("span");
    nameEl.className = "tree-table-name";
    if (table.schemaName) {
      const schemaPrefix = document.createElement("span");
      schemaPrefix.className = "tree-schema-prefix";
      schemaPrefix.textContent = `${table.schemaName}.`;
      nameEl.append(schemaPrefix, document.createTextNode(table.name));
    } else {
      nameEl.textContent = table.name;
    }

    const quickBtn = document.createElement("button");
    quickBtn.className = "tree-quick-btn";
    if (isProc) {
      quickBtn.textContent = "EXEC";
      quickBtn.title = `Insert EXEC ${qualifiedName}`;
      quickBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        insertTextAtCursor(buildExecSqlForProc(table));
      });
    } else {
      quickBtn.textContent = "TOP 100";
      quickBtn.title = `Insert SELECT TOP 100 * FROM ${qualifiedName}`;
      quickBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        insertTextAtCursor(`SELECT TOP 100 * FROM ${qualifiedName}\n`);
      });
    }

    row.append(chevron, badge, nameEl, quickBtn);

    row.addEventListener("click", () => {
      if (isProc) {
        openProcedureInEditor(table);
      } else {
        tableNode.classList.toggle("expanded");
      }
    });

    row.addEventListener("dblclick", (e) => {
      e.stopPropagation();
      if (!isProc) {
        insertTextAtCursor(qualifiedName);
      }
    });

    row.addEventListener("contextmenu", (e) => {
      e.preventDefault();
      e.stopPropagation();
      contextMenuTable = table;
      showTableContextMenu(e.clientX, e.clientY);
    });

    const colsContainer = document.createElement("div");
    colsContainer.className = "tree-columns";

    for (const col of colsToRender) {
      const colRow = document.createElement("div");
      colRow.className = "tree-col-row";
      colRow.title = `${displayName}.${col.name} (${formatColumnType(col)}) — Double-click to insert`;

      const colLeft = document.createElement("div");
      colLeft.className = "tree-col-left";

      const colDot = document.createElement("span");
      colDot.className = "tree-col-dot";

      const colName = document.createElement("span");
      colName.className = "tree-col-name";
      colName.textContent = col.name;

      colLeft.append(colDot, colName);

      const colType = document.createElement("span");
      colType.className = "tree-col-type";
      colType.textContent = formatColumnType(col);

      colRow.append(colLeft, colType);
      colRow.addEventListener("dblclick", (e) => {
        e.stopPropagation();
        insertTextAtCursor(col.name);
      });

      colsContainer.appendChild(colRow);
    }

    tableNode.append(row, colsContainer);
    return tableNode;
  }

  function renderSchemaTree() {
    const query = dom.schemaSearch.value.trim().toLowerCase();
    dom.btnClearSearch.classList.toggle("hidden", query.length === 0);

    if (schemaTables.length === 0) {
      dom.schemaSummary.textContent = "0 tables/views";
      dom.schemaTree.innerHTML = `
        <div class="empty-state">
          <div class="empty-icon-ring">${ICONS.databaseLg}</div>
          <p class="empty-title">No Objects Loaded</p>
          <p class="empty-desc">Connect to SQL Server or open a <strong>.udl</strong> file to browse tables and views.</p>
          <div class="empty-actions">
            <button id="btn-open-sql-empty" class="primary-btn">${ICONS.plus}<span>SQL Server</span></button>
            <button id="btn-open-udl-empty" class="secondary-btn">${ICONS.folder}<span>Open .udl</span></button>
          </div>
        </div>
      `;
      const sqlBtn = document.getElementById("btn-open-sql-empty");
      if (sqlBtn) sqlBtn.addEventListener("click", () => postToHost("openSqlDialog"));
      const udlBtn = document.getElementById("btn-open-udl-empty");
      if (udlBtn) udlBtn.addEventListener("click", () => postToHost("openUdl"));
      return;
    }

    const groupsByType = new Map(SCHEMA_GROUPS.map(g => [g.type, []]));
    let visibleTables = 0;

    for (const table of schemaTables) {
      const fullNameLower = formatDisplayTableName(table).toLowerCase();
      const tableMatches = !query ||
        table.name.toLowerCase().includes(query) ||
        (table.schemaName || "").toLowerCase().includes(query) ||
        fullNameLower.includes(query);
      const matchingColumns = query
        ? table.columns.filter(c => c.name.toLowerCase().includes(query) || c.dataType.toLowerCase().includes(query))
        : table.columns;

      if (!tableMatches && matchingColumns.length === 0) {
        continue;
      }

      visibleTables++;
      const colsToRender = tableMatches ? table.columns : matchingColumns;
      const meta = getObjectMeta(table.objectType);
      groupsByType.get(meta.type).push({ table, colsToRender, meta });
    }

    const fragment = document.createDocumentFragment();

    for (const group of SCHEMA_GROUPS) {
      const items = groupsByType.get(group.type) || [];
      if (query && items.length === 0) {
        continue;
      }

      const isExpanded = query ? true : expandedGroups.has(group.type);
      const groupNode = document.createElement("div");
      groupNode.className = "tree-group" + (isExpanded ? " expanded" : "");

      const header = document.createElement("div");
      header.className = "tree-group-header";

      const chevron = document.createElement("span");
      chevron.className = "tree-group-chevron";
      chevron.innerHTML = ICONS.chevronRight;

      const groupIcon = document.createElement("span");
      groupIcon.className = `tree-group-icon ${group.badgeClass}`;
      groupIcon.innerHTML = group.icon;

      const title = document.createElement("span");
      title.className = "tree-group-title";
      title.textContent = group.label;

      const count = document.createElement("span");
      count.className = "tree-group-count";
      count.textContent = String(items.length);

      header.append(chevron, groupIcon, title, count);
      header.addEventListener("click", () => {
        if (!query) {
          if (expandedGroups.has(group.type)) {
            expandedGroups.delete(group.type);
          } else {
            expandedGroups.add(group.type);
          }
        }
        groupNode.classList.toggle("expanded");
      });

      const itemsContainer = document.createElement("div");
      itemsContainer.className = "tree-group-items";

      for (const item of items) {
        itemsContainer.appendChild(
          buildTableTreeNode(item.table, item.colsToRender, item.meta, Boolean(query))
        );
      }

      groupNode.append(header, itemsContainer);
      fragment.appendChild(groupNode);
    }

    // Linked Servers group
    const filteredLinks = query
      ? linkedServers.filter(ls =>
          (ls.name || "").toLowerCase().includes(query) ||
          (ls.dataSource || "").toLowerCase().includes(query) ||
          (ls.provider || "").toLowerCase().includes(query))
      : linkedServers;

    if (!query || filteredLinks.length > 0) {
      const lsGroup = document.createElement("div");
      const lsExpanded = Boolean(query) || expandedGroups.has("LS");
      lsGroup.className = "tree-group" + (lsExpanded ? " expanded" : "");

      const lsHeader = document.createElement("div");
      lsHeader.className = "tree-group-header";

      const lsChev = document.createElement("span");
      lsChev.className = "tree-chevron";
      lsChev.innerHTML = ICONS.chevronRight;

      const lsIcon = document.createElement("span");
      lsIcon.className = "tree-group-icon obj-view";
      lsIcon.innerHTML = `<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"></path><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"></path></svg>`;

      const lsTitle = document.createElement("span");
      lsTitle.className = "tree-group-title";
      lsTitle.textContent = "Linked Servers";

      const lsAddBtn = document.createElement("button");
      lsAddBtn.type = "button";
      lsAddBtn.className = "ai-history-del";
      lsAddBtn.textContent = "+";
      lsAddBtn.title = "Add Linked Server";
      lsAddBtn.addEventListener("click", (e) => {
        e.stopPropagation();
        postToHost("openAddLinkedServer", null);
      });

      const lsCount = document.createElement("span");
      lsCount.className = "tree-group-count";
      lsCount.textContent = String(filteredLinks.length);

      lsHeader.append(lsChev, lsIcon, lsTitle, lsAddBtn, lsCount);
      lsHeader.addEventListener("click", () => {
        if (!query) {
          if (expandedGroups.has("LS")) expandedGroups.delete("LS");
          else expandedGroups.add("LS");
        }
        lsGroup.classList.toggle("expanded");
      });

      const lsItems = document.createElement("div");
      lsItems.className = "tree-group-items";

      for (const ls of filteredLinks) {
        const lsNode = document.createElement("div");
        const isLsExpanded = expandedLinkedServers.has(ls.name);
        lsNode.className = "tree-table" + (isLsExpanded ? " expanded" : "");

        const row = document.createElement("div");
        row.className = "tree-table-row";
        row.title = `${ls.name} (${ls.provider || "OLE-DB"} · ${ls.dataSource || ""}${ls.catalog ? " · " + ls.catalog : ""})`;

        const chev = document.createElement("span");
        chev.className = "tree-chevron";
        chev.innerHTML = ICONS.chevronRight;

        const badge = document.createElement("span");
        badge.className = "obj-icon obj-linked";
        badge.innerHTML = `<svg class="ui-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"></path><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"></path></svg>`;

        const nameSpan = document.createElement("span");
        nameSpan.className = "tree-table-name";
        nameSpan.textContent = ls.name;

        const delBtn = document.createElement("button");
        delBtn.type = "button";
        delBtn.className = "tree-linked-del";
        delBtn.textContent = "✕";
        delBtn.title = `Drop linked server ${ls.name}`;
        delBtn.addEventListener("click", (e) => {
          e.stopPropagation();
          postToHost("dropLinkedServer", { name: ls.name });
        });

        row.addEventListener("click", () => {
          if (expandedLinkedServers.has(ls.name)) {
            expandedLinkedServers.delete(ls.name);
            lsNode.classList.remove("expanded");
          } else {
            expandedLinkedServers.add(ls.name);
            lsNode.classList.add("expanded");
            if (!linkedServerTables[ls.name]) {
              postToHost("loadLinkedServerTables", { name: ls.name });
            }
          }
        });

        row.addEventListener("dblclick", () => {
          const snippet = ls.catalog
            ? `SELECT TOP 100 * FROM [${ls.name}].[${ls.catalog}].[dbo].[TableName];\n`
            : `SELECT TOP 100 * FROM OPENQUERY([${ls.name}], 'SELECT TOP 100 * FROM dbo.TableName');\n`;
          insertSqlIntoEditor(snippet);
        });

        row.append(chev, badge, nameSpan, delBtn);

        const subList = document.createElement("div");
        subList.className = "tree-table-columns";
        const cachedTables = linkedServerTables[ls.name];
        if (cachedTables === undefined) {
          const loadingRow = document.createElement("div");
          loadingRow.className = "tree-col-row";
          loadingRow.innerHTML = `<span class="tree-col-name" style="opacity:0.65">Click to load tables...</span>`;
          subList.appendChild(loadingRow);
        } else if (cachedTables.length === 0) {
          const emptyRow = document.createElement("div");
          emptyRow.className = "tree-col-row";
          emptyRow.innerHTML = `<span class="tree-col-name" style="opacity:0.65">No tables found (use OPENQUERY)</span>`;
          subList.appendChild(emptyRow);
        } else {
          for (const rt of cachedTables) {
            const tRow = document.createElement("div");
            tRow.className = "tree-col-row";
            tRow.style.cursor = "pointer";
            tRow.title = `Insert SELECT TOP 100 from ${rt.schema}.${rt.name}`;
            tRow.innerHTML = `<span class="tree-col-name">${escapeHtml(rt.schema)}.${escapeHtml(rt.name)}</span><span class="tree-col-meta">${escapeHtml(rt.tableType === "VIEW" ? "view" : "table")}</span>`;
            tRow.addEventListener("click", (e) => {
              e.stopPropagation();
              const full = rt.catalog
                ? `[${ls.name}].[${rt.catalog}].[${rt.schema}].[${rt.name}]`
                : `[${ls.name}]..[${rt.schema}].[${rt.name}]`;
              insertSqlIntoEditor(`SELECT TOP 100 * FROM ${full};\n`);
            });
            subList.appendChild(tRow);
          }
        }

        lsNode.append(row, subList);
        lsItems.appendChild(lsNode);
      }

      // Cross-Server @import helper snippet
      const crossNode = document.createElement("div");
      crossNode.className = "tree-table";
      const crossRow = document.createElement("div");
      crossRow.className = "tree-table-row";
      crossRow.title = "Insert cross-server @import template (works between SQL 7 and SQL 2019+)";
      const crossChev = document.createElement("span");
      crossChev.className = "tree-chevron";
      crossChev.style.visibility = "hidden";
      crossChev.innerHTML = ICONS.chevronRight;
      const crossBadge = document.createElement("span");
      crossBadge.className = "obj-icon obj-linked";
      crossBadge.textContent = "+";
      const crossLabel = document.createElement("span");
      crossLabel.className = "tree-table-name";
      crossLabel.textContent = "Cross-Server @import";
      crossRow.append(crossChev, crossBadge, crossLabel);
      crossRow.addEventListener("click", () => {
        const tpl = [
          "-- @import #RemoteData FROM [NombreConexionGuardada]",
          "-- SELECT TOP 100 * FROM dbo.TablaRemota",
          "-- @endimport",
          "",
          "SELECT * FROM #RemoteData;",
          ""
        ].join("\n");
        insertSqlIntoEditor(tpl);
      });
      crossNode.appendChild(crossRow);
      lsItems.appendChild(crossNode);

      lsGroup.append(lsHeader, lsItems);
      fragment.appendChild(lsGroup);
    }

    const dbPrefix = currentDatabase ? `${currentDatabase} · ` : "";
    dom.schemaSummary.textContent = query
      ? `${dbPrefix}${visibleTables} of ${schemaTables.length} objects`
      : `${dbPrefix}${schemaTables.length} objects`;

    dom.schemaTree.innerHTML = "";
    if (visibleTables === 0) {
      dom.schemaTree.innerHTML = `<div class="empty-state"><p>No matches for "${escapeHtml(dom.schemaSearch.value)}".</p></div>`;
    } else {
      dom.schemaTree.appendChild(fragment);
    }
  }

  const ACCENT_PALETTES = {
    blue:    { main: "#3b82f6", hover: "#60a5fa", soft: "rgba(59, 130, 246, 0.16)", sel: "rgba(59, 130, 246, 0.22)", selStrong: "rgba(59, 130, 246, 0.32)", codeColor: "#4d8ee8" },
    red:     { main: "#dc2626", hover: "#ef4444", soft: "rgba(220, 38, 38, 0.18)", sel: "rgba(220, 38, 38, 0.24)", selStrong: "rgba(220, 38, 38, 0.36)", codeColor: "#d94b42" },
    emerald: { main: "#10b981", hover: "#34d399", soft: "rgba(16, 185, 129, 0.16)", sel: "rgba(16, 185, 129, 0.22)", selStrong: "rgba(16, 185, 129, 0.32)", codeColor: "#32b886" },
    violet:  { main: "#8b5cf6", hover: "#a78bfa", soft: "rgba(139, 92, 246, 0.16)", sel: "rgba(139, 92, 246, 0.22)", selStrong: "rgba(139, 92, 246, 0.32)", codeColor: "#9570e8" },
    amber:   { main: "#f59e0b", hover: "#fbbf24", soft: "rgba(245, 158, 11, 0.16)", sel: "rgba(245, 158, 11, 0.22)", selStrong: "rgba(245, 158, 11, 0.32)", codeColor: "#e09b2d" },
    rose:    { main: "#f43f5e", hover: "#fb7185", soft: "rgba(244, 63, 94, 0.16)", sel: "rgba(244, 63, 94, 0.22)", selStrong: "rgba(244, 63, 94, 0.32)", codeColor: "#e0556e" },
    cyan:    { main: "#06b6d4", hover: "#22d3ee", soft: "rgba(6, 182, 212, 0.16)", sel: "rgba(6, 182, 212, 0.22)", selStrong: "rgba(6, 182, 212, 0.32)", codeColor: "#2db5cc" }
  };

  function applyAccent(accent) {
    const key = typeof accent === "string" ? accent.toLowerCase() : "default";
    const targetStyle = document.body.style;
    const palette = ACCENT_PALETTES[key];
    if (!palette) {
      targetStyle.removeProperty("--accent");
      targetStyle.removeProperty("--accent-hover");
      targetStyle.removeProperty("--accent-soft");
      targetStyle.removeProperty("--bg-selected");
      targetStyle.removeProperty("--bg-selected-strong");
      targetStyle.removeProperty("--ai-code-color");
    } else {
      targetStyle.setProperty("--accent", palette.main);
      targetStyle.setProperty("--accent-hover", palette.hover);
      targetStyle.setProperty("--accent-soft", palette.soft);
      targetStyle.setProperty("--bg-selected", palette.sel);
      targetStyle.setProperty("--bg-selected-strong", palette.selStrong);
      targetStyle.setProperty("--ai-code-color", palette.codeColor);
    }
  }

  function applyEditorFontSize(size) {
    const parsed = Math.max(10, Math.min(32, Number(size) || 14));
    editorFontSize = parsed;
    localStorage.setItem("legacySqlClient.editorFontSize", String(parsed));
    if (editor) {
      editor.updateOptions({
        fontSize: parsed,
        lineHeight: Math.round(parsed * 1.55)
      });
    }
  }

  function applyTheme(theme, accent) {
    currentTheme = theme === "light" ? "light" : theme === "monokai" ? "monokai" : "dark";
    localStorage.setItem("legacySqlClient.theme", currentTheme);
    document.body.classList.toggle("theme-light", currentTheme === "light");
    document.body.classList.toggle("theme-monokai", currentTheme === "monokai");
    if (typeof accent === "string") {
      applyAccent(accent);
    }
    if (window.monaco && window.monaco.editor) {
      monaco.editor.setTheme(
        currentTheme === "light" ? "modern-light" : currentTheme === "monokai" ? "modern-monokai" : "modern-dark"
      );
    }
  }

  function applyWordWrap(enabled) {
    wordWrapEnabled = Boolean(enabled);
    localStorage.setItem("legacySqlClient.wordWrap", wordWrapEnabled ? "on" : "off");
    if (editor) {
      editor.updateOptions({ wordWrap: wordWrapEnabled ? "on" : "off" });
    }
    dom.btnWordWrap.classList.toggle("active", wordWrapEnabled);
    dom.btnWordWrap.setAttribute("aria-pressed", String(wordWrapEnabled));
  }

  function applyResultsModeUi() {
    dom.btnModeGrid.classList.toggle("active", resultsMode === "grid");
    dom.btnModeText.classList.toggle("active", resultsMode === "text");
    if (dom.btnModeChart) {
      dom.btnModeChart.classList.toggle("active", resultsMode === "chart");
    }
  }

  function setResultsMode(mode) {
    resultsMode = (mode === "text" || mode === "chart") ? mode : "grid";
    const activeTab = getActiveTab();
    if (activeTab) {
      activeTab.resultsMode = resultsMode;
    }
    localStorage.setItem("legacySqlClient.resultsMode", resultsMode);
    applyResultsModeUi();
    if (lastQueryResult && !isQueryRunning) {
      renderQueryResultView(lastQueryResult);
    }
  }

  function setResultActionButtonsEnabled(enabled) {
    if (dom.btnResultsExportMenu) dom.btnResultsExportMenu.disabled = !enabled;
    dom.btnCopyNoHeaders.disabled = !enabled;
    dom.btnCopyWithHeaders.disabled = !enabled;
    if (dom.btnCopyInsert) dom.btnCopyInsert.disabled = !enabled;
    if (dom.btnCopyJson) dom.btnCopyJson.disabled = !enabled;
    if (dom.btnDiffResults) dom.btnDiffResults.disabled = !enabled;
    dom.btnExportCsv.disabled = !enabled;
    if (!enabled && dom.resultsExportDropdown) {
      dom.resultsExportDropdown.classList.add("hidden");
    }
  }

  function destroyAllTabulators() {
    for (const inst of tabulatorInstances) {
      try {
        if (inst) inst.destroy();
      } catch {
        // Ignore destroy errors.
      }
    }
    tabulatorInstances = [];
    dom.resultsGrid.innerHTML = "";
    dom.resultsGrid.classList.remove("multi-result", "grid-all-selected");
  }

  function getResultSet(index) {
    if (!lastQueryResult || !Array.isArray(lastQueryResult.resultSets)) {
      return null;
    }
    const idx = typeof index === "number" ? index : activeResultSetIndex;
    return lastQueryResult.resultSets[idx] || null;
  }

  function getGridContainerForResultSet(index) {
    if (!lastQueryResult || !Array.isArray(lastQueryResult.resultSets)) {
      return null;
    }
    if (lastQueryResult.resultSets.length === 1) {
      return dom.resultsGrid;
    }
    return dom.resultsGrid.querySelector(`.result-set-grid[data-rs-index="${index}"]`);
  }

  function setActiveResultSet(index) {
    activeResultSetIndex = index;
    const cards = dom.resultsGrid.querySelectorAll(".result-set-card");
    for (const card of cards) {
      card.classList.toggle("active", Number(card.dataset.rsIndex) === index);
    }
  }

  function updateSelectAllCornerVisual(index) {
    const container = getGridContainerForResultSet(index);
    if (!container) return;
    const corner = container.querySelector(".select-all-corner");
    if (corner) {
      corner.classList.toggle("active", allRowsSelectedSet.has(index));
    }
  }

  function setAllRowsSelected(selected, index) {
    const idx = typeof index === "number" ? index : activeResultSetIndex;
    const container = getGridContainerForResultSet(idx);
    const tableInst = tabulatorInstances[idx];
    if (!container || !tableInst) {
      return;
    }

    if (selected) {
      allRowsSelectedSet.add(idx);
      container.classList.add("grid-all-selected");
      tableInst.selectRow();
    } else {
      allRowsSelectedSet.delete(idx);
      container.classList.remove("grid-all-selected");
      tableInst.deselectRow();
    }
    updateSelectAllCornerVisual(idx);
  }

  function toggleSelectAllRows(index) {
    const idx = typeof index === "number" ? index : activeResultSetIndex;
    if (!tabulatorInstances[idx] || !lastQueryResult || lastQueryResult.isNonQuery) {
      return;
    }
    setActiveResultSet(idx);
    setAllRowsSelected(!allRowsSelectedSet.has(idx), idx);
  }

  function sanitizeSingleLineCell(value) {
    if (value === null || value === undefined) {
      return "";
    }
    return String(value).replace(/[\t\r\n]+/g, " ");
  }

  function formatSingleResultSetAsText(rs, showHeading) {
    const lines = [];
    if (showHeading) {
      lines.push(`--- Result #${rs.index} (${rs.rowCount} rows) ---`);
    }

    const colNames = rs.columns.map(c => sanitizeSingleLineCell(c.name));
    const widths = colNames.map(name => name.length);

    const formattedRows = rs.rows.map((row) =>
      rs.columns.map((col, idx) => {
        const raw = row[col.field];
        const str = raw === null || raw === undefined ? "NULL" : sanitizeSingleLineCell(raw);
        if (str.length > widths[idx]) {
          widths[idx] = str.length;
        }
        return str;
      })
    );

    lines.push(colNames.map((name, idx) => name.padEnd(widths[idx])).join("  "));
    lines.push(widths.map(w => "-".repeat(w)).join("  "));

    for (const rowVals of formattedRows) {
      lines.push(rowVals.map((val, idx) => val.padEnd(widths[idx])).join("  "));
    }

    lines.push(`(${rs.rowCount} rows)`);
    return lines.join("\r\n");
  }

  function formatResultsAsText(result) {
    if (!result.resultSets || result.resultSets.length === 0) {
      return `(${result.rowsAffected} rows affected)`;
    }

    const multiple = result.resultSets.length > 1;
    return result.resultSets
      .map(rs => formatSingleResultSetAsText(rs, multiple))
      .join("\r\n\r\n");
  }

  function buildTsv(includeHeaders, resultSetIndex) {
    const idx = typeof resultSetIndex === "number" ? resultSetIndex : activeResultSetIndex;
    const rs = getResultSet(idx);
    if (!rs || !rs.columns || rs.columns.length === 0) {
      return "";
    }

    let sourceRows = rs.rows;
    const tableInst = tabulatorInstances[idx];
    if (resultsMode === "grid" && !allRowsSelectedSet.has(idx) && tableInst) {
      const selectedRows = tableInst.getSelectedData();
      if (selectedRows && selectedRows.length > 0) {
        sourceRows = selectedRows;
      }
    }

    const lines = [];
    if (includeHeaders) {
      lines.push(rs.columns.map(c => sanitizeSingleLineCell(c.name)).join("\t"));
    }

    for (const row of sourceRows) {
      const line = rs.columns
        .map((c) => {
          const val = row[c.field];
          return val === null || val === undefined ? "" : sanitizeSingleLineCell(val);
        })
        .join("\t");
      lines.push(line);
    }

    return lines.join("\r\n");
  }

  function flashCopiedButton(button) {
    if (!button) return;
    const originalHtml = button.dataset.originalHtml || button.innerHTML;
    button.dataset.originalHtml = originalHtml;
    button.innerHTML = `${ICONS.check}<span>Copied</span>`;
    clearTimeout(button._copyTimer);
    button._copyTimer = setTimeout(() => {
      button.innerHTML = originalHtml;
    }, 1400);
  }

  function copyResults(includeHeaders, sourceButton, resultSetIndex) {
    const tsv = buildTsv(includeHeaders, resultSetIndex);
    if (!tsv) return;

    if (window.chrome && window.chrome.webview) {
      postToHost("copyToClipboard", { text: tsv });
    } else if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(tsv).catch(() => {});
    }

    flashCopiedButton(sourceButton || (includeHeaders ? dom.btnCopyWithHeaders : dom.btnCopyNoHeaders));
    showToast(includeHeaders ? "Copied with headers" : "Copied to clipboard");
  }

  function hideContextMenu() {
    dom.gridContextMenu.classList.add("hidden");
    dom.tableContextMenu.classList.add("hidden");
  }

  function showContextMenu(x, y) {
    dom.tableContextMenu.classList.add("hidden");
    dom.gridContextMenu.classList.remove("hidden");
    const rect = dom.gridContextMenu.getBoundingClientRect();
    const maxX = Math.max(4, window.innerWidth - rect.width - 4);
    const maxY = Math.max(4, window.innerHeight - rect.height - 4);
    dom.gridContextMenu.style.left = `${Math.min(x, maxX)}px`;
    dom.gridContextMenu.style.top = `${Math.min(y, maxY)}px`;
  }

  function showTableContextMenu(x, y) {
    dom.gridContextMenu.classList.add("hidden");
    const isProc = contextMenuTable && (contextMenuTable.objectType || "").toUpperCase() === "P";
    dom.tableContextMenu.querySelectorAll(".proc-only").forEach(el => el.classList.toggle("hidden", !isProc));
    dom.tableContextMenu.querySelectorAll(".table-only").forEach(el => el.classList.toggle("hidden", isProc));
    dom.tableContextMenu.classList.remove("hidden");
    const rect = dom.tableContextMenu.getBoundingClientRect();
    const maxX = Math.max(4, window.innerWidth - rect.width - 4);
    const maxY = Math.max(4, window.innerHeight - rect.height - 4);
    dom.tableContextMenu.style.left = `${Math.min(x, maxX)}px`;
    dom.tableContextMenu.style.top = `${Math.min(y, maxY)}px`;
  }

  function openTableQuickQuery(table, sql, autoExecute) {
    if (!table) return null;
    const tab = createTab({ title: table.name, sql });
    if (autoExecute) {
      executeCurrentSql();
    } else if (editor) {
      const model = editor.getModel();
      if (model) {
        const lastLine = model.getLineCount();
        const lastCol = model.getLineMaxColumn(lastLine);
        editor.setPosition({ lineNumber: lastLine, column: lastCol });
        editor.focus();
      }
    }
    return tab;
  }

  function collapseAllSchemaNodes() {
    expandedGroups.clear();
    const openGroups = dom.schemaTree.querySelectorAll(".tree-group.expanded");
    for (const g of openGroups) {
      g.classList.remove("expanded");
    }
    const openTables = dom.schemaTree.querySelectorAll(".tree-table.expanded");
    for (const t of openTables) {
      t.classList.remove("expanded");
    }
  }

  function setRunningUiState(running) {
    isQueryRunning = Boolean(running);
  }

  function applyResultsCollapsedState(collapsed, persistToTab = true) {
    const isCollapsed = Boolean(collapsed);
    if (dom.resultsPane) {
      dom.resultsPane.classList.toggle("collapsed", isCollapsed);
    }
    if (dom.editorPane) {
      dom.editorPane.classList.toggle("results-collapsed", isCollapsed);
      if (!isCollapsed) {
        const tab = getActiveTab();
        if (tab && typeof tab.editorHeight === "number") {
          dom.editorPane.style.height = `${tab.editorHeight}px`;
        } else {
          dom.editorPane.style.height = "";
        }
      }
    }
    setupTabScrollButton(dom.btnTabsScrollLeft, -1);
    setupTabScrollButton(dom.btnTabsScrollRight, 1);
    if (dom.tabsList) {
      dom.tabsList.addEventListener("scroll", () => updateTabScrollButtons(), { passive: true });
    }
    window.addEventListener("resize", () => updateTabScrollButtons());

    if (dom.btnToggleResultsCollapse) {
      dom.btnToggleResultsCollapse.title = isCollapsed ? "Restore results panel" : "Minimize results panel";
    }
    if (persistToTab) {
      const tab = getActiveTab();
      if (tab) {
        tab.resultsCollapsed = isCollapsed;
      }
    }
    if (editor) {
      requestAnimationFrame(() => editor.layout());
    }
  }

  function showQueryRunning() {
    applyResultsCollapsedState(false, true);
    setRunningUiState(true);
    allRowsSelectedSet.clear();
    dom.resultsGrid.classList.remove("grid-all-selected");
    hideContextMenu();
    setResultActionButtonsEnabled(false);
    dom.resultStatusBadge.textContent = "Running...";
    dom.resultStatusBadge.className = "badge badge-running";
    dom.resultRows.textContent = "...";
    dom.resultTime.textContent = "...";
  }

  function createTabulatorForResultSet(targetElement, rs, index, heightValue) {
    const clearAllSelectedOnDataInteraction = () => {
      setActiveResultSet(index);
      if (allRowsSelectedSet.has(index)) {
        allRowsSelectedSet.delete(index);
        targetElement.classList.remove("grid-all-selected");
        updateSelectAllCornerVisual(index);
      }
    };

    const rowNumColumn = {
      title: "",
      field: "__rownum__",
      formatter: "rownum",
      titleFormatter: () => '<div class="select-all-corner" title="Select all results"></div>',
      hozAlign: "right",
      headerHozAlign: "center",
      width: 54,
      minWidth: 46,
      headerSort: false,
      resizable: false,
      frozen: true,
      clipboard: false,
      cssClass: "rownum-cell",
      headerClick: () => toggleSelectAllRows(index),
      cellClick: (_e, cell) => {
        clearAllSelectedOnDataInteraction();
        cell.getRow().toggleSelect();
      }
    };

    const activeTab = getActiveTab();
    const editEnabled = index === 0 && Boolean(activeTab && activeTab.editState && activeTab.editState.enabled);
    const identitySet = new Set(
      (editEnabled && Array.isArray(activeTab.editState.identityColumns) ? activeTab.editState.identityColumns : [])
        .map(c => c.toLowerCase())
    );

    const gridData = editEnabled
      ? prepareEditRows(activeTab, rs)
      : rs.rows;

    const dataColumns = rs.columns.map((col) => {
      const isIdentity = identitySet.has((col.name || "").toLowerCase());
      return {
        title: col.name,
        field: col.field,
        headerSort: true,
        minWidth: 90,
        editor: editEnabled && !isIdentity ? "input" : false,
        cellClick: () => clearAllSelectedOnDataInteraction(),
        cellDblClick: editEnabled
          ? undefined
          : (_e, cell) => openCellInspector(col.name, cell.getValue(), cell.getElement(), col.dataType),
        cellEdited: editEnabled
          ? (cell) => handleEditCellChanged(activeTab, rs, cell, col)
          : undefined,
        formatter: (cell) => {
          const val = cell.getValue();
          if (val === null || val === undefined) {
            return '<span class="null-val">NULL</span>';
          }
          return escapeHtml(val);
        }
      };
    });

    const instance = new Tabulator(targetElement, {
      data: gridData,
      columns: [rowNumColumn, ...dataColumns],
      height: heightValue,
      layout: "fitDataStretch",
      nestedFieldSeparator: false,
      placeholder: "",
      selectableRows: true,
      clipboard: false,
      columnDefaults: {
        resizable: true
      }
    });

    instance.on("tableBuilt", () => {
      const headerCell = targetElement.querySelector('.tabulator-col[tabulator-field="__rownum__"]');
      if (headerCell) {
        headerCell.classList.add("rownum-col-header");
      }
    });

    tabulatorInstances[index] = instance;
  }

  function renderQueryResultView(result) {
    hideContextMenu();
    allRowsSelectedSet.clear();
    activeResultSetIndex = 0;
    destroyAllTabulators();

    const resultSets = Array.isArray(result.resultSets) ? result.resultSets : [];

    if (result.isNonQuery || resultSets.length === 0) {
      dom.resultsGrid.classList.add("hidden");
      dom.resultsText.classList.add("hidden");
      dom.resultsText.value = "";
      dom.emptyResults.classList.remove("hidden");
      dom.emptyResults.innerHTML = `
        <div class="empty-icon-ring">${ICONS.checkCircleLg}</div>
        <p class="empty-title">Command Completed</p>
        <p class="empty-desc">Rows affected: <strong>${result.rowsAffected}</strong> (${result.elapsedMs} ms)</p>
      `;
      dom.resultStatusBadge.textContent = "Completed";
      dom.resultStatusBadge.className = "badge badge-success";
      dom.resultRows.textContent = `${result.rowsAffected} affected`;
      setResultActionButtonsEnabled(false);
      return;
    }

    dom.emptyResults.classList.add("hidden");
    dom.resultStatusBadge.textContent = "OK";
    dom.resultStatusBadge.className = "badge badge-success";
    dom.resultRows.textContent = resultSets.length > 1
      ? `${resultSets.length} tables · ${result.totalRowCount.toLocaleString()} rows`
      : (resultSets[0].rowCount > (resultSets[0].rows ? resultSets[0].rows.length : 0)
        ? `First ${resultSets[0].rows.length.toLocaleString()} of ${resultSets[0].rowCount.toLocaleString()} rows`
        : `${result.totalRowCount.toLocaleString()} rows`);
    setResultActionButtonsEnabled(true);

    if (resultsMode === "text") {
      dom.resultsGrid.classList.add("hidden");
      if (dom.resultsChart) dom.resultsChart.classList.add("hidden");
      dom.resultsText.classList.remove("hidden");
      dom.resultsText.value = formatResultsAsText(result);
      dom.resultsText.scrollTop = 0;
      dom.resultsText.scrollLeft = 0;
      return;
    }

    if (resultsMode === "chart" && dom.resultsChart) {
      dom.resultsGrid.classList.add("hidden");
      dom.resultsText.classList.add("hidden");
      dom.resultsChart.classList.remove("hidden");
      populateChartSelectors(resultSets[0]);
      renderResultsChart();
      return;
    }

    dom.resultsText.classList.add("hidden");
    if (dom.resultsChart) dom.resultsChart.classList.add("hidden");
    dom.resultsText.value = "";
    dom.resultsGrid.classList.remove("hidden");
    syncEditModeUiForActiveTab(resultSets);

    if (resultSets.length === 1) {
      createTabulatorForResultSet(dom.resultsGrid, resultSets[0], 0, "100%");
      return;
    }

    dom.resultsGrid.classList.add("multi-result");
    resultSets.forEach((rs, idx) => {
      const card = document.createElement("div");
      card.className = "result-set-card" + (idx === 0 ? " active" : "");
      card.dataset.rsIndex = String(idx);

      card.addEventListener("mousedown", () => setActiveResultSet(idx));
      card.addEventListener("contextmenu", () => setActiveResultSet(idx));

      const header = document.createElement("div");
      header.className = "result-set-header";

      const titleWrap = document.createElement("div");
      titleWrap.className = "result-set-title-wrap";

      const title = document.createElement("span");
      title.className = "result-set-title";
      title.textContent = `Result #${rs.index}`;

      const badge = document.createElement("span");
      badge.className = `result-set-badge ${rs.rowCount === 0 ? "empty" : "has-rows"}`;
      const shownCount = rs.rows ? rs.rows.length : 0;
      badge.textContent = rs.rowCount > shownCount
        ? `First ${shownCount.toLocaleString()} of ${rs.rowCount.toLocaleString()}`
        : `${rs.rowCount.toLocaleString()} rows`;

      titleWrap.append(title, badge);

      const actions = document.createElement("div");
      actions.className = "result-set-actions";

      const btnCopy = document.createElement("button");
      btnCopy.className = "secondary-btn compact-btn";
      btnCopy.innerHTML = `${ICONS.copy}<span>Copy</span>`;
      btnCopy.title = "Copy this result without headers (TSV)";
      btnCopy.addEventListener("click", (e) => {
        e.stopPropagation();
        setActiveResultSet(idx);
        copyResults(false, btnCopy, idx);
      });

      const btnCopyHeaders = document.createElement("button");
      btnCopyHeaders.className = "secondary-btn compact-btn";
      btnCopyHeaders.innerHTML = `${ICONS.clipboardList}<span>w/ Headers</span>`;
      btnCopyHeaders.title = "Copy this result with headers (TSV)";
      btnCopyHeaders.addEventListener("click", (e) => {
        e.stopPropagation();
        setActiveResultSet(idx);
        copyResults(true, btnCopyHeaders, idx);
      });

      const btnCsv = document.createElement("button");
      btnCsv.className = "secondary-btn compact-btn";
      btnCsv.innerHTML = `${ICONS.download}<span>CSV</span>`;
      btnCsv.title = "Export this result to CSV";
      btnCsv.addEventListener("click", (e) => {
        e.stopPropagation();
        setActiveResultSet(idx);
        buildCsvAndExport(idx);
      });

      actions.append(btnCopy, btnCopyHeaders, btnCsv);
      header.append(titleWrap, actions);

      const gridEl = document.createElement("div");
      gridEl.className = "result-set-grid";
      gridEl.dataset.rsIndex = String(idx);

      card.append(header, gridEl);
      dom.resultsGrid.appendChild(card);

      const heightPx = rs.rowCount === 0
        ? 56
        : Math.min(300, 38 + rs.rowCount * 29 + 14);
      createTabulatorForResultSet(gridEl, rs, idx, heightPx);
    });
  }

  function showQueryResult(result) {
    setRunningUiState(false);

    const targetTab = tabs.find(t => t.id === runningTabId) || getActiveTab();
    runningTabId = null;
    if (targetTab) {
      targetTab.lastResult = result;
      targetTab.lastError = null;
      if (targetTab.id !== activeTabId) {
        return;
      }
    }

    lastQueryResult = result;
    dom.errorPanel.classList.add("hidden");
    dom.errorPanel.innerHTML = "";
    dom.resultTime.textContent = `${result.elapsedMs} ms`;

    renderQueryResultView(result);
  }

  function renderErrorView(err) {
    allRowsSelectedSet.clear();
    destroyAllTabulators();
    hideContextMenu();
    setResultActionButtonsEnabled(false);
    lastQueryResult = null;

    dom.emptyResults.classList.add("hidden");
    dom.resultsGrid.classList.add("hidden");
    dom.resultsText.classList.add("hidden");
    if (dom.resultsChart) dom.resultsChart.classList.add("hidden");
    if (dom.editModeBar) dom.editModeBar.classList.add("hidden");
    if (dom.btnToggleEditMode) dom.btnToggleEditMode.classList.add("hidden");
    dom.resultsText.value = "";
    dom.errorPanel.classList.remove("hidden");

    dom.resultStatusBadge.textContent = "Error";
    dom.resultStatusBadge.className = "badge badge-error";
    dom.resultRows.textContent = "0 rows";
    dom.resultTime.textContent = `${err.elapsedMs || 0} ms`;

    const detailsHtml = Array.isArray(err.errors) && err.errors.length > 0
      ? err.errors.map((d) => `
          <div class="error-card">
            <div class="error-card-meta">
              SQLState: ${escapeHtml(d.sqlState || "N/A")} |
              NativeError: ${escapeHtml(d.nativeError)} |
              Source: ${escapeHtml(d.source || "OLE-DB")}
            </div>
            <div class="error-card-msg">${escapeHtml(d.message)}</div>
          </div>
        `).join("")
      : `<div class="error-card"><div class="error-card-msg">${escapeHtml(err.message || "Unknown error")}</div></div>`;

    dom.errorPanel.innerHTML = `
      <div class="error-header">${ICONS.alertCircle}<span>Error executing SQL operation</span></div>
      ${detailsHtml}
      <button type="button" class="btn-fix-ai" id="btn-fix-with-ai">✨ Fix with AI</button>
    `;

    const fixBtn = dom.errorPanel.querySelector("#btn-fix-with-ai");
    if (fixBtn) {
      fixBtn.addEventListener("click", () => {
        const errText = Array.isArray(err.errors) && err.errors.length > 0
          ? err.errors.map(d => d.message).join("\n")
          : (err.message || "Unknown SQL error");
        openAiPanel();
        sendAiPrompt(`Fix the SQL error below in my current query and return the corrected T-SQL:\n\nError:\n${errText}`);
      });
    }
  }

  function showErrorView(err) {
    setRunningUiState(false);

    const targetTab = tabs.find(t => t.id === runningTabId) || getActiveTab();
    runningTabId = null;
    if (targetTab) {
      targetTab.lastError = err;
      targetTab.lastResult = null;
      if (targetTab.id !== activeTabId) {
        return;
      }
    }

    renderErrorView(err);
  }

  function buildCsvAndExport(resultSetIndex) {
    const idx = typeof resultSetIndex === "number" ? resultSetIndex : activeResultSetIndex;
    const rs = getResultSet(idx);
    if (!rs || !rs.columns || rs.columns.length === 0) {
      return;
    }

    const csvEscape = (value) => {
      if (value === null || value === undefined) return "";
      const str = String(value);
      if (/[",\r\n]/.test(str)) {
        return `"${str.replace(/"/g, '""')}"`;
      }
      return str;
    };

    const lines = [];
    lines.push(rs.columns.map(c => csvEscape(c.name)).join(","));

    for (const row of rs.rows) {
      const line = rs.columns.map(c => csvEscape(row[c.field])).join(",");
      lines.push(line);
    }

    const now = new Date();
    const stamp = now.toISOString().replace(/[:T]/g, "-").slice(0, 19);
    const rsSuffix = lastQueryResult && lastQueryResult.resultSets.length > 1 ? `_r${rs.index}` : "";
    postToHost("exportCsv", {
      defaultFileName: `consulta${rsSuffix}_${stamp}.csv`,
      csvContent: lines.join("\r\n")
    });
  }

  function setActiveQueryName(name) {
    activeQueryName = name || null;
    if (activeQueryName) {
      dom.activeQueryBadge.textContent = activeQueryName;
      dom.activeQueryBadge.classList.remove("hidden");
    } else {
      dom.activeQueryBadge.textContent = "";
      dom.activeQueryBadge.classList.add("hidden");
    }
    renderMyQueries();
  }

  function getQueryGroupKindBadge(kind, label) {
    if (kind === "OleDbUdl" || (label && label.startsWith("[UDL]"))) {
      return { text: "UDL", cls: "udl" };
    }
    if (kind === "SqlClient" || (label && label.startsWith("[SQL]"))) {
      return { text: "SQL", cls: "sql" };
    }
    return { text: "GEN", cls: "gen" };
  }

  function renderMyQueries() {
    dom.myQueriesCount.textContent = String(savedQueries.length);

    if (savedQueries.length === 0) {
      dom.myQueriesList.innerHTML = '<div class="queries-empty">No saved queries</div>';
      return;
    }

    const groupsMap = new Map();
    for (const q of savedQueries) {
      const label = q.connectionLabel || "General";
      let group = groupsMap.get(label);
      if (!group) {
        group = {
          label,
          kind: q.connectionKind || null,
          items: []
        };
        groupsMap.set(label, group);
      }
      group.items.push(q);
    }

    const activeLabelLower = activeConnection.label ? activeConnection.label.toLowerCase() : null;
    const groups = Array.from(groupsMap.values()).sort((a, b) => {
      const aActive = activeLabelLower && a.label.toLowerCase() === activeLabelLower;
      const bActive = activeLabelLower && b.label.toLowerCase() === activeLabelLower;
      if (aActive !== bActive) return aActive ? -1 : 1;

      const aGen = a.label === "General";
      const bGen = b.label === "General";
      if (aGen !== bGen) return aGen ? 1 : -1;

      return a.label.localeCompare(b.label, "es", { sensitivity: "base" });
    });

    const fragment = document.createDocumentFragment();
    for (const group of groups) {
      const isExpanded = !collapsedQueryGroups.has(group.label);
      const isActiveConn = activeLabelLower && group.label.toLowerCase() === activeLabelLower;
      const badgeInfo = getQueryGroupKindBadge(group.kind, group.label);

      const groupEl = document.createElement("div");
      groupEl.className = "query-group" +
        (isExpanded ? " expanded" : "") +
        (isActiveConn ? " active-conn" : "");

      const header = document.createElement("div");
      header.className = "query-group-header";
      header.title = group.label;

      const chevron = document.createElement("span");
      chevron.className = "query-group-chevron";
      chevron.innerHTML = ICONS.chevronRight;

      const badge = document.createElement("span");
      badge.className = `query-group-badge ${badgeInfo.cls}`;
      badge.textContent = badgeInfo.text;

      const title = document.createElement("span");
      title.className = "query-group-title";
      title.textContent = group.label.replace(/^\[(UDL|SQL)\]\s*/i, "");

      const count = document.createElement("span");
      count.className = "tree-group-count";
      count.textContent = String(group.items.length);

      header.append(chevron, badge, title, count);
      header.addEventListener("click", () => {
        if (collapsedQueryGroups.has(group.label)) {
          collapsedQueryGroups.delete(group.label);
        } else {
          collapsedQueryGroups.add(group.label);
        }
        groupEl.classList.toggle("expanded");
      });

      const itemsContainer = document.createElement("div");
      itemsContainer.className = "query-group-items";

      for (const q of group.items) {
        const item = document.createElement("div");
        const isActive = activeQueryName && q.name.toLowerCase() === activeQueryName.toLowerCase();
        item.className = "query-item" + (isActive ? " active" : "");
        item.title = `${q.name}\nConnection: ${group.label}`;

        const itemLeft = document.createElement("div");
        itemLeft.className = "query-item-left";

        const itemIcon = document.createElement("span");
        itemIcon.className = "query-item-icon";
        itemIcon.innerHTML = ICONS.fileCode;

        const nameEl = document.createElement("span");
        nameEl.className = "query-item-name";
        nameEl.textContent = q.name;

        itemLeft.append(itemIcon, nameEl);

        const delBtn = document.createElement("button");
        delBtn.className = "query-delete-btn";
        delBtn.innerHTML = ICONS.trash;
        delBtn.title = `Delete "${q.name}"`;
        delBtn.addEventListener("click", (e) => {
          e.stopPropagation();
          postToHost("deleteQuery", { name: q.name });
        });

        item.append(itemLeft, delBtn);
        item.addEventListener("click", () => {
          const existingTab = tabs.find(
            t => t.savedQueryName && t.savedQueryName.toLowerCase() === q.name.toLowerCase()
          );
          if (existingTab) {
            switchToTab(existingTab.id);
            return;
          }

          const current = getActiveTab();
          if (current && !current.savedQueryName && !current.model.getValue().trim()) {
            current.title = q.name;
            current.savedQueryName = q.name;
            current.model.setValue(q.sql || "");
            if (q.connectionId) {
              current.connectionId = q.connectionId;
              current.connectionLabel = q.connectionLabel || current.connectionLabel;
              if (q.connectionId !== activeConnection.id) {
                current.database = "";
              }
            }
            setActiveQueryName(q.name);
            switchToTab(current.id);
          } else {
            createTab({
              title: q.name,
              sql: q.sql || "",
              savedQueryName: q.name,
              connectionId: q.connectionId || null,
              connectionLabel: q.connectionLabel || null,
              database: q.connectionId && q.connectionId !== activeConnection.id ? "" : null
            });
          }
        });

        itemsContainer.appendChild(item);
      }

      groupEl.append(header, itemsContainer);
      fragment.appendChild(groupEl);
    }

    dom.myQueriesList.innerHTML = "";
    dom.myQueriesList.appendChild(fragment);
  }

  function openSaveModal(defaultName) {
    dom.saveQueryName.value = defaultName || "";
    dom.saveModalConnection.textContent = activeConnection.label
      ? `Connection: ${activeConnection.label}`
      : "Connection: General";
    dom.saveQueryModal.classList.remove("hidden");
    setTimeout(() => {
      dom.saveQueryName.focus();
      dom.saveQueryName.select();
    }, 0);
  }

  function closeSaveModal() {
    dom.saveQueryModal.classList.add("hidden");
    if (editor) {
      editor.focus();
    }
  }

  function submitSaveModal() {
    const name = dom.saveQueryName.value.trim();
    if (!name) {
      dom.saveQueryName.focus();
      return;
    }

    const sql = editor ? editor.getValue() : "";
    postToHost("saveQuery", {
      name,
      sql,
      connectionId: activeConnection.id,
      connectionLabel: activeConnection.label,
      connectionKind: activeConnection.kind
    });
    closeSaveModal();
  }

  function saveCurrentQuery(forcePrompt) {
    const sql = editor ? editor.getValue() : "";
    if (!forcePrompt && activeQueryName) {
      const existing = savedQueries.find(q => q.name.toLowerCase() === activeQueryName.toLowerCase());
      postToHost("saveQuery", {
        name: activeQueryName,
        sql,
        connectionId: existing?.connectionId || activeConnection.id,
        connectionLabel: existing?.connectionLabel || activeConnection.label,
        connectionKind: existing?.connectionKind || activeConnection.kind
      });
      return;
    }
    openSaveModal(activeQueryName || "");
  }

  function setupSplitters() {
    let draggingV = false;
    let draggingH = false;
    let draggingSidebar = false;
    let rafId = null;
    let pendingEvent = null;

    function startDrag(cursor) {
      document.body.classList.add("is-resizing");
      document.body.style.cursor = cursor;
    }

    function applyDrag() {
      rafId = null;
      if (!pendingEvent) return;
      const e = pendingEvent;
      pendingEvent = null;

      if (draggingV) {
        const newWidth = Math.max(220, Math.min(520, e.clientX));
        dom.sidebar.style.width = `${newWidth}px`;
      } else if (draggingH) {
        const rect = dom.editorPane.parentElement.getBoundingClientRect();
        const newHeight = Math.max(160, Math.min(rect.height - 160, e.clientY - rect.top));
        dom.editorPane.style.height = `${newHeight}px`;
        const activeTab = getActiveTab();
        if (activeTab) {
          activeTab.editorHeight = newHeight;
        }
      } else if (draggingSidebar) {
        const sidebarRect = dom.sidebar.getBoundingClientRect();
        const newQueriesHeight = Math.max(115, Math.min(sidebarRect.height - 160, sidebarRect.bottom - e.clientY));
        dom.myQueriesSection.style.height = `${newQueriesHeight}px`;
      }

      if (editor) {
        editor.layout();
      }
    }

    dom.resizerV.addEventListener("mousedown", (e) => {
      e.preventDefault();
      draggingV = true;
      dom.resizerV.classList.add("active");
      startDrag("col-resize");
    });

    dom.resizerH.addEventListener("mousedown", (e) => {
      e.preventDefault();
      draggingH = true;
      dom.resizerH.classList.add("active");
      startDrag("row-resize");
    });

    dom.resizerSidebar.addEventListener("mousedown", (e) => {
      e.preventDefault();
      draggingSidebar = true;
      dom.resizerSidebar.classList.add("active");
      startDrag("row-resize");
    });

    window.addEventListener("mousemove", (e) => {
      if (!draggingV && !draggingH && !draggingSidebar) return;
      pendingEvent = e;
      if (!rafId) {
        rafId = requestAnimationFrame(applyDrag);
      }
    });

    window.addEventListener("mouseup", () => {
      if (draggingV || draggingH || draggingSidebar) {
        draggingV = false;
        draggingH = false;
        draggingSidebar = false;
        pendingEvent = null;
        if (rafId) {
          cancelAnimationFrame(rafId);
          rafId = null;
        }
        dom.resizerV.classList.remove("active");
        dom.resizerH.classList.remove("active");
        dom.resizerSidebar.classList.remove("active");
        document.body.classList.remove("is-resizing");
        document.body.style.cursor = "";
        if (editor) {
          editor.layout();
        }
      }
    });
  }

  function selectDatabaseOption(dbName) {
    if (!dbName || availableDatabases.length === 0) {
      return;
    }

    const match = availableDatabases.find(d => d.toLowerCase() === dbName.toLowerCase());
    if (match) {
      currentDatabase = match;
      dom.dbSelect.value = match;
    }
  }

  function setupHostListeners() {
    if (!window.chrome || !window.chrome.webview) return;

    window.chrome.webview.addEventListener("message", (event) => {
      const msg = event.data;
      if (!msg || !msg.type) return;

      switch (msg.type) {
        case "themeChanged":
          if (msg.payload && msg.payload.theme) {
            applyTheme(msg.payload.theme, msg.payload.accent);
          }
          break;

        case "editorFontSizeChanged":
          if (msg.payload && msg.payload.fontSize) {
            applyEditorFontSize(msg.payload.fontSize);
          }
          break;

        case "linkedServersLoaded":
          linkedServers = Array.isArray(msg.payload) ? msg.payload : [];
          linkedServerTables = {};
          renderSchemaTree();
          break;

        case "linkedServerTablesLoaded":
          if (msg.payload && msg.payload.server) {
            linkedServerTables[msg.payload.server] = Array.isArray(msg.payload.tables) ? msg.payload.tables : [];
            renderSchemaTree();
          }
          break;

        case "udlChanged": {
          const chipText = dom.udlIndicator.querySelector(".chip-text");
          if (msg.payload && msg.payload.fileName) {
            if (chipText) {
              chipText.textContent = msg.payload.fileName;
            } else {
              dom.udlIndicator.textContent = msg.payload.fileName;
            }
            dom.udlIndicator.classList.add("connected");
            dom.udlIndicator.title = msg.payload.path || "";
            activeConnection = {
              id: msg.payload.id || null,
              label: msg.payload.label || msg.payload.fileName,
              kind: msg.payload.kind || null
            };
            const activeTab = getActiveTab();
            if (activeTab && (!msg.payload.fromTabSwitch || !activeTab.connectionId)) {
              activeTab.connectionId = activeConnection.id;
              activeTab.connectionLabel = activeConnection.label;
              if (!msg.payload.fromTabSwitch) {
                activeTab.database = "";
              }
              renderTabs();
            }
          } else {
            if (chipText) {
              chipText.textContent = "No connection";
            } else {
              dom.udlIndicator.textContent = "No connection";
            }
            dom.udlIndicator.classList.remove("connected");
            dom.udlIndicator.title = "";
            activeConnection = { id: null, label: null, kind: null };
            availableDatabases = [];
            currentDatabase = "";
            dom.dbSelect.innerHTML = '<option value="">Not connected</option>';
            dom.dbSelect.disabled = true;
          }
          renderMyQueries();
          break;
        }

        case "databasesLoaded":
          availableDatabases = msg.payload && Array.isArray(msg.payload.databases)
            ? msg.payload.databases
            : [];
          currentDatabase = msg.payload && msg.payload.currentDatabase
            ? msg.payload.currentDatabase
            : "";

          dom.dbSelect.innerHTML = "";
          if (availableDatabases.length === 0) {
            dom.dbSelect.innerHTML = '<option value="">No databases</option>';
            dom.dbSelect.disabled = true;
          } else {
            for (const dbName of availableDatabases) {
              const opt = document.createElement("option");
              opt.value = dbName;
              opt.textContent = dbName;
              dom.dbSelect.appendChild(opt);
            }
            selectDatabaseOption(currentDatabase);
            dom.dbSelect.disabled = false;
          }
          const activeTabOnDb = getActiveTab();
          const fromTabSwitchDb = Boolean(msg.payload && msg.payload.fromTabSwitch);
          if (activeTabOnDb && currentDatabase && (!fromTabSwitchDb || !activeTabOnDb.database)) {
            activeTabOnDb.connectionId = activeConnection.id || activeTabOnDb.connectionId;
            activeTabOnDb.connectionLabel = activeConnection.label || activeTabOnDb.connectionLabel;
            activeTabOnDb.database = currentDatabase;
            renderTabs();
          }
          break;

        case "schemaLoading":
          dom.dbSelect.disabled = true;
          dom.btnRefreshSchema.classList.add("spinning");
          dom.schemaSummary.textContent = currentDatabase
            ? `Loading ${currentDatabase}...`
            : "Loading schema...";
          break;

        case "schemaLoaded":
          dom.btnRefreshSchema.classList.remove("spinning");
          if (msg.payload && msg.payload.database) {
            currentDatabase = msg.payload.database;
            selectDatabaseOption(currentDatabase);
            const activeTabOnSchema = getActiveTab();
            if (activeTabOnSchema && !activeTabOnSchema.database) {
              activeTabOnSchema.database = currentDatabase;
              renderTabs();
            }
          }
          dom.dbSelect.disabled = availableDatabases.length === 0;
          expandedGroups = new Set(["U"]);
          setSchemaData(msg.payload ? msg.payload.tables : []);
          renderSchemaTree();
          break;

        case "schemaError":
          dom.btnRefreshSchema.classList.remove("spinning");
          dom.dbSelect.disabled = availableDatabases.length === 0;
          setSchemaData([]);
          renderSchemaTree();
          if (msg.payload) {
            showErrorView(msg.payload);
          }
          break;

        case "triggerExecute":
          executeCurrentSql();
          break;

        case "queryStarted":
          showQueryRunning();
          break;

        case "queryResult":
          if (msg.payload) {
            showQueryResult(msg.payload);
          }
          break;

        case "queryError":
          if (msg.payload) {
            showErrorView(msg.payload);
          }
          break;

        case "objectDefinitionLoaded":
          if (msg.payload) {
            if (msg.payload.error) {
              showToast(msg.payload.error, "error");
            } else if (typeof msg.payload.sql === "string") {
              createTab({ title: msg.payload.name || "Stored Procedure", sql: msg.payload.sql });
              if (editor) {
                editor.setPosition({ lineNumber: 1, column: 1 });
                editor.revealLine(1);
                editor.focus();
              }
            }
          }
          break;

        case "tableEditMetadataLoaded":
          if (msg.payload) {
            handleTableEditMetadataLoaded(msg.payload);
          }
          break;

        case "tableEditsApplied":
          if (msg.payload) {
            handleTableEditsApplied(msg.payload);
          }
          break;

        case "aiConfigChanged":
          if (msg.payload) {
            updateAiConfigUi(msg.payload);
          }
          break;

        case "aiResponse":
          if (msg.payload) {
            handleAiResponse(msg.payload);
          }
          break;

        case "aiTitleGenerated":
          if (msg.payload && msg.payload.chatId && msg.payload.title) {
            applyGeneratedAiTitle(msg.payload.chatId, msg.payload.title);
          }
          break;

        case "queriesLoaded":
          savedQueries = Array.isArray(msg.payload) ? msg.payload : [];
          renderMyQueries();
          break;

        case "querySaved":
          if (msg.payload && msg.payload.name) {
            const activeTab = getActiveTab();
            if (activeTab) {
              activeTab.title = msg.payload.name;
              activeTab.savedQueryName = msg.payload.name;
              renderTabs();
            }
            setActiveQueryName(msg.payload.name);
            showToast(`Saved "${msg.payload.name}"`);
          }
          break;

        case "queryDeleted":
          if (msg.payload && msg.payload.name &&
              activeQueryName &&
              msg.payload.name.toLowerCase() === activeQueryName.toLowerCase()) {
            setActiveQueryName(null);
          }
          if (msg.payload && msg.payload.name) {
            showToast(`Deleted "${msg.payload.name}"`, "info");
          }
          break;

        case "exportResult":
          if (msg.payload && msg.payload.saved) {
            showToast("Exported results to CSV");
          }
          break;
      }
    });
  }

  function setupUiEvents() {
    window.addEventListener("keydown", (e) => {
      if (e.key === "F5") {
        e.preventDefault();
        e.stopPropagation();
        if (!e.repeat && !isQueryRunning) {
          executeCurrentSql();
        }
        return;
      }

      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "s") {
        e.preventDefault();
        saveCurrentQuery(false);
        return;
      }

      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "f") {
        const monacoEl = document.getElementById("monaco-container");
        const inMonaco = monacoEl && monacoEl.contains(document.activeElement);
        if (!inMonaco && lastQueryResult && !lastQueryResult.isNonQuery) {
          e.preventDefault();
          openResultsFindBar();
          return;
        }
      }

      if (e.key === "Escape") {
        hideContextMenu();
        if (findDom.bar && !findDom.bar.classList.contains("hidden")) {
          closeResultsFindBar();
          return;
        }
        if (!dom.saveQueryModal.classList.contains("hidden")) {
          closeSaveModal();
        }
        return;
      }

      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "c") {
        const activeTag = document.activeElement ? document.activeElement.tagName : "";
        const inEditor = Boolean(document.activeElement && document.activeElement.closest("#monaco-container"));
        if (inEditor || activeTag === "INPUT" || activeTag === "TEXTAREA" || activeTag === "SELECT") {
          return;
        }

        if (lastQueryResult && !lastQueryResult.isNonQuery && resultsMode === "grid") {
          const browserSel = window.getSelection ? window.getSelection().toString() : "";
          const activeInst = tabulatorInstances[activeResultSetIndex];
          const hasSelectedRows = allRowsSelectedSet.has(activeResultSetIndex) ||
            (activeInst && activeInst.getSelectedData().length > 0);
          if (hasSelectedRows || !browserSel) {
            e.preventDefault();
            copyResults(e.shiftKey, e.shiftKey ? dom.btnCopyWithHeaders : dom.btnCopyNoHeaders);
          }
        }
      }
    }, true);

    dom.btnAddTab.addEventListener("click", () => createTab({ sql: "" }));
    dom.btnSaveQuery.addEventListener("click", () => saveCurrentQuery(false));
    dom.btnSaveQueryAs.addEventListener("click", () => saveCurrentQuery(true));
    dom.btnSaveQuerySidebar.addEventListener("click", () => saveCurrentQuery(false));
    dom.btnNewQuery.addEventListener("click", () => createTab({ sql: "" }));
    dom.btnModalCancel.addEventListener("click", () => closeSaveModal());
    dom.btnModalSave.addEventListener("click", () => submitSaveModal());
    dom.saveQueryModal.addEventListener("click", (e) => {
      if (e.target === dom.saveQueryModal) {
        closeSaveModal();
      }
    });
    dom.saveQueryName.addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        submitSaveModal();
      } else if (e.key === "Escape") {
        e.preventDefault();
        closeSaveModal();
      }
    });
    dom.btnWordWrap.addEventListener("click", () => applyWordWrap(!wordWrapEnabled));
    dom.btnModeGrid.addEventListener("click", () => setResultsMode("grid"));
    dom.btnModeText.addEventListener("click", () => setResultsMode("text"));
    if (dom.btnModeChart) {
      dom.btnModeChart.addEventListener("click", () => setResultsMode("chart"));
    }
    if (dom.ctxViewInCharts) {
      dom.ctxViewInCharts.addEventListener("click", () => {
        hideContextMenu();
        if (!lastQueryResult || !Array.isArray(lastQueryResult.resultSets) || lastQueryResult.resultSets.length === 0) return;
        const rs = lastQueryResult.resultSets[activeResultSetIndex] || lastQueryResult.resultSets[0];
        if (!rs) return;
        populateChartSelectors(rs, true);
        setResultsMode("chart");
      });
    }
    if (dom.chartTypeSelect) dom.chartTypeSelect.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartXSelect) dom.chartXSelect.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartAggSelect) dom.chartAggSelect.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartSortSelect) dom.chartSortSelect.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartTopNSelect) dom.chartTopNSelect.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartOptLabels) dom.chartOptLabels.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartOptAvg) dom.chartOptAvg.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });
    if (dom.chartOptCompact) dom.chartOptCompact.addEventListener("change", () => { syncChartConfigFromUi(); renderResultsChart(); });

    if (dom.btnChartYSelect && dom.chartYPopover) {
      dom.btnChartYSelect.addEventListener("click", (e) => {
        e.stopPropagation();
        if (dom.chartOptionsPopover) dom.chartOptionsPopover.classList.add("hidden");
        dom.chartYPopover.classList.toggle("hidden");
      });
    }
    if (dom.btnChartOptions && dom.chartOptionsPopover) {
      dom.btnChartOptions.addEventListener("click", (e) => {
        e.stopPropagation();
        if (dom.chartYPopover) dom.chartYPopover.classList.add("hidden");
        dom.chartOptionsPopover.classList.toggle("hidden");
      });
    }
    document.addEventListener("click", (e) => {
      if (dom.chartYPopover && !dom.chartYPopover.classList.contains("hidden") &&
          !dom.chartYPopover.contains(e.target) && e.target !== dom.btnChartYSelect) {
        dom.chartYPopover.classList.add("hidden");
      }
      if (dom.chartOptionsPopover && !dom.chartOptionsPopover.classList.contains("hidden") &&
          !dom.chartOptionsPopover.contains(e.target) && e.target !== dom.btnChartOptions) {
        dom.chartOptionsPopover.classList.add("hidden");
      }
    });

    if (dom.btnChartCopy) {
      dom.btnChartCopy.addEventListener("click", async () => {
        if (!dom.chartCanvas) return;
        try {
          const blob = await new Promise(resolve => dom.chartCanvas.toBlob(resolve, "image/png"));
          if (blob && navigator.clipboard && typeof ClipboardItem !== "undefined") {
            await navigator.clipboard.write([new ClipboardItem({ "image/png": blob })]);
            showToast("Chart copied to clipboard", "success");
            return;
          }
        } catch { /* fallback below */ }
        showToast("Clipboard image copy not supported; use Download PNG", "info");
      });
    }

    if (dom.btnChartDownload) {
      dom.btnChartDownload.addEventListener("click", () => {
        if (!dom.chartCanvas) return;
        const link = document.createElement("a");
        link.download = `nexsqel-chart-${Date.now()}.png`;
        link.href = dom.chartCanvas.toDataURL("image/png");
        link.click();
      });
    }

    if (dom.chartCanvas) {
      dom.chartCanvas.addEventListener("mousemove", (e) => handleChartCanvasHover(e));
      dom.chartCanvas.addEventListener("mouseleave", () => {
        if (chartHoveredIndex !== -1) {
          chartHoveredIndex = -1;
          renderResultsChart();
        }
        if (dom.chartTooltip) dom.chartTooltip.classList.add("hidden");
      });
    }
    if (dom.btnDiffResults) {
      dom.btnDiffResults.addEventListener("click", () => {
        hideContextMenu();
        openDiffModal();
      });
    }
    if (dom.btnDiffClose) dom.btnDiffClose.addEventListener("click", () => dom.diffModal.classList.add("hidden"));
    if (dom.btnDiffRun) dom.btnDiffRun.addEventListener("click", () => runResultDiff());
    if (dom.diffTabA) dom.diffTabA.addEventListener("change", () => populateDiffKeyColumns());
    if (dom.diffTabB) dom.diffTabB.addEventListener("change", () => populateDiffKeyColumns());
    if (dom.diffOnlyChanges) dom.diffOnlyChanges.addEventListener("change", () => runResultDiff());
    if (dom.btnResultsExportMenu && dom.resultsExportDropdown) {
      dom.btnResultsExportMenu.addEventListener("click", (e) => {
        e.stopPropagation();
        dom.resultsExportDropdown.classList.toggle("hidden");
      });
      dom.resultsExportDropdown.addEventListener("click", () => {
        dom.resultsExportDropdown.classList.add("hidden");
      });
      document.addEventListener("click", () => {
        dom.resultsExportDropdown.classList.add("hidden");
      });
    }
    if (dom.btnCopyInsert) dom.btnCopyInsert.addEventListener("click", () => copyResultsAsInsert());
    if (dom.btnCopyJson) dom.btnCopyJson.addEventListener("click", () => copyResultsAsJson());
    if (dom.btnCellClose) dom.btnCellClose.addEventListener("click", () => closeCellInspector());
    if (dom.btnCellCopy) {
      dom.btnCellCopy.addEventListener("click", () => {
        postToHost("copyToClipboard", { text: dom.cellInspectorContent.textContent || "" });
      });
    }
    if (dom.cellInspectorPopover) {
      dom.cellInspectorPopover.addEventListener("mousedown", (e) => e.stopPropagation());
      document.addEventListener("mousedown", (e) => {
        if (!dom.cellInspectorPopover.classList.contains("hidden") &&
            !dom.cellInspectorPopover.contains(e.target)) {
          closeCellInspector();
        }
      });
      document.addEventListener("keydown", (e) => {
        if (e.key === "Escape" && !dom.cellInspectorPopover.classList.contains("hidden")) {
          closeCellInspector();
        }
      });
    }
    dom.btnCopyNoHeaders.addEventListener("click", () => copyResults(false, dom.btnCopyNoHeaders));
    dom.btnCopyWithHeaders.addEventListener("click", () => copyResults(true, dom.btnCopyWithHeaders));

    dom.resultsGrid.addEventListener("contextmenu", (e) => {
      if (!lastQueryResult || lastQueryResult.isNonQuery || resultsMode !== "grid") {
        return;
      }
      e.preventDefault();
      showContextMenu(e.clientX, e.clientY);
    });

    dom.ctxCopyNoHeaders.addEventListener("click", () => {
      hideContextMenu();
      copyResults(false, dom.btnCopyNoHeaders);
    });
    dom.ctxCopyWithHeaders.addEventListener("click", () => {
      hideContextMenu();
      copyResults(true, dom.btnCopyWithHeaders);
    });
    dom.ctxSelectAll.addEventListener("click", () => {
      hideContextMenu();
      setAllRowsSelected(true);
    });
    if (dom.ctxViewAllGrid) {
      dom.ctxViewAllGrid.addEventListener("click", () => {
        const rs = getResultSet();
        hideContextMenu();
        if (rs) {
          postToHost("viewAllRowsInGrid", { resultSetIndex: rs.index });
        }
      });
    }
    if (dom.ctxOpenExcelAll) {
      dom.ctxOpenExcelAll.addEventListener("click", () => {
        const rs = getResultSet();
        hideContextMenu();
        if (rs) {
          postToHost("openInExcelAllRows", { resultSetIndex: rs.index });
        }
      });
    }

    window.addEventListener("click", (e) => {
      if (!dom.gridContextMenu.classList.contains("hidden") &&
          !dom.gridContextMenu.contains(e.target)) {
        dom.gridContextMenu.classList.add("hidden");
      }
      if (!dom.tableContextMenu.classList.contains("hidden") &&
          !dom.tableContextMenu.contains(e.target)) {
        dom.tableContextMenu.classList.add("hidden");
      }
    });

    if (dom.tctxExec) {
      dom.tctxExec.addEventListener("click", () => {
        hideContextMenu();
        if (!contextMenuTable) return;
        const hasParams = Array.isArray(contextMenuTable.columns) && contextMenuTable.columns.length > 0;
        openTableQuickQuery(contextMenuTable, buildExecSqlForProc(contextMenuTable), !hasParams);
      });
    }
    if (dom.tctxSpHelptext) {
      dom.tctxSpHelptext.addEventListener("click", () => {
        hideContextMenu();
        if (!contextMenuTable) return;
        openProcedureInEditor(contextMenuTable);
      });
    }
    if (dom.tctxEdit200) {
      dom.tctxEdit200.addEventListener("click", () => {
        hideContextMenu();
        if (!contextMenuTable) return;
        const schema = contextMenuTable.schemaName || "dbo";
        const table = contextMenuTable.name;
        const tab = openTableQuickQuery(
          contextMenuTable,
          `SELECT TOP 200 *\nFROM ${formatQualifiedTable(contextMenuTable)}\n-- WHERE ...\n-- ORDER BY ...\n`,
          false
        );
        if (tab) {
          tab.editState = createInitialEditState(schema, table, true);
          postToHost("getTableEditMetadata", { schema, table });
          executeCurrentSql();
        }
      });
    }
    setupTabScrollButton(dom.btnTabsScrollLeft, -1);
    setupTabScrollButton(dom.btnTabsScrollRight, 1);
    if (dom.tabsList) {
      dom.tabsList.addEventListener("scroll", () => updateTabScrollButtons(), { passive: true });
    }
    window.addEventListener("resize", () => updateTabScrollButtons());

    if (dom.btnToggleResultsCollapse) {
      dom.btnToggleResultsCollapse.addEventListener("click", () => {
        const isCollapsed = dom.resultsPane && dom.resultsPane.classList.contains("collapsed");
        applyResultsCollapsedState(!isCollapsed, true);
      });
    }
    if (dom.btnToggleEditMode) {
      dom.btnToggleEditMode.addEventListener("click", () => toggleEditModeForActiveTab());
    }
    if (dom.btnEditAddRow) dom.btnEditAddRow.addEventListener("click", () => addNewEditRow());
    if (dom.btnEditDelRow) dom.btnEditDelRow.addEventListener("click", () => markSelectedRowsDeleted());
    if (dom.btnEditPreview) dom.btnEditPreview.addEventListener("click", () => openEditSqlPreview());
    if (dom.btnEditSave) dom.btnEditSave.addEventListener("click", () => savePendingTableEdits());
    if (dom.btnEditDiscard) dom.btnEditDiscard.addEventListener("click", () => discardPendingTableEdits());
    if (dom.btnEditExit) dom.btnEditExit.addEventListener("click", () => exitEditModeForActiveTab());
    if (dom.btnEditPreviewClose) {
      dom.btnEditPreviewClose.addEventListener("click", () => dom.editSqlPreviewModal.classList.add("hidden"));
    }
    dom.tctxTop100.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      openTableQuickQuery(contextMenuTable, `SELECT TOP 100 * FROM ${formatQualifiedTable(contextMenuTable)}\n`, true);
    });
    dom.tctxTop1000.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      openTableQuickQuery(contextMenuTable, `SELECT TOP 1000 * FROM ${formatQualifiedTable(contextMenuTable)}\n`, true);
    });
    dom.tctxCount.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      openTableQuickQuery(contextMenuTable, `SELECT COUNT(*) AS TotalRows FROM ${formatQualifiedTable(contextMenuTable)}\n`, true);
    });
    dom.tctxWhere.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      openTableQuickQuery(contextMenuTable, `SELECT TOP 100 *\nFROM ${formatQualifiedTable(contextMenuTable)}\nWHERE `, false);
    });
    dom.tctxOrderDesc.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      const firstCol = contextMenuTable.columns && contextMenuTable.columns.length > 0
        ? `[${contextMenuTable.columns[0].name}]`
        : "1";
      openTableQuickQuery(
        contextMenuTable,
        `SELECT TOP 100 *\nFROM ${formatQualifiedTable(contextMenuTable)}\nORDER BY ${firstCol} DESC\n`,
        true
      );
    });
    dom.tctxAllCols.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      const cols = contextMenuTable.columns && contextMenuTable.columns.length > 0
        ? contextMenuTable.columns.map(c => `    [${c.name}]`).join(",\n")
        : "    *";
      openTableQuickQuery(
        contextMenuTable,
        `SELECT TOP 100\n${cols}\nFROM ${formatQualifiedTable(contextMenuTable)}\n`,
        false
      );
    });
    dom.tctxExcel1000.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      postToHost("openInExcel", {
        sql: `SELECT TOP 1000 * FROM ${formatQualifiedTable(contextMenuTable)}`,
        label: `${contextMenuTable.name}_top1000`
      });
    });
    dom.tctxExcel50000.addEventListener("click", () => {
      hideContextMenu();
      if (!contextMenuTable) return;
      postToHost("openInExcel", {
        sql: `SELECT TOP 50000 * FROM ${formatQualifiedTable(contextMenuTable)}`,
        label: `${contextMenuTable.name}_top50000`
      });
    });

    dom.btnCollapseSchema.addEventListener("click", () => collapseAllSchemaNodes());
    dom.btnRefreshSchema.addEventListener("click", () => postToHost("refreshSchema"));
    dom.dbSelect.addEventListener("change", () => {
      const selectedDb = dom.dbSelect.value;
      if (selectedDb) {
        currentDatabase = selectedDb;
        const activeTab = getActiveTab();
        if (activeTab) {
          activeTab.connectionId = activeConnection.id || activeTab.connectionId;
          activeTab.connectionLabel = activeConnection.label || activeTab.connectionLabel;
          activeTab.database = selectedDb;
          renderTabs();
        }
        postToHost("selectDatabase", { database: selectedDb });
      }
    });
    if (dom.btnOpenSqlInline) {
      dom.btnOpenSqlInline.addEventListener("click", () => postToHost("openSqlDialog"));
    }
    if (dom.btnOpenUdlInline) {
      dom.btnOpenUdlInline.addEventListener("click", () => postToHost("openUdl"));
    }
    dom.btnClearEditor.addEventListener("click", () => {
      if (editor) {
        editor.setValue("");
        editor.focus();
      }
    });
    dom.btnExportCsv.addEventListener("click", () => buildCsvAndExport());
    let searchDebounceTimer = null;
    dom.schemaSearch.addEventListener("input", () => {
      clearTimeout(searchDebounceTimer);
      searchDebounceTimer = setTimeout(() => renderSchemaTree(), 65);
    });
    dom.btnClearSearch.addEventListener("click", () => {
      clearTimeout(searchDebounceTimer);
      dom.schemaSearch.value = "";
      renderSchemaTree();
      dom.schemaSearch.focus();
    });
  }

  // =========================================================================
  // AI Assistant (Gemini / Claude)
  // =========================================================================
  const aiDom = {
    panel: document.getElementById("ai-panel"),
    btnToggle: document.getElementById("btn-toggle-ai"),
    btnNew: document.getElementById("btn-ai-new"),
    btnHistory: document.getElementById("btn-ai-history"),
    historyDrawer: document.getElementById("ai-history-drawer"),
    btnSettings: document.getElementById("btn-ai-settings"),
    btnClose: document.getElementById("btn-ai-close"),
    providerBadge: document.getElementById("ai-provider-badge"),
    messages: document.getElementById("ai-messages"),
    input: document.getElementById("ai-input"),
    btnSend: document.getElementById("btn-ai-send"),
    status: document.getElementById("ai-status-text")
  };

  const AI_CHATS_STORAGE_KEY = "legacySqlClient.aiChats";
  let aiChats = [];
  let activeAiChatId = null;
  let aiHistory = [];
  let aiBusy = false;

  function loadAiChatsFromStorage() {
    try {
      const raw = localStorage.getItem(AI_CHATS_STORAGE_KEY);
      const parsed = raw ? JSON.parse(raw) : [];
      aiChats = Array.isArray(parsed) ? parsed : [];
    } catch {
      aiChats = [];
    }
  }

  function saveAiChatsToStorage() {
    try {
      localStorage.setItem(AI_CHATS_STORAGE_KEY, JSON.stringify(aiChats.slice(0, 40)));
    } catch {
    }
  }

  function persistCurrentAiChat() {
    if (aiHistory.length === 0) return;
    const firstUser = aiHistory.find(m => m.role === "user");
    const fallbackTitle = firstUser ? firstUser.content.replace(/\s+/g, " ").slice(0, 48) : "Chat";
    const now = Date.now();

    if (!activeAiChatId) {
      activeAiChatId = `chat_${now}_${Math.random().toString(36).slice(2, 7)}`;
      aiChats.unshift({ id: activeAiChatId, title: fallbackTitle, aiTitled: false, customTitle: false, updatedAt: now, messages: [...aiHistory] });
    } else {
      const idx = aiChats.findIndex(c => c.id === activeAiChatId);
      if (idx >= 0) {
        if (!aiChats[idx].customTitle && !aiChats[idx].aiTitled) {
          aiChats[idx].title = fallbackTitle;
        }
        aiChats[idx].updatedAt = now;
        aiChats[idx].messages = [...aiHistory];
        const [item] = aiChats.splice(idx, 1);
        aiChats.unshift(item);
      } else {
        aiChats.unshift({ id: activeAiChatId, title: fallbackTitle, aiTitled: false, customTitle: false, updatedAt: now, messages: [...aiHistory] });
      }
    }
    saveAiChatsToStorage();
    if (aiDom.historyDrawer && !aiDom.historyDrawer.classList.contains("hidden")) {
      renderAiHistoryDrawer();
    }
  }

  function applyGeneratedAiTitle(chatId, title) {
    const chat = aiChats.find(c => c.id === chatId);
    if (!chat || chat.customTitle) return;
    chat.title = title;
    chat.aiTitled = true;
    saveAiChatsToStorage();
    if (aiDom.historyDrawer && !aiDom.historyDrawer.classList.contains("hidden")) {
      renderAiHistoryDrawer();
    }
  }

  function startNewAiChat() {
    activeAiChatId = null;
    aiHistory = [];
    if (aiDom.messages) {
      aiDom.messages.innerHTML = `<div class="ai-empty-hint">Ask in natural language to generate T-SQL using your active database schema, or click <strong>Fix with AI</strong> on any SQL error.</div>`;
    }
    if (aiDom.historyDrawer) aiDom.historyDrawer.classList.add("hidden");
    if (aiDom.input) aiDom.input.focus();
  }

  function openAiChatById(chatId) {
    const chat = aiChats.find(c => c.id === chatId);
    if (!chat) return;
    activeAiChatId = chat.id;
    aiHistory = Array.isArray(chat.messages) ? [...chat.messages] : [];
    if (aiDom.messages) {
      aiDom.messages.innerHTML = "";
      for (const m of aiHistory) {
        appendAiMessageElement(m.role, m.content);
      }
    }
    if (aiDom.historyDrawer) aiDom.historyDrawer.classList.add("hidden");
  }

  function renderAiHistoryDrawer() {
    if (!aiDom.historyDrawer) return;
    aiDom.historyDrawer.innerHTML = "";
    if (aiChats.length === 0) {
      aiDom.historyDrawer.innerHTML = `<div class="ai-history-empty">No saved conversations yet.</div>`;
      return;
    }
    for (const chat of aiChats) {
      const row = document.createElement("div");
      row.className = "ai-history-item" + (chat.id === activeAiChatId ? " active" : "");

      const title = document.createElement("span");
      title.className = "ai-history-title";
      title.textContent = chat.title || "Untitled chat";
      title.title = chat.title || "";
      row.addEventListener("click", () => openAiChatById(chat.id));

      const rename = document.createElement("button");
      rename.type = "button";
      rename.className = "ai-history-del";
      rename.textContent = "✎";
      rename.title = "Rename conversation";
      rename.addEventListener("click", (e) => {
        e.stopPropagation();
        const input = document.createElement("input");
        input.type = "text";
        input.className = "results-find-input";
        input.value = chat.title || "";
        input.style.height = "22px";
        input.style.padding = "2px 6px";
        const commit = () => {
          const next = input.value.trim();
          if (next) {
            chat.title = next;
            chat.customTitle = true;
            saveAiChatsToStorage();
          }
          renderAiHistoryDrawer();
        };
        input.addEventListener("click", (ev) => ev.stopPropagation());
        input.addEventListener("keydown", (ev) => {
          if (ev.key === "Enter") { ev.preventDefault(); commit(); }
          else if (ev.key === "Escape") { ev.preventDefault(); renderAiHistoryDrawer(); }
        });
        input.addEventListener("blur", commit);
        title.replaceWith(input);
        input.focus();
        input.select();
      });

      const del = document.createElement("button");
      del.type = "button";
      del.className = "ai-history-del";
      del.textContent = "✕";
      del.title = "Delete conversation";
      del.addEventListener("click", (e) => {
        e.stopPropagation();
        aiChats = aiChats.filter(c => c.id !== chat.id);
        saveAiChatsToStorage();
        if (activeAiChatId === chat.id) {
          startNewAiChat();
        }
        renderAiHistoryDrawer();
      });

      row.append(title, rename, del);
      aiDom.historyDrawer.appendChild(row);
    }
  }

  loadAiChatsFromStorage();

  function updateAiConfigUi(cfg) {
    if (!aiDom.providerBadge) return;
    const isClaude = cfg.provider === "claude";
    const label = isClaude ? "Claude" : "Gemini";
    aiDom.providerBadge.textContent = cfg.configured ? `${label}` : `${label} (no token)`;
  }

  function openAiPanel() {
    if (!aiDom.panel) return;
    aiDom.panel.classList.add("is-open");
    if (aiDom.btnToggle) aiDom.btnToggle.classList.add("active");
    if (aiDom.input) setTimeout(() => aiDom.input.focus(), 180);
  }

  function closeAiPanel() {
    if (!aiDom.panel) return;
    aiDom.panel.classList.remove("is-open");
    if (aiDom.btnToggle) aiDom.btnToggle.classList.remove("active");
  }

  function showAiTypingIndicator() {
    if (!aiDom.messages) return;
    removeAiTypingIndicator();
    const typing = document.createElement("div");
    typing.className = "ai-msg assistant ai-typing";
    typing.id = "ai-typing-indicator";
    typing.innerHTML = `<span class="ai-typing-dot"></span><span class="ai-typing-dot"></span><span class="ai-typing-dot"></span>`;
    aiDom.messages.appendChild(typing);
    aiDom.messages.scrollTop = aiDom.messages.scrollHeight;
  }

  function removeAiTypingIndicator() {
    if (!aiDom.messages) return;
    const existing = aiDom.messages.querySelector("#ai-typing-indicator");
    if (existing) existing.remove();
  }

  function buildSchemaContextForAi() {
    if (!Array.isArray(schemaTables) || schemaTables.length === 0) return "";
    const maxTables = 80;
    const lines = [];
    for (let i = 0; i < Math.min(schemaTables.length, maxTables); i++) {
      const t = schemaTables[i];
      const fullName = t.schema ? `${t.schema}.${t.name}` : t.name;
      const cols = Array.isArray(t.columns) && t.columns.length > 0
        ? ` (${t.columns.slice(0, 25).map(c => c.name).join(", ")})`
        : "";
      lines.push(`- ${fullName}${cols}`);
    }
    return lines.join("\n");
  }

  function insertSqlIntoEditor(sql) {
    if (!editor) return;
    const sel = editor.getSelection();
    editor.executeEdits("ai-insert", [{
      range: sel,
      text: sql,
      forceMoveMarkers: true
    }]);
    editor.focus();
  }

  function replaceSqlInEditor(sql) {
    if (!editor) return;
    const model = editor.getModel();
    if (!model) return;
    editor.executeEdits("ai-replace", [{
      range: model.getFullModelRange(),
      text: sql,
      forceMoveMarkers: true
    }]);
    editor.focus();
  }

  function renderAiMarkdown(raw) {
    const formatInline = (str) => {
      let s = escapeHtml(str);
      s = s.replace(/`([^`]+)`/g, '<code class="ai-md-code">$1</code>');
      s = s.replace(/\*\*([^*]+)\*\*/g, "<strong>$1</strong>");
      s = s.replace(/(^|[^*])\*([^*]+)\*(?!\*)/g, "$1<em>$2</em>");
      return s;
    };

    const lines = raw.split(/\r?\n/);
    const out = [];
    let inUl = false;
    let inOl = false;

    const closeLists = () => {
      if (inUl) { out.push("</ul>"); inUl = false; }
      if (inOl) { out.push("</ol>"); inOl = false; }
    };

    for (const line of lines) {
      const trimmed = line.trim();
      if (!trimmed) {
        closeLists();
        continue;
      }

      const hMatch = trimmed.match(/^(#{1,4})\s+(.+)$/);
      if (hMatch) {
        closeLists();
        out.push(`<div class="ai-md-h ai-md-h${hMatch[1].length}">${formatInline(hMatch[2])}</div>`);
        continue;
      }

      const ulMatch = trimmed.match(/^[-*•]\s+(.+)$/);
      if (ulMatch) {
        if (inOl) { out.push("</ol>"); inOl = false; }
        if (!inUl) { out.push('<ul class="ai-md-list">'); inUl = true; }
        out.push(`<li>${formatInline(ulMatch[1])}</li>`);
        continue;
      }

      const olMatch = trimmed.match(/^\d+\.\s+(.+)$/);
      if (olMatch) {
        if (inUl) { out.push("</ul>"); inUl = false; }
        if (!inOl) { out.push('<ol class="ai-md-list">'); inOl = true; }
        out.push(`<li>${formatInline(olMatch[1])}</li>`);
        continue;
      }

      closeLists();
      out.push(`<p class="ai-md-p">${formatInline(trimmed)}</p>`);
    }

    closeLists();
    return out.join("");
  }

  function appendAiMessageElement(role, content) {
    if (!aiDom.messages) return;
    const hint = aiDom.messages.querySelector(".ai-empty-hint");
    if (hint) hint.remove();

    const msgEl = document.createElement("div");
    msgEl.className = `ai-msg ${role}`;

    if (role !== "assistant") {
      msgEl.textContent = content;
      aiDom.messages.appendChild(msgEl);
      aiDom.messages.scrollTop = aiDom.messages.scrollHeight;
      return;
    }

    const regex = /```(?:sql)?\s*\r?\n([\s\S]*?)```/gi;
    let lastIndex = 0;
    let match;
    while ((match = regex.exec(content)) !== null) {
      if (match.index > lastIndex) {
        const chunk = content.slice(lastIndex, match.index).trim();
        if (chunk) {
          const textDiv = document.createElement("div");
          textDiv.className = "ai-md-body";
          textDiv.innerHTML = renderAiMarkdown(chunk);
          msgEl.appendChild(textDiv);
        }
      }

      const sqlCode = match[1].trim();
      const block = document.createElement("div");
      block.className = "ai-sql-block";

      const bar = document.createElement("div");
      bar.className = "ai-sql-block-bar";
      bar.innerHTML = `<span>T-SQL</span>`;

      const actions = document.createElement("div");
      actions.className = "ai-sql-block-actions";

      const btnInsert = document.createElement("button");
      btnInsert.type = "button";
      btnInsert.className = "ai-sql-btn";
      btnInsert.textContent = "Insert";
      btnInsert.addEventListener("click", () => insertSqlIntoEditor(sqlCode));

      const btnReplace = document.createElement("button");
      btnReplace.type = "button";
      btnReplace.className = "ai-sql-btn";
      btnReplace.textContent = "Replace";
      btnReplace.addEventListener("click", () => replaceSqlInEditor(sqlCode));

      actions.append(btnInsert, btnReplace);
      bar.appendChild(actions);

      const pre = document.createElement("pre");
      pre.className = "ai-sql-code";
      pre.textContent = sqlCode;

      block.append(bar, pre);
      msgEl.appendChild(block);

      lastIndex = regex.lastIndex;
    }

    if (lastIndex < content.length) {
      const tailChunk = content.slice(lastIndex).trim();
      if (tailChunk) {
        const tail = document.createElement("div");
        tail.className = "ai-md-body";
        tail.innerHTML = renderAiMarkdown(tailChunk);
        msgEl.appendChild(tail);
      }
    }

    aiDom.messages.appendChild(msgEl);
    aiDom.messages.scrollTop = aiDom.messages.scrollHeight;
  }

  function sendAiPrompt(text) {
    const prompt = (text || "").trim();
    if (!prompt || aiBusy) return;

    aiBusy = true;
    if (aiDom.btnSend) aiDom.btnSend.disabled = true;
    if (aiDom.status) aiDom.status.textContent = "Thinking...";

    aiHistory.push({ role: "user", content: prompt });
    persistCurrentAiChat();
    appendAiMessageElement("user", prompt);
    showAiTypingIndicator();

    const currentSql = editor ? editor.getValue() : "";
    postToHost("aiChat", {
      messages: aiHistory.slice(-12),
      schemaContext: buildSchemaContextForAi(),
      currentSql
    });
  }

  function handleAiResponse(payload) {
    aiBusy = false;
    removeAiTypingIndicator();
    if (aiDom.btnSend) aiDom.btnSend.disabled = false;
    if (aiDom.status) aiDom.status.textContent = "";

    if (payload.error) {
      appendAiMessageElement("error", payload.error);
      return;
    }

    const reply = payload.text || "";
    if (reply) {
      aiHistory.push({ role: "assistant", content: reply });
      persistCurrentAiChat();
      streamAiMessageElement(reply);

      const currentChat = aiChats.find(c => c.id === activeAiChatId);
      const firstUser = aiHistory.find(m => m.role === "user");
      if (currentChat && !currentChat.aiTitled && !currentChat.customTitle && firstUser) {
        postToHost("aiGenerateTitle", {
          chatId: currentChat.id,
          userMessage: firstUser.content,
          assistantReply: reply
        });
      }
    }
  }

  function streamAiMessageElement(content) {
    if (!aiDom.messages) return;
    const hint = aiDom.messages.querySelector(".ai-empty-hint");
    if (hint) hint.remove();

    const msgEl = document.createElement("div");
    msgEl.className = "ai-msg assistant";
    aiDom.messages.appendChild(msgEl);

    const totalLen = content.length;
    const durationMs = Math.min(1500, Math.max(250, totalLen * 4));
    const startTime = performance.now();

    function step(now) {
      const progress = Math.min(1, (now - startTime) / durationMs);
      const chars = Math.ceil(totalLen * progress);
      if (progress < 1) {
        msgEl.textContent = content.slice(0, chars);
        aiDom.messages.scrollTop = aiDom.messages.scrollHeight;
        requestAnimationFrame(step);
      } else {
        msgEl.remove();
        appendAiMessageElement("assistant", content);
      }
    }

    requestAnimationFrame(step);
  }

  if (aiDom.btnToggle) {
    aiDom.btnToggle.addEventListener("click", () => {
      if (aiDom.panel.classList.contains("is-open")) closeAiPanel();
      else openAiPanel();
    });
  }
  if (aiDom.btnNew) {
    aiDom.btnNew.addEventListener("click", startNewAiChat);
  }
  if (aiDom.btnHistory) {
    aiDom.btnHistory.addEventListener("click", () => {
      if (!aiDom.historyDrawer) return;
      const isHidden = aiDom.historyDrawer.classList.contains("hidden");
      if (isHidden) {
        renderAiHistoryDrawer();
        aiDom.historyDrawer.classList.remove("hidden");
      } else {
        aiDom.historyDrawer.classList.add("hidden");
      }
    });
  }
  if (aiDom.btnClose) {
    aiDom.btnClose.addEventListener("click", closeAiPanel);
  }
  if (aiDom.btnSettings) {
    aiDom.btnSettings.addEventListener("click", () => postToHost("openAiSettings", null));
  }

  // =========================================================================
  // Ctrl+F Search in Results
  // =========================================================================
  const findDom = {
    bar: document.getElementById("results-find-bar"),
    input: document.getElementById("results-find-input"),
    count: document.getElementById("results-find-count"),
    btnPrev: document.getElementById("btn-find-prev"),
    btnNext: document.getElementById("btn-find-next"),
    btnClose: document.getElementById("btn-find-close")
  };

  let findMatches = [];
  let findMatchIdx = -1;

  function clearFindHighlight() {
    document.querySelectorAll(".tabulator-cell.find-match-cell").forEach(el => {
      el.classList.remove("find-match-cell");
    });
  }

  function openResultsFindBar() {
    if (!findDom.bar) return;
    findDom.bar.classList.remove("hidden");
    if (findDom.input) {
      findDom.input.focus();
      findDom.input.select();
      runResultsFind(findDom.input.value);
    }
  }

  function closeResultsFindBar() {
    if (!findDom.bar) return;
    findDom.bar.classList.add("hidden");
    clearFindHighlight();
    findMatches = [];
    findMatchIdx = -1;
    if (findDom.count) findDom.count.textContent = "0 / 0";
  }

  function runResultsFind(term) {
    clearFindHighlight();
    findMatches = [];
    findMatchIdx = -1;

    const query = (term || "").trim().toLowerCase();
    const resultSets = lastQueryResult && Array.isArray(lastQueryResult.resultSets)
      ? lastQueryResult.resultSets
      : [];
    if (!query || resultSets.length === 0) {
      if (findDom.count) findDom.count.textContent = "0 / 0";
      return;
    }

    for (let rsIdx = 0; rsIdx < resultSets.length; rsIdx++) {
      const rs = resultSets[rsIdx];
      if (!rs || !Array.isArray(rs.rows) || !Array.isArray(rs.columns)) continue;
      for (let r = 0; r < rs.rows.length; r++) {
        const row = rs.rows[r];
        for (let c = 0; c < rs.columns.length; c++) {
          const field = rs.columns[c].field;
          const val = row[field];
          if (val !== null && val !== undefined && String(val).toLowerCase().includes(query)) {
            findMatches.push({ rsIdx, rowIndex: r, field });
          }
        }
      }
    }

    if (findMatches.length === 0) {
      if (findDom.count) findDom.count.textContent = "0 / 0";
      return;
    }

    jumpToFindMatch(0);
  }

  function jumpToFindMatch(index) {
    if (findMatches.length === 0) return;
    clearFindHighlight();
    findMatchIdx = ((index % findMatches.length) + findMatches.length) % findMatches.length;
    if (findDom.count) {
      findDom.count.textContent = `${findMatchIdx + 1} / ${findMatches.length}`;
    }

    const match = findMatches[findMatchIdx];
    if (lastQueryResult && lastQueryResult.resultSets.length > 1) {
      setActiveResultSet(match.rsIdx);
    }

    const table = tabulatorInstances[match.rsIdx];
    if (!table) return;

    const rows = table.getRows();
    const rowComp = rows[match.rowIndex];
    if (!rowComp) return;

    table.scrollToRow(rowComp, "center", false).finally(() => {
      const cell = rowComp.getCell(match.field);
      if (cell) {
        const el = cell.getElement();
        if (el) {
          el.classList.add("find-match-cell");
          el.scrollIntoView({ block: "nearest", inline: "nearest" });
        }
      }
    });
  }

  if (findDom.input) {
    findDom.input.addEventListener("input", () => runResultsFind(findDom.input.value));
    findDom.input.addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        e.preventDefault();
        if (findMatches.length > 0) {
          jumpToFindMatch(findMatchIdx + (e.shiftKey ? -1 : 1));
        }
      } else if (e.key === "Escape") {
        e.preventDefault();
        closeResultsFindBar();
      }
    });
  }
  if (findDom.btnNext) {
    findDom.btnNext.addEventListener("click", () => jumpToFindMatch(findMatchIdx + 1));
  }
  if (findDom.btnPrev) {
    findDom.btnPrev.addEventListener("click", () => jumpToFindMatch(findMatchIdx - 1));
  }
  if (findDom.btnClose) {
    findDom.btnClose.addEventListener("click", closeResultsFindBar);
  }
  if (aiDom.btnSend) {
    aiDom.btnSend.addEventListener("click", () => {
      const val = aiDom.input ? aiDom.input.value : "";
      if (aiDom.input) aiDom.input.value = "";
      sendAiPrompt(val);
    });
  }
  if (aiDom.input) {
    aiDom.input.addEventListener("keydown", (e) => {
      if (e.key === "Enter" && !e.shiftKey) {
        e.preventDefault();
        const val = aiDom.input.value;
        aiDom.input.value = "";
        sendAiPrompt(val);
      }
    });
  }

  async function bootstrap() {
    applyTheme(currentTheme);
    applyWordWrap(wordWrapEnabled);
    applyResultsModeUi();
    setupSplitters();
    setupUiEvents();
    setupHostListeners();
    await initMonaco();
    postToHost("ready");
  }

  // =========================================================================
  // Instant Charting (Bar / H-Bar / Stacked / Line / Area / Pie / Donut / Scatter)
  // =========================================================================
  let chartHitTargets = [];
  let chartHoveredIndex = -1;

  function getDefaultChartConfig() {
    return {
      type: "bar",
      xField: "",
      yFields: [],
      agg: "none",
      sort: "orig",
      topN: 20,
      showLabels: false,
      showAvg: false,
      compactNumbers: true,
      hiddenSeries: new Set()
    };
  }

  function getActiveChartConfig() {
    const tab = getActiveTab();
    if (!tab) return getDefaultChartConfig();
    if (!tab.chartConfig) {
      tab.chartConfig = getDefaultChartConfig();
    }
    return tab.chartConfig;
  }

  function formatChartNumber(val, compact) {
    if (!Number.isFinite(val)) return "0";
    const abs = Math.abs(val);
    if (compact) {
      if (abs >= 1e9) return (val / 1e9).toFixed(1).replace(/\.0$/, "") + "B";
      if (abs >= 1e6) return (val / 1e6).toFixed(1).replace(/\.0$/, "") + "M";
      if (abs >= 1e3) return (val / 1e3).toFixed(1).replace(/\.0$/, "") + "K";
    }
    if (Math.abs(val - Math.round(val)) < 1e-6) {
      return Math.round(val).toLocaleString();
    }
    return val.toLocaleString(undefined, { maximumFractionDigits: 2 });
  }

  function updateChartYButtonLabel(cols, yFields) {
    if (!dom.btnChartYSelect) return;
    if (!yFields || yFields.length === 0) {
      dom.btnChartYSelect.textContent = "Select Y ▾";
      return;
    }
    if (yFields.length === 1) {
      const col = cols.find(c => c.field === yFields[0]);
      dom.btnChartYSelect.textContent = `${col ? col.name : yFields[0]} ▾`;
      return;
    }
    dom.btnChartYSelect.textContent = `${yFields.length} series ▾`;
  }

  function syncChartConfigFromUi() {
    const cfg = getActiveChartConfig();
    if (dom.chartTypeSelect) cfg.type = dom.chartTypeSelect.value;
    if (dom.chartXSelect) cfg.xField = dom.chartXSelect.value;
    if (dom.chartAggSelect) cfg.agg = dom.chartAggSelect.value;
    if (dom.chartSortSelect) cfg.sort = dom.chartSortSelect.value;
    if (dom.chartTopNSelect) cfg.topN = Number(dom.chartTopNSelect.value) || 0;
    if (dom.chartOptLabels) cfg.showLabels = Boolean(dom.chartOptLabels.checked);
    if (dom.chartOptAvg) cfg.showAvg = Boolean(dom.chartOptAvg.checked);
    if (dom.chartOptCompact) cfg.compactNumbers = Boolean(dom.chartOptCompact.checked);
  }

  function populateChartSelectors(rs, forceReset = false) {
    if (!rs || !dom.chartXSelect || !dom.chartYPopover) return;
    const cols = rs.columns || [];
    const cfg = getActiveChartConfig();
    dom.chartXSelect.innerHTML = "";
    dom.chartYPopover.innerHTML = "";

    const validFields = new Set(cols.map(c => c.field));
    let firstNumericField = null;

    for (const col of cols) {
      const optX = document.createElement("option");
      optX.value = col.field;
      optX.textContent = col.name;
      dom.chartXSelect.appendChild(optX);

      if (!firstNumericField && Array.isArray(rs.rows) && rs.rows.length > 0) {
        const sample = rs.rows.find(r => r[col.field] !== null && r[col.field] !== undefined && r[col.field] !== "");
        if (sample && !Number.isNaN(Number(sample[col.field]))) {
          firstNumericField = col.field;
        }
      }
    }

    if (forceReset || !cfg.xField || !validFields.has(cfg.xField)) {
      cfg.xField = cols.length > 0 ? cols[0].field : "";
    }
    const existingY = (cfg.yFields || []).filter(f => validFields.has(f));
    if (forceReset || existingY.length === 0) {
      const defY = firstNumericField || (cols.length > 1 ? cols[1].field : (cols[0]?.field || ""));
      cfg.yFields = defY ? [defY] : [];
      cfg.hiddenSeries = new Set();
    } else {
      cfg.yFields = existingY;
    }

    // Build Multi-Y checkboxes
    for (const col of cols) {
      const lbl = document.createElement("label");
      lbl.className = "chart-opt-check";
      const cb = document.createElement("input");
      cb.type = "checkbox";
      cb.value = col.field;
      cb.checked = cfg.yFields.includes(col.field);
      cb.addEventListener("change", () => {
        const checked = Array.from(dom.chartYPopover.querySelectorAll("input[type='checkbox']:checked")).map(i => i.value);
        if (checked.length === 0) {
          cb.checked = true;
          return;
        }
        cfg.yFields = checked;
        updateChartYButtonLabel(cols, cfg.yFields);
        renderResultsChart();
      });
      lbl.append(cb, document.createTextNode(col.name));
      dom.chartYPopover.appendChild(lbl);
    }

    if (dom.chartTypeSelect) dom.chartTypeSelect.value = cfg.type;
    if (dom.chartXSelect) dom.chartXSelect.value = cfg.xField;
    if (dom.chartAggSelect) dom.chartAggSelect.value = cfg.agg;
    if (dom.chartSortSelect) dom.chartSortSelect.value = cfg.sort;
    if (dom.chartTopNSelect) dom.chartTopNSelect.value = String(cfg.topN);
    if (dom.chartOptLabels) dom.chartOptLabels.checked = cfg.showLabels;
    if (dom.chartOptAvg) dom.chartOptAvg.checked = cfg.showAvg;
    if (dom.chartOptCompact) dom.chartOptCompact.checked = cfg.compactNumbers;
    updateChartYButtonLabel(cols, cfg.yFields);
  }

  function prepareChartData(rs, cfg) {
    const xField = cfg.xField || rs.columns[0]?.field;
    const yFields = (cfg.yFields && cfg.yFields.length > 0)
      ? cfg.yFields
      : [rs.columns[1]?.field || rs.columns[0]?.field].filter(Boolean);

    const colNameByField = new Map((rs.columns || []).map(c => [c.field, c.name]));
    const seriesMeta = yFields.map(f => ({ field: f, name: colNameByField.get(f) || f }));

    let points = [];
    if (cfg.agg === "none" || cfg.type === "scatter") {
      points = rs.rows.map((row, idx) => ({
        label: row[xField] !== null && row[xField] !== undefined ? String(row[xField]) : `#${idx + 1}`,
        xNum: Number(row[xField]),
        values: yFields.map(f => Number(row[f]) || 0)
      }));
    } else {
      const groups = new Map();
      for (const row of rs.rows) {
        const key = row[xField] !== null && row[xField] !== undefined ? String(row[xField]) : "(NULL)";
        if (!groups.has(key)) {
          groups.set(key, {
            label: key,
            count: 0,
            sums: yFields.map(() => 0),
            mins: yFields.map(() => Infinity),
            maxs: yFields.map(() => -Infinity)
          });
        }
        const g = groups.get(key);
        g.count++;
        yFields.forEach((f, si) => {
          const v = Number(row[f]) || 0;
          g.sums[si] += v;
          if (v < g.mins[si]) g.mins[si] = v;
          if (v > g.maxs[si]) g.maxs[si] = v;
        });
      }
      for (const g of groups.values()) {
        const vals = yFields.map((_, si) => {
          if (cfg.agg === "count") return g.count;
          if (cfg.agg === "avg") return g.count > 0 ? g.sums[si] / g.count : 0;
          if (cfg.agg === "min") return Number.isFinite(g.mins[si]) ? g.mins[si] : 0;
          if (cfg.agg === "max") return Number.isFinite(g.maxs[si]) ? g.maxs[si] : 0;
          return g.sums[si];
        });
        points.push({ label: g.label, xNum: Number(g.label), values: vals });
      }
    }

    // Sorting (by first visible series sum)
    if (cfg.sort === "desc" || cfg.sort === "asc") {
      const dir = cfg.sort === "desc" ? -1 : 1;
      points.sort((a, b) => {
        const va = a.values.reduce((s, v) => s + v, 0);
        const vb = b.values.reduce((s, v) => s + v, 0);
        return (va - vb) * dir;
      });
    }

    // Top N (group remainder into "Others" for categorical charts)
    const limit = cfg.topN > 0 ? cfg.topN : (cfg.type === "pie" || cfg.type === "donut" ? 12 : 200);
    if (points.length > limit && cfg.type !== "scatter") {
      const head = points.slice(0, limit);
      const tail = points.slice(limit);
      const othersVals = yFields.map((_, si) => tail.reduce((s, p) => s + (p.values[si] || 0), 0));
      head.push({ label: `Others (${tail.length})`, xNum: NaN, values: othersVals });
      points = head;
    }

    return { seriesMeta, points };
  }

  function renderChartLegend(items, hiddenSet) {
    if (!dom.chartLegend) return;
    if (!items || items.length <= 1) {
      dom.chartLegend.classList.add("hidden");
      dom.chartLegend.innerHTML = "";
      return;
    }
    dom.chartLegend.classList.remove("hidden");
    dom.chartLegend.innerHTML = "";
    for (const item of items) {
      const el = document.createElement("span");
      el.className = "chart-legend-item" + (hiddenSet.has(item.key) ? " hidden-series" : "");
      el.title = "Click to toggle visibility";
      const sw = document.createElement("span");
      sw.className = "chart-legend-swatch";
      sw.style.background = item.color;
      el.append(sw, document.createTextNode(item.label));
      el.addEventListener("click", () => {
        if (hiddenSet.has(item.key)) hiddenSet.delete(item.key);
        else hiddenSet.add(item.key);
        renderResultsChart();
      });
      dom.chartLegend.appendChild(el);
    }
  }

  function handleChartCanvasHover(e) {
    if (!dom.chartCanvas || !dom.chartTooltip || chartHitTargets.length === 0) return;
    const rect = dom.chartCanvas.getBoundingClientRect();
    const mx = e.clientX - rect.left;
    const my = e.clientY - rect.top;

    let hitIdx = -1;
    for (let i = chartHitTargets.length - 1; i >= 0; i--) {
      const t = chartHitTargets[i];
      if (t.kind === "rect") {
        if (mx >= t.x && mx <= t.x + t.w && my >= t.y && my <= t.y + t.h) {
          hitIdx = i;
          break;
        }
      } else if (t.kind === "circle") {
        const dx = mx - t.x, dy = my - t.y;
        if (dx * dx + dy * dy <= (t.r + 6) * (t.r + 6)) {
          hitIdx = i;
          break;
        }
      } else if (t.kind === "arc") {
        const dx = mx - t.cx, dy = my - t.cy;
        const dist = Math.hypot(dx, dy);
        if (dist >= t.innerR && dist <= t.outerR) {
          let ang = Math.atan2(dy, dx);
          if (ang < -Math.PI / 2) ang += Math.PI * 2;
          if (ang >= t.startAngle && ang <= t.endAngle) {
            hitIdx = i;
            break;
          }
        }
      }
    }

    if (hitIdx !== chartHoveredIndex) {
      chartHoveredIndex = hitIdx;
      renderResultsChart();
    }

    if (hitIdx === -1) {
      dom.chartTooltip.classList.add("hidden");
      return;
    }

    const hit = chartHitTargets[hitIdx];
    const pctHtml = hit.pct !== undefined ? ` <span style="opacity:.7">(${hit.pct}%)</span>` : "";
    dom.chartTooltip.innerHTML = `
      <div class="chart-tooltip-title">${escapeHtml(hit.title)}</div>
      <div class="chart-tooltip-row">
        <span class="chart-legend-swatch" style="background:${hit.color}"></span>
        <span>${escapeHtml(hit.seriesName)}</span>
        <span class="chart-tooltip-val">${escapeHtml(hit.valueText)}${pctHtml}</span>
      </div>
    `;
    dom.chartTooltip.classList.remove("hidden");

    const wrapRect = dom.chartCanvas.parentElement.getBoundingClientRect();
    const ttRect = dom.chartTooltip.getBoundingClientRect();
    let left = mx + 14;
    let top = my - ttRect.height - 10;
    if (left + ttRect.width > wrapRect.width - 8) left = Math.max(6, mx - ttRect.width - 14);
    if (top < 6) top = my + 14;
    dom.chartTooltip.style.left = `${left}px`;
    dom.chartTooltip.style.top = `${top}px`;
  }

  function renderResultsChart() {
    if (!dom.chartCanvas || !lastQueryResult || !Array.isArray(lastQueryResult.resultSets) || lastQueryResult.resultSets.length === 0) return;
    const rs = lastQueryResult.resultSets[activeResultSetIndex] || lastQueryResult.resultSets[0];
    if (!rs || !Array.isArray(rs.rows) || rs.rows.length === 0) return;

    const cfg = getActiveChartConfig();
    const { seriesMeta, points } = prepareChartData(rs, cfg);
    chartHitTargets = [];

    const canvas = dom.chartCanvas;
    const rect = canvas.parentElement.getBoundingClientRect();
    const dpr = window.devicePixelRatio || 1;
    const width = Math.max(300, Math.floor(rect.width - 16));
    const height = Math.max(190, Math.floor(rect.height - 16));
    canvas.width = width * dpr;
    canvas.height = height * dpr;
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;

    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

    const style = getComputedStyle(document.body);
    const accent = style.getPropertyValue("--accent").trim() || "#3b82f6";
    const textMain = style.getPropertyValue("--text-main").trim() || "#e6eaf2";
    const textMuted = style.getPropertyValue("--text-secondary").trim() || "#9aa4b8";
    const borderCol = style.getPropertyValue("--border-strong").trim() || "rgba(255,255,255,0.12)";
    const palette = [accent, "#10b981", "#f59e0b", "#8b5cf6", "#f43f5e", "#06b6d4", "#ec4899", "#84cc16", "#f97316", "#6366f1", "#14b8a6", "#eab308"];

    ctx.clearRect(0, 0, width, height);

    const chartType = cfg.type || "bar";
    const hiddenSet = cfg.hiddenSeries || new Set();

    // Pie / Donut
    if (chartType === "pie" || chartType === "donut") {
      const sliceItems = points.map((p, i) => ({
        key: `slice:${i}`,
        label: p.label,
        value: Math.max(0, p.values[0] || 0),
        color: palette[i % palette.length]
      }));
      renderChartLegend(sliceItems, hiddenSet);

      const visibleSlices = sliceItems.filter(s => !hiddenSet.has(s.key));
      const total = visibleSlices.reduce((acc, d) => acc + d.value, 0);
      if (total <= 0) {
        ctx.fillStyle = textMuted;
        ctx.font = "13px Segoe UI, sans-serif";
        ctx.fillText("Select a numeric Y column with positive values for Pie/Donut chart.", 20, 40);
        return;
      }

      const outerR = Math.min(width * 0.36, height * 0.42);
      const innerR = chartType === "donut" ? outerR * 0.56 : 0;
      const cx = width * 0.5;
      const cy = height * 0.5;
      let startAngle = -Math.PI / 2;

      visibleSlices.forEach((d) => {
        const sliceAngle = (d.value / total) * Math.PI * 2;
        const endAngle = startAngle + sliceAngle;
        const targetIdx = chartHitTargets.length;
        const isHovered = targetIdx === chartHoveredIndex;
        const midAngle = (startAngle + endAngle) / 2;
        const offset = isHovered ? 6 : 0;
        const ocx = cx + Math.cos(midAngle) * offset;
        const ocy = cy + Math.sin(midAngle) * offset;

        ctx.beginPath();
        if (innerR > 0) {
          ctx.arc(ocx, ocy, outerR, startAngle, endAngle);
          ctx.arc(ocx, ocy, innerR, endAngle, startAngle, true);
        } else {
          ctx.moveTo(ocx, ocy);
          ctx.arc(ocx, ocy, outerR, startAngle, endAngle);
        }
        ctx.closePath();
        ctx.fillStyle = d.color;
        ctx.fill();

        const pct = ((d.value / total) * 100).toFixed(1);
        chartHitTargets.push({
          kind: "arc",
          cx, cy, innerR, outerR: outerR + 6, startAngle, endAngle,
          title: d.label,
          seriesName: seriesMeta[0]?.name || "Value",
          valueText: formatChartNumber(d.value, false),
          pct,
          color: d.color
        });

        if (cfg.showLabels && sliceAngle > 0.22) {
          const lr = innerR > 0 ? (innerR + outerR) / 2 : outerR * 0.65;
          const lx = ocx + Math.cos(midAngle) * lr;
          const ly = ocy + Math.sin(midAngle) * lr;
          ctx.fillStyle = "#ffffff";
          ctx.font = "600 11px Segoe UI, sans-serif";
          ctx.textAlign = "center";
          ctx.fillText(`${pct}%`, lx, ly + 4);
          ctx.textAlign = "left";
        }
        startAngle = endAngle;
      });

      if (chartType === "donut") {
        ctx.fillStyle = textMuted;
        ctx.font = "11px Segoe UI, sans-serif";
        ctx.textAlign = "center";
        ctx.fillText("TOTAL", cx, cy - 6);
        ctx.fillStyle = textMain;
        ctx.font = "700 16px Segoe UI, sans-serif";
        ctx.fillText(formatChartNumber(total, cfg.compactNumbers), cx, cy + 14);
        ctx.textAlign = "left";
      }
      return;
    }

    // Series legend for multi-series charts
    const legendItems = seriesMeta.map((s, si) => ({
      key: `series:${s.field}`,
      label: s.name,
      color: palette[si % palette.length]
    }));
    renderChartLegend(legendItems, hiddenSet);

    const visibleSeriesIndices = seriesMeta
      .map((s, si) => ({ s, si, color: palette[si % palette.length] }))
      .filter(item => !hiddenSet.has(`series:${item.s.field}`));

    if (visibleSeriesIndices.length === 0) {
      ctx.fillStyle = textMuted;
      ctx.font = "13px Segoe UI, sans-serif";
      ctx.fillText("All series are hidden. Click a legend item above to show it.", 20, 40);
      return;
    }

    // Horizontal Bar
    if (chartType === "hbar") {
      const padL = 128, padR = 26, padT = 14, padB = 28;
      const plotW = Math.max(80, width - padL - padR);
      const plotH = Math.max(80, height - padT - padB);
      const allVals = points.flatMap(p => visibleSeriesIndices.map(v => p.values[v.si] || 0));
      const maxVal = Math.max(...allVals, 1);
      const minVal = Math.min(...allVals, 0);
      const range = maxVal - minVal || 1;

      // Vertical grid lines
      ctx.strokeStyle = borderCol;
      ctx.fillStyle = textMuted;
      ctx.font = "11px Segoe UI, sans-serif";
      for (let i = 0; i <= 4; i++) {
        const x = padL + (plotW * i) / 4;
        const val = minVal + (range * i) / 4;
        ctx.beginPath();
        ctx.moveTo(x, padT);
        ctx.lineTo(x, padT + plotH);
        ctx.stroke();
        ctx.textAlign = "center";
        ctx.fillText(formatChartNumber(val, cfg.compactNumbers), x, height - 8);
      }
      ctx.textAlign = "left";

      const stepY = plotH / Math.max(1, points.length);
      const groupH = Math.max(4, Math.min(30, stepY * 0.72));
      const barH = Math.max(3, groupH / visibleSeriesIndices.length);
      const zeroX = padL + ((0 - minVal) / range) * plotW;

      points.forEach((p, pi) => {
        const yBase = padT + pi * stepY + (stepY - groupH) / 2;
        ctx.fillStyle = textMuted;
        ctx.font = "11px Segoe UI, sans-serif";
        const lbl = p.label.length > 18 ? p.label.slice(0, 17) + "…" : p.label;
        ctx.fillText(lbl, 8, padT + pi * stepY + stepY / 2 + 4);

        visibleSeriesIndices.forEach((vs, vi) => {
          const val = p.values[vs.si] || 0;
          const valX = padL + ((val - minVal) / range) * plotW;
          const x = Math.min(zeroX, valX);
          const w = Math.max(2, Math.abs(valX - zeroX));
          const y = yBase + vi * barH;
          const targetIdx = chartHitTargets.length;
          ctx.fillStyle = vs.color;
          ctx.globalAlpha = targetIdx === chartHoveredIndex ? 1 : 0.88;
          ctx.fillRect(x, y, w, Math.max(2, barH - 1));
          ctx.globalAlpha = 1;

          chartHitTargets.push({
            kind: "rect", x, y, w, h: Math.max(4, barH),
            title: p.label,
            seriesName: vs.s.name,
            valueText: formatChartNumber(val, false),
            color: vs.color
          });

          if (cfg.showLabels) {
            ctx.fillStyle = textMain;
            ctx.font = "10px Segoe UI, sans-serif";
            ctx.fillText(formatChartNumber(val, cfg.compactNumbers), x + w + 4, y + barH * 0.75);
          }
        });
      });
      return;
    }

    // Scatter plot
    if (chartType === "scatter") {
      const padL = 62, padR = 20, padT = 18, padB = 38;
      const plotW = width - padL - padR;
      const plotH = height - padT - padB;
      const xVals = points.map((p, i) => Number.isFinite(p.xNum) ? p.xNum : i);
      const yVals = points.flatMap(p => visibleSeriesIndices.map(v => p.values[v.si] || 0));
      const minX = Math.min(...xVals), maxX = Math.max(...xVals);
      const rangeX = maxX - minX || 1;
      const minY = Math.min(...yVals, 0), maxY = Math.max(...yVals, 1);
      const rangeY = maxY - minY || 1;

      ctx.strokeStyle = borderCol;
      ctx.fillStyle = textMuted;
      ctx.font = "11px Segoe UI, sans-serif";
      for (let i = 0; i <= 4; i++) {
        const y = padT + (plotH * i) / 4;
        const val = maxY - (rangeY * i) / 4;
        ctx.beginPath(); ctx.moveTo(padL, y); ctx.lineTo(width - padR, y); ctx.stroke();
        ctx.fillText(formatChartNumber(val, cfg.compactNumbers), 6, y + 4);
      }

      visibleSeriesIndices.forEach((vs) => {
        points.forEach((p, i) => {
          const xv = xVals[i];
          const yv = p.values[vs.si] || 0;
          const cx = padL + ((xv - minX) / rangeX) * plotW;
          const cy = padT + ((maxY - yv) / rangeY) * plotH;
          const targetIdx = chartHitTargets.length;
          const r = targetIdx === chartHoveredIndex ? 6 : 4;
          ctx.beginPath();
          ctx.arc(cx, cy, r, 0, Math.PI * 2);
          ctx.fillStyle = vs.color;
          ctx.globalAlpha = 0.85;
          ctx.fill();
          ctx.globalAlpha = 1;
          chartHitTargets.push({
            kind: "circle", x: cx, y: cy, r: 5,
            title: `X: ${p.label}`,
            seriesName: vs.s.name,
            valueText: formatChartNumber(yv, false),
            color: vs.color
          });
        });
      });
      return;
    }

    // Vertical Bar / Stacked / Line / Area
    const padL = 64, padR = 20, padT = 18, padB = 44;
    const plotW = width - padL - padR;
    const plotH = height - padT - padB;

    let maxVal = 1, minVal = 0;
    if (chartType === "stacked") {
      const sums = points.map(p => visibleSeriesIndices.reduce((s, vs) => s + Math.max(0, p.values[vs.si] || 0), 0));
      maxVal = Math.max(...sums, 1);
      minVal = 0;
    } else {
      const allVals = points.flatMap(p => visibleSeriesIndices.map(vs => p.values[vs.si] || 0));
      maxVal = Math.max(...allVals, 1);
      minVal = Math.min(...allVals, 0);
    }
    const range = maxVal - minVal || 1;

    // Horizontal grid lines
    ctx.strokeStyle = borderCol;
    ctx.fillStyle = textMuted;
    ctx.font = "11px Segoe UI, sans-serif";
    ctx.lineWidth = 1;
    for (let i = 0; i <= 4; i++) {
      const y = padT + (plotH * i) / 4;
      const val = maxVal - (range * i) / 4;
      ctx.beginPath();
      ctx.moveTo(padL, y);
      ctx.lineTo(width - padR, y);
      ctx.stroke();
      ctx.fillText(formatChartNumber(val, cfg.compactNumbers), 6, y + 4);
    }

    const stepX = plotW / Math.max(1, points.length);
    const zeroY = padT + ((maxVal - 0) / range) * plotH;

    if (chartType === "bar") {
      const groupW = Math.max(6, Math.min(54, stepX * 0.72));
      const barW = Math.max(3, groupW / visibleSeriesIndices.length);
      points.forEach((p, pi) => {
        const xBase = padL + pi * stepX + (stepX - groupW) / 2;
        visibleSeriesIndices.forEach((vs, vi) => {
          const val = p.values[vs.si] || 0;
          const valY = padT + ((maxVal - val) / range) * plotH;
          const x = xBase + vi * barW;
          const y = Math.min(zeroY, valY);
          const h = Math.max(2, Math.abs(zeroY - valY));
          const targetIdx = chartHitTargets.length;
          ctx.fillStyle = vs.color;
          ctx.globalAlpha = targetIdx === chartHoveredIndex ? 1 : 0.88;
          ctx.fillRect(x, y, Math.max(2, barW - 1), h);
          ctx.globalAlpha = 1;

          chartHitTargets.push({
            kind: "rect", x, y, w: Math.max(4, barW), h,
            title: p.label,
            seriesName: vs.s.name,
            valueText: formatChartNumber(val, false),
            color: vs.color
          });

          if (cfg.showLabels) {
            ctx.fillStyle = textMain;
            ctx.font = "10px Segoe UI, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText(formatChartNumber(val, cfg.compactNumbers), x + barW / 2, y - 4);
            ctx.textAlign = "left";
          }
        });
      });
    } else if (chartType === "stacked") {
      const barW = Math.max(6, Math.min(46, stepX * 0.68));
      points.forEach((p, pi) => {
        const x = padL + pi * stepX + (stepX - barW) / 2;
        let acc = 0;
        const rowTotal = visibleSeriesIndices.reduce((s, vs) => s + Math.max(0, p.values[vs.si] || 0), 0);
        visibleSeriesIndices.forEach((vs) => {
          const val = Math.max(0, p.values[vs.si] || 0);
          const yBottom = padT + ((maxVal - acc) / range) * plotH;
          acc += val;
          const yTop = padT + ((maxVal - acc) / range) * plotH;
          const h = Math.max(1, yBottom - yTop);
          const targetIdx = chartHitTargets.length;
          ctx.fillStyle = vs.color;
          ctx.globalAlpha = targetIdx === chartHoveredIndex ? 1 : 0.9;
          ctx.fillRect(x, yTop, barW, h);
          ctx.globalAlpha = 1;

          chartHitTargets.push({
            kind: "rect", x, y: yTop, w: barW, h,
            title: p.label,
            seriesName: vs.s.name,
            valueText: formatChartNumber(val, false),
            pct: rowTotal > 0 ? ((val / rowTotal) * 100).toFixed(1) : "0",
            color: vs.color
          });
        });
        if (cfg.showLabels && rowTotal > 0) {
          const yTop = padT + ((maxVal - acc) / range) * plotH;
          ctx.fillStyle = textMain;
          ctx.font = "10px Segoe UI, sans-serif";
          ctx.textAlign = "center";
          ctx.fillText(formatChartNumber(rowTotal, cfg.compactNumbers), x + barW / 2, yTop - 4);
          ctx.textAlign = "left";
        }
      });
    } else {
      // Line / Area
      visibleSeriesIndices.forEach((vs) => {
        const coords = points.map((p, i) => ({
          x: padL + i * stepX + stepX / 2,
          y: padT + ((maxVal - (p.values[vs.si] || 0)) / range) * plotH,
          val: p.values[vs.si] || 0,
          label: p.label
        }));

        if (chartType === "area" && coords.length > 0) {
          ctx.beginPath();
          coords.forEach((c, i) => i === 0 ? ctx.moveTo(c.x, c.y) : ctx.lineTo(c.x, c.y));
          ctx.lineTo(coords[coords.length - 1].x, zeroY);
          ctx.lineTo(coords[0].x, zeroY);
          ctx.closePath();
          ctx.fillStyle = vs.color;
          ctx.globalAlpha = 0.18;
          ctx.fill();
          ctx.globalAlpha = 1;
        }

        ctx.beginPath();
        ctx.strokeStyle = vs.color;
        ctx.lineWidth = 2.2;
        coords.forEach((c, i) => i === 0 ? ctx.moveTo(c.x, c.y) : ctx.lineTo(c.x, c.y));
        ctx.stroke();

        coords.forEach((c) => {
          const targetIdx = chartHitTargets.length;
          const r = targetIdx === chartHoveredIndex ? 5.5 : 3.5;
          ctx.beginPath();
          ctx.arc(c.x, c.y, r, 0, Math.PI * 2);
          ctx.fillStyle = vs.color;
          ctx.fill();
          chartHitTargets.push({
            kind: "circle", x: c.x, y: c.y, r: 5,
            title: c.label,
            seriesName: vs.s.name,
            valueText: formatChartNumber(c.val, false),
            color: vs.color
          });
          if (cfg.showLabels) {
            ctx.fillStyle = textMain;
            ctx.font = "10px Segoe UI, sans-serif";
            ctx.textAlign = "center";
            ctx.fillText(formatChartNumber(c.val, cfg.compactNumbers), c.x, c.y - 7);
            ctx.textAlign = "left";
          }
        });
      });
    }

    // Optional Average reference line (AVG of first visible series)
    if (cfg.showAvg && points.length > 0) {
      const firstVs = visibleSeriesIndices[0];
      const avg = points.reduce((s, p) => s + (p.values[firstVs.si] || 0), 0) / points.length;
      const avgY = padT + ((maxVal - avg) / range) * plotH;
      ctx.save();
      ctx.setLineDash([5, 4]);
      ctx.strokeStyle = "#f59e0b";
      ctx.lineWidth = 1.5;
      ctx.beginPath();
      ctx.moveTo(padL, avgY);
      ctx.lineTo(width - padR, avgY);
      ctx.stroke();
      ctx.setLineDash([]);
      ctx.fillStyle = "#f59e0b";
      ctx.font = "600 10.5px Segoe UI, sans-serif";
      ctx.textAlign = "right";
      ctx.fillText(`AVG: ${formatChartNumber(avg, cfg.compactNumbers)}`, width - padR - 4, avgY - 4);
      ctx.restore();
    }

    // X labels
    const labelEvery = Math.max(1, Math.ceil(points.length / 10));
    ctx.fillStyle = textMuted;
    ctx.font = "11px Segoe UI, sans-serif";
    points.forEach((p, i) => {
      if (i % labelEvery !== 0) return;
      const x = padL + i * stepX + stepX / 2;
      const lbl = p.label.length > 12 ? p.label.slice(0, 11) + "…" : p.label;
      ctx.textAlign = "center";
      ctx.fillText(lbl, x, height - 14);
    });
    ctx.textAlign = "left";
  }

  // =========================================================================
  // Result Diff Comparator between Tabs
  // =========================================================================
  function getTabsWithResults() {
    return tabs.filter(t => t.lastResult && Array.isArray(t.lastResult.resultSets) && t.lastResult.resultSets.length > 0);
  }

  function openDiffModal() {
    if (!dom.diffModal) return;
    const readyTabs = getTabsWithResults();
    dom.diffTabA.innerHTML = "";
    dom.diffTabB.innerHTML = "";

    if (readyTabs.length < 2) {
      dom.diffSummary.innerHTML = '<span class="diff-badge diff-badge-changed">Run queries in at least 2 tabs to compare their results.</span>';
      dom.diffTableWrap.innerHTML = "";
      dom.diffModal.classList.remove("hidden");
      return;
    }

    for (const t of readyTabs) {
      const ctx = [t.connectionLabel, t.database].filter(Boolean).join(" / ");
      const label = ctx ? `${t.title} (${ctx})` : t.title;
      const optA = document.createElement("option");
      optA.value = t.id;
      optA.textContent = label;
      dom.diffTabA.appendChild(optA);

      const optB = document.createElement("option");
      optB.value = t.id;
      optB.textContent = label;
      dom.diffTabB.appendChild(optB);
    }

    const activeIdx = readyTabs.findIndex(t => t.id === activeTabId);
    dom.diffTabA.value = readyTabs[activeIdx >= 0 ? activeIdx : 0].id;
    dom.diffTabB.value = readyTabs[activeIdx === 0 ? 1 : 0].id;

    populateDiffKeyColumns();
    runResultDiff();
    dom.diffModal.classList.remove("hidden");
  }

  function populateDiffKeyColumns() {
    if (!dom.diffKeyCol) return;
    const tabA = tabs.find(t => t.id === dom.diffTabA.value);
    const rsA = tabA?.lastResult?.resultSets?.[0];
    dom.diffKeyCol.innerHTML = '<option value="__index__">(Row Position)</option>';
    if (rsA && Array.isArray(rsA.columns)) {
      for (const col of rsA.columns) {
        const opt = document.createElement("option");
        opt.value = col.field;
        opt.textContent = col.name;
        dom.diffKeyCol.appendChild(opt);
      }
      if (rsA.columns.length > 0) {
        dom.diffKeyCol.value = rsA.columns[0].field;
      }
    }
  }

  function runResultDiff() {
    const tabA = tabs.find(t => t.id === dom.diffTabA.value);
    const tabB = tabs.find(t => t.id === dom.diffTabB.value);
    const rsA = tabA?.lastResult?.resultSets?.[0];
    const rsB = tabB?.lastResult?.resultSets?.[0];
    if (!rsA || !rsB) return;

    const keyField = dom.diffKeyCol.value || "__index__";
    const onlyChanges = Boolean(dom.diffOnlyChanges && dom.diffOnlyChanges.checked);

    const colNames = [];
    const seen = new Set();
    for (const c of [...(rsA.columns || []), ...(rsB.columns || [])]) {
      if (!seen.has(c.name)) {
        seen.add(c.name);
        colNames.push(c.name);
      }
    }

    const fieldMapA = new Map((rsA.columns || []).map(c => [c.name, c.field]));
    const fieldMapB = new Map((rsB.columns || []).map(c => [c.name, c.field]));

    const mapA = new Map();
    const mapB = new Map();
    (rsA.rows || []).forEach((row, i) => {
      const k = keyField === "__index__" ? `#${i + 1}` : String(row[keyField] ?? `NULL_${i}`);
      mapA.set(k, row);
    });
    const keyColName = (rsA.columns || []).find(c => c.field === keyField)?.name;
    const keyFieldB = keyField === "__index__" ? "__index__" : (fieldMapB.get(keyColName) || keyField);
    (rsB.rows || []).forEach((row, i) => {
      const k = keyFieldB === "__index__" ? `#${i + 1}` : String(row[keyFieldB] ?? `NULL_${i}`);
      mapB.set(k, row);
    });

    const allKeys = Array.from(new Set([...mapA.keys(), ...mapB.keys()]));
    let added = 0, removed = 0, changed = 0, same = 0;
    const diffRows = [];

    for (const k of allKeys) {
      const rA = mapA.get(k);
      const rB = mapB.get(k);
      if (!rA && rB) {
        added++;
        diffRows.push({ status: "added", key: k, rA: null, rB });
      } else if (rA && !rB) {
        removed++;
        diffRows.push({ status: "removed", key: k, rA, rB: null });
      } else {
        const changedCols = new Set();
        for (const name of colNames) {
          const vA = rA[fieldMapA.get(name)] ?? null;
          const vB = rB[fieldMapB.get(name)] ?? null;
          if (String(vA) !== String(vB)) {
            changedCols.add(name);
          }
        }
        if (changedCols.size > 0) {
          changed++;
          diffRows.push({ status: "changed", key: k, rA, rB, changedCols });
        } else {
          same++;
          if (!onlyChanges) {
            diffRows.push({ status: "same", key: k, rA, rB, changedCols });
          }
        }
      }
    }

    dom.diffSummary.innerHTML = `
      <span class="diff-badge diff-badge-added">+${added} Added</span>
      <span class="diff-badge diff-badge-removed">-${removed} Removed</span>
      <span class="diff-badge diff-badge-changed">~${changed} Changed</span>
      <span class="diff-badge diff-badge-same">=${same} Identical</span>
    `;

    const maxRender = 500;
    const slice = diffRows.slice(0, maxRender);
    let html = '<table class="diff-table"><thead><tr><th>Status</th>';
    for (const name of colNames) {
      html += `<th>${escapeHtml(name)}</th>`;
    }
    html += '</tr></thead><tbody>';

    for (const item of slice) {
      const cls = item.status === "added" ? "diff-row-added"
        : item.status === "removed" ? "diff-row-removed"
        : item.status === "changed" ? "diff-row-changed" : "";
      const tag = item.status === "added" ? "+ Added"
        : item.status === "removed" ? "- Removed"
        : item.status === "changed" ? "~ Changed" : "= Same";
      html += `<tr class="${cls}"><td>${tag}</td>`;
      for (const name of colNames) {
        const vA = item.rA ? item.rA[fieldMapA.get(name)] : undefined;
        const vB = item.rB ? item.rB[fieldMapB.get(name)] : undefined;
        if (item.status === "changed" && item.changedCols.has(name)) {
          html += `<td class="diff-cell-changed" title="Left: ${escapeHtml(vA ?? "NULL")} | Right: ${escapeHtml(vB ?? "NULL")}">${escapeHtml(vA ?? "NULL")} → ${escapeHtml(vB ?? "NULL")}</td>`;
        } else {
          const val = item.status === "added" ? vB : vA;
          html += `<td>${val === null || val === undefined ? '<span class="null-val">NULL</span>' : escapeHtml(val)}</td>`;
        }
      }
      html += '</tr>';
    }
    html += '</tbody></table>';
    dom.diffTableWrap.innerHTML = html;
  }

  // =========================================================================
  // Cell Inspector (JSON / XML / Long Text)
  // =========================================================================
  function prettyFormatXml(xml) {
    let formatted = "";
    let indent = 0;
    const nodes = xml.replace(/>\s*</g, ">\n<").split("\n");
    for (const node of nodes) {
      const trimmed = node.trim();
      if (!trimmed) continue;
      if (trimmed.startsWith("</")) indent = Math.max(0, indent - 1);
      formatted += "  ".repeat(indent) + trimmed + "\n";
      if (trimmed.startsWith("<") && !trimmed.startsWith("</") && !trimmed.startsWith("<?") && !trimmed.endsWith("/>") && !trimmed.includes("</")) {
        indent++;
      }
    }
    return formatted.trim();
  }

  function closeCellInspector() {
    if (dom.cellInspectorPopover) {
      dom.cellInspectorPopover.classList.add("hidden");
    }
  }

  function formatFriendlyDataType(rawType) {
    if (!rawType) return "string";
    const t = String(rawType).trim().toLowerCase();
    const map = {
      "int32": "int",
      "int64": "bigint",
      "int16": "smallint",
      "byte": "tinyint",
      "decimal": "decimal",
      "double": "float",
      "single": "real",
      "boolean": "bit",
      "guid": "uniqueidentifier",
      "datetime": "datetime",
      "datetimeoffset": "datetimeoffset",
      "timespan": "time",
      "byte[]": "varbinary",
      "string": "string"
    };
    return map[t] || t;
  }

  function openCellInspector(colName, rawVal, anchorEl, colDataType) {
    if (!dom.cellInspectorPopover) return;
    const isNull = rawVal === null || rawVal === undefined;
    let text = isNull ? "NULL" : String(rawVal);
    let typeLabel = formatFriendlyDataType(colDataType);

    if (!isNull) {
      const trimmed = text.trim();
      if ((trimmed.startsWith("{") && trimmed.endsWith("}")) || (trimmed.startsWith("[") && trimmed.endsWith("]"))) {
        try {
          text = JSON.stringify(JSON.parse(trimmed), null, 2);
          typeLabel = `${typeLabel} (JSON)`;
        } catch { /* keep raw */ }
      } else if (trimmed.startsWith("<") && trimmed.endsWith(">")) {
        text = prettyFormatXml(trimmed);
        typeLabel = `${typeLabel} (XML)`;
      }
    }

    dom.cellInspectorTitle.textContent = colName;
    dom.cellInspectorMeta.textContent = isNull
      ? `${typeLabel} · NULL`
      : `${typeLabel} · ${text.length.toLocaleString()} chars`;
    dom.cellInspectorContent.textContent = text;

    const pop = dom.cellInspectorPopover;
    pop.style.visibility = "hidden";
    pop.classList.remove("hidden");

    const margin = 12;
    const gap = 6;
    const popRect = pop.getBoundingClientRect();
    const vw = window.innerWidth;
    const vh = window.innerHeight;

    let left = margin;
    let top = margin;

    if (anchorEl && typeof anchorEl.getBoundingClientRect === "function") {
      const cellRect = anchorEl.getBoundingClientRect();
      left = cellRect.left;
      if (left + popRect.width > vw - margin) {
        left = vw - popRect.width - margin;
      }
      if (left < margin) {
        left = margin;
      }

      const spaceBelow = vh - cellRect.bottom - margin;
      const spaceAbove = cellRect.top - margin;
      if (spaceBelow >= popRect.height + gap || spaceBelow >= spaceAbove) {
        top = cellRect.bottom + gap;
      } else {
        top = cellRect.top - popRect.height - gap;
      }
      if (top + popRect.height > vh - margin) {
        top = vh - popRect.height - margin;
      }
      if (top < margin) {
        top = margin;
      }
    } else {
      left = Math.max(margin, (vw - popRect.width) / 2);
      top = Math.max(margin, (vh - popRect.height) / 2);
    }

    pop.style.left = `${Math.round(left)}px`;
    pop.style.top = `${Math.round(top)}px`;
    pop.style.visibility = "";
  }

  // =========================================================================
  // Copy as SQL INSERT & Copy as JSON
  // =========================================================================
  function getActiveRowsForExport() {
    if (!lastQueryResult || !Array.isArray(lastQueryResult.resultSets) || lastQueryResult.resultSets.length === 0) {
      return null;
    }
    const rs = lastQueryResult.resultSets[activeResultSetIndex] || lastQueryResult.resultSets[0];
    if (!rs || !Array.isArray(rs.rows) || rs.rows.length === 0) return null;
    const inst = tabulatorInstances[activeResultSetIndex];
    const selected = inst && !allRowsSelectedSet.has(activeResultSetIndex) ? inst.getSelectedData() : [];
    return {
      columns: rs.columns || [],
      rows: selected.length > 0 ? selected : rs.rows
    };
  }

  function copyResultsAsInsert() {
    const payload = getActiveRowsForExport();
    if (!payload) return;
    const colsJoined = payload.columns.map(c => `[${c.name.replace(/\]/g, "]]")}]`).join(", ");
    const lines = payload.rows.map(row => {
      const vals = payload.columns.map(c => {
        const v = row[c.field];
        if (v === null || v === undefined) return "NULL";
        if (typeof v === "number") return String(v);
        if (typeof v === "boolean") return v ? "1" : "0";
        return `N'${String(v).replace(/'/g, "''")}'`;
      });
      return `INSERT INTO [TableName] (${colsJoined}) VALUES (${vals.join(", ")});`;
    });
    postToHost("copyToClipboard", { text: lines.join("\r\n") });
  }

  function copyResultsAsJson() {
    const payload = getActiveRowsForExport();
    if (!payload) return;
    const objects = payload.rows.map(row => {
      const obj = {};
      for (const c of payload.columns) {
        obj[c.name] = row[c.field] ?? null;
      }
      return obj;
    });
    postToHost("copyToClipboard", { text: JSON.stringify(objects, null, 2) });
  }

  // =========================================================================
  // Direct Grid Editing (Edit Data) with WHERE / ORDER BY support
  // =========================================================================
  function createInitialEditState(schema, table, enabled) {
    return {
      enabled: Boolean(enabled),
      schema: schema || "dbo",
      table: table || "",
      primaryKeys: [],
      identityColumns: [],
      metadataLoaded: false,
      originalRows: new Map(),
      modifiedMap: new Map(),
      insertedRows: new Map(),
      deletedIds: new Set(),
      nextNewRowId: 1
    };
  }

  function detectEditableTableFromSql(sql) {
    if (!sql) return null;
    const cleaned = sql
      .replace(/\/\*[\s\S]*?\*\//g, " ")
      .replace(/--[^\r\n]*/g, " ")
      .trim();
    if (!/^SELECT\b/i.test(cleaned)) return null;
    if (/\b(JOIN|GROUP\s+BY|UNION|INTERSECT|EXCEPT|INTO)\b/i.test(cleaned)) return null;

    const fromMatch = cleaned.match(/\bFROM\s+(?:\[([^\]]+)\]|([A-Za-z_][A-Za-z0-9_]*))(?:\s*\.\s*(?:\[([^\]]+)\]|([A-Za-z_][A-Za-z0-9_]*)))?/i);
    if (!fromMatch) return null;

    const part1 = fromMatch[1] || fromMatch[2];
    const part2 = fromMatch[3] || fromMatch[4];
    if (part2) {
      return { schema: part1, table: part2 };
    }
    return { schema: "dbo", table: part1 };
  }

  function prepareEditRows(tab, rs) {
    const st = tab.editState;
    st.originalRows.clear();
    st.modifiedMap.clear();
    st.insertedRows.clear();
    st.deletedIds.clear();
    st.nextNewRowId = 1;

    return (rs.rows || []).map((row, idx) => {
      const editRowId = `r_${idx}`;
      const copy = { ...row, __editRowId: editRowId };
      const origByName = {};
      for (const c of (rs.columns || [])) {
        origByName[c.name] = row[c.field] ?? null;
      }
      st.originalRows.set(editRowId, origByName);
      return copy;
    });
  }

  function updateTabScrollButtons() {
    if (!dom.tabsList) return;
    const maxScroll = dom.tabsList.scrollWidth - dom.tabsList.clientWidth;
    const canLeft = dom.tabsList.scrollLeft > 1;
    const canRight = maxScroll > 1 && dom.tabsList.scrollLeft < maxScroll - 1;
    if (dom.btnTabsScrollLeft) dom.btnTabsScrollLeft.classList.toggle("can-scroll", canLeft);
    if (dom.btnTabsScrollRight) dom.btnTabsScrollRight.classList.toggle("can-scroll", canRight);
  }

  function setupTabScrollButton(btn, direction) {
    if (!btn || !dom.tabsList) return;
    let holdTimer = null;
    let rafId = null;
    let isHolding = false;
    let lastTs = 0;

    const stopScrolling = (shouldClickJump) => {
      if (holdTimer) {
        clearTimeout(holdTimer);
        holdTimer = null;
      }
      if (rafId) {
        cancelAnimationFrame(rafId);
        rafId = null;
      }
      btn.classList.remove("scrolling");
      if (shouldClickJump && !isHolding) {
        dom.tabsList.scrollBy({ left: direction * 150, behavior: "smooth" });
      }
      isHolding = false;
    };

    btn.addEventListener("pointerdown", (e) => {
      if (e.button !== 0) return;
      e.preventDefault();
      isHolding = false;
      btn.classList.add("scrolling");
      holdTimer = setTimeout(() => {
        isHolding = true;
        lastTs = performance.now();
        const step = (ts) => {
          const dt = Math.min(50, ts - lastTs);
          lastTs = ts;
          dom.tabsList.scrollLeft += direction * (dt * 0.45);
          updateTabScrollButtons();
          rafId = requestAnimationFrame(step);
        };
        rafId = requestAnimationFrame(step);
      }, 160);
    });

    btn.addEventListener("pointerup", () => stopScrolling(true));
    btn.addEventListener("pointerleave", () => stopScrolling(false));
    btn.addEventListener("pointercancel", () => stopScrolling(false));
  }

  function syncEditModeUiForActiveTab(resultSets) {
    const tab = getActiveTab();
    if (!tab || !dom.btnToggleEditMode || !dom.editModeBar) return;

    const sql = tab.lastExecutedSql || (tab.model ? tab.model.getValue() : "");
    const detected = detectEditableTableFromSql(sql);

    if (resultSets.length === 1 && detected) {
      dom.btnToggleEditMode.classList.remove("hidden");
      const isEnabled = Boolean(tab.editState && tab.editState.enabled);
      dom.btnToggleEditMode.classList.toggle("btn-edit-active", isEnabled);
      if (isEnabled) {
        dom.editModeBar.classList.remove("hidden");
        updateEditModeBarSummary(tab);
      } else {
        dom.editModeBar.classList.add("hidden");
      }
    } else {
      dom.btnToggleEditMode.classList.add("hidden");
      dom.editModeBar.classList.add("hidden");
    }
  }

  function getPendingEditCount(tab) {
    if (!tab || !tab.editState) return 0;
    const st = tab.editState;
    return st.modifiedMap.size + st.insertedRows.size + st.deletedIds.size;
  }

  function updateEditModeBarSummary(tab) {
    if (!tab || !tab.editState || !dom.editModeInfo) return;
    const st = tab.editState;
    const pkText = st.primaryKeys.length > 0
      ? `PK: ${st.primaryKeys.join(", ")}`
      : (st.metadataLoaded ? "No PK (row-match)" : "Loading PK...");
    dom.editModeInfo.textContent = `Edit Mode · [${st.schema}].[${st.table}] (${pkText})`;

    const count = getPendingEditCount(tab);
    dom.btnEditSave.textContent = count > 0 ? `Save Changes (${count})` : "Save Changes";
    dom.btnEditSave.disabled = count === 0;
    dom.btnEditPreview.disabled = count === 0;
    dom.btnEditDiscard.disabled = count === 0;
  }

  function toggleEditModeForActiveTab() {
    const tab = getActiveTab();
    if (!tab || !lastQueryResult) return;

    if (tab.editState && tab.editState.enabled) {
      exitEditModeForActiveTab();
      return;
    }

    const sql = tab.lastExecutedSql || (tab.model ? tab.model.getValue() : "");
    const detected = detectEditableTableFromSql(sql);
    const schema = (detected && detected.schema) || "dbo";
    const table = (detected && detected.table) || "";
    if (!table) return;

    tab.editState = createInitialEditState(schema, table, true);
    postToHost("getTableEditMetadata", { schema, table });
    renderQueryResultView(lastQueryResult);
  }

  function exitEditModeForActiveTab() {
    const tab = getActiveTab();
    if (!tab || !tab.editState) return;
    tab.editState.enabled = false;
    if (lastQueryResult) {
      renderQueryResultView(lastQueryResult);
    }
  }

  function handleTableEditMetadataLoaded(meta) {
    const tab = getActiveTab();
    if (!tab || !tab.editState) return;
    tab.editState.schema = meta.schemaName || tab.editState.schema;
    tab.editState.table = meta.tableName || tab.editState.table;
    tab.editState.primaryKeys = Array.isArray(meta.primaryKeys) ? meta.primaryKeys : [];
    tab.editState.identityColumns = Array.isArray(meta.identityColumns) ? meta.identityColumns : [];
    tab.editState.metadataLoaded = true;
    updateEditModeBarSummary(tab);
    if (tab.editState.enabled && lastQueryResult && !isQueryRunning) {
      renderQueryResultView(lastQueryResult);
    }
  }

  function handleEditCellChanged(tab, rs, cell, col) {
    if (!tab || !tab.editState || !tab.editState.enabled) return;
    const st = tab.editState;
    const rowData = cell.getRow().getData();
    const rowId = rowData.__editRowId;
    if (!rowId) return;

    let newVal = cell.getValue();
    if (typeof newVal === "string" && newVal.trim().toUpperCase() === "NULL") {
      newVal = null;
      cell.setValue(null, true);
    }

    if (st.insertedRows.has(rowId)) {
      const ins = st.insertedRows.get(rowId);
      ins[col.name] = newVal;
    } else {
      const orig = st.originalRows.get(rowId) || {};
      const origVal = orig[col.name] ?? null;
      let mod = st.modifiedMap.get(rowId);
      if (String(newVal ?? "") === String(origVal ?? "")) {
        if (mod) {
          delete mod[col.name];
          if (Object.keys(mod).length === 0) st.modifiedMap.delete(rowId);
        }
        cell.getElement().classList.remove("edit-cell-modified");
      } else {
        if (!mod) {
          mod = {};
          st.modifiedMap.set(rowId, mod);
        }
        mod[col.name] = newVal;
        cell.getElement().classList.add("edit-cell-modified");
      }
    }
    updateEditModeBarSummary(tab);
  }

  function addNewEditRow() {
    const tab = getActiveTab();
    const inst = tabulatorInstances[0];
    const rs = lastQueryResult?.resultSets?.[0];
    if (!tab || !tab.editState || !tab.editState.enabled || !inst || !rs) return;

    const st = tab.editState;
    const rowId = `new_${st.nextNewRowId++}`;
    const newRowData = { __editRowId: rowId };
    const newValuesByName = {};
    for (const c of (rs.columns || [])) {
      newRowData[c.field] = null;
      newValuesByName[c.name] = null;
    }
    st.insertedRows.set(rowId, newValuesByName);
    inst.addRow(newRowData, true).then((rowComp) => {
      if (rowComp && rowComp.getElement()) {
        rowComp.getElement().classList.add("edit-row-new");
      }
    });
    updateEditModeBarSummary(tab);
  }

  function markSelectedRowsDeleted() {
    const tab = getActiveTab();
    const inst = tabulatorInstances[0];
    if (!tab || !tab.editState || !tab.editState.enabled || !inst) return;
    const st = tab.editState;
    const selectedRows = inst.getSelectedRows();
    if (!selectedRows || selectedRows.length === 0) return;

    for (const rowComp of selectedRows) {
      const data = rowComp.getData();
      const rowId = data.__editRowId;
      if (!rowId) continue;
      if (st.insertedRows.has(rowId)) {
        st.insertedRows.delete(rowId);
        rowComp.delete();
      } else if (st.deletedIds.has(rowId)) {
        st.deletedIds.delete(rowId);
        rowComp.getElement().classList.remove("edit-row-deleted");
      } else {
        st.deletedIds.add(rowId);
        st.modifiedMap.delete(rowId);
        rowComp.getElement().classList.add("edit-row-deleted");
      }
    }
    updateEditModeBarSummary(tab);
  }

  function buildTableEditPayload(tab) {
    const st = tab.editState;
    const changes = [];

    for (const [, newVals] of st.insertedRows.entries()) {
      changes.push({ action: "insert", originalValues: {}, newValues: newVals });
    }
    for (const [rowId, modVals] of st.modifiedMap.entries()) {
      if (st.deletedIds.has(rowId)) continue;
      changes.push({
        action: "update",
        originalValues: st.originalRows.get(rowId) || {},
        newValues: modVals
      });
    }
    for (const rowId of st.deletedIds.values()) {
      changes.push({
        action: "delete",
        originalValues: st.originalRows.get(rowId) || {},
        newValues: {}
      });
    }

    return {
      schemaName: st.schema,
      tableName: st.table,
      primaryKeys: st.primaryKeys,
      identityColumns: st.identityColumns,
      changes
    };
  }

  function formatPreviewSqlLiteral(v) {
    if (v === null || v === undefined) return "NULL";
    if (typeof v === "number") return String(v);
    if (typeof v === "boolean") return v ? "1" : "0";
    return `N'${String(v).replace(/'/g, "''")}'`;
  }

  function openEditSqlPreview() {
    const tab = getActiveTab();
    if (!tab || !tab.editState || !dom.editSqlPreviewModal) return;
    const payload = buildTableEditPayload(tab);
    const tbl = `[${payload.schemaName}].[${payload.tableName}]`;
    const idSet = new Set((payload.identityColumns || []).map(c => c.toLowerCase()));
    const lines = ["BEGIN TRANSACTION;"];

    for (const ch of payload.changes) {
      if (ch.action === "insert") {
        const entries = Object.entries(ch.newValues).filter(([k]) => !idSet.has(k.toLowerCase()));
        const cols = entries.map(([k]) => `[${k}]`).join(", ");
        const vals = entries.map(([, v]) => formatPreviewSqlLiteral(v)).join(", ");
        lines.push(`INSERT INTO ${tbl} (${cols}) VALUES (${vals});`);
      } else if (ch.action === "update") {
        const sets = Object.entries(ch.newValues)
          .filter(([k]) => !idSet.has(k.toLowerCase()))
          .map(([k, v]) => `[${k}] = ${formatPreviewSqlLiteral(v)}`)
          .join(", ");
        const keys = payload.primaryKeys.length > 0 ? payload.primaryKeys : Object.keys(ch.originalValues);
        const where = keys.map(k => ch.originalValues[k] === null || ch.originalValues[k] === undefined
          ? `[${k}] IS NULL`
          : `[${k}] = ${formatPreviewSqlLiteral(ch.originalValues[k])}`).join(" AND ");
        lines.push(`UPDATE ${tbl} SET ${sets} WHERE ${where};`);
      } else if (ch.action === "delete") {
        const keys = payload.primaryKeys.length > 0 ? payload.primaryKeys : Object.keys(ch.originalValues);
        const where = keys.map(k => ch.originalValues[k] === null || ch.originalValues[k] === undefined
          ? `[${k}] IS NULL`
          : `[${k}] = ${formatPreviewSqlLiteral(ch.originalValues[k])}`).join(" AND ");
        lines.push(`DELETE FROM ${tbl} WHERE ${where};`);
      }
    }
    lines.push("COMMIT TRANSACTION;");
    dom.editSqlPreviewContent.textContent = lines.join("\n");
    dom.editSqlPreviewModal.classList.remove("hidden");
  }

  function savePendingTableEdits() {
    const tab = getActiveTab();
    if (!tab || !tab.editState || getPendingEditCount(tab) === 0) return;
    const payload = buildTableEditPayload(tab);
    dom.btnEditSave.disabled = true;
    postToHost("applyTableEdits", payload);
  }

  function discardPendingTableEdits() {
    const tab = getActiveTab();
    if (!tab || !tab.editState || !lastQueryResult) return;
    renderQueryResultView(lastQueryResult);
  }

  function handleTableEditsApplied(res) {
    const tab = getActiveTab();
    if (!res.success) {
      if (tab) updateEditModeBarSummary(tab);
      showErrorView({
        message: res.error || "Failed to save table edits.",
        errors: [],
        elapsedMs: 0
      });
      return;
    }
    executeCurrentSql();
  }

  bootstrap();
})();
