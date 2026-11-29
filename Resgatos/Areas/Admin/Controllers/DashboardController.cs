using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Resgatos.Areas.Admin.ViewModels;
using Resgatos.Data;
using Resgatos.Models;

namespace Resgatos.Areas.Admin.Controllers;

// Página inicial do admin (/admin): resumo, andamento dos animais, adoções e gastos.
// Só lê o banco (nenhuma tabela nova). Animais e gastos na lixeira já ficam de fora pelos filtros do AppDbContext.
public class DashboardController : AdminBaseController
{
    private const int QuantidadeRecentes = 5;
    private const int MesesDoGrafico = 12;

    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var hoje = DateTime.Today;
        var inicioAno = new DateTime(hoje.Year, 1, 1);
        var inicioProximoAno = inicioAno.AddYears(1);
        var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);
        var inicioProximoMes = inicioMes.AddMonths(1);
        var inicioGrafico = inicioMes.AddMonths(-(MesesDoGrafico - 1));

        var animais = _context.Animais.AsNoTracking();
        var adotados = _context.Adotados.AsNoTracking();
        var gastos = _context.Transparencias.AsNoTracking();

        // ---------- Animais por status (Adotado fica de fora: some da rotina do dia a dia) ----------
        var contagem = await animais
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key, Quantidade = g.Count() })
            .ToListAsync();

        var porStatus = contagem.ToDictionary(c => c.Status, c => c.Quantidade);
        var totalNoResgatos = contagem.Where(c => c.Status != StatusAnimal.Adotado).Sum(c => c.Quantidade);

        // ---------- Adoções ----------
        var adocoesNoAno = await adotados.CountAsync(a => a.DataAdocao >= inicioAno && a.DataAdocao < inicioProximoAno);

        var datasDoGrafico = await adotados
            .Where(a => a.DataAdocao >= inicioGrafico && a.DataAdocao < inicioProximoMes)
            .Select(a => a.DataAdocao)
            .ToListAsync();

        // Todos os 12 meses aparecem, mesmo os sem adoção (o gráfico nunca muda de formato)
        var adocoesPorMes = Enumerable.Range(0, MesesDoGrafico)
            .Select(i => inicioGrafico.AddMonths(i))
            .Select(mes => new DashboardMesViewModel
            {
                Mes = mes,
                Quantidade = datasDoGrafico.Count(d => d.Year == mes.Year && d.Month == mes.Month)
            })
            .ToList();

        var ultimasAdocoes = await adotados
            .OrderByDescending(a => a.DataAdocao)
            .ThenByDescending(a => a.IdAdotado)
            .Take(QuantidadeRecentes)
            .Select(a => new DashboardAdocaoRecenteViewModel
            {
                IdAdotado = a.IdAdotado,
                NomeAnimal = a.Animal!.Nome,
                NomeAdotante = a.NomeAdotante,
                DataAdocao = a.DataAdocao,
                FotoCapa = a.Animal!.Fotos
                    .OrderByDescending(f => f.Capa)
                    .ThenBy(f => f.IdAnimalFoto)
                    .Select(f => f.Foto)
                    .FirstOrDefault()
            })
            .ToListAsync();

        // ---------- Gastos do mês ----------
        var gastosDoMes = gastos.Where(t => t.Data >= inicioMes && t.Data < inicioProximoMes);

        var porCategoria = await gastosDoMes
            .GroupBy(t => t.Categoria)
            .Select(g => new { Categoria = g.Key, Total = g.Sum(t => t.Valor), Quantidade = g.Count() })
            .ToListAsync();

        // Todas as categorias aparecem, mesmo as sem gasto no mês
        var gastosPorCategoria = Enum.GetValues<CategoriaTransparencia>()
            .Select(categoria =>
            {
                var item = porCategoria.FirstOrDefault(c => c.Categoria == categoria);
                return new DashboardGastoCategoriaViewModel
                {
                    Categoria = categoria,
                    Total = item?.Total ?? 0m,
                    Quantidade = item?.Quantidade ?? 0
                };
            })
            .ToList();

        var ultimosGastos = await gastos
            .OrderByDescending(t => t.Data)
            .ThenByDescending(t => t.IdTransparencia)
            .Take(QuantidadeRecentes)
            .Select(t => new DashboardGastoRecenteViewModel
            {
                IdTransparencia = t.IdTransparencia,
                Titulo = t.Titulo,
                Categoria = t.Categoria,
                Valor = t.Valor,
                Data = t.Data
            })
            .ToListAsync();

        var nomeCompleto = User.Identity?.Name;
        var primeiroNome = string.IsNullOrWhiteSpace(nomeCompleto)
            ? "Administrador"
            : nomeCompleto.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

        return View(new DashboardViewModel
        {
            PrimeiroNome = primeiroNome,
            TotalNoResgatos = totalNoResgatos,
            TotalDisponiveis = porStatus.GetValueOrDefault(StatusAnimal.Disponivel),
            AdocoesNoAno = adocoesNoAno,
            GastosDoMes = gastosPorCategoria.Sum(c => c.Total),
            LancamentosDoMes = gastosPorCategoria.Sum(c => c.Quantidade),
            ContagemPorStatus = porStatus,
            AdocoesPorMes = adocoesPorMes,
            UltimasAdocoes = ultimasAdocoes,
            GastosPorCategoria = gastosPorCategoria,
            UltimosGastos = ultimosGastos
        });
    }
}
