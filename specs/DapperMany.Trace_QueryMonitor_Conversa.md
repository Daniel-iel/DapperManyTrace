Você pode implementar isso no DapperMany.Trace criando uma camada de instrumentação que monitora automaticamente cada execução de query no banco de dados.

A ideia é que, sem precisar adicionar código manual em cada repositório, o sistema consiga capturar:
- Nome do método que executou a query.
- SQL executado.
- Tempo de execução.
- Parâmetros utilizados (opcional).
- Banco de dados utilizado.
- Quantidade de registros retornados.
- Identificação de queries lentas.
1. Arquitetura proposta
Considerando C# com Dapper, podemos utilizar um mecanismo de interceptação das chamadas ao banco.
Repository / Service

GetCustomerById()

DapperMany.Trace Interceptor

Identifica método e operação SQL

Query Execution Monitor

Cronometra a execução com Stopwatch

Dapper → Database

Query Metrics / Dashboard

Método • SQL • Duração • Status


2. Exemplo de resultado
Imagine que o DapperMany.Trace disponibilize uma janela de monitoramento:
Database Query Monitor
Monitoring

1,284
Executions
42ms
Avg. duration
12
Slow queries

Query executions
METHOD	TIME	STATUS
GetCustomerById	12ms	Fast
GetOrdersByCustomer	245ms	Slow
GetAllProducts	1.2s	Critical
Selected query: GetOrdersByCustomer

245 ms · SELECT · SQL Server
SELECT *
FROM Orders
WHERE CustomerId = @CustomerId


Parameter: CustomerId = 123

3. Como implementar em C#
Uma alternativa é criar um DbCommandInterceptor quando estiver utilizando Entity Framework Core. Mas, para Dapper, podemos criar um DbConnection / DbCommand decorator que intercepta as execuções.

O ponto principal é instrumentar:
- ExecuteReader
- ExecuteReaderAsync
- ExecuteNonQuery
- ExecuteNonQueryAsync
- ExecuteScalar
- ExecuteScalarAsync
Exemplo simplificado do mecanismo de medição:
public async Task<T> MeasureAsync<T>(
    string methodName,
    string sql,
    Func<Task<T>> execution)
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        return await execution();
    }
    finally
    {
        stopwatch.Stop();

        QueryMetrics.Record(
            methodName,
            sql,
            stopwatch.Elapsed);
    }
}


Um detalhe importante: para descobrir automaticamente o método de origem, o interceptor pode capturar a stack trace ou receber metadados de execução. Eu evitaria capturar a stack trace em todas as execuções em produção, devido ao custo. Uma alternativa é gerar metadados durante a compilação.
4. Integração com Roslynbility / DapperMany.Trace
Se a ideia é fazer isso integrado ao seu analisador Roslyn, existe uma possibilidade ainda mais interessante:

Utilizar um Source Generator para identificar métodos que executam Dapper e gerar instrumentação automaticamente.

Exemplo:

Código original:
public Task<Customer?> GetCustomer(int id)
{
    return connection.QueryFirstOrDefaultAsync<Customer>(
        "SELECT * FROM Customer WHERE Id = @id",
        new { id });
}


Código instrumentado conceitualmente:
public Task<Customer?> GetCustomer(int id)
{
    return QueryMonitor.TrackAsync(
        methodName: "GetCustomer",
        sql: "SELECT * FROM Customer WHERE Id = @id",
        execution: () =>
            connection.QueryFirstOrDefaultAsync<Customer>(
                "SELECT * FROM Customer WHERE Id = @id",
                new { id }));
}


Assim, o desenvolvedor não precisa modificar seus métodos manualmente.
5. Uma decisão importante de arquitetura
Antes de definir a implementação, precisamos decidir como o DapperMany.Trace vai interceptar as queries.


