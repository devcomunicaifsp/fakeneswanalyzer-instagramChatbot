using GalaSoft.MvvmLight.Command;
using InstaFakeAnalyzerClient;
using InstaFakeAnalyzerClient.ApiServices;
using InstaFakeAnalyzerClient.Models;
using InstaFakeAnalyzerClient.View;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace InstaFakeAnalyzerClient.ViewModel
{
    public class InserirNoticiaVM : INotifyPropertyChanged
    {
        public event Action? RequestClose;
        private readonly NoticiaService _noticiaService;
        private readonly CategoriaService _categoriaService;
        public RelayCommand SalvarCommand { get; }
        public RelayCommand VoltarCommand { get; }


    public InserirNoticiaVM(NoticiaService noticiaService, CategoriaService categoriaService)
    {
        _noticiaService = noticiaService;
        _categoriaService = categoriaService;
        SalvarCommand = new RelayCommand(async () => await SalvarNoticiaAsync());
        VoltarCommand = new RelayCommand(Voltar);
        _ = CarregarCategoriasAsync();
    }

    public ObservableCollection<Categoria> Categorias { get; } = new();

    private Guid? _categoriaIdSelecionada;
    public Guid? CategoriaIdSelecionada
    {
        get => _categoriaIdSelecionada;
        set { _categoriaIdSelecionada = value; OnPropertyChanged(); }
    }

    private string _conteudo = "";
    public string Conteudo
    {
        get => _conteudo;
        set { _conteudo = value; OnPropertyChanged(); }
    }

    private string _justificativa = "";
    public string Justificativa
    {
        get => _justificativa;
        set { _justificativa = value; OnPropertyChanged(); }
    }

    private bool _isFake;
    public bool IsFake
    {
        get => _isFake;
        set { _isFake = value; OnPropertyChanged(); }
    }

    private void Voltar()
    {
        var telaDashboard = App.ServiceProvider.GetRequiredService<ViewDashboard>();
        telaDashboard.Show();
        RequestClose?.Invoke();
    }

    private async Task SalvarNoticiaAsync()
    {
        var novaNoticia = new Noticia
        {
            Conteudo = Conteudo,
            Justificativa = Justificativa,
            CategoriaId = CategoriaIdSelecionada,
            snFalsa = IsFake,
            snAnalizada = false
        };

        if (string.IsNullOrWhiteSpace(novaNoticia.Conteudo))
        {
            MessageBox.Show(
                "Informe o conteúdo da notícia.",
                "Campo obrigatório",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _noticiaService.EnviarNoticiaDiretamenteAsync(novaNoticia);
            Conteudo = "";
            Justificativa = "";
            CategoriaIdSelecionada = null;
            IsFake = false;
            MessageBox.Show("Notícia salva com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erro ao salvar a notícia. {ex.Message}",
                "Erro",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task CarregarCategoriasAsync()
    {
        try
        {
            var categorias = await _categoriaService.ObterCategoriasAsync();
            foreach (var categoria in categorias)
                Categorias.Add(categoria);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Não foi possível carregar as categorias. {ex.Message}",
                "Erro",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
