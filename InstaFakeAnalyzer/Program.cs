using InstaFakeAnalyzer.Data;
using InstaFakeAnalyzer.Services;
using InstaFakeAnalyzer.Services.Analyzers;
using InstaFakeAnalyzer.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "Postgres";
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection não foi configurada.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    switch (databaseProvider.ToLowerInvariant())
    {
        case "sqlite":
            options.UseSqlite(connectionString);
            break;

        case "mysql":
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
            break;

        case "sqlserver":
        case "azuresql":
            options.UseSqlServer(connectionString, sqlServer =>
                sqlServer.EnableRetryOnFailure());
            break;

        case "postgres":
        case "postgresql":
            options.UseNpgsql(connectionString);
            break;

        default:
            throw new InvalidOperationException(
                $"Provedor de banco '{databaseProvider}' não reconhecido.");
    }
});

builder.Services.AddControllers();
builder.Services.AddScoped<ConfiguracaoIAStore>();
builder.Services.AddSingleton<InstagramMessageDeduplicator>();
builder.Services.AddSingleton<InstagramMessageQueue>();
builder.Services.AddHostedService(serviceProvider =>
    serviceProvider.GetRequiredService<InstagramMessageQueue>());

builder.Services.AddHttpClient("InstagramInternalApi", client =>
{
    var apiUrl = builder.Configuration["ApiUrl"] ?? builder.Configuration["Urls:ApiUrl"];
    if (!string.IsNullOrWhiteSpace(apiUrl))
        client.BaseAddress = new Uri(apiUrl);
    client.Timeout = TimeSpan.FromSeconds(90);
});
builder.Services.AddHttpClient("InstagramGraphApi", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHttpClient<DeepSeekAnalyzer>(client =>
{
    var baseUrl = builder.Configuration["AI:DeepSeek:BaseUrl"] ?? builder.Configuration["DEEPSEEK_BASE_URL"];
    if (!string.IsNullOrWhiteSpace(baseUrl)) client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<GeminiAnalyzer>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddHttpClient<IClaimResearcher, BraveSearchClaimResearcher>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<INoticiaAnalyzer>(serviceProvider =>
{
    var providers = new[]
    {
        (Name: "DeepSeek", Analyzer: (INoticiaAnalyzer)serviceProvider.GetRequiredService<DeepSeekAnalyzer>()),
        (Name: "Gemini", Analyzer: (INoticiaAnalyzer)serviceProvider.GetRequiredService<GeminiAnalyzer>())
    };

    return new FailoverNoticiaAnalyzer(
        providers,
        serviceProvider.GetRequiredService<ILogger<FailoverNoticiaAnalyzer>>(),
        serviceProvider.GetRequiredService<IClaimResearcher>(),
        serviceProvider.GetRequiredService<ConfiguracaoIAStore>());
});

builder.Services.AddScoped<NoticiasService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var isSqlServer =
        databaseProvider.Equals("sqlserver", StringComparison.OrdinalIgnoreCase) ||
        databaseProvider.Equals("azuresql", StringComparison.OrdinalIgnoreCase);
    if (isSqlServer)
    {
        await db.Database.OpenConnectionAsync();
        await db.Database.CloseConnectionAsync();
    }
    if (!isSqlServer)
        db.Database.EnsureCreated();

    var configurationTableSql = databaseProvider.ToLowerInvariant() switch
    {
        "sqlite" => """
            CREATE TABLE IF NOT EXISTS "Categoria" (
                "categoria_id" TEXT NOT NULL CONSTRAINT "PK_Categoria" PRIMARY KEY,
                "nome" TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "ConfiguracaoIA" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ConfiguracaoIA" PRIMARY KEY,
                "ProvedorPrincipal" TEXT NOT NULL,
                "ProvedorReserva" TEXT NULL
            );
            """,
        "sqlserver" or "azuresql" => """
            IF OBJECT_ID(N'[dbo].[Categoria]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[Categoria] (
                    [categoria_id] uniqueidentifier NOT NULL CONSTRAINT [PK_Categoria] PRIMARY KEY,
                    [nome] nvarchar(100) NOT NULL
                );
            END
            IF OBJECT_ID(N'[dbo].[ConfiguracaoIA]', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[ConfiguracaoIA] (
                    [Id] int NOT NULL CONSTRAINT [PK_ConfiguracaoIA] PRIMARY KEY,
                    [ProvedorPrincipal] nvarchar(20) NOT NULL,
                    [ProvedorReserva] nvarchar(20) NULL
                );
            END
            """,
        "postgres" or "postgresql" => """
            CREATE TABLE IF NOT EXISTS "Categoria" (
                "categoria_id" uuid PRIMARY KEY,
                "nome" varchar(100) NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "ConfiguracaoIA" (
                "Id" integer PRIMARY KEY,
                "ProvedorPrincipal" varchar(20) NOT NULL,
                "ProvedorReserva" varchar(20) NULL
            );
            """,
        "mysql" => """
            CREATE TABLE IF NOT EXISTS `Categoria` (
                `categoria_id` char(36) NOT NULL PRIMARY KEY,
                `nome` varchar(100) NOT NULL
            );
            CREATE TABLE IF NOT EXISTS `ConfiguracaoIA` (
                `Id` int NOT NULL PRIMARY KEY,
                `ProvedorPrincipal` varchar(20) NOT NULL,
                `ProvedorReserva` varchar(20) NULL
            );
            """,
        _ => throw new InvalidOperationException(
            $"Provedor de banco '{databaseProvider}' não reconhecido.")
    };

    await db.Database.ExecuteSqlRawAsync(configurationTableSql);
}

app.UseCors("AllowAll");
app.MapControllers();

app.Run();