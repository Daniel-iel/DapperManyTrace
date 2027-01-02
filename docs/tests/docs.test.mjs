import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import test from "node:test";

test("root page redirects to the Portuguese documentation", async () => {
  const page = await readFile("src/app/page.tsx", "utf8");

  assert.match(page, /pt-BR/);
  assert.match(page, /window\.location\.replace/);
});

test("localized docs expose installation and configuration content", async () => {
  const docs = await readFile("src/lib/docs.ts", "utf8");

  assert.match(docs, /dotnet add package DapperMany\.Trace/);
  assert.doesNotMatch(docs, /dotnet add package DMany\.Trace/);
  assert.match(docs, /DataTraceDbConnection/);
  assert.match(docs, /configuration\.GetSection\("DataTrace"\)\.Bind\(dataTrace\)/);
  assert.match(docs, /does not|no .*automaticamente|no .*automaticamente|no .*automaticamente/i);
  assert.match(docs, /does not instrument|no instrumenta|does not instrument|no intercepta/i);
  assert.match(docs, /Enable/);
  assert.match(docs, /CaptureSql/);
  assert.match(docs, /CaptureParameters/);
  assert.match(docs, /SlowQueryThresholdMs/);
  assert.match(docs, /Dashboard/);
  assert.match(docs, /Output/);
  assert.match(docs, /SQL Server/);
  assert.match(docs, /PostgreSQL/);
  assert.match(docs, /MySQL/);
  assert.match(docs, /SQLite/);
  assert.match(docs, /DATATRACE_DB/);
});

test("localized routes are generated for every supported locale", async () => {
  const route = await readFile(
    "src/app/[locale]/[[...slug]]/page.tsx",
    "utf8",
  );

  assert.match(route, /generateStaticParams/);
  assert.match(route, /routeSlugs/);
});
