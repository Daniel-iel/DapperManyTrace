const CS_KEYWORDS = new Set([
  "public", "private", "internal", "protected", "static", "async", "await",
  "class", "void", "var", "new", "using", "return", "if", "else", "for",
  "foreach", "in", "null", "true", "false", "this", "get", "set", "readonly",
  "sealed", "record", "namespace", "interface", "override", "virtual", "out",
  "ref", "try", "catch", "finally", "throw",
]);

const CS_TYPES = new Set([
  "Task", "IDbConnection", "IQueryMonitorSink", "QueryMonitor", "QueryExecution",
  "DataTraceOptions", "DataTraceDbConnection", "DataTraceDbCommand", "string",
  "int", "object", "DateTimeOffset", "TimeSpan", "IEnumerable", "List",
]);

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;");
}

function highlightCsharp(code: string): string {
  return code
    .split("\n")
    .map((line) => {
      const commentIndex = line.indexOf("//");
      const codePart = commentIndex >= 0 ? line.slice(0, commentIndex) : line;
      const commentPart = commentIndex >= 0 ? line.slice(commentIndex) : "";
      const regex =
        /("([^"\\]|\\.)*")|(\[[A-Za-z_][A-Za-z0-9]*(\([^)]*\))?\])|(\b\d+\b)|([A-Za-z_][A-Za-z0-9_]*)|(\s+)|([^\sA-Za-z0-9_])/g;
      let match: RegExpExecArray | null;
      let result = "";

      while ((match = regex.exec(codePart)) !== null) {
        const token = match[0];
        if (match[1]) {
          result += `<span class="tok-str">${escapeHtml(token)}</span>`;
        } else if (match[3]) {
          result += `<span class="tok-attr">${escapeHtml(token)}</span>`;
        } else if (match[5]) {
          result += `<span class="tok-num">${escapeHtml(token)}</span>`;
        } else if (match[6]) {
          if (CS_KEYWORDS.has(token)) {
            result += `<span class="tok-kw">${escapeHtml(token)}</span>`;
          } else if (CS_TYPES.has(token) || /^[A-Z]/.test(token)) {
            result += `<span class="tok-type">${escapeHtml(token)}</span>`;
          } else {
            result += escapeHtml(token);
          }
        } else {
          result += escapeHtml(token);
        }
      }

      if (commentPart) {
        result += `<span class="tok-com">${escapeHtml(commentPart)}</span>`;
      }
      return result;
    })
    .join("\n");
}

function highlightBash(code: string): string {
  return code
    .split("\n")
    .map((line) => {
      const match = line.match(/^(\s*)([a-zA-Z0-9_.-]+)(.*)$/);
      if (!match) return escapeHtml(line);
      return (
        escapeHtml(match[1]) +
        `<span class="tok-fn">${escapeHtml(match[2])}</span>` +
        escapeHtml(match[3])
      );
    })
    .join("\n");
}

export function highlightCode(code: string, lang?: "csharp" | "bash"): string {
  const detected =
    lang ??
    (/^(dotnet|docker|cd\b|\$env:|Host=|Server=)/m.test(code) ? "bash" : "csharp");
  return detected === "bash" ? highlightBash(code) : highlightCsharp(code);
}