Quero implementar o monitoramento de queries no DapperMany.Trace usando Source Generator (Roslyn) e monitorando Dapper. Desenvolva a arquitetura e implementação.
DapperMany.Trace — Dapper Query Monitor
Minha proposta é transformar esse recurso em um módulo de instrumentação do DapperMany.Trace, utilizando Roslyn Source Generator + Roslyn Analyzer + Runtime Monitor.

O objetivo é monitorar automaticamente as operações Dapper, sem exigir que o desenvolvedor escreva código de instrumentação em cada Repository.

O monitoramento deverá identificar:

Classe responsável pela execução.

Nome do método que executou a query.

SQL executado.

Parâmetros utilizados.

Tempo de execução.

Tipo de operação (Query, QueryFirst, Execute, Scalar etc.).

Exceções durante a execução.

Quantidade de registros retornados, quando disponível.

Existe uma particularidade importante do Roslyn: um Source Generator não consegue modificar métodos já existentes no código do usuário. Ele adiciona arquivos à compilação, mas não reescreve os arquivos originais.

Por isso, recomendo dividir a solução em três partes:

Roslyn
DapperMany.Trace.Analyzers

Identifica chamadas Dapper e fornece diagnósticos e Code Fixes.

Source Generator
DapperMany.Trace.Generators

Gera metadados e infraestrutura de instrumentação durante a compilação.

Runtime
DapperMany.Trace

Cronometra e registra as execuções reais no banco.

O Analyzer pode oferecer uma ação de Code Fix para instrumentar automaticamente as chamadas existentes. Depois disso, o Runtime coleta os dados em execução.

Essa separação permite manter o custo de instrumentação baixo e ter controle sobre o código gerado.

1. Estrutura dos projetos
Sugiro organizar o módulo desta forma:

DapperMany.Trace/
│
├── src/
│   │
│   ├── DapperMany.Trace/
│   │   ├── QueryMonitor.cs
│   │   ├── QueryExecution.cs
│   │   ├── QueryExecutionContext.cs
│   │   ├── QueryMonitorOptions.cs
│   │   ├── IQueryMonitorSink.cs
│   │   ├── ConsoleQueryMonitorSink.cs
│   │   └── QueryMetrics.cs
│   │
│   ├── DapperMany.Trace.Generators/
│   │   ├── QueryMonitorGenerator.cs
│   │   ├── QueryMethodCollector.cs
│   │   └── QueryMetadataEmitter.cs
│   │
│   ├── DapperMany.Trace.Analyzers/
│   │   ├── DapperQueryAnalyzer.cs
│   │   ├── DapperQueryCodeFixProvider.cs
│   │   └── Diagnostics/
│   │       └── CG001.cs
│   │
│   └── DapperMany.Trace.Tests/
│       ├── QueryMonitorTests.cs
│       ├── QueryGeneratorTests.cs
│       └── DapperAnalyzerTests.cs
│
└── samples/
    └── DapperSample/
Responsabilidade de cada projeto:

Projeto

Responsabilidade

QueryMonitor

Execução e coleta das métricas

Generators

Geração de metadados

Analyzers

Identificação das chamadas Dapper

Tests

Validação da instrumentação

2. Como ficará a utilização
Imagine que o usuário tenha um Repository tradicional:

Antes da instrumentação:

public class CustomerRepository
{
    private readonly IDbConnection _connection;

