export const locales = ["pt-BR", "en", "es"] as const;
export type Locale = (typeof locales)[number];

export const routeSlugs = [
  "overview",
  "installation",
  "quickstart",
  "configuration",
  "features",
  "providers",
  "dashboard",
  "api",
  "architecture",
] as const;

export type RouteSlug = (typeof routeSlugs)[number];

export type DocSection = {
  title: string;
  paragraphs: string[];
  code?: string;
};

export type DocPage = {
  eyebrow: string;
  title: string;
  description: string;
  sections: DocSection[];
};

export const navLabels: Record<Locale, Record<RouteSlug, string>> = {
  "pt-BR": {
    overview: "Visao geral",
    installation: "Instalacao",
    quickstart: "Inicio rapido",
    configuration: "Configuracao",
    features: "Recursos",
    providers: "Bancos de dados",
    dashboard: "Dashboard",
    api: "Referencia da API",
    architecture: "Arquitetura",
  },
  en: {
    overview: "Overview",
    installation: "Installation",
    quickstart: "Quickstart",
    configuration: "Configuration",
    features: "Features",
    providers: "Databases",
    dashboard: "Dashboard",
    api: "API reference",
    architecture: "Architecture",
  },
  es: {
    overview: "Descripcion general",
    installation: "Instalacion",
    quickstart: "Inicio rapido",
    configuration: "Configuracion",
    features: "Funciones",
    providers: "Bases de datos",
    dashboard: "Dashboard",
    api: "Referencia de la API",
    architecture: "Arquitectura",
  },
};

