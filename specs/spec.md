# Especificacao: DapperMany.Trace Dapper Query Monitor

## 1. Resumo

> Status da implementacao: este documento combina requisitos originais e
> comportamento implementado. As ferramentas Roslyn sao auxiliares de
> instrumentacao; o Source Generator nao reescreve chamadas nem configura o
> runtime. A captura real ocorre por `QueryMonitor` ou `DataTraceDbConnection`.

Esta especificacao define o modulo de monitoramento de queries Dapper do DapperMany.Trace.
O objetivo e medir automaticamente operacoes de banco executadas por repositorios C#, sem exigir instrumentacao manual em cada chamada.

A solucao sera composta por:

- Runtime independente, responsavel por medir e registrar execucoes;
- Analyzer Roslyn, responsavel por detectar chamadas Dapper nao instrumentadas;
- Code Fix Roslyn, responsavel por envolver chamadas Dapper em APIs de monitoramento;
- Source Generator Roslyn, responsavel por gerar metadados e um catalogo das operacoes reconhecidas.

O modulo deve permitir responder:

- Qual metodo executa queries mais lentas?
- Qual SQL causa lentidao?
- Quantas vezes uma query foi executada?
- Qual e o tempo medio e o tempo P95/P99?
- Qual metodo executa mais queries?
- Quais consultas possuem excecoes?

## Constraints

1. Deve Haver no appsettings da aplicação a possibilidade para ativar ou desativar a feature, de estiver ativo, então implementar o tracking

"DataTrace": {
    "Enable": true,
    "Dashboard": false,
    "Output": "json|csv|excel"
}
2. Ter a possíbilidade de gerar o dashboard igual da imagem assets/dashboard_queries.jpg
3. Ter a possibilidade de gerar um json igual do k6 com os dados necessarios.
4. O consumo de memoria desse projeto deve ser minimo quando estiver enable, então deve ser bastante otimizado tirando proveito de value type.
5. Não quero que seja executado nenhum comando esperficio no banco de dados, pois o usuário de acesso não terá permissões necessário, como Query Plan.
6. Projeto deve ser capaz de analisar os repositorios que estão usando dapper e aplicar a feature, os projeto não estão padronizados, então talvez seja necessário usaro o Static code analizer, se facilicar, podemos usar algum atributto de marcação nos metodos ex: [DataTrace]
7. Faça um código extendivel e com um bom design.
8. O Código deve estar 100% coberto, use o commando do terminal `dotnet stryker` para analisar pontos sem cobertura.
9. Crie um projeto de samples em samples/samples.csproj ensinando a usar as funcionalidades.
10. Você pode criar ferramentas para desenvolver o projeto necessário, salve-as em tools/
11. O projeto deve ser em inglês.

## Capatibilidades

1. SQl SERVER
2. Postgress
3. MYSQL
4. .NET 6, 7, 8, 9 e 10. Os novos runtimes devem ser validados antes de ampliar o suporte da biblioteca runtime.

## 2. Objetivos

O modulo deve:

1. Identificar chamadas Dapper em codigo C# por meio de simbolos semanticos do Roslyn.
2. Instrumentar chamadas sincronas e assincronas.
3. Registrar classe, metodo, SQL, parametros opcionais, operacao Dapper, duracao, sucesso e excecao.
4. Permitir destinos diferentes de coleta por meio de uma interface de sink.
5. Identificar queries lentas por um limite configuravel.
6. Agregar metricas por classe, metodo, SQL normalizado e operacao.
7. Preservar o comportamento, os tipos de retorno e os argumentos originais da chamada Dapper.
8. Permitir que o Runtime seja usado sem depender de compilacao ou packages Roslyn.

## 3. Nao objetivos

Nesta versao:

- O Source Generator nao alterara diretamente metodos existentes.
- O modulo nao fara interceptacao global do Dapper nem de `IDbConnection`.
- O monitoramento nao fara analise de plano de execucao.
- O monitoramento nao fara instrumentacao automatica de SQL construído dinamicamente sem intervencao humana.
- O dashboard nao fara parte do MVP.
- OpenTelemetry sera um destino futuro, nao uma dependencia obrigatoria.