    public CustomerRepository(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task<Customer?> GetById(int id)
    {
        const string sql = """
            SELECT *
            FROM Customers
            WHERE Id = @Id
            """;

        return await _connection
            .QueryFirstOrDefaultAsync<Customer>(sql, new { Id = id });
    }
}

Depois da instrumentação:

public async Task<Customer?> GetById(int id)
{
    const string sql = """
        SELECT *
        FROM Customers
        WHERE Id = @Id
        """;

    return await QueryMonitor.TrackAsync(
        connection: _connection,
        sql: sql,
        operation: "QueryFirstOrDefault",
        execution: () =>
            _connection.QueryFirstOrDefaultAsync<Customer>(
                sql,
                new { Id = id }));
}

O desenvolvedor não precisa fazer essa alteração manualmente: a intenção é que o Code Fix do Analyzer possa aplicar a transformação.

O Source Generator também pode gerar o catálogo dos métodos instrumentados.

3. Implementação do Runtime
Esta é a parte responsável por medir o tempo real da execução.

3.1 QueryExecution
Representa os dados coletados em cada execução.

public sealed record QueryExecution(
    string MethodName,
    string ClassName,
    string Operation,
    string Sql,
    TimeSpan Duration,
    bool Success,
    string? Exception,
    DateTimeOffset StartedAt,
    string? Parameters = null);

3.2 QueryMonitorOptions
Configurações do monitor.

public sealed class QueryMonitorOptions
{
    public bool Enabled { get; set; } = true;

    public bool CaptureParameters { get; set; } = false;

    public bool CaptureSql { get; set; } = true;

    public TimeSpan SlowQueryThreshold { get; set; }
        = TimeSpan.FromMilliseconds(500);
}

Recomendo que a captura de parâmetros venha desabilitada por padrão, pois pode expor informações pessoais ou credenciais.

3.3 Interface de coleta
Não vamos acoplar o monitoramento ao Console, ILogger ou qualquer ferramenta externa.

public interface IQueryMonitorSink
{
    void Record(QueryExecution execution);
}

Isso permite implementar diferentes destinos:

Console.

ILogger.

OpenTelemetry.

Arquivo JSON.

Dashboard próprio.

3.4 QueryMonitor
Implementação central:

using System.Diagnostics;
using System.Data;
using System.Runtime.CompilerServices;

public static class QueryMonitor
{
    public static QueryMonitorOptions Options { get; set; }
        = new();

    public static IQueryMonitorSink? Sink { get; set; }

    public static async Task<T> TrackAsync<T>(
        IDbConnection connection,
        string sql,
        string operation,
        Func<Task<T>> execution,
        object? parameters = null,
        [CallerMemberName] string methodName = "",
        [CallerFilePath] string classPath = "")
    {
        if (!Options.Enabled || Sink is null)
            return await execution();

        var stopwatch = Stopwatch.StartNew();
        var startedAt = DateTimeOffset.UtcNow;

        Exception? exception = null;

        try
        {
            return await execution();
        }
        catch (Exception ex)
        {
            exception = ex;
            throw;
        }
        finally
        {
            stopwatch.Stop();

            var result = new QueryExecution(
                MethodName: methodName,
                ClassName: Path.GetFileNameWithoutExtension(classPath),
                Operation: operation,
                Sql: Options.CaptureSql ? sql : string.Empty,
                Duration: stopwatch.Elapsed,
                Success: exception is null,
                Exception: exception?.GetType().FullName,
                StartedAt: startedAt,
                Parameters: Options.CaptureParameters
                    ? System.Text.Json.JsonSerializer.Serialize(parameters)
                    : null
            );

            Sink.Record(result);
        }
    }
}

Observação: o parâmetro connection serve para contextualizar a instrumentação e poderá futuramente identificar provider e banco de dados. Nesta primeira versão, a execução é delegada diretamente ao Dapper.

O CallerMemberName resolve o nome do método chamador sem precisar utilizar StackTrace. O caminho do arquivo também permite identificar a classe, embora em projetos com partial classes seja interessante gerar essa informação diretamente pelo Roslyn.

3.5 ConsoleQueryMonitorSink
Um destino inicial para visualizar os resultados:

public sealed class ConsoleQueryMonitorSink
    : IQueryMonitorSink
{
    public void Record(QueryExecution execution)
    {
        var status = execution.Duration.TotalMilliseconds >= 500
            ? "SLOW"
            : "OK";

        Console.WriteLine(
            $"[{status}] {execution.ClassName}.{execution.MethodName}");

        Console.WriteLine(
            $"Duration: {execution.Duration.TotalMilliseconds:F2} ms");

        Console.WriteLine(
            $"Operation: {execution.Operation}");

        Console.WriteLine(execution.Sql);

        Console.WriteLine(new string('-', 80));
    }
}

Exemplo de saída:

[OK] CustomerRepository.GetById
Duration: 12.43 ms
Operation: QueryFirstOrDefault

SELECT *
FROM Customers
WHERE Id = @Id

--------------------------------------------------------------------------------

[SLOW] OrderRepository.GetOrders
Duration: 1245.72 ms
Operation: QueryAsync

SELECT *
FROM Orders
WHERE CustomerId = @CustomerId

--------------------------------------------------------------------------------
4. Implementação do Source Generator
Aqui está a parte que torna o recurso interessante dentro do DapperMany.Trace.

O Generator deverá identificar métodos que possuem chamadas para as extensões do Dapper.

Exemplos que queremos reconhecer:

connection.Query<T>()
connection.QueryAsync<T>()
connection.QueryFirst<T>()
connection.QueryFirstOrDefault<T>()
connection.QuerySingle<T>()
connection.QuerySingleOrDefault<T>()
connection.Execute()
connection.ExecuteAsync()
connection.ExecuteScalar<T>()
connection.ExecuteScalarAsync<T>()

Não devemos procurar apenas pelo nome do método. O ideal é identificar o símbolo pertencente ao assembly Dapper usando IMethodSymbol.ContainingType e o namespace correspondente.

4.1 Identificando chamadas Dapper
Exemplo simplificado de um IIncrementalGenerator:

[Generator]
public sealed class QueryMonitorGenerator : IIncrementalGenerator
{
    public void Initialize(
        IncrementalGeneratorInitializationContext context)
    {
        var invocations = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) =>
                    node is InvocationExpressionSyntax,
                transform: static (ctx, _) =>
                    GetDapperInvocation(ctx))
            .Where(static invocation => invocation is not null);

