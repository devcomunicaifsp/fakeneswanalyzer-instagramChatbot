using InstaFakeAnalyzer.Models;
using Microsoft.EntityFrameworkCore;

namespace InstaFakeAnalyzer.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Noticia> Noticia { get; set; }
    public DbSet<Categoria> Categoria { get; set; }
    public DbSet<Usuario> Usuario { get; set; }
    public DbSet<ConfiguracaoIARecord> ConfiguracoesIA { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var schema = Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer"
            ? "dbo"
            : null;

        modelBuilder.Entity<Noticia>(entity =>
        {
            entity.ToTable("Noticia", schema);
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Id).HasColumnName("noticia_id").ValueGeneratedNever();
            entity.Property(n => n.Titulo).HasColumnName("titulo").HasMaxLength(255).IsRequired();
            entity.Property(n => n.Conteudo).HasColumnName("texto").IsRequired();
            entity.Property(n => n.Imagem).HasColumnName("imagem").HasMaxLength(500);
            entity.Property(n => n.CategoriaId).HasColumnName("categoria_id");
            entity.Property(n => n.HashConteudo).HasColumnName("hash_conteudo").HasMaxLength(500);
            entity.Property(n => n.CadastradoPor).HasColumnName("cadastrado_por");
            entity.Property(n => n.Visualizacoes).HasColumnName("visualizacoes").IsRequired();
            entity.Property(n => n.VerdadeiroIa).HasColumnName("verdadeiro_ia");
            entity.Property(n => n.Justificativa).HasColumnName("justificativa");
            entity.Property(n => n.ModeloIa).HasColumnName("modelo_ia").HasMaxLength(100);
            entity.Property(n => n.ConfiancaIa).HasColumnName("confianca_ia");
            entity.Property(n => n.DataClassificacaoIa).HasColumnName("data_classificacao_ia");
            entity.Property(n => n.VerdadeiroFinal).HasColumnName("verdadeiro_final");
            entity.Property(n => n.Verificado).HasColumnName("verificado").IsRequired();
            entity.Property(n => n.VerificadoPor).HasColumnName("verificado_por");
            entity.Property(n => n.DataVerificacao).HasColumnName("data_verificacao");
            entity.Property(n => n.Embedding).HasColumnName("embedding");
        });

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("Categoria", schema);
            entity.HasKey(c => c.CategoriaId);
            entity.Property(c => c.CategoriaId)
                .HasColumnName("categoria_id")
                .ValueGeneratedNever();
            entity.Property(c => c.Nome)
                .HasColumnName("nome")
                .HasMaxLength(100)
                .IsRequired();
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuario", schema);
            entity.HasKey(u => u.UsuarioId);
            entity.Property(u => u.UsuarioId).HasColumnName("usuario_id").ValueGeneratedNever();
            entity.Property(u => u.NomeCompleto).HasColumnName("nome_completo").HasMaxLength(200).IsRequired();
            entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(u => u.Senha).HasColumnName("senha").HasMaxLength(500).IsRequired();
            entity.Property(u => u.FotoPerfil).HasColumnName("foto_perfil").HasMaxLength(500);
            entity.Property(u => u.UfId).HasColumnName("uf_id");
            entity.Property(u => u.TipoUsuario).HasColumnName("tipo_usuario")
                .HasMaxLength(50).IsRequired();
            entity.Property(u => u.ScoreContribuidor).HasColumnName("score_contribuidor").IsRequired();
            entity.Property(u => u.Ativo).HasColumnName("ativo").IsRequired();
            entity.Property(u => u.DataCadastro).HasColumnName("data_cadastro").IsRequired();
            entity.Property(u => u.DataAtualizacao).HasColumnName("data_atualizacao");
        });

        modelBuilder.Entity<ConfiguracaoIARecord>(entity =>
        {
            entity.ToTable("ConfiguracaoIA", schema);
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.ProvedorPrincipal).HasMaxLength(20).IsRequired();
            entity.Property(c => c.ProvedorReserva).HasMaxLength(20);
        });
    }
}