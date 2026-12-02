using Resgatos.Models;

namespace Resgatos.ViewModels;

// Período do filtro. "Mes" = mês atual do calendário; "Meses" = últimos 3 meses.
public enum PeriodoTransparencia
{
    Todos = 0,
    Semana = 1,
    Mes = 2,
    Meses = 3
}

public enum OrdenacaoTransparencia
{
    MaisRecentes = 0,
    MaisAntigos = 1,
    MaiorValor = 2,
    MenorValor = 3
}

// Filtros da página de Transparência. Vêm da query string
// (?categorias=Alimentacao&periodo=Mes&ordem=MaiorValor), então a URL filtrada pode ser copiada e compartilhada.
// Dentro das categorias vale "OU"; entre categoria e período vale "E".
public class TransparenciaFiltroViewModel
{
    public List<CategoriaTransparencia> Categorias { get; set; } = new();
    public PeriodoTransparencia Periodo { get; set; } = PeriodoTransparencia.Todos;
    public OrdenacaoTransparencia Ordem { get; set; } = OrdenacaoTransparencia.MaisRecentes;
    public int Pagina { get; set; } = 1;

    // "Algo diferente do padrão": é o que decide se o botão "Limpar" aparece
    public bool TemFiltroAtivo =>
        Categorias.Count > 0
        || Periodo != PeriodoTransparencia.Todos
        || Ordem != OrdenacaoTransparencia.MaisRecentes;

    // Query string com os filtros de agora + a página pedida (usada nos links da paginação).
    // Categorias repetem o nome (?categorias=A&categorias=B), igual ao que o formulário envia.
    public string QueryString(int pagina)
    {
        var partes = new List<string>();
        partes.AddRange(Categorias.Select(c => "categorias=" + c));
        if (Periodo != PeriodoTransparencia.Todos) partes.Add("periodo=" + Periodo);
        if (Ordem != OrdenacaoTransparencia.MaisRecentes) partes.Add("ordem=" + Ordem);
        if (pagina > 1) partes.Add("pagina=" + pagina);
        return partes.Count == 0 ? "" : "?" + string.Join("&", partes);
    }
}

// Um lançamento (card) da lista.
public class TransparenciaItemViewModel
{
    public int IdTransparencia { get; set; }
    public CategoriaTransparencia Categoria { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime Data { get; set; }
    public string Comprovante { get; set; }   // caminho a partir da wwwroot (ou null)
    public string Imagem { get; set; }        // caminho a partir da wwwroot (ou null)
}

// Uma linha do "Em que usamos os recursos": quanto foi gasto em cada categoria NO MÊS ATUAL.
public class TransparenciaCategoriaResumoViewModel
{
    public CategoriaTransparencia Categoria { get; set; }
    public decimal Total { get; set; }
    public int Quantidade { get; set; }
    public decimal Percentual { get; set; }   // 0 a 100, em relação ao total do mês
}

public class TransparenciaViewModel
{
    public TransparenciaFiltroViewModel Filtro { get; set; } = new();

    // Lista (respeita o filtro): só os gastos da página atual
    public List<TransparenciaItemViewModel> Lancamentos { get; set; } = new();
    public decimal TotalFiltrado { get; set; }          // soma em R$ de TODOS os gastos filtrados (não só da página)
    public int QuantidadeFiltrada { get; set; }         // quantos gastos o filtro encontrou (não só da página)

    // Paginação
    public int Pagina { get; set; } = 1;
    public int TotalPaginas { get; set; } = 1;

    // Cards do topo: total e quantidade do MÊS ATUAL (não mudam com o filtro)
    public DateTime MesReferencia { get; set; }
    public decimal TotalMes { get; set; }
    public int QuantidadeMes { get; set; }
    public DateTime? UltimaData { get; set; }   // data do último gasto lançado

    // TotalGeral e QuantidadeGeral: todos os gastos (só servem para saber se já há lançamentos).
    // PorCategoria: resumo MENSAL (só o mês atual). Nenhum dos dois muda com o filtro.
    public decimal TotalGeral { get; set; }
    public int QuantidadeGeral { get; set; }
    public List<TransparenciaCategoriaResumoViewModel> PorCategoria { get; set; } = new();
}