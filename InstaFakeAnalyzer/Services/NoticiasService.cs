using InstaFakeAnalyzer.Models;
using InstaFakeAnalyzer.Data;
using InstaFakeAnalyzer.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InstaFakeAnalyzer.Services;

public class NoticiasService
{
    private readonly INoticiaAnalyzer _noticiaAnalyzer;
    private readonly AppDbContext _context;

    public NoticiasService(INoticiaAnalyzer noticiaAnalyzer, AppDbContext context)
    {
        _noticiaAnalyzer = noticiaAnalyzer;
        _context = context;
    }

    public async Task<Noticia> ProcessaNoticia(Noticia noticia)
    {
        if (noticia == null || string.IsNullOrWhiteSpace(noticia.Conteudo))
            throw new ArgumentException("Conteúdo da notícia não pode ser vazio.");

        var categorias = await _context.Categoria
            .AsNoTracking()
            .Select(categoria => new { categoria.CategoriaId, categoria.Nome })
            .ToListAsync();
        var analise = await _noticiaAnalyzer.AnalisarAsync(
            noticia.Conteudo,
            categorias.Select(categoria => categoria.Nome).ToArray());
        var categoriaSelecionada = categorias.FirstOrDefault(categoria =>
            string.Equals(
                categoria.Nome.Trim(),
                analise.Category?.Trim(),
                StringComparison.OrdinalIgnoreCase));

        return new Noticia
        {
            Id = Guid.NewGuid(),
            Titulo = noticia.Conteudo[..Math.Min(noticia.Conteudo.Length, 255)],
            Conteudo = noticia.Conteudo,
            Justificativa = analise.Text ?? "Sem justificativa.",
            snFalsa = analise.Fake,
            CategoriaId = categoriaSelecionada?.CategoriaId,
            CategoriaNome = categoriaSelecionada?.Nome,
            snAnalizada = true,
            Visualizacoes = 0,
            Verificado = false
        };
    }
}