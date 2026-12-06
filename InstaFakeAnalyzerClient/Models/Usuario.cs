namespace InstaFakeAnalyzerClient.Models
{
    public class Usuario
    {
        public enum PerfilUsuario
        {
            Administrador = 1,
            Verificador = 2,
            Comum = 3
        }

        public Guid UsuarioId { get; set; }
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public string? FotoPerfil { get; set; }
        public Guid? UfId { get; set; }
        public string TipoUsuario { get; set; } = nameof(PerfilUsuario.Comum);
        public int ScoreContribuidor { get; set; }
        public bool Ativo { get; set; }
        public DateTime DataCadastro { get; set; }
        public DateTime? DataAtualizacao { get; set; }
    }
}
