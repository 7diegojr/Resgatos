using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Resgatos.Data;
using Resgatos.Helpers;
using Resgatos.Models;
using Resgatos.ViewModels;

namespace Resgatos.Controllers;

public class HomeController : Controller
{
    // 3 cards por linha x 3 linhas
    private const int AnimaisPorPagina = 12;
    private const int GastosPorPagina = 12;

    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    // Quantos animais entram no carrossel da Home
    private const int AnimaisNoCarrossel = 12;

    public async Task<IActionResult> Index()
    {
        // Carrossel "Conheça nossos gatinhos": os gatos disponíveis que chegaram mais recentemente.
        // (Para incluir os cães, é só tirar a condição de Especie.)
        var animais = await _context.Animais
            .AsNoTracking()
            .Where(a => a.Status == StatusAnimal.Disponivel && a.Especie == EspecieAnimal.Gato)
            .OrderByDescending(a => a.CriadoEm)
            .ThenByDescending(a => a.IdAnimal)
            .Take(AnimaisNoCarrossel)
            .Select(a => new AnimalCardViewModel
            {
                IdAnimal = a.IdAnimal,
                Nome = a.Nome,
                Especie = a.Especie,
                // Foto de capa; se nenhuma foi marcada como capa, usa a primeira
                FotoCapa = a.Fotos
                    .OrderByDescending(f => f.Capa)
                    .ThenBy(f => f.IdAnimalFoto)
                    .Select(f => f.Foto)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return View(animais);
    }

    public IActionResult Sobre()
    {
        return View();
    }

    public async Task<IActionResult> Adocoes(AnimalFiltroViewModel filtro)
    {
        // Só aparecem no site os animais disponíveis
        var consulta = _context.Animais
            .AsNoTracking()
            .Where(a => a.Status == StatusAnimal.Disponivel);

        // Cada grupo só filtra se tiver algo marcado (nada marcado = "todos")
        if (filtro.Especies.Count > 0)
            consulta = consulta.Where(a => filtro.Especies.Contains(a.Especie));

        if (filtro.Sexos.Count > 0)
            consulta = consulta.Where(a => filtro.Sexos.Contains(a.Sexo));

        if (filtro.FaixasEtarias.Count > 0)
            consulta = consulta.Where(a => filtro.FaixasEtarias.Contains(a.FaixaEtaria));

        if (filtro.Portes.Count > 0)
            consulta = consulta.Where(a => filtro.Portes.Contains(a.Porte));

        // Total já filtrado (alimenta o "X animais disponíveis" e a paginação)
        var totalAnimais = await consulta.CountAsync();

        // Página fora do intervalo (ex.: ?pagina=99) volta para a última existente
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(totalAnimais / (double)AnimaisPorPagina));
        var pagina = Math.Clamp(filtro.Pagina, 1, totalPaginas);
        filtro.Pagina = pagina;

        var animais = await consulta
            .OrderBy(a => a.Nome)
            .ThenBy(a => a.IdAnimal)   // desempate: sem ele, animais com o mesmo nome podem repetir/sumir entre páginas
            .Skip((pagina - 1) * AnimaisPorPagina)
            .Take(AnimaisPorPagina)
            .Select(a => new AnimalCardViewModel
            {
                IdAnimal = a.IdAnimal,
                Nome = a.Nome,
                Especie = a.Especie,
                Sexo = a.Sexo,
                Porte = a.Porte,
                IdadeEstimada = a.IdadeEstimada,
                // Foto de capa; se nenhuma foi marcada como capa, usa a primeira
                FotoCapa = a.Fotos
                    .OrderByDescending(f => f.Capa)
                    .ThenBy(f => f.IdAnimalFoto)
                    .Select(f => f.Foto)
                    .FirstOrDefault()
            })
            .ToListAsync();

        // O link do WhatsApp é montado em C# (não dá para fazer isso dentro da consulta SQL)
        foreach (var animal in animais)
            animal.LinkWhatsApp = WhatsAppHelper.LinkConhecerAnimal(animal);

        return View(new AdocoesViewModel
        {
            Filtro = filtro,
            Animais = animais,
            TotalAnimais = totalAnimais,
            Pagina = pagina,
            TotalPaginas = totalPaginas
        });
    }

    // Detalhes de um animal. Devolve só o miolo do modal (partial), que o JavaScript
    // busca com fetch e encaixa dentro do <dialog> da página de Adoções.
    public async Task<IActionResult> DetalhesAnimal(int id)
    {
        // Mesma regra da listagem: só animais disponíveis aparecem no site.
        // Se o animal foi adotado/reservado enquanto a pessoa olhava a página, cai no NotFound.
        var animal = await _context.Animais
            .AsNoTracking()
            .Include(a => a.Fotos)
            .FirstOrDefaultAsync(a => a.IdAnimal == id && a.Status == StatusAnimal.Disponivel);

        if (animal == null)
            return NotFound();

        var detalhe = new AnimalDetalheViewModel
        {
            IdAnimal = animal.IdAnimal,
            Nome = animal.Nome,
            Especie = animal.Especie,
            Sexo = animal.Sexo,
            Porte = animal.Porte,
            FaixaEtaria = animal.FaixaEtaria,
            IdadeEstimada = animal.IdadeEstimada,
            Cor = animal.Cor,
            Historia = animal.Historia,
            Observacoes = animal.Observacoes,
            // Capa primeiro; as demais na ordem em que foram enviadas
            Fotos = animal.Fotos
                .OrderByDescending(f => f.Capa)
                .ThenBy(f => f.IdAnimalFoto)
                .Select(f => f.Foto)
                .ToList(),
            AntipulgasOk = animal.AntipulgasOk,
            VermifugadoOk = animal.VermifugadoOk,
            VacinadoOk = animal.VacinadoOk,
            FivTestado = animal.FivTestado,
            ResultadoFiv = animal.ResultadoFiv,
            FelvTestado = animal.FelvTestado,
            ResultadoFelv = animal.ResultadoFelv,
            CastradoOk = animal.CastradoOk
        };

        detalhe.FotoCapa = detalhe.Fotos.FirstOrDefault();
        detalhe.LinkWhatsApp = WhatsAppHelper.LinkConhecerAnimal(detalhe);

        return PartialView("_DetalhesAnimal", detalhe);
    }

    public IActionResult Doacoes()
    {
        return View();
    }

    public async Task<IActionResult> Transparencia(TransparenciaFiltroViewModel filtro)
    {
        var hoje = DateTime.Today;
        var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);
        var inicioProximoMes = inicioMes.AddMonths(1);

        var todos = _context.Transparencias.AsNoTracking();

        // ---------- Cards do topo: mês atual (não dependem do filtro) ----------
        var doMes = todos.Where(t => t.Data >= inicioMes && t.Data < inicioProximoMes);
        var quantidadeMes = await doMes.CountAsync();
        var totalMes = await doMes.SumAsync(t => (decimal?)t.Valor) ?? 0m;
        var ultimaData = await todos.MaxAsync(t => (DateTime?)t.Data);

        // ---------- Totais de todos os gastos (só para saber se já existe algum lançamento; não dependem do filtro) ----------
        var somas = await todos
            .GroupBy(t => t.Categoria)
            .Select(g => new { Categoria = g.Key, Total = g.Sum(t => t.Valor), Quantidade = g.Count() })
            .ToListAsync();

        var totalGeral = somas.Sum(s => s.Total);

        // ---------- "Em que usamos os recursos": resumo MENSAL por categoria (só os gastos do mês atual; não depende do filtro) ----------
        var somasMes = await doMes
            .GroupBy(t => t.Categoria)
            .Select(g => new { Categoria = g.Key, Total = g.Sum(t => t.Valor), Quantidade = g.Count() })
            .ToListAsync();

        var porCategoria = somasMes
            .OrderByDescending(s => s.Total)
            .Select(s => new TransparenciaCategoriaResumoViewModel
            {
                Categoria = s.Categoria,
                Total = s.Total,
                Quantidade = s.Quantidade,
                Percentual = totalMes > 0 ? Math.Round(s.Total / totalMes * 100, 1) : 0   // em relação ao total do mês
            })
            .ToList();

        // Todas as categorias aparecem sempre: as que não tiveram gasto no mês entram zeradas, depois das que tiveram
        foreach (var categoria in Enum.GetValues<CategoriaTransparencia>())
        {
            if (porCategoria.Any(c => c.Categoria == categoria)) continue;
            porCategoria.Add(new TransparenciaCategoriaResumoViewModel { Categoria = categoria, Total = 0m, Quantidade = 0, Percentual = 0 });
        }

        // ---------- Lista (respeita o filtro) ----------
        var consulta = todos;

        // Nada marcado = "todas as categorias"
        if (filtro.Categorias.Count > 0)
            consulta = consulta.Where(t => filtro.Categorias.Contains(t.Categoria));

        switch (filtro.Periodo)
        {
            case PeriodoTransparencia.Semana:   // últimos 7 dias (hoje + 6 anteriores)
                var seteDias = hoje.AddDays(-6);
                consulta = consulta.Where(t => t.Data >= seteDias);
                break;
            case PeriodoTransparencia.Mes:      // mês atual do calendário
                consulta = consulta.Where(t => t.Data >= inicioMes && t.Data < inicioProximoMes);
                break;
            case PeriodoTransparencia.Meses:    // últimos 3 meses
                var tresMeses = hoje.AddMonths(-3);
                consulta = consulta.Where(t => t.Data >= tresMeses);
                break;
        }

        // Em empate, o mais recente (e o lançado por último) vem primeiro
        IQueryable<Transparencia> ordenada = filtro.Ordem switch
        {
            OrdenacaoTransparencia.MaisAntigos => consulta.OrderBy(t => t.Data).ThenBy(t => t.IdTransparencia),
            OrdenacaoTransparencia.MaiorValor  => consulta.OrderByDescending(t => t.Valor).ThenByDescending(t => t.Data).ThenByDescending(t => t.IdTransparencia),
            OrdenacaoTransparencia.MenorValor  => consulta.OrderBy(t => t.Valor).ThenByDescending(t => t.Data).ThenByDescending(t => t.IdTransparencia),
            _                                  => consulta.OrderByDescending(t => t.Data).ThenByDescending(t => t.IdTransparencia)
        };

        // Total e soma de TODOS os gastos filtrados (a página mostra só uma parte deles)
        var quantidadeFiltrada = await ordenada.CountAsync();
        var valorFiltrado = await ordenada.SumAsync(t => (decimal?)t.Valor) ?? 0m;

        // Página fora do intervalo (ex.: ?pagina=99) volta para a última existente
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(quantidadeFiltrada / (double)GastosPorPagina));
        var pagina = Math.Clamp(filtro.Pagina, 1, totalPaginas);
        filtro.Pagina = pagina;

        var lancamentos = await ordenada
            .Skip((pagina - 1) * GastosPorPagina)
            .Take(GastosPorPagina)
            .Select(t => new TransparenciaItemViewModel
            {
                IdTransparencia = t.IdTransparencia,
                Categoria = t.Categoria,
                Titulo = t.Titulo,
                Valor = t.Valor,
                Data = t.Data,
                Comprovante = t.Comprovante,
                Imagem = t.Imagem
            })
            .ToListAsync();

        return View(new TransparenciaViewModel
        {
            Filtro = filtro,
            Lancamentos = lancamentos,
            TotalFiltrado = valorFiltrado,
            QuantidadeFiltrada = quantidadeFiltrada,
            Pagina = pagina,
            TotalPaginas = totalPaginas,
            MesReferencia = inicioMes,
            TotalMes = totalMes,
            QuantidadeMes = quantidadeMes,
            UltimaData = ultimaData,
            TotalGeral = totalGeral,
            QuantidadeGeral = somas.Sum(s => s.Quantidade),
            PorCategoria = porCategoria
        });
    }

    public IActionResult Contatos()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}