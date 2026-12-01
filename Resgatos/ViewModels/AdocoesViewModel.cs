namespace Resgatos.ViewModels;

public class AdocoesViewModel
{
    public AnimalFiltroViewModel Filtro { get; set; } = new();
    public List<AnimalCardViewModel> Animais { get; set; } = new();   // só os animais da página atual

    public int TotalAnimais { get; set; }     // quantos animais o filtro encontrou (não só da página)
    public int Pagina { get; set; } = 1;
    public int TotalPaginas { get; set; } = 1;
}
