using Resgatos.Models;

namespace Resgatos.ViewModels;

// Filtros da página de Adoções. Vêm da query string (?especies=Gato&sexos=Femea...),
// então a URL filtrada pode ser copiada e compartilhada.
// Dentro de um mesmo grupo vale "OU" (Gato ou Cachorro); entre grupos vale "E".
public class AnimalFiltroViewModel
{
    public List<EspecieAnimal> Especies { get; set; } = new();
    public List<SexoAnimal> Sexos { get; set; } = new();
    public List<FaixaEtariaAnimal> FaixasEtarias { get; set; } = new();
    public List<PorteAnimal> Portes { get; set; } = new();
    public int Pagina { get; set; } = 1;

    public bool TemFiltroAtivo =>
        Especies.Count > 0 || Sexos.Count > 0 || FaixasEtarias.Count > 0 || Portes.Count > 0;

    // Query string com os filtros de agora + a página pedida (usada nos links da paginação).
    // Os nomes são os mesmos dos campos do formulário (especies, sexos, faixasEtarias, portes).
    public string QueryString(int pagina)
    {
        var partes = new List<string>();
        partes.AddRange(Especies.Select(e => "especies=" + e));
        partes.AddRange(Sexos.Select(x => "sexos=" + x));
        partes.AddRange(FaixasEtarias.Select(f => "faixasEtarias=" + f));
        partes.AddRange(Portes.Select(x => "portes=" + x));
        if (pagina > 1) partes.Add("pagina=" + pagina);
        return partes.Count == 0 ? "" : "?" + string.Join("&", partes);
    }
}