        context.RegisterSourceOutput(
            invocations,
            static (productionContext, invocation) =>
            {
                // Geração dos metadados.
            });
    }

    private static DapperInvocation? GetDapperInvocation(
        GeneratorSyntaxContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        var symbol = context.SemanticModel
            .GetSymbolInfo(invocation)
            .Symbol as IMethodSymbol;

        if (symbol is null)
            return null;

        var containingType = symbol.ContainingType;

        if (containingType.Name != "SqlMapper" ||
            containingType.ContainingNamespace.ToDisplayString()
                != "Dapper")
        {
            return null;
        }

        return new DapperInvocation(
            symbol.Name,
            invocation.GetLocation());
    }
}

Modelo:

internal sealed record DapperInvocation(
    string MethodName,
    Location Location);

Esse código identifica chamadas cujo método é resolvido pelo Roslyn para o SqlMapper do Dapper.

É importante evoluir o filtro para verificar também o assembly de origem, evitando falsos positivos em bibliotecas que possuam símbolos semelhantes.

4.2 O que o Generator deverá produzir?
Podemos gerar um catálogo contendo os métodos detectados:

namespace DapperMany.Trace.Generated;

internal static class QueryMonitorCatalog
{
    public static readonly string[] Methods =
    [
        "Query",
        "QueryAsync",
        "QueryFirst",
        "QueryFirstOrDefault",
        "QuerySingle",
        "QuerySingleOrDefault",
        "Execute",
        "ExecuteAsync",
        "ExecuteScalar",
        "ExecuteScalarAsync"
    ];
}

Esse catálogo pode ser utilizado pelo Runtime, pelo dashboard e por ferramentas de diagnóstico.

Importante: esse catálogo identifica métodos disponíveis, não significa que cada chamada já foi instrumentada. A transformação do código original será responsabilidade do Analyzer + Code Fix.

5. Analyzer e Code Fix: instrumentação automática
O Analyzer será responsável por identificar chamadas Dapper que ainda não possuem instrumentação.

Podemos criar o diagnóstico:

