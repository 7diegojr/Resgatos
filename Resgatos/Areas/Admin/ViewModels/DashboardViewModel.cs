using Resgatos.Models;

namespace Resgatos.Areas.Admin.ViewModels;

// Dados da página Dashboard do admin. Tudo é calculado na hora a partir do banco (nada é guardado à parte).
public class DashboardViewModel
{
    // Primeiro nome de quem está logado (para a saudação)
    public string PrimeiroNome { get; set; } = "Administrador";

    // ---------- Resumo (cards do topo) ----------
    public int TotalNoResgatos { get; set; }       // animais que ainda não foram adotados
    public int TotalDisponiveis { get; set; }
    public int AdocoesNoAno { get; set; }
    public decimal GastosDoMes { get; set; }
    public int LancamentosDoMes { get; set; }

    // ---------- Andamento dos animais ----------
    public Dictionary<StatusAnimal, int> ContagemPorStatus { get; set; } = new();

    // ---------- Adoções ----------
    public List<DashboardMesViewModel> AdocoesPorMes { get; set; } = new();   // últimos 12 meses, do mais antigo ao atual
    public List<DashboardAdocaoRecenteViewModel> UltimasAdocoes { get; set; } = new();

    // ---------- Gastos ----------
    public List<DashboardGastoCategoriaViewModel> GastosPorCategoria { get; set; } = new();   // todas as categorias, mês atual
    public List<DashboardGastoRecenteViewModel> UltimosGastos { get; set; } = new();
}

public class DashboardMesViewModel
{
    public DateTime Mes { get; set; }      // sempre o dia 1 do mês
    public int Quantidade { get; set; }
}

public class DashboardAdocaoRecenteViewModel
{
    public int IdAdotado { get; set; }
    public string NomeAnimal { get; set; } = string.Empty;
    public string NomeAdotante { get; set; } = string.Empty;
    public DateTime DataAdocao { get; set; }
    public string? FotoCapa { get; set; }
}

public class DashboardGastoCategoriaViewModel
{
    public CategoriaTransparencia Categoria { get; set; }
    public decimal Total { get; set; }
    public int Quantidade { get; set; }
}

public class DashboardGastoRecenteViewModel
{
    public int IdTransparencia { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public CategoriaTransparencia Categoria { get; set; }
    public decimal Valor { get; set; }
    public DateTime Data { get; set; }
}