## 4. Terminologia

- **Chamada Dapper:** invocacao resolvida semanticamente para uma extensao do namespace Dapper.
- **Instrumentacao:** envolvimento explicito de uma chamada Dapper por `QueryMonitor.Track` ou `TrackAsync`.
- **Execucao:** uma unica chamada instrumentada que iniciou, terminou ou falhou.
- **Sink:** destino que recebe uma execucao registrada.
- **SQL normalizado:** SQL com literais substituidos por marcadores antes do agrupamento.
- **Query lenta:** execucao cuja duracao seja igual ou superior ao limite configurado.
- **Buffered false:** modo Dapper em que o resultado enumera registros apos a chamada inicial.

## 5. Estrutura dos projetos

```text
DapperMany.Trace/
├── src/
│   ├── DapperMany.Trace/
│   ├── DapperMany.Trace.Generators/
│   ├── DapperMany.Trace.Analyzers/
│   └── DapperMany.Trace.Tests/
└── samples/
    └── DapperSample/
```

### 5.1 DapperMany.Trace

Responsavel pelo runtime:

- `QueryMonitor`
- `QueryExecution`
- `QueryExecutionContext`
- `QueryMonitorOptions`
- `IQueryMonitorSink`
- `ConsoleQueryMonitorSink`
- `QueryMetrics`

### 5.2 DapperMany.Trace.Generators

Responsavel pelo Source Generator:

- descobrir chamadas Dapper;
- gerar metadados por compilacao;
- gerar o catalogo de operacoes reconhecidas;
- nunca reescrever metodos existentes.

### 5.3 DapperMany.Trace.Analyzers

Responsavel pelo Analyzer e Code Fix:

- identificar chamadas Dapper nao instrumentadas;
- emitir diagnosticos;
- aplicar transformacoes validadas semanticamente;
- evitar instrumentacao duplicada.

### 5.4 DapperMany.Trace.Tests

Deve cobrir runtime, gerador, analyzer e code fix com testes unitarios e de integracao.

## 6. Arquitetura

```text
Codigo C# do usuario
        |
        v
Roslyn Analyzer ----------> Diagnostico CG001
        |                         |
        v                         v
Source Generator          Code Fix
        |                         |
        v                         v
Catalogo de metadados     Codigo instrumentado
                                  |
                                  v
                         QueryMonitor runtime
                                  |
                                  v
                             IQueryMonitorSink
                                  |
          +-----------------------+-----------------------+
          |                       |                       |
       Console                 Logger                 Fila/JSON
```

O Source Generator coleta metadados durante a compilacao.
O Analyzer decide quais chamadas podem ser transformadas.
O Code Fix cria o envolvimento explicitamente no codigo original.
O Runtime mede a execucao em tempo real e publica o resultado em um sink.

## 7. Operacoes Dapper suportadas

O MVP deve reconhecer operacoes com estes metodos:

- `Query`
- `QueryAsync`
- `QueryFirst`
- `QueryFirstAsync`
- `QueryFirstOrDefault`
- `QueryFirstOrDefaultAsync`
- `QuerySingle`
- `QuerySingleAsync`
- `QuerySingleOrDefault`
- `QuerySingleOrDefaultAsync`
- `Execute`
- `ExecuteAsync`
- `ExecuteScalar`
- `ExecuteScalarAsync`

Metodos sincronos e assincronos podem ser adicionados ao catalogo conforme suporte validado.

## 8. Contratos do runtime

### 8.1 QueryExecution

Cada execucao deve conter:

```csharp
public sealed record QueryExecution(
    string MethodName,
    string ClassName,
    string Operation,
    string Sql,
    TimeSpan Duration,
    bool Success,
    string? Exception,
    DateTimeOffset StartedAt,
    long? RecordsAffected = null,
    long? RecordsRead = null,
    string? Parameters = null);
```

Significado dos campos:

