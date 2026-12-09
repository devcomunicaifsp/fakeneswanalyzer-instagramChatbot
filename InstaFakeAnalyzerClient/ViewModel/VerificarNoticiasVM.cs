using GalaSoft.MvvmLight.CommandWpf;
using InstaFakeAnalyzerClient.ApiServices;
using InstaFakeAnalyzerClient.Models;
using InstaFakeAnalyzerClient.View;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;

namespace InstaFakeAnalyzerClient.ViewModel
{
    public class VerificarNoticiasVM : INotifyPropertyChanged
    {
        public sealed record OpcaoCategoria(string Rotulo, string? Nome, bool Todas = false);

        private static readonly OpcaoCategoria TodasAsCategorias = new("Todas as categorias", null, true);
        private readonly NoticiaService _noticiaService;
        private readonly List<Noticia> _noticias = new();
        private readonly RelayCommand _salvar;
        private Noticia? _noticiaSelecionada;
        private string _pesquisa = "";
        private int _classificacaoFiltro;
        private int _situacaoFiltro;
        private OpcaoCategoria? _categoriaFiltro = TodasAsCategorias;
        private bool _ocupado;
        private string _mensagem = "";

        public ListCollectionView Noticias { get; }
        public IReadOnlyList<OpcaoCategoria> Categorias { get; private set; } = [TodasAsCategorias];
        public Noticia? Edicao { get; private set; }
        public int TotalVisivel => Noticias.Count;
        public bool Disponivel => !_ocupado;
        public ICommand SalvarCommand => _salvar;
        public ICommand AtualizarCommand { get; }
        public ICommand VoltarCommand { get; }

        public string Mensagem
        {
            get => _mensagem;
            private set { _mensagem = value; OnPropertyChanged(); }
        }

        public string Pesquisa
        {
            get => _pesquisa;
            set { _pesquisa = value; AplicarFiltros(); }
        }

        public int ClassificacaoFiltro
        {
            get => _classificacaoFiltro;
            set { _classificacaoFiltro = value; AplicarFiltros(); }
        }

        public int SituacaoFiltro
        {
            get => _situacaoFiltro;
            set { _situacaoFiltro = value; AplicarFiltros(); }
        }

        public OpcaoCategoria? CategoriaFiltro
        {
            get => _categoriaFiltro;
            set { _categoriaFiltro = value; OnPropertyChanged(); AplicarFiltros(); }
        }

        public Noticia? NoticiaSelecionada
        {
            get => _noticiaSelecionada;
            set
            {
                if (ReferenceEquals(_noticiaSelecionada, value))
                    return;

                _noticiaSelecionada = value;
                Edicao = value is null ? null : new Noticia
                {
                    Id = value.Id,
                    Titulo = value.Titulo,
                    Conteudo = value.Conteudo,
                    Justificativa = value.Justificativa,
                    CategoriaId = value.CategoriaId,
                    CategoriaNome = value.CategoriaNome,
                    snFalsa = value.snFalsa,
                    snAnalizada = true
                };
                OnPropertyChanged();
                OnPropertyChanged(nameof(Edicao));
                OnPropertyChanged(nameof(ClassificacaoEdicao));
                _salvar.RaiseCanExecuteChanged();
            }
        }

        public int ClassificacaoEdicao
        {
            get => Edicao?.snFalsa switch { false => 1, true => 2, _ => 0 };
            set
            {
                if (Edicao is not null)
                    Edicao.snFalsa = value switch { 1 => false, 2 => true, _ => null };
            }
        }

        public VerificarNoticiasVM(NoticiaService noticiaService)
        {
            _noticiaService = noticiaService;
            Noticias = new ListCollectionView(_noticias) { Filter = CorrespondeAosFiltros };
            _salvar = new RelayCommand(async () => await SalvarAsync(), () => Disponivel && Edicao is not null);
            AtualizarCommand = new RelayCommand(async () => await CarregarNoticiasAsync());
            VoltarCommand = new RelayCommand(Voltar);
            _ = CarregarNoticiasAsync();
        }

        private void Voltar()
        {
            App.ServiceProvider.GetService<ViewDashboard>()?.Show();
            RequestClose?.Invoke();
        }

