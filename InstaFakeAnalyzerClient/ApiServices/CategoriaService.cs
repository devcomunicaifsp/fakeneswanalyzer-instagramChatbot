using System.Net.Http;
using System.Net.Http.Json;
using InstaFakeAnalyzerClient.Models;

namespace InstaFakeAnalyzerClient.ApiServices;

public sealed class CategoriaService
{
    private readonly HttpClient _httpClient;

    public CategoriaService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<Categoria>> ObterCategoriasAsync()
    {
        using var response = await _httpClient.GetAsync("categoria");
        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"A API de categorias retornou HTTP {(int)response.StatusCode}: {details}",
                null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<List<Categoria>>()
               ?? throw new InvalidOperationException(
                   "A API de categorias retornou uma resposta vazia ou inválida.");
    }
}