- `MethodName`: metodo chamador identificado por `CallerMemberName` ou metadata gerada.
- `ClassName`: nome completo ou identificador univoco da classe que executou a operacao.
- `Operation`: nome da operacao Dapper detectada.
- `Sql`: SQL executado, conforme configuracao.
- `Duration`: tempo medido da execucao.
- `Success`: indica se a execucao terminou sem excecao.
- `Exception`: nome completo do tipo da excecao quando houver.
- `StartedAt`: instante UTC do inicio da execucao.
- `RecordsAffected`: quantidade afetada em operacoes `Execute`, quando disponivel.
- `RecordsRead`: quantidade de registros retornados em operacoes de consulta, quando disponivel.
- `Parameters`: representacao opcional dos parametros.

A excecao original nao deve ser substituida ou encapsulada pelo monitor.

### 8.2 QueryMonitorOptions

```csharp
public sealed class QueryMonitorOptions
{
    public bool Enabled { get; set; } = true;
    public bool CaptureParameters { get; set; } = false;
    public bool CaptureSql { get; set; } = true;
    public TimeSpan SlowQueryThreshold { get; set; }
        = TimeSpan.FromMilliseconds(500);
}
```

Valores padrao:

| Configuracao | Padrao |
|---|---:|
| Enabled | `true` |
| CaptureParameters | `false` |
| CaptureSql | `true` |
| SlowQueryThreshold | 500 ms |

A captura de parametros sera desabilitada por padrao por risco de exposicao de dados pessoais, credenciais e outros valores sensiveis.

### 8.3 IQueryMonitorSink

```csharp
public interface IQueryMonitorSink
{
    void Record(QueryExecution execution);
}
```

O sink nao participa da execucao da consulta nem pode alterar o retorno da operacao.
O runtime deve capturar falhas do sink para evitar que falhas de observabilidade afetem a aplicacao.

Destinos permitidos futuramente:

- Console;
- `ILogger`;
- Arquivo JSON;
- OpenTelemetry;
- Dashboard proprio;
- Fila limitada com consumidor em background.

### 8.4 QueryMonitor.Track

```csharp
public static T Track<T>(
    IDbConnection connection,
    string sql,
    string operation,
    Func<T> execution,
    object? parameters = null,
    [CallerMemberName] string methodName = "",
    [CallerFilePath] string classPath = "");
```

`Track` deve:

1. Retornar imediatamente pela execucao original quando o monitor estiver desabilitado ou sem sink.
2. Registrar o inicio em UTC.
3. Executar a delegacao uma unica vez.
4. Medir com `Stopwatch.GetTimestamp()` ou `Stopwatch`.
5. Registrar sucesso ou excecao no bloco finally.
6. Liberar o resultado original ao chamador.
7. Relançar a mesma excecao sem alterar seu stack trace ou tipo.

### 8.5 QueryMonitor.TrackAsync

```csharp
public static async Task<T> TrackAsync<T>(
    IDbConnection connection,
    string sql,
    string operation,
    Func<Task<T>> execution,
    object? parameters = null,
    [CallerMemberName] string methodName = "",
    [CallerFilePath] string classPath = "");
```

`TrackAsync` deve medir a duracao completa da tarefa aguardada.
Suporte a `ValueTask` pode ser adicionado em versoes posteriores.

### 8.6 Operacoes de consulta buffered

Para consultas com retorno `IEnumerable<T>` ou metodos `Query` que podem ler todos os registros antes de retornar, a duracao da chamada deve representar a execucao completa disponivel pela API.

Para `QueryAsync<T>(..., buffered: false)`, a duracao da chamada nao representa a enumeração completa.
Caso os resultados sejam enumerados posteriormente, o MVP deve documentar essa limitacao ou fornecer uma instrumentacao especifica de enumerable.

## 9. Identificacao pelo Analyzer

O Analyzer deve identificar o simbolo resolvido da chamada Dapper e nao apenas o nome textual do metodo.

As regras de identificacao devem verificar:

- o tipo contendo pertence ao namespace `Dapper`;
- o nome do tipo pode ser `SqlMapper`, mas o assembly de origem tambem deve ser validado;
- o nome do metodo pertence ao conjunto suportado;
- a chamada nao esta dentro de um envolvimento `QueryMonitor` existente.