        private async Task CarregarNoticiasAsync()
        {
            if (!Disponivel)
                return;

            DefinirOcupado(true);
            Mensagem = "Carregando notícias…";
            try
            {
                var noticias = await _noticiaService.ObterNoticiasAsync();
                var pendentes = await _noticiaService.ObterNoticiasParaVerificarAsync();
                var idsPendentes = pendentes.Select(noticia => noticia.Id).ToHashSet();
                foreach (var noticia in noticias)
                    noticia.Revisada = !idsPendentes.Contains(noticia.Id);
                var categoriaAnterior = CategoriaFiltro;
                var nomes = noticias.Select(n => CategoriaDaNoticia(n))
                    .OfType<string>()
                    .Distinct(StringComparer.CurrentCultureIgnoreCase)
                    .OrderBy(nome => nome, StringComparer.CurrentCultureIgnoreCase)
                    .Select(nome => new OpcaoCategoria(nome, nome));
                var categorias = new List<OpcaoCategoria> { TodasAsCategorias, new("Sem categoria", null) };
                categorias.AddRange(nomes);

                NoticiaSelecionada = null;
                _noticias.Clear();
                _noticias.AddRange(noticias);
                Categorias = categorias;
                OnPropertyChanged(nameof(Categorias));
                CategoriaFiltro = categorias.FirstOrDefault(item => item == categoriaAnterior) ?? TodasAsCategorias;
                Mensagem = noticias.Count == 0 ? "Não há notícias cadastradas." : "";
            }
            catch (Exception ex)
            {
                Mensagem = $"Não foi possível carregar as notícias. {ex.Message}";
            }
            finally
            {
                DefinirOcupado(false);
            }
        }

        private bool CorrespondeAosFiltros(object item)
        {
            var noticia = (Noticia)item;
            var situacaoCorresponde = SituacaoFiltro switch
            {
                0 => !noticia.Revisada,
                1 => noticia.Revisada,
                _ => true
            };
            if (!situacaoCorresponde)
                return false;
            if (CategoriaFiltro is { Todas: false } categoria &&
                !string.Equals(CategoriaDaNoticia(noticia), categoria.Nome, StringComparison.CurrentCultureIgnoreCase))
                return false;

            var classificacaoCorresponde = ClassificacaoFiltro switch
            {
                1 => noticia.snFalsa == false,
                2 => noticia.snFalsa == true,
                3 => noticia.snFalsa == null,
                _ => true
            };
            if (!classificacaoCorresponde)
                return false;

            var termo = Pesquisa.Trim();
            if (termo.Length == 0)
                return true;

            var comparador = CultureInfo.CurrentCulture.CompareInfo;
            const CompareOptions opcoes = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            return comparador.IndexOf(noticia.Titulo ?? "", termo, opcoes) >= 0 ||
                   comparador.IndexOf(noticia.Conteudo ?? "", termo, opcoes) >= 0;
        }

        private static string? CategoriaDaNoticia(Noticia noticia) =>
            string.IsNullOrWhiteSpace(noticia.CategoriaNome) ? null : noticia.CategoriaNome.Trim();

        private void AplicarFiltros()
        {
            Noticias.Refresh();
            OnPropertyChanged(nameof(TotalVisivel));
        }

        private async Task SalvarAsync()
        {
            if (!Disponivel || NoticiaSelecionada is not { } selecionada || Edicao is not { } edicao)
                return;

            DefinirOcupado(true);
            Mensagem = "Salvando revisão…";
            try
            {
                var revisada = await _noticiaService.AtualizarNoticiaAsync(edicao);
                revisada.Revisada = true;
                NoticiaSelecionada = null;
                _noticias[_noticias.IndexOf(selecionada)] = revisada;
                AplicarFiltros();
                if (Noticias.Contains(revisada))
                    NoticiaSelecionada = revisada;
                Mensagem = "Revisão salva.";
            }
            catch (Exception ex)
            {
                Mensagem = $"Não foi possível salvar a revisão. {ex.Message}";
            }
            finally
            {
                DefinirOcupado(false);
            }
        }

        private void DefinirOcupado(bool ocupado)
        {
            _ocupado = ocupado;
            OnPropertyChanged(nameof(Disponivel));
            _salvar.RaiseCanExecuteChanged();
        }

        public event Action? RequestClose;
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
