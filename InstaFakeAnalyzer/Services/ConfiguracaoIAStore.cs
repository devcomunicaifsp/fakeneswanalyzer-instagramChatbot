using InstaFakeAnalyzer.Data;
using InstaFakeAnalyzer.Models;
using Microsoft.EntityFrameworkCore;

namespace InstaFakeAnalyzer.Services;

public sealed record OrdemIA(string ProvedorPrincipal, string? ProvedorReserva);

public sealed class ConfiguracaoIAStore
{
    private const int RegistroConfiguracaoId = 1;
    private readonly AppDbContext _context;
    private readonly OrdemIA _ordemPadrao;

    public ConfiguracaoIAStore(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        var reservas = configuration.GetSection("AI:FallbackProviders")
            .Get<string[]>() ?? Array.Empty<string>();
        var nomes = new[] { configuration["AI:Provider"] ?? "DeepSeek" }
            .Concat(reservas)
            .Select(nome => nome.Trim())
            .Where(nome => nome.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _ordemPadrao = nomes.Length == 0
            ? new OrdemIA("DeepSeek", null)
            : new OrdemIA(nomes[0], nomes.ElementAtOrDefault(1));
    }

    public async Task<OrdemIA> ObterOrdemAsync(CancellationToken cancellationToken = default)
    {
        var configuracao = await _context.ConfiguracoesIA
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == RegistroConfiguracaoId,
                cancellationToken);

        return configuracao is null
            ? _ordemPadrao
            : new OrdemIA(configuracao.ProvedorPrincipal, configuracao.ProvedorReserva);
    }

    public async Task SalvarAsync(OrdemIA ordem, CancellationToken cancellationToken = default)
    {
        var configuracao = await _context.ConfiguracoesIA
            .SingleOrDefaultAsync(
                item => item.Id == RegistroConfiguracaoId,
                cancellationToken);

        if (configuracao is null)
        {
            configuracao = new ConfiguracaoIARecord { Id = RegistroConfiguracaoId };
            _context.ConfiguracoesIA.Add(configuracao);
        }

        configuracao.ProvedorPrincipal = ordem.ProvedorPrincipal;
        configuracao.ProvedorReserva = ordem.ProvedorReserva;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