CG001
Dapper query is not monitored

Mensagem:

Dapper query is not monitored.
Consider wrapping this invocation with QueryMonitor.TrackAsync().
No Visual Studio, o desenvolvedor poderá clicar na lâmpada de sugestões:

GetById(int id)

return await connection
    .QueryFirstOrDefaultAsync<Customer>(
        sql, new { Id = id });

DapperMany.Trace


Instrument with QueryMonitor

Estratégia de transformação
O Code Fix deve:

Identificar a expressão que representa a chamada Dapper.

Identificar o objeto IDbConnection.

Extrair o SQL e os parâmetros quando forem argumentos identificáveis.

Identificar se é uma operação síncrona ou assíncrona.

Envolver a chamada original no monitor.

Preservar os argumentos nomeados, genéricos e demais configurações do Dapper.

Por exemplo:

connection.QueryAsync<Customer>(
    sql,
    new { Id = id },
    commandTimeout: 30);

Deve preservar o comportamento original:

QueryMonitor.TrackAsync(
    connection,
    sql,
    "QueryAsync",
    () => connection.QueryAsync<Customer>(
        sql,
        new { Id = id },
        commandTimeout: 30));

O Code Fix também deverá evitar instrumentar novamente chamadas já monitoradas.

Uma consideração: não devemos transformar cegamente todas as chamadas. Por exemplo, chamadas encadeadas, SQL construído dinamicamente e expressões com efeitos colaterais exigem análise semântica para garantir que a transformação não execute expressões adicionais ou altere a ordem de avaliação.

6. Monitoramento de queries síncronas e assíncronas
O Runtime deverá ter duas APIs:

public static T Track<T>(
    IDbConnection connection,
    string sql,
    string operation,
    Func<T> execution,
    object? parameters = null,
    [CallerMemberName] string methodName = "",
    [CallerFilePath] string classPath = "")
{
    // Mesma lógica de medição usando Stopwatch.
}

E:

public static Task<T> TrackAsync<T>(
    IDbConnection connection,
    string sql,
    string operation,
    Func<Task<T>> execution,
    object? parameters = null,
    [CallerMemberName] string methodName = "",
    [CallerFilePath] string classPath = "")
{
    // Medição assíncrona.
}

Assim teremos suporte aos dois cenários:

Dapper

Monitor

Query

Track

QueryAsync

TrackAsync

QueryFirst

Track

QueryFirstAsync

TrackAsync

QueryFirstOrDefault

Track

QueryFirstOrDefaultAsync

TrackAsync

QuerySingle

Track

QuerySingleAsync

TrackAsync

Execute

Track

ExecuteAsync

TrackAsync

ExecuteScalar

Track

ExecuteScalarAsync

TrackAsync

Para queries com buffered: false, o tempo da chamada não representa o tempo total de leitura dos resultados. Esse caso deverá ter uma instrumentação específica para medir a enumeração completa.

7. Métricas e identificação de queries lentas
Além de registrar cada execução, podemos criar uma camada de agregação.

Exemplo:

public sealed class QueryMetrics
{
    public string MethodName { get; init; } = "";

    public string Sql { get; init; } = "";

    public long ExecutionCount { get; set; }

    public double AverageDurationMs { get; set; }

    public double MinDurationMs { get; set; }

    public double MaxDurationMs { get; set; }

    public long SlowQueryCount { get; set; }
}

Com isso, conseguimos identificar métodos que executam frequentemente e métodos que possuem maior latência.

Exemplo de agregação:

Método

Execuções

Média

Máximo

GetCustomer

1.200

12 ms

80 ms

GetOrders

800

245 ms

1.200 ms

GetProducts

2.400

8 ms

40 ms

Recomendo agrupar por uma combinação de:

Classe.

Método.

SQL normalizado.

Operação Dapper.

Isso evita misturar queries diferentes que são executadas pelo mesmo método.

Também é interessante utilizar percentis P95 e P99, pois uma média baixa pode esconder execuções muito lentas.

8. Configuração pelo desenvolvedor
A integração deverá ser simples.

No Program.cs:

QueryMonitor.Options = new QueryMonitorOptions
{
    Enabled = true,
    CaptureSql = true,
    CaptureParameters = false,
    SlowQueryThreshold = TimeSpan.FromMilliseconds(500)
};

QueryMonitor.Sink = new ConsoleQueryMonitorSink();

No futuro, podemos permitir:

QueryMonitor.Sink = new LoggerQueryMonitorSink(logger);

Ou integração com OpenTelemetry.

A configuração também pode ser carregada via appsettings.json.

{
  "DapperMany.Trace": {
    "QueryMonitor": {
      "Enabled": true,
      "CaptureSql": true,
      "CaptureParameters": false,
      "SlowQueryThresholdMs": 500
    }
  }
}

9. Pontos importantes de performance
Como o objetivo é monitorar performance, o próprio monitor não pode se tornar um gargalo.

Minha recomendação:

Recurso

Estratégia

Cronometragem

Stopwatch.GetTimestamp() ou Stopwatch

Identificação do método

Metadados Roslyn

Identificação da classe

Metadados Roslyn

Captura de SQL

Configurável

Captura de parâmetros

Desabilitada por padrão

Armazenamento

Sink desacoplado

Concorrência

Coleta thread-safe

Logging

Não bloquear a execução da query

Exceções

Registrar e preservar a exceção original

Outro detalhe importante: o Sink.Record() da primeira implementação é síncrono. Para produção, recomendo uma fila limitada com consumidor em background, evitando que uma gravação de métricas atrase a aplicação. Também é necessário definir uma política de descarte quando a fila estiver cheia.

10. Plano de implementação
Eu dividiria o desenvolvimento em quatro etapas.

Runtime QueryMonitor

Primeira prioridade
Track e TrackAsync.

Stopwatch.

QueryExecution.

Sink.

Console monitor.

Identificação do método e classe.

Roslyn Analyzer

Detectar chamadas Dapper.

Identificar métodos síncronos e assíncronos.

Criar diagnóstico CG001.

Evitar falsos positivos.

Code Fix + Source Generator

Transformação automática das chamadas.

Geração do catálogo.

Preservação dos argumentos originais.

Suporte a diferentes versões do Dapper.

Dashboard e métricas

Histórico de execuções.

Queries lentas.

P95 e P99.

Agrupamento por método.

Comparação de desempenho.

11. Resultado esperado
Database Monitoring - Coralogix Docs
O resultado final seria uma ferramenta capaz de responder perguntas como:

Qual método está executando queries mais lentas?

Qual SQL está causando lentidão?

Quantas vezes determinada query foi executada?

Qual é o tempo médio de execução?

Qual método executa mais queries?

Existem queries duplicadas?

Qual query possui maior P95?

Quais métodos precisam de otimização?

Minha recomendação para o DapperMany.Trace
Eu começaria pelo Runtime + Analyzer, deixando o Source Generator responsável pelos metadados gerados.

Uma decisão arquitetural importante: não tentaria interceptar o Dapper inteiro através do Source Generator. A transformação deve ser explícita e semanticamente validada pelo Code Fix. Isso torna a solução previsível e compatível com o funcionamento do Roslyn.

Também manteria o Runtime independente do Roslyn, permitindo utilizá-lo em qualquer aplicação .NET.

Primeira entrega que eu desenvolveria: um pacote funcional com QueryMonitor.Track, TrackAsync, QueryExecution e ConsoleQueryMonitorSink, acompanhado de testes usando SQLite e Dapper. Depois adicionaria a automação Roslyn.

Assim teremos uma base real de medição antes de investir na transformação automática do código.
# Historical design conversation

> This file records design discussion and may contain proposed behavior that
> differs from the implementation. Use `spec.md`, the source code and the
> documentation site as the reference for current behavior.