namespace InstaFakeAnalyzerClient.Models
{
    public class Noticia
    {
        public Guid Id { get; set; }
        public string? Titulo { get; set; }
        public string? Conteudo { get; set; }
        public string? Justificativa { get; set; }
        public Guid? CategoriaId { get; set; }
        public string? CategoriaNome { get; set; }
        public bool? snFalsa { get; set; }
        public bool? snAnalizada { get; set; }
    }
}