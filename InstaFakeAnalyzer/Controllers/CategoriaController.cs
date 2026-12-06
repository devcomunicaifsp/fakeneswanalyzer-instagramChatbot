using InstaFakeAnalyzer.Data;
using InstaFakeAnalyzer.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InstaFakeAnalyzer.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CategoriaController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriaController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoriaResponse>>> ObterTodas(
        CancellationToken cancellationToken)
    {
        var categorias = await _context.Categoria
            .AsNoTracking()
            .OrderBy(categoria => categoria.Nome)
            .Select(categoria => new CategoriaResponse(
                categoria.CategoriaId,
                categoria.Nome))
            .ToListAsync(cancellationToken);

        return Ok(categorias);
    }
}
