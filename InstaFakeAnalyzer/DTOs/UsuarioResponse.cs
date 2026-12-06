using InstaFakeAnalyzer.Models;

namespace InstaFakeAnalyzer.DTOs;

public sealed record UsuarioResponse(
    Guid UsuarioId,
    string NomeCompleto,
    string Email,
    string? FotoPerfil,
    Guid? UfId,
    string TipoUsuario,
    int ScoreContribuidor,
    bool Ativo,
    DateTime DataCadastro,
    DateTime? DataAtualizacao)
{
    public static UsuarioResponse From(Usuario usuario) =>
        new(
            usuario.UsuarioId,
            usuario.NomeCompleto,
            usuario.Email,
            usuario.FotoPerfil,
            usuario.UfId,
            usuario.TipoUsuario,
            usuario.ScoreContribuidor,
            usuario.Ativo,
            usuario.DataCadastro,
            usuario.DataAtualizacao);
}