O uso exclusivo de `InvocationExpressionSyntax.Expression.ToString()` ou do nome do metodo nao e suficiente.

### 9.1 Diagnostico CG001

Identificador:

```text
CG001
```

Titulo:

```text
Dapper query is not monitored
```

Mensagem:

```text
Dapper query is not monitored. Consider wrapping this invocation with QueryMonitor.
```

Severidade inicial: informativa ou sugestao.
Uma severidade mais alta deve ser configuravel pelo consumidor.

## 10. Code Fix

O Code Fix deve oferecer a ação:

```text
Instrument with QueryMonitor
```

A transformação deve:

1. Identificar a invocação Dapper.
2. Identificar o objeto `IDbConnection`.
3. Extrair argumentos SQL e parametros quando forem identificaveis.
4. Determinar se a chamada e sincrona ou assincrona.
5. Preservar genericos, argumentos nomeados e argumentos opcionais.
6. Envolver a chamada em `Track` ou `TrackAsync`.
7. Preservar o tipo de retorno da expressao original.
8. Evitar instrumentacao em chamadas ja envolvidas.

Exemplo:

```csharp
connection.QueryAsync<Customer>(
    sql,
    new { Id = id },
    commandTimeout: 30);
```

deve ser transformada em:

```csharp
QueryMonitor.TrackAsync(
    connection,
    sql,
    "QueryAsync",
    () => connection.QueryAsync<Customer>(
        sql,
        new { Id = id },
        commandTimeout: 30),
    new { Id = id });
```

O Code Fix nao deve transformar automaticamente SQL construído dinamicamente, chamadas com efeitos colaterais desconhecidos ou invocacoes que a analise semantica nao consiga validar com segurança.

Antes de executar a substituição, o Code Fix deve garantir que os argumentos extraidos nao sejam avaliados duas vezes.

## 11. Source Generator

O Source Generator deve utilizar `IIncrementalGenerator`.

Ele deve:

- analisar invocacoes candidatas;
- resolver o simbolo pelo `SemanticModel`;
- validar o assembly e namespace Dapper;
- gerar metadados das chamadas detectadas;
- gerar um catalogo das operacoes suportadas;
- nao modificar o codigo usuario.

Exemplo simplificado de catalogo:

```csharp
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
```

O catalogo indica operacoes reconhecidas pela ferramenta e não afirma que toda chamada foi instrumentada.

## 12. Uso da API

### 12.1 Antes

```csharp
public async Task<Customer?> GetById(int id)
{
    const string sql = """
        SELECT *
        FROM Customers
        WHERE Id = @Id
        """;

    return await _connection.QueryFirstOrDefaultAsync<Customer>(
        sql,
        new { Id = id });
}
```

### 12.2 Depois do Code Fix

```csharp
public async Task<Customer?> GetById(int id)
{
    const string sql = """
        SELECT *
        FROM Customers
        WHERE Id = @Id
        """;

    var parameters = new { Id = id };

    return await QueryMonitor.TrackAsync(
        connection: _connection,
        sql: sql,
        operation: "QueryFirstOrDefaultAsync",
        execution: () => _connection.QueryFirstOrDefaultAsync<Customer>(
            sql,
            parameters),
        parameters: parameters);
}
```

O desenvolvedor pode aplicar a transformacao manualmente ou por meio do Code Fix.

## 13. Configuracao

Configuracao em codigo:

```csharp
QueryMonitor.Options = new QueryMonitorOptions
{
    Enabled = true,
    CaptureSql = true,
    CaptureParameters = false,
    SlowQueryThreshold = TimeSpan.FromMilliseconds(500)
};

QueryMonitor.Sink = new ConsoleQueryMonitorSink();
```

Configuracao futura por `appsettings.json`:

```json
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
```

A configuracao JSON nao precisa fazer parte da primeira entrega do runtime.

## 14. Console sink

O Console sink deve apresentar:

- classificacao `OK` ou `SLOW`;
- classe e metodo;
- duracao;
- operacao;
- SQL capturado;
- excecao, quando existir.

Exemplo:

```text
[OK] CustomerRepository.GetById
Duration: 12.43 ms
Operation: QueryFirstOrDefaultAsync
SQL: SELECT * FROM Customers WHERE Id = @Id
```

A classificacao `SLOW` deve usar `SlowQueryThreshold`.

## 15. Metricas agregadas

O modelo agregado deve conter:

```csharp
public sealed class QueryMetrics
{
    public string MethodName { get; init; } = "";
    public string ClassName { get; init; } = "";
    public string Sql { get; init; } = "";
    public string Operation { get; init; } = "";
    public long ExecutionCount { get; set; }
    public double AverageDurationMs { get; set; }
    public double MinDurationMs { get; set; }
    public double MaxDurationMs { get; set; }
    public double P95DurationMs { get; set; }
    public double P99DurationMs { get; set; }
    public long SlowQueryCount { get; set; }
    public long FailureCount { get; set; }
}
```

As metricas devem ser agrupadas pela combinação:

- classe;
- metodo;
- SQL normalizado;
- operacao Dapper.

O agregador deve ser thread-safe.

Métricas adicionais podem ser derivadas:

- execucoes por minuto;
- quantidade de registros retornados;
- quantidade de registros afetados;
- probabilidade de falha.

## 16. Identificacao de queries lentas

Uma execucao sera lenta quando sua duracao for maior ou igual a `SlowQueryThreshold`.

O Console sink e o dashboard devem distinguir:

- `OK`: abaixo do limite;
- `SLOW`: igual ou acima do limite.

Faixas adicionais, como critico, sao opcionais e nao devem ser adotadas sem um limite configuravel.

## 17. Performance

O modulo nao pode atrasar de forma significativa a execução da aplicacao.

Requisitos:

- a medicao usa `Stopwatch.GetTimestamp()` ou `Stopwatch`;
- a captura de SQL e parametros e opcional;
- a captura de parametros e desabilitada por padrao;
- o sink e desacoplado da instrumentacao;
- o agregador e o sink devem ser thread-safe;
- o registro nao deve bloquear a query por operacoes externas;
- a falha no sink nao deve ser propagada ao chamador;
- o monitoramento desabilitado nao deve gerar execucao demorada.

Para producao, o sink deve preferir uma fila limitada com consumidor em background.
A politica deve definir explicitamente o que acontece quando a fila estiver cheia:

- descartar a execucao mais antiga;
- descartar a nova execucao;
- ou rejeitar o lote.

A primeira entrega deve documentar a politica utilizada e nao pode bloquear indefinidamente.

## 18. Seguranca e privacidade

Os requisitos obrigatorios sao:

- nao registrar parametros por padrao;
- permitir desabilitar SQL capturado;
- nao registrar senhas, tokens ou dados sensiveis automaticos;
- evitar serializacao insegura de objetos arbitrarios;
- mascarar ou omitir parametros sempre que a serializacao falhar;
- documentar que o consumidor e responsavel pelas politicas de retencao e acesso aos dados.

A serializacao de parametros deve ser opt-in e limitada a uma representacao segura.

## 19. Plano de implementacao

### Entrega 1: Runtime

Implementar:

- `Track`;
- `TrackAsync`;
- `QueryExecution`;
- `QueryMonitorOptions`;
- `IQueryMonitorSink`;
- `ConsoleQueryMonitorSink`;
- suporte basico a metodo e classe chamadora;
- configuracao habilitar/desabilitar.

Validacao:

- testes para execucao sincrona;
- testes para execucao assincrona;
- testes de excecao;
- testes para opcoes desabilitadas;
- testes de sink.

### Entrega 2: Analyzer

Implementar:

- identificacao semantica Dapper;
- diagnostico `CG001`;
- exclusao de chamadas ja instrumentadas;
- testes positivos e negativos;
- testes contra bibliotecas com nomes semelhantes.

### Entrega 3: Code Fix

Implementar:

- transformacao sincrona;
- transformacao assincrona;
- preservacao de genericos e argumentos nomeados;
- protecao contra transformacoes perigosas;
- testes de equivalencia de compilacao e comportamento.

### Entrega 4: Source Generator

Implementar:

- geracao incremental;
- catalogo de metadados;
- identificacao de metodos instrumentaveis;
- testes de compilacao do codigo gerado.

### Entrega 5: Metricas e destinos

Implementar:

- agregacao thread-safe;
- media, minimo, maximo;
- P95 e P99;
- queries lentas;
- fila de sink, se necessaria;
- sink de logger ou OpenTelemetry.

## 20. Casos de uso

### 20.1 Identificar lentidao

Quando uma chamada dura mais que o limite configurado:

1. o runtime registra uma execucao;
2. o sink recebe a excecao ou o sucesso;
3. a duracao e comparada ao limite;
4. a execucao e marcada como lenta;
5. o agregador atualiza os contadores e percentis.

### 20.2 Capturar erro

Quando a query falha:

1. a excecao e preservada;
2. `Success` recebe `false`;
3. `Exception` recebe o nome completo do tipo;
4. a duracao ainda e registrada;
5. a excecao original continua propagada.

### 20.3 Instrumentar pelo IDE

1. o Analyzer encontra uma chamada Dapper;
2. o diagnostico `CG001` e exibido;
3. o usuario solicita o Code Fix;
4. a chamada original e envolvida em `Track` ou `TrackAsync`;
5. a compilacao valida o codigo produzido.

## 21. Criterios de aceitacao

O MVP sera considerado completo quando:

- chamadas Dapper sincronas e assincronas forem detectadas por simbolo Roslyn;
- `CG001` nao aparecer em chamadas ja monitoradas;
- o Code Fix preservar tipos de retorno e argumentos Dapper;
- `Track` e `TrackAsync` medirem duracao corretamente;
- excecoes forem registradas e propagadas sem alteracao;
- parametros nao forem capturados por padrao;
- SQL puder ser desabilitado por configuracao;
- o Console sink deve exibir metodo, duracao, operacao e SQL;
- o agregador calcular media, minimo, maximo, P95, P99 e falhas;
- a coleta do sink nao puder quebrar a execucao da consulta;
- o pacote QueryMonitor puder ser usado sem dependencias Roslyn;
- testes do Runtime, Analyzer, Generator e Code Fix forem incluidos.

## 22. Estrategia de testes

### 22.1 Runtime

- Stopwatch e duracao aproximada;
- retorno de valor;
- retorno de `Task<T>`;
- excecao sincrona;
- excecao assincrona;
- monitor desabilitado;
- sink nulo;
- sink que lança excecao;
- captura condicional de SQL;
- captura condicional de parametros;
- limiar de query lenta.

### 22.2 Analyzer e Code Fix

- Query;
- QueryAsync;
- QueryFirst;
- QueryFirstOrDefaultAsync;
- Execute;
- ExecuteAsync;
- ExecuteScalar;
- ExecuteScalarAsync;
- chamada ja instrumentada;
- biblioteca com nome Dapper semelhante;
- SQL dinamico;
- argumentos nomeados;
- genericos;
- partial classes;
- metodos estaticos e de instancia.

### 22.3 Source Generator

- nenhuma invocacao;
- uma invocacao;
- varias invocacoes;
- compilacao incremental;
- referencias a diferentes assemblies;
- codigo gerado compila.

### 22.4 Integracao

- projeto sample com SQLite e Dapper;
- consulta rapida;
- consulta lenta simulada;
- excecao de banco;
- query executada e metrica agregada.

## 23. Resultado esperado

A primeira entrega funcional sera um pacote com:

- `QueryMonitor.Track`;
- `QueryMonitor.TrackAsync`;
- `QueryExecution`;
- `QueryMonitorOptions`;
- `IQueryMonitorSink`;
- `ConsoleQueryMonitorSink`;
- testes de runtime com SQLite e Dapper.

Depois dessa base, o projeto acrescentara:

- Analyzer `CG001`;
- Code Fix;
- Source Generator;
- agregacao P95/P99;
- sinks adicionais.

A recomendacao e priorizar runtime e analyzer antes do gerador.
O gerador deve fornecer metadados e catalogo, enquanto a transformacao do codigo deve continuar explicita e validada pelo Code Fix.
