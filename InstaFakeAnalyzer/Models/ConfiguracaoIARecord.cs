namespace InstaFakeAnalyzer.Models;

public sealed class ConfiguracaoIARecord
{
    public int Id { get; set; }
    public string ProvedorPrincipal { get; set; } = string.Empty;
    public string? ProvedorReserva { get; set; }
}
