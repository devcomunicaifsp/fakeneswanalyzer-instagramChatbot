using InstaFakeAnalyzer.Data;
using InstaFakeAnalyzer.DTOs;
using InstaFakeAnalyzer.Models;
using InstaFakeAnalyzer.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstaFakeAnalyzer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsuarioController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsuarioController(AppDbContext context)
    {
        _context = context;
    }

    private async Task<bool> UsuarioJaCadastrado(string email)
    {
        var usuario = await _context.Usuario.FirstOrDefaultAsync(
            u => u.Email.ToLower() == email);
        return usuario != null;
    }

    [HttpPost("cadastrar")]
    public async Task<IActionResult> CadastrarUsuario([FromBody] CadastroUsuarioRequest cadastro)
    {
        if (string.IsNullOrWhiteSpace(cadastro.NomeCompleto) ||
            string.IsNullOrWhiteSpace(cadastro.Email) ||
            string.IsNullOrWhiteSpace(cadastro.Senha))
            return BadRequest(new { resultado = "Nome completo, email e senha são obrigatórios." });

        var email = cadastro.Email.Trim().ToLowerInvariant();
        if (await UsuarioJaCadastrado(email))
            return BadRequest(new
            {
                resultado = "Email já cadastrado"
            });

        var usuario = new Usuario
        {
            UsuarioId = Guid.NewGuid(),
            NomeCompleto = cadastro.NomeCompleto.Trim(),
            Email = email,
            Senha = MD5.Md5Hash(cadastro.Senha),
            DataCadastro = DateTime.UtcNow,
            TipoUsuario = NormalizarTipoUsuario(cadastro.TipoUsuario),
            Ativo = true,
            ScoreContribuidor = 0
        };

        _context.Usuario.Add(usuario);
        await _context.SaveChangesAsync();
        return Ok(UsuarioResponse.From(usuario));
    }

    [HttpPost("login")]
    public async Task<IActionResult> FazerLogin([FromBody] LoginRequest login)
    {
        if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrWhiteSpace(login.Senha))
            return BadRequest(new { resultado = "Email e senha são obrigatórios." });

        var email = login.Email.Trim().ToLowerInvariant();
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u =>
            u.Email.ToLower() == email &&
            u.Ativo);
        if (usuario != null &&
            string.Equals(
                usuario.Senha,
                MD5.Md5Hash(login.Senha),
                StringComparison.OrdinalIgnoreCase))
        {
            Sessao.Iniciar(usuario);
            return Ok(UsuarioResponse.From(usuario));
        }

        return BadRequest(new
        {
            resultado = "Login ou senha inválidos"
        }); // Falha no login
    }

    [HttpPost("logout")]
    public IActionResult FazerLogout()
    {
        Sessao.Encerrar();
        return Ok();
    }

    [HttpGet]
    public IActionResult ObterUsuarioLogado()
    {
        var usuario = Sessao.ObterUsuarioLogado();

        if (usuario != null) return Ok(UsuarioResponse.From(usuario));
        return BadRequest(new
        {
            resultado = "Nenhum Usuário logado"
        });
    }

    private static string NormalizarTipoUsuario(string? tipoUsuario)
    {
        if (Enum.TryParse<Usuario.PerfilUsuario>(tipoUsuario, ignoreCase: true, out var tipo))
            return tipo.ToString();

        return nameof(Usuario.PerfilUsuario.Comum);
    }
}