const pages: Record<Locale, Record<RouteSlug, DocPage>> = {
  "pt-BR": {
    overview: {
      eyebrow: "Visao geral",
      title: "Veja o que cada query esta fazendo",
      description: "DapperMany.Trace transforma execucoes Dapper em dados de observabilidade sem exigir planos de execucao ou instrumentacao repetitiva.",
      sections: [
        { title: "O que o DapperMany.Trace faz", paragraphs: ["Mede duracao, sucesso, excecao, classe chamadora, metodo, SQL, operacao e parametros opcionais.", "Os dados podem ser enviados ao console, JSONL, CSV, Excel ou ao dashboard HTML."] },
        {
          title: "Informacoes extraidas de cada execucao",
          paragraphs: [
            "Cada registro contem `MethodName`, `ClassName`, `Operation`, `Sql`, `Duration`, `Success`, `Exception`, `StartedAt`, `RecordsAffected`, `RecordsRead` e `Parameters`.",
            "`MethodName` e `ClassName` identificam o chamador automatico; `Operation` informa a chamada Dapper; `Sql` pode ser omitido por configuracao; `Duration` registra o tempo; `StartedAt` marca o inicio.",
            "`Success` indica se a execucao terminou sem erro, `Exception` contem o nome completo da excecao e `RecordsAffected`/`RecordsRead` registram contagens fornecidas pela instrumentacao.",
            "`Parameters` contem a serializacao JSON dos parametros somente quando `CaptureParameters` estiver habilitado."
          ],
          code: `{
  "MethodName": "QueryFirstOrDefaultAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryFirstOrDefaultAsync",
  "Sql": "SELECT Id, Name FROM Customers WHERE Id = ?",
  "Duration": "00:00:00.0234567",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": null,
  "Parameters": null
}`
        },
        { title: "Quando usar", paragraphs: ["Use em repositorios Dapper para investigar queries lentas, falhas, volume de consultas e comportamento entre ambientes."] },
      ],
    },
    installation: {
      eyebrow: "Instalacao",
      title: "Instale o pacote DapperMany.Trace",
      description: "Adicione o NuGet ao projeto que executa as consultas Dapper.",
      sections: [
        { title: "NuGet", paragraphs: ["Execute o comando na raiz do projeto da aplicacao."], code: "dotnet add package DMany.Trace" },
        { title: "Registrar o runtime", paragraphs: ["Configure `DataTraceOptions`, converta os valores e atribua os sinks ao `QueryMonitor.Sink`."], code: `var dataTrace = new DataTraceOptions();
QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();
QueryMonitor.Sink = new ConsoleQueryMonitorSink();` },
      ],
    },
    quickstart: {
      eyebrow: "Inicio rapido",
      title: "Monitore a primeira consulta",
      description: "Ative a captura, configure um destino e envolva a chamada Dapper.",
      sections: [
        { title: "1. Configure appsettings.json", paragraphs: ["O bloco usa os campos implementados pelo projeto."], code: `{
  "DataTrace": {
    "Enable": true,
    "CaptureSql": true,
    "CaptureParameters": false,
    "SlowQueryThresholdMs": 500,
    "Dashboard": true,
    "Output": "json"
  }
}` },
        { title: "2. Instrumente a chamada", paragraphs: ["`TrackAsync` preserva o resultado e registra a excecao antes de propagala."], code: `var customer = await QueryMonitor.TrackAsync(
    connection,
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    "QueryFirstOrDefaultAsync",
    () => connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT Id, Name FROM Customers WHERE Id = @Id",
        new { Id = id }),
    new { Id = id });` },
      ],
    },
    configuration: {
      eyebrow: "Configuracao",
      title: "Referencia de appsettings.json",
      description: "Todos os campos implementados pelo runtime.",
      sections: [
        { title: "Enable", paragraphs: ["Tipo: booleano. Padrao: `true`. Controla se o DapperMany.Trace captura execucoes. Quando falso, `Track` e `TrackAsync` executam a funcao sem registrar dados."] },
        { title: "CaptureSql", paragraphs: ["Tipo: booleano. Padrao: `true`. Controla `QueryExecution.Sql`. Desative para reduzir dados sensiveis ou exportacao textual."] },
        { title: "CaptureParameters", paragraphs: ["Tipo: booleano. Padrao: `false`. Serializa parametros como JSON. Mantenha falso se parametros puderem conter dados pessoais ou segredos."] },
        { title: "SlowQueryThresholdMs", paragraphs: ["Tipo: numero. Padrao: `500`. Valor em milissegundos usado para marcar execucoes lentas. Negativos lancam `ArgumentOutOfRangeException`."] },
        { title: "Dashboard", paragraphs: ["Tipo: booleano. Padrao: `false`. Ativa `HtmlDashboardQueryMonitorSink` e gera `dashboard.html` na pasta da sessao."] },
        { title: "Output", paragraphs: ["Tipo: string. Padrao: `json`. Valores aceitos: `json`, `csv` e `excel`. Outros valores lancam `ArgumentException`."] },
      ],
    },
    features: {
      eyebrow: "Recursos",
      title: "Tudo que ocorre em uma execucao",
      description: "`QueryExecution` e a unidade central da observabilidade.",
      sections: [
        { title: "Tracking manual", paragraphs: ["Use `QueryMonitor.Track` para metodos sincronos e `TrackAsync` para assincronos. Os resultados e erros originais sao preservados."] },
        { title: "Captura por DbConnection", paragraphs: ["`DataTraceDbConnection` cria `DataTraceDbCommand`, permitindo registrar operacoes sem envolver manualmente cada chamada."] },
        { title: "Sinks", paragraphs: ["Implemente `IQueryMonitorSink.Record(QueryExecution)` para integrar console, arquivos, buffers ou destinos externos."] },
        { title: "Ferramentas Roslyn", paragraphs: ["O analyzer detecta chamadas Dapper, o code fix cria o wrapper e o source generator produz catalogo e metadados."] },
      ],
    },
    providers: {
      eyebrow: "Bancos de dados",
      title: "SQL Server, PostgreSQL, MySQL e SQLite",
      description: "Selecione o banco pela variavel `DATATRACE_DB` ao executar o sample.",
      sections: [
        { title: "SQL Server", paragraphs: ["Inicie o Docker Compose e execute o sample. Senha de sample: `DataTrace!2026`."], code: "docker compose -f docker/docker-compose.yml up -d sqlserver\n$env:DATATRACE_DB=\"sqlserver\"\ndotnet run --project samples/samples.csproj -c Release" },
        { title: "Connection string SQL Server", paragraphs: ["Configure em `ConnectionStrings.SqlServer`."], code: "Server=localhost,1433;Database=datatrace;User Id=sa;Password=DataTrace!2026;Encrypt=False;TrustServerCertificate=True" },
        { title: "PostgreSQL", paragraphs: ["Use `postgres` ou `postgresql` na fabrica. Porta padrao: 5432."], code: "docker compose -f docker/docker-compose.yml up -d postgres\n$env:DATATRACE_DB=\"postgres\"\ndotnet run --project samples/samples.csproj -c Release" },
        { title: "Connection string PostgreSQL", paragraphs: ["Configure em `ConnectionStrings.Postgres`."], code: "Host=localhost;Port=5432;Database=datatrace;Username=datatrace;Password=DataTrace2026" },
        { title: "MySQL", paragraphs: ["Use `mysql`. Porta padrao: 3306."], code: "docker compose -f docker/docker-compose.yml up -d mysql\n$env:DATATRACE_DB=\"mysql\"\ndotnet run --project samples/samples.csproj -c Release" },
        { title: "Connection string MySQL", paragraphs: ["Configure em `ConnectionStrings.MySql`."], code: "Server=localhost;Port=3306;Database=datatrace;User=datatrace;Password=DataTrace2026" },
        { title: "SQLite", paragraphs: ["O sample usa `Data Source=:memory:`. Use `sqlite` sem Docker."], code: "$env:DATATRACE_DB=\"sqlite\"\ndotnet run --project samples/samples.csproj -c Release" },
      ],
    },
    dashboard: {
      eyebrow: "Dashboard",
      title: "Relatorio visual da sessao",
      description: "O dashboard HTML usa todas as execucoes capturadas pela aplicacao.",
      sections: [
        { title: "Ativacao", paragraphs: ["Defina `Dashboard: true` e escolha `json`, `csv` ou `excel` no campo `Output`."], code: `"Dashboard": true,\n"Output": "json"` },
        { title: "Conteudo", paragraphs: ["A interface mostra totais, duracao media e P95, sucesso/falha, operacoes, SQL filtravel, classes chamadoras, execucoes lentas e detalhes de falha."] },
        { title: "Persistencia", paragraphs: ["Cada execucao cria `Executions_YYYY_MM_DD_HHMMSS/`. O JSONL comeca vazio e recebe uma linha por execucao."] },
      ],
    },
    api: {
      eyebrow: "Referencia da API",
      title: "Tipos publicos implementados",
      description: "Resumo dos contratos principais usados pelo runtime.",
      sections: [
        { title: "QueryMonitor", paragraphs: ["Expõe `Track`, `TrackAsync`, `Options` e `Sink`. Falhas no sink nao impedem a consulta original."] },
        {
          title: "QueryExecution",
          paragraphs: [
            "`MethodName` identifica o metodo chamador, `ClassName` identifica a classe chamadora e `Operation` descreve a operacao Dapper.",
            "`Sql` pode ser uma string vazia quando `CaptureSql` esta desativado. `Duration` usa `TimeSpan`, `Success` indica sucesso, `Exception` contem o erro e `StartedAt` usa `DateTimeOffset`.",
            "`RecordsAffected` e `RecordsRead` sao contagens opcionais. `Parameters` e uma string JSON opcional gerada por `CaptureParameters`."
          ]
        },
        {
          title: "Formato JSON de uma execucao",
          paragraphs: ["O `JsonFileQueryMonitorSink` grava um objeto `QueryExecution` por linha no arquivo JSONL."],
          code: `{
  "MethodName": "QueryAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryAsync",
  "Sql": "SELECT Id, Name FROM Customers",
  "Duration": "00:00:00.0182000",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": 25,
  "Parameters": null
}`
        },
        { title: "IQueryMonitorSink", paragraphs: ["Define `void Record(QueryExecution execution)`."] , code: "public interface IQueryMonitorSink\n{\n    void Record(QueryExecution execution);\n}" },
        { title: "DataTraceOptions", paragraphs: ["Fornece os campos de appsettings e converte os valores com `ToQueryMonitorOptions()`."] },
      ],
    },
    architecture: {
      eyebrow: "Arquitetura",
      title: "Runtime independente de ferramentas Roslyn",
      description: "A captura pode ser usada sem compilacao ou packages Roslyn.",
      sections: [
        { title: "Fluxo", paragraphs: ["A chamada Dapper ou `DbCommand` inicia uma medida. Ao finalizar, o runtime cria `QueryExecution` e envia ao sink configurado."] },
        { title: "Ferramentas de desenvolvimento", paragraphs: ["O analyzer encontra chamadas Dapper, o code fix sugere instrumentacao e o generator cria catalogo e metadados."] },
        { title: "Limites", paragraphs: ["SQL construido dinamicamente pode exigir instrumentacao manual. O projeto nao executa planos de consulta nem interceptacao global do Dapper."] },
      ],
    },
  },
  en: {
    overview: {
      eyebrow: "Overview",
      title: "Know what every query is doing",
      description: "Turn Dapper executions into observability data without execution-plan privileges.",
      sections: [
        { title: "What it does", paragraphs: ["Captures duration, success, exception, calling class, method, SQL, operation and optional parameters.", "Exports to console, JSONL, CSV, Excel or HTML dashboard."] },
        {
          title: "Information extracted per execution",
          paragraphs: [
            "Each record contains `MethodName`, `ClassName`, `Operation`, `Sql`, `Duration`, `Success`, `Exception`, `StartedAt`, `RecordsAffected`, `RecordsRead` and `Parameters`.",
            "`MethodName` and `ClassName` identify the automatic caller; `Operation` describes the Dapper call; `Sql` can be omitted by configuration; `Duration` records elapsed time; `StartedAt` records when it started.",
            "`Success` indicates whether the execution completed without an error, `Exception` contains the exception type name and `RecordsAffected`/`RecordsRead` contain optional provider counts.",
            "`Parameters` contains serialized JSON parameters only when `CaptureParameters` is enabled."
          ],
          code: `{
  "MethodName": "QueryFirstOrDefaultAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryFirstOrDefaultAsync",
  "Sql": "SELECT Id, Name FROM Customers WHERE Id = ?",
  "Duration": "00:00:00.0234567",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": null,
  "Parameters": null
}`
        },
        { title: "When to use it", paragraphs: ["Investigate slow queries, failures, query volume and behavior across environments."] }
      ]
    },
    installation: { eyebrow: "Installation", title: "Install the DapperMany.Trace package", description: "Add the NuGet package to the project that executes Dapper queries.", sections: [{ title: "NuGet", paragraphs: ["Run the command from the application project directory."], code: "dotnet add package DMany.Trace" },  { title: "Register the runtime", paragraphs: ["Configure `DataTraceOptions`, convert the values and assign sinks to `QueryMonitor.Sink`."], code: `var dataTrace = new DataTraceOptions();
QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();
QueryMonitor.Sink = new ConsoleQueryMonitorSink();` }] },
    quickstart: { eyebrow: "Quickstart", title: "Monitor the first query", description: "Enable capture, configure a sink and wrap the Dapper call.", sections: [{ title: "1. Configure appsettings.json", paragraphs: ["This block uses the fields implemented by the project."], code: `{
  "DataTrace": {
    "Enable": true,
    "CaptureSql": true,
    "CaptureParameters": false,
    "SlowQueryThresholdMs": 500,
    "Dashboard": true,
    "Output": "json"
  }
}` }, { title: "2. Instrument the call", paragraphs: ["`TrackAsync` preserves the result and rethrows the original exception after recording failure."], code: `var customer = await QueryMonitor.TrackAsync(
    connection,
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    "QueryFirstOrDefaultAsync",
    () => connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT Id, Name FROM Customers WHERE Id = @Id",
        new { Id = id }),
    new { Id = id });` }] },
    configuration: { eyebrow: "Configuration", title: "appsettings.json reference", description: "Every configuration field implemented by the runtime.", sections: [{ title: "Enable", paragraphs: ["Boolean. Default: `true`. Controls capture. When false, `Track` and `TrackAsync` execute without recording."] }, { title: "CaptureSql", paragraphs: ["Boolean. Default: `true`. Controls `QueryExecution.Sql`. Disable to reduce sensitive SQL export."] }, { title: "CaptureParameters", paragraphs: ["Boolean. Default: `false`. Serializes parameters as JSON. Keep it false when parameters contain personal data or secrets."] }, { title: "SlowQueryThresholdMs", paragraphs: ["Number. Default: `500`. Duration in milliseconds used to classify slow executions. Negative values throw `ArgumentOutOfRangeException`."] }, { title: "Dashboard", paragraphs: ["Boolean. Default: `false`. Enables `HtmlDashboardQueryMonitorSink` and creates `dashboard.html`."] }, { title: "Output", paragraphs: ["String. Default: `json`. Accepted values: `json`, `csv` and `excel`."] }] },
    features: { eyebrow: "Features", title: "Everything in one execution", description: "`QueryExecution` is the central observability unit.", sections: [{ title: "Manual tracking", paragraphs: ["Use `Track` for synchronous methods and `TrackAsync` for asynchronous methods."] }, { title: "DbConnection capture", paragraphs: ["`DataTraceDbConnection` creates `DataTraceDbCommand` so operations can be recorded without wrapping every call."] }, { title: "Sinks", paragraphs: ["Implement `IQueryMonitorSink.Record(QueryExecution)` for console, files, buffers or external destinations."] }, { title: "Roslyn tools", paragraphs: ["The analyzer detects Dapper calls, the code fix creates the wrapper and the generator produces metadata and a catalog."] }] },
    providers: { eyebrow: "Databases", title: "SQL Server, PostgreSQL, MySQL and SQLite", description: "Select the sample database with `DATATRACE_DB`.", sections: [{ title: "SQL Server", paragraphs: ["Start Docker and run the sample."], code: "docker compose -f docker/docker-compose.yml up -d sqlserver\n$env:DATATRACE_DB=\"sqlserver\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "SQL Server connection string", paragraphs: ["Configure `ConnectionStrings.SqlServer`."], code: "Server=localhost,1433;Database=datatrace;User Id=sa;Password=DataTrace!2026;Encrypt=False;TrustServerCertificate=True" }, { title: "PostgreSQL", paragraphs: ["Use `postgres` or `postgresql`. Port: 5432."], code: "docker compose -f docker/docker-compose.yml up -d postgres\n$env:DATATRACE_DB=\"postgres\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "PostgreSQL connection string", paragraphs: ["Configure `ConnectionStrings.Postgres`."], code: "Host=localhost;Port=5432;Database=datatrace;Username=datatrace;Password=DataTrace2026" }, { title: "MySQL", paragraphs: ["Use `mysql`. Port: 3306."], code: "docker compose -f docker/docker-compose.yml up -d mysql\n$env:DATATRACE_DB=\"mysql\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "MySQL connection string", paragraphs: ["Configure `ConnectionStrings.MySql`."], code: "Server=localhost;Port=3306;Database=datatrace;User=datatrace;Password=DataTrace2026" }, { title: "SQLite", paragraphs: ["The sample uses `Data Source=:memory:`. Use `sqlite` without Docker."], code: "$env:DATATRACE_DB=\"sqlite\"\ndotnet run --project samples/samples.csproj -c Release" }] },
    dashboard: { eyebrow: "Dashboard", title: "Visual session report", description: "The HTML dashboard includes every execution captured during the application run.", sections: [{ title: "Enable it", paragraphs: ["Set `Dashboard: true` and choose `json`, `csv` or `excel` as `Output`."], code: `"Dashboard": true,\n"Output": "json"` }, { title: "Included views", paragraphs: ["Totals, average and P95 duration, success/failure, operations, filterable SQL, calling classes, slow executions and failure details."] }, { title: "Session persistence", paragraphs: ["Each run creates `Executions_YYYY_MM_DD_HHMMSS/`. JSONL starts empty and appends one line per execution."] }] },
    api: {
      eyebrow: "API reference",
      title: "Implemented public types",
      description: "The main contracts used by the runtime.",
      sections: [
        { title: "QueryMonitor", paragraphs: ["Exposes `Track`, `TrackAsync`, `Options` and `Sink`. Sink failures do not prevent the original query from executing."] },
        {
          title: "QueryExecution",
          paragraphs: [
            "`MethodName` identifies the calling method, `ClassName` identifies the calling class and `Operation` describes the Dapper operation.",
            "`Sql` is an empty string when `CaptureSql` is disabled. `Duration` uses `TimeSpan`, `Success` indicates success, `Exception` contains the error and `StartedAt` uses `DateTimeOffset`.",
            "`RecordsAffected` and `RecordsRead` are optional counts. `Parameters` is an optional JSON string produced by `CaptureParameters`."
          ]
        },
        {
          title: "JSON format for one execution",
          paragraphs: ["`JsonFileQueryMonitorSink` writes one `QueryExecution` object per line to the JSONL file."],
          code: `{
  "MethodName": "QueryAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryAsync",
  "Sql": "SELECT Id, Name FROM Customers",
  "Duration": "00:00:00.0182000",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": 25,
  "Parameters": null
}`
        },
        { title: "IQueryMonitorSink", paragraphs: ["Defines `void Record(QueryExecution execution)`."], code: "public interface IQueryMonitorSink\n{\n    void Record(QueryExecution execution);\n}" },
        { title: "DataTraceOptions", paragraphs: ["Provides appsettings fields and converts values with `ToQueryMonitorOptions()`."] }
      ]
    },
    architecture: { eyebrow: "Architecture", title: "Runtime independent of Roslyn tooling", description: "Capture can be used without compilation or Roslyn packages.", sections: [{ title: "Flow", paragraphs: ["A Dapper call or `DbCommand` starts a timer. Completion creates `QueryExecution` and sends it to the configured sink."] }, { title: "Developer tooling", paragraphs: ["The analyzer finds Dapper calls, the code fix suggests instrumentation and the generator creates metadata and a catalog."] }, { title: "Limitations", paragraphs: ["Dynamic SQL may require manual instrumentation. The project does not execute query-plan queries or intercept Dapper globally."] }] },
  },
  es: {
    overview: {
      eyebrow: "Descripcion general",
      title: "Descubre que hace cada consulta",
      description: "Convierte ejecuciones Dapper en datos de observabilidad sin privilegios de plan de ejecucion.",
      sections: [
        { title: "Que hace", paragraphs: ["Registra duracion, exito, excepcion, clase llamadora, metodo, SQL, operacion y parametros opcionales.", "Exporta a consola, JSONL, CSV, Excel o dashboard HTML."] },
        {
          title: "Informacion extraida por ejecucion",
          paragraphs: [
            "Cada registro contiene `MethodName`, `ClassName`, `Operation`, `Sql`, `Duration`, `Success`, `Exception`, `StartedAt`, `RecordsAffected`, `RecordsRead` y `Parameters`.",
            "`MethodName` y `ClassName` identifican al llamador automatico; `Operation` describe la llamada Dapper; `Sql` puede omitirse por configuracion; `Duration` registra el tiempo; `StartedAt` registra el inicio.",
            "`Success` indica si finalizo sin error, `Exception` contiene el nombre completo de la excepcion y `RecordsAffected`/`RecordsRead` contienen conteos opcionales.",
            "`Parameters` contiene parametros JSON serializados solo cuando `CaptureParameters` esta habilitado."
          ],
          code: `{
  "MethodName": "QueryFirstOrDefaultAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryFirstOrDefaultAsync",
  "Sql": "SELECT Id, Name FROM Customers WHERE Id = ?",
  "Duration": "00:00:00.0234567",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": null,
  "Parameters": null
}`
        },
        { title: "Cuando usarlo", paragraphs: ["Investiga consultas lentas, fallos, volumen de consultas y comportamiento entre entornos."] }
      ]
    },
    installation: { eyebrow: "Instalacion", title: "Instala el paquete DapperMany.Trace", description: "Agrega el NuGet al proyecto que ejecuta consultas Dapper.", sections: [{ title: "NuGet", paragraphs: ["Ejecuta el comando desde el proyecto de la aplicacion."], code: "dotnet add package DMany.Trace" }, { title: "Registrar el runtime", paragraphs: ["Configura `DataTraceOptions`, convierte los valores y asigna los sinks a `QueryMonitor.Sink`."], code: `var dataTrace = new DataTraceOptions();
QueryMonitor.Options = dataTrace.ToQueryMonitorOptions();
QueryMonitor.Sink = new ConsoleQueryMonitorSink();` }] },
    quickstart: { eyebrow: "Inicio rapido", title: "Monitorea la primera consulta", description: "Activa la captura, configura un sink e instrumenta la llamada Dapper.", sections: [{ title: "1. Configura appsettings.json", paragraphs: ["Este bloque usa los campos implementados por el proyecto."], code: `{
  "DataTrace": {
    "Enable": true,
    "CaptureSql": true,
    "CaptureParameters": false,
    "SlowQueryThresholdMs": 500,
    "Dashboard": true,
    "Output": "json"
  }
}` }, { title: "2. Instrumenta la llamada", paragraphs: ["`TrackAsync` conserva el resultado y vuelve a lanzar la excepcion despues de registrar el fallo."], code: `var customer = await QueryMonitor.TrackAsync(
    connection,
    "SELECT Id, Name FROM Customers WHERE Id = @Id",
    "QueryFirstOrDefaultAsync",
    () => connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT Id, Name FROM Customers WHERE Id = @Id",
        new { Id = id }),
    new { Id = id });` }] },
    configuration: { eyebrow: "Configuracion", title: "Referencia de appsettings.json", description: "Todos los campos implementados por el runtime.", sections: [{ title: "Enable", paragraphs: ["Booleano. Predeterminado: `true`. Controla la captura. Con false, `Track` y `TrackAsync` ejecutan sin registrar."] }, { title: "CaptureSql", paragraphs: ["Booleano. Predeterminado: `true`. Controla `QueryExecution.Sql`. Desactivalo para reducir datos SQL sensibles."] }, { title: "CaptureParameters", paragraphs: ["Booleano. Predeterminado: `false`. Serializa parametros como JSON. Mantelo false si pueden contener datos personales o secretos."] }, { title: "SlowQueryThresholdMs", paragraphs: ["Numero. Predeterminado: `500`. Duracion en milisegundos para clasificar ejecuciones lentas."] }, { title: "Dashboard", paragraphs: ["Booleano. Predeterminado: `false`. Activa `HtmlDashboardQueryMonitorSink` y crea `dashboard.html`."] }, { title: "Output", paragraphs: ["Cadena. Predeterminado: `json`. Valores aceptados: `json`, `csv` y `excel`."] }] },
    features: { eyebrow: "Funciones", title: "Todo ocurre dentro de una ejecucion", description: "`QueryExecution` es la unidad central de observabilidad.", sections: [{ title: "Tracking manual", paragraphs: ["Usa `Track` para metodos sincronos y `TrackAsync` para asincronos."] }, { title: "Captura DbConnection", paragraphs: ["`DataTraceDbConnection` crea `DataTraceDbCommand` y registra operaciones sin envolver cada llamada."] }, { title: "Sinks", paragraphs: ["Implementa `IQueryMonitorSink.Record(QueryExecution)` para consola, archivos, buffers o destinos externos."] }, { title: "Herramientas Roslyn", paragraphs: ["El analyzer detecta llamadas Dapper, el code fix crea el wrapper y el generator genera metadatos y catalogo."] }] },
    providers: { eyebrow: "Bases de datos", title: "SQL Server, PostgreSQL, MySQL y SQLite", description: "Selecciona el banco del sample con `DATATRACE_DB`.", sections: [{ title: "SQL Server", paragraphs: ["Inicia Docker y ejecuta el sample."], code: "docker compose -f docker/docker-compose.yml up -d sqlserver\n$env:DATATRACE_DB=\"sqlserver\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "Cadena SQL Server", paragraphs: ["Configura `ConnectionStrings.SqlServer`."], code: "Server=localhost,1433;Database=datatrace;User Id=sa;Password=DataTrace!2026;Encrypt=False;TrustServerCertificate=True" }, { title: "PostgreSQL", paragraphs: ["Usa `postgres` o `postgresql`. Puerto: 5432."], code: "docker compose -f docker/docker-compose.yml up -d postgres\n$env:DATATRACE_DB=\"postgres\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "Cadena PostgreSQL", paragraphs: ["Configura `ConnectionStrings.Postgres`."], code: "Host=localhost;Port=5432;Database=datatrace;Username=datatrace;Password=DataTrace2026" }, { title: "MySQL", paragraphs: ["Usa `mysql`. Puerto: 3306."], code: "docker compose -f docker/docker-compose.yml up -d mysql\n$env:DATATRACE_DB=\"mysql\"\ndotnet run --project samples/samples.csproj -c Release" }, { title: "Cadena MySQL", paragraphs: ["Configura `ConnectionStrings.MySql`."], code: "Server=localhost;Port=3306;Database=datatrace;User=datatrace;Password=DataTrace2026" }, { title: "SQLite", paragraphs: ["El sample usa `Data Source=:memory:`. Usa `sqlite` sin Docker."], code: "$env:DATATRACE_DB=\"sqlite\"\ndotnet run --project samples/samples.csproj -c Release" }] },
    dashboard: { eyebrow: "Dashboard", title: "Informe visual de la sesion", description: "El dashboard HTML incluye todas las ejecuciones capturadas durante la aplicacion.", sections: [{ title: "Activacion", paragraphs: ["Define `Dashboard: true` y elige `json`, `csv` o `excel` en `Output`."], code: `"Dashboard": true,\n"Output": "json"` }, { title: "Contenido", paragraphs: ["Totales, duracion media y P95, exito/fallo, operaciones, SQL filtrable, clases llamadoras, ejecuciones lentas y fallos."] }, { title: "Persistencia", paragraphs: ["Cada ejecucion crea `Executions_YYYY_MM_DD_HHMMSS/`. El JSONL comienza vacio y agrega una linea por ejecucion."] }] },
    api: {
      eyebrow: "Referencia de la API",
      title: "Tipos publicos implementados",
      description: "Los contratos principales usados por el runtime.",
      sections: [
        { title: "QueryMonitor", paragraphs: ["Expone `Track`, `TrackAsync`, `Options` y `Sink`. Los fallos del sink no impiden la consulta original."] },
        {
          title: "QueryExecution",
          paragraphs: [
            "`MethodName` identifica el metodo llamador, `ClassName` identifica la clase llamadora y `Operation` describe la operacion Dapper.",
            "`Sql` es una cadena vacia cuando `CaptureSql` esta desactivado. `Duration` usa `TimeSpan`, `Success` indica exito, `Exception` contiene el error y `StartedAt` usa `DateTimeOffset`.",
            "`RecordsAffected` y `RecordsRead` son conteos opcionales. `Parameters` es una cadena JSON opcional producida por `CaptureParameters`."
          ]
        },
        {
          title: "Formato JSON de una ejecucion",
          paragraphs: ["`JsonFileQueryMonitorSink` escribe un objeto `QueryExecution` por linea en el archivo JSONL."],
          code: `{
  "MethodName": "QueryAsync",
  "ClassName": "CustomerRepository",
  "Operation": "QueryAsync",
  "Sql": "SELECT Id, Name FROM Customers",
  "Duration": "00:00:00.0182000",
  "Success": true,
  "Exception": null,
  "StartedAt": "2027-01-01T12:30:00.0000000-03:00",
  "RecordsAffected": null,
  "RecordsRead": 25,
  "Parameters": null
}`
        },
        { title: "IQueryMonitorSink", paragraphs: ["Define `void Record(QueryExecution execution)`."], code: "public interface IQueryMonitorSink\n{\n    void Record(QueryExecution execution);\n}" },
        { title: "DataTraceOptions", paragraphs: ["Proporciona los campos de appsettings y convierte los valores con `ToQueryMonitorOptions()`."] }
      ]
    },
    architecture: { eyebrow: "Arquitectura", title: "Runtime independiente de Roslyn", description: "La captura puede usarse sin paquetes de compilacion o Roslyn.", sections: [{ title: "Flujo", paragraphs: ["Una llamada Dapper o `DbCommand` inicia el tiempo. Al finalizar, el runtime crea `QueryExecution` y lo entrega al sink."] }, { title: "Herramientas de desarrollo", paragraphs: ["El analyzer encuentra llamadas Dapper, el code fix propone instrumentacion y el generator crea metadatos y catalogo."] }, { title: "Limitaciones", paragraphs: ["SQL construido dinamicamente puede requerir instrumentacion manual. El proyecto no ejecuta planes de consulta ni intercepta Dapper globalmente."] }] },
  },
};

export function isLocale(value: string): value is Locale {
  return locales.includes(value as Locale);
}

export function getDocPage(locale: Locale, slug: RouteSlug): DocPage {
  return pages[locale][slug];
}
