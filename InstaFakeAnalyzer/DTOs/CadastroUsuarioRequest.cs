namespace InstaFakeAnalyzer.DTOs;

public sealed record CadastroUsuarioRequest(
    string NomeCompleto,
    string Email,
    string Senha,
    string? TipoUsuario);
