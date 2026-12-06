using InstaFakeAnalyzerClient.Models;
using System.Net.Http;
using System.Net.Http.Json;

namespace InstaFakeAnalyzerClient.ApiServices
{
    public class NoticiaService
    {
        private readonly HttpClient _httpClient;
        private const string Api = "noticia";

        public NoticiaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<Noticia> EnviarNoticiaAsync(Noticia noticia)
        {
            using var response = await _httpClient.PostAsJsonAsync(Api, noticia);
            await EnsureSuccessAsync(response);
            return await ReadRequiredAsync<Noticia>(response);
        }

        public async Task<bool> EnviarNoticiaDiretamenteAsync(Noticia noticia)
        {
            using var response = await _httpClient.PostAsJsonAsync($"{Api}/direto", noticia);
            await EnsureSuccessAsync(response);
            return true;
        }

        public async Task<Noticia> ObterNoticiaAsync(Guid id)
        {
            using var response = await _httpClient.GetAsync($"{Api}/{id}");
            await EnsureSuccessAsync(response);
            return await ReadRequiredAsync<Noticia>(response);
        }

        public async Task<List<Noticia>> ObterNoticiasAsync()
        {
            using var response = await _httpClient.GetAsync(Api);
            await EnsureSuccessAsync(response);
            return await ReadRequiredAsync<List<Noticia>>(response);
        }

        public async Task<List<Noticia>> ObterNoticiasParaVerificarAsync()
        {
            using var response = await _httpClient.GetAsync($"{Api}/verificar");
            await EnsureSuccessAsync(response);
            return await ReadRequiredAsync<List<Noticia>>(response);
        }

        public async Task<Noticia> AtualizarNoticiaAsync(Noticia noticia)
        {
            using var response = await _httpClient.PutAsJsonAsync(Api, noticia);
            await EnsureSuccessAsync(response);
            return await ReadRequiredAsync<Noticia>(response);
        }

        private static async Task EnsureSuccessAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            var details = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"A API de notícias retornou HTTP {(int)response.StatusCode}: {details}",
                null,
                response.StatusCode);
        }

        private static async Task<T> ReadRequiredAsync<T>(HttpResponseMessage response)
        {
            var result = await response.Content.ReadFromJsonAsync<T>();
            return result ?? throw new InvalidOperationException(
                "A API de notícias retornou uma resposta vazia ou inválida.");
        }
    }
}
