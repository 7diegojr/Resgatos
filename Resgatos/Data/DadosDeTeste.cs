using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Resgatos.Models;

namespace Resgatos.Data;

// Animais oficiais do Resgatos (seed inicial), animais já adotados (seed de teste) e gastos de teste da Transparência (TEMPORÁRIO, até o CRUD da Sprint 15).
// Roda sozinha em toda inicialização (Program.cs), sem argumentos, e é idempotente: não duplica nem apaga dados.
// Quando a seed de transparência não for mais necessária, remova a parte dela daqui e do Program.cs.
public static class DadosDeTeste
{
    // Apaga TODOS os animais (com fotos e adotados) e cria a seed de novo.
    // Uso MANUAL: o Program.cs não chama mais este método (o PopularAnimaisAsync já se atualiza sozinho). Cuidado: apaga as adoções.
    public static async Task RefazerAnimaisAsync(AppDbContext context)
    {
        // Ordem importa: primeiro quem depende do animal, por último o animal
        context.Adotados.RemoveRange(await context.Adotados.ToListAsync());
        context.AnimalFotos.RemoveRange(await context.AnimalFotos.ToListAsync());
        context.Animais.RemoveRange(await context.Animais.ToListAsync());
        await context.SaveChangesAsync();

        await PopularAnimaisAsync(context);
    }

    public static async Task PopularAnimaisAsync(AppDbContext context)
    {
        // IgnoreQueryFilters: animal na lixeira também conta como existente (senão a seed recriaria o que o admin excluiu)
        var jaTemAnimais = await context.Animais.IgnoreQueryFilters().AnyAsync();

        // Animais reais do Resgatos (dados do PDF "Finalização TCC - Resgatos").
        // Todos têm porte pequeno. A cor é a oficial de cada animal e as fotos seguem o nome do animal (ex.: theo1.png é a capa e theo2.png).
        // Clóvis e July só têm a foto 1 (qtdFotos: 1); os demais têm 2.
        // Disponíveis, exceto os marcados "(EM TRATAMENTO)" no PDF (Gil, July e Rubi), que ficam como Em tratamento.
        // Nos gatos, fiv/felv: ResultadoX.Negativo, Positivo ou null (= não testado). Cachorros não têm FIV/FeLV.
        // mesesNoResgate: há quantos meses o animal está no Resgatos (vira a DataChegada, sempre dia 1 do mês).
        var seeds = new[]
        {
            Novo("Theo", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Branco e cinza", mesesNoResgate: 1, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Vivia em um local insalubre, com acesso à rua e uma mãe doente. Chegou com rinotraqueite e muita secreção ocular, mas já está ganhando peso e imunidade. É um pouco assustado, mas amoroso e carinhoso."),
            Novo("Cheetos", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Laranja rajado", mesesNoResgate: 1, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Vivia em um local insalubre, com acesso à rua e uma mãe doente. Chegou com rinotraqueite e muita secreção ocular, mas já está ganhando peso e imunidade. É um pouco assustado, mas amoroso e carinhoso."),
            Novo("Mel", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Tricolor", mesesNoResgate: 1, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Vivia em um local insalubre, com acesso à rua e uma mãe doente. Chegou com rinotraqueite e muita secreção ocular, mas já está ganhando peso e imunidade. É um pouco assustado, mas amoroso e carinhoso."),
            Novo("Amêndoa", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Bege", mesesNoResgate: 1, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Vivia em um local insalubre, com acesso à rua e uma mãe doente. Chegou com rinotraqueite e muita secreção ocular, mas já está ganhando peso e imunidade. É um pouco assustado, mas amoroso e carinhoso."),
            Novo("João", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "4 meses", cor: "Preto", mesesNoResgate: 0, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Resgatado no Cemitério do Água Verde após um ataque de cães que vitimou outros quatro filhotes, ainda é medroso, mas está se soltando aos poucos. Precisam de paciência, segurança e carinho."),
            Novo("Maria", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "4 meses", cor: "Cinza e bege", mesesNoResgate: 0, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Resgatada no Cemitério do Água Verde após um ataque de cães que vitimou outros quatro filhotes, ainda é medrosa, mas está se soltando aos poucos. Precisam de paciência, segurança e carinho."),
            Novo("Filó", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "2 meses", cor: "Cinza", mesesNoResgate: 2, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrada em um terreno baldio durante a época de chuvas com seus irmãos, foi alimentada na mamadeira após não conseguirmos resgatar a mãe. É doce, amorosa, carinhosa e adora colo."),
            Novo("Mili", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "2 meses", cor: "Siamês", mesesNoResgate: 2, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrada em um terreno baldio durante a época de chuvas com seus irmãos, foi alimentada na mamadeira após não conseguirmos resgatar a mãe. É doce, amorosa, carinhosa e adora colo."),
            Novo("Marley", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "2 meses", cor: "Marrom rajado", mesesNoResgate: 2, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrado em um terreno baldio durante a época de chuvas com seus irmãos, foi alimentado na mamadeira após não conseguirmos resgatar a mãe. É doce, amoroso, carinhoso e adora colo."),
            Novo("Fumaça", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "2 meses", cor: "Preto", mesesNoResgate: 2, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrado em um terreno baldio durante a época de chuvas com seus irmãos, foi alimentado na mamadeira após não conseguirmos resgatar a mãe. É doce, amoroso, carinhoso e adora colo."),
            Novo("Romeo", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Cinza rajado", mesesNoResgate: 0, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrado nas ruas durante uma tempestade, com uma ninhada de irmãozinhos carinhosos, molhados e desamparados. É dócil, brincalhão, ativo e amoroso."),
            Novo("Tom", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Cinza rajado", mesesNoResgate: 0, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrado nas ruas durante uma tempestade, com uma ninhada de irmãozinhos carinhosos, molhados e desamparados. É dócil, brincalhão, ativo e amoroso."),
            Novo("Mila", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "3 meses", cor: "Preto e branco", mesesNoResgate: 0, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Encontrada nas ruas durante uma tempestade, com uma ninhada de irmãozinhos carinhosos, molhados e desamparados. É dócil, brincalhona, ativa e amorosa."),
            Novo("Miguel", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Idoso, "10 anos", cor: "Cinza e branco", mesesNoResgate: 60, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Positivo,
                 historia: "Resgatado de um apartamento com cerca de 20 gatos, de uma senhora que faleceu. É brincalhão, tranquilo, dócil e carente. Atualmente, está em tratamento para otite e precisa de acompanhamento."),
            Novo("Abel", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "5 anos", cor: "Cinza e branco", mesesNoResgate: 18, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: true, fiv: ResultadoFiv.Positivo, felv: ResultadoFelv.Negativo,
                 historia: "Resgatado de uma situação de acumulação, chegou com o rabo amputado e incontinência urinária e fecal. É dócil, amoroso, carente e falante. Está em tratamento para esporotricose e precisa de acompanhamento."),
            Novo("Gil", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "1 ano", cor: "Cinza rajado", mesesNoResgate: 11, status: StatusAnimal.EmTratamento,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: false, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Negativo,
                 historia: "Encontrado em um cemitério com apenas um mês de vida, Gil enfrentou um longo tratamento contra a esporotricose. É carinhoso, dócil e muito amoroso."),
            Novo("Clóvis", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "3 anos", cor: "Cinza rajado", mesesNoResgate: 12, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Positivo,
                 historia: "Vivia nas ruas do Cemitério do Água Verde, enfrentando fome e brigas, até ser resgatado com uma perna machucada. Hoje é dócil, amoroso, falante e adora carinho. Precisa de acompanhamento veterinário.", qtdFotos: 1),
            Novo("July", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Adulto, "9 anos", cor: "Cinza e branco", mesesNoResgate: 4, status: StatusAnimal.EmTratamento,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: true, fiv: null, felv: null,
                 historia: "Resgatada das ruas, ela estava prenha, cega de um olho e com problemas dentários. É medrosa e desconfiada, mas gosta muito de carinho e precisa de cuidados veterinários.", qtdFotos: 1),
            Novo("Garfield", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "3 anos", cor: "Laranja rajado", mesesNoResgate: 7, status: StatusAnimal.Disponivel,
                 antipulgas: false, vermifugado: false, vacinado: true, castrado: true, fiv: null, felv: null,
                 historia: "Garfield foi resgatado de uma situação de acumulação, onde vivia com outros gatos em condições precárias. É medroso, mas aceita toque e carinho. Precisa de paciência e tempo para ganhar confiança e se adaptar."),
            Novo("Milo", EspecieAnimal.Gato, SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "3 anos", cor: "Laranja rajado", mesesNoResgate: 7, status: StatusAnimal.Disponivel,
                 antipulgas: false, vermifugado: false, vacinado: true, castrado: true, fiv: null, felv: null,
                 historia: "Resgatado de uma situação de acumulação junto com outros gatos, teve pouca socialização e ainda tem bastante medo das pessoas. Aceita pouco toque e precisa de uma família paciente, que respeite seu tempo."),
            Novo("Lana", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Adulto, "1 ano", cor: "Preto e branco", mesesNoResgate: 4, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: false, castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Negativo,
                 historia: "Vivia nas ruas, exposta à chuva, ao frio e ao risco de atropelamento. Chegou muito medrosa, mas, com carinho, aprendeu a confiar. Hoje aceita colo, pede carinho e é muito doce e amorosa."),
            Novo("Rubi", EspecieAnimal.Gato, SexoAnimal.Femea, FaixaEtariaAnimal.Adulto, "3 anos", cor: "Preto", mesesNoResgate: 2, status: StatusAnimal.EmTratamento,
                 antipulgas: false, vermifugado: true, vacinado: false, castrado: false, fiv: null, felv: null,
                 historia: "Chegou muito debilitada, com esporotricose, filhotes mamando e sem enxergar dos dois olhos. É carinhosa, dócil e um pouco desconfiada."),
            Novo("Bernadete", EspecieAnimal.Cachorro, SexoAnimal.Femea, FaixaEtariaAnimal.Adulto, "3 anos", cor: "Tricolor", mesesNoResgate: 12, status: StatusAnimal.Disponivel,
                 antipulgas: true, vermifugado: true, vacinado: true, castrado: true, fiv: null, felv: null,
                 historia: "Encontrada nas ruas com muitos carrapatos e sem histórico conhecido, recebeu cuidados e hoje está bem. É uma cachorrinha de porte pequeno, muito amorosa, carinhosa, dócil, tranquila e se dá bem com outros cães.")
        };

        if (!jaTemAnimais)
        {
            context.Animais.AddRange(seeds);
            await context.SaveChangesAsync();
            return;
        }

        // Já há animais: não apaga nem recria. Só ajusta os animais da seed (achados pelo nome), sem pisar no que o admin editou:
        // - Cor: só troca se ainda for a genérica antiga ("Preto e branco" de quando a seed não tinha as cores reais);
        // - Fotos: só troca as que apontam para img/adocoes/ (as da seed). Fotos enviadas pelo admin (uploads/) ficam intactas.
        var existentes = await context.Animais.IgnoreQueryFilters().Include(a => a.Fotos).ToListAsync();

        foreach (var seed in seeds)
        {
            // Compara sem acento e sem diferenciar maiúsculas: acha o registro antigo mesmo se o nome foi gravado diferente (ex.: "Filo" x "Filó")
            var atual = existentes.FirstOrDefault(a => SemAcento(a.Nome).Equals(SemAcento(seed.Nome), StringComparison.OrdinalIgnoreCase));
            if (atual == null) continue;

            // Corrige o nome para o oficial da seed (ex.: "Filo" -> "Filó")
            if (atual.Nome != seed.Nome) atual.Nome = seed.Nome;

            if (atual.Cor == "Preto e branco") atual.Cor = seed.Cor;

            var fotosDaSeed = atual.Fotos.Where(f => f.Foto != null && f.Foto.StartsWith("img/adocoes/")).ToList();
            var atuais = fotosDaSeed.Select(f => f.Foto).OrderBy(f => f).ToList();
            var novas = seed.Fotos.Select(f => f.Foto).OrderBy(f => f).ToList();

            if (fotosDaSeed.Count > 0 && !atuais.SequenceEqual(novas))
            {
                context.AnimalFotos.RemoveRange(fotosDaSeed);
                foreach (var foto in seed.Fotos)
                    atual.Fotos.Add(new AnimalFoto { Foto = foto.Foto, Capa = foto.Capa });
            }
        }

        await context.SaveChangesAsync();
    }

    // ---------- Adotados ----------

    // 5 animais já adotados (com o registro da adoção), para a página de Adotados do admin não começar vazia.
    // Idempotente: só cria o adotado cujo nome ainda não aparece em nenhuma adoção, então não duplica e não mexe no que o admin cadastrou.
    // As fotos ficam em wwwroot/img/adotados/ (adotado1.png ... adotado5.png). Os dados dos adotantes são fictícios.
    // Termo assinado: Amadeu e Daisy recebem o termo de exemplo (wwwroot/img/adotados/termo.png); os outros ficam como "Termo pendente".
    // Como os termos ficam fora da wwwroot (App_Data/termos, só abrem com login), a seed COPIA o termo.png para lá, uma cópia para cada um.
    public static async Task PopularAdotadosAsync(AppDbContext context, IWebHostEnvironment env)
    {
        // IgnoreQueryFilters: adoção de animal que está na lixeira também conta como existente
        var jaAdotados = (await context.Adotados.IgnoreQueryFilters().Select(a => a.Animal.Nome).ToListAsync())
            .Select(n => SemAcento(n).ToLowerInvariant())
            .ToHashSet();

        var seeds = new[]
        {
            Adotar(1, "Amadeu", SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "4 anos", "Preto e branco", chegada: new DateTime(2026, 2, 1),
                   castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Negativo,
                   historia: "Encontrado nas ruas com um ferimento na orelha, de uma briga com outros gatos. Depois de tratado, mostrou ser um gato tranquilo, sociável e muito apegado às pessoas. Adora colo e se dá bem com outros gatos.",
                   adotante: "Mariana Souza Lima", telefone: "(41) 99100-0001", email: "mariana.lima@example.com",
                   endereco: "Rua das Palmeiras, 120, apto 31 - Batel, Curitiba - PR", dataAdocao: new DateTime(2026, 11, 14)),

            Adotar(2, "Chico", SexoAnimal.Macho, FaixaEtariaAnimal.Filhote, "4 meses", "Preto", chegada: new DateTime(2026, 8, 1),
                   castrado: false, fiv: null, felv: null,
                   historia: "Encontrado ainda bem pequeno, sozinho em uma calçada. Foi alimentado na mamadeira e cresceu forte e saudável. É brincalhão, curioso e cheio de energia.",
                   adotante: "Rafael Cardoso Nunes", telefone: "(41) 99100-0002", email: "rafael.nunes@example.com",
                   endereco: "Rua Marechal Deodoro, 455 - Centro, Curitiba - PR", dataAdocao: new DateTime(2026, 11, 2),
                   parcelas: 2, observacoes: "Castração a ser realizada aos 6 meses de idade, conforme o termo de adoção."),

            Adotar(3, "Misty", SexoAnimal.Femea, FaixaEtariaAnimal.Filhote, "5 meses", "Tricolor", chegada: new DateTime(2026, 7, 1),
                   castrado: false, fiv: null, felv: null,
                   historia: "Resgatada com os irmãos de uma casa abandonada. Chegou assustada, mas logo ganhou confiança. É doce, brincalhona e adora dormir no colo.",
                   adotante: "Camila Ferreira Dias", telefone: "(41) 99100-0003", email: "camila.dias@example.com",
                   endereco: "Avenida Sete de Setembro, 3200, apto 82 - Água Verde, Curitiba - PR", dataAdocao: new DateTime(2026, 10, 18)),

            Adotar(4, "Jorge", SexoAnimal.Macho, FaixaEtariaAnimal.Adulto, "6 anos", "Branco", chegada: new DateTime(2025, 11, 1),
                   castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Negativo,
                   historia: "Vivia nas ruas do bairro e era alimentado por moradores, até ser resgatado com sinais de desnutrição. Depois de se recuperar, mostrou ser um gato calmo, independente e muito carinhoso com quem ele confia.",
                   adotante: "Paulo Henrique Alves", telefone: "(41) 99100-0004", email: "paulo.alves@example.com",
                   endereco: "Rua Bruno Filgueira, 88 - Bigorrilho, Curitiba - PR", dataAdocao: new DateTime(2026, 9, 27),
                   parcelas: 3),

            Adotar(5, "Daisy", SexoAnimal.Femea, FaixaEtariaAnimal.Adulto, "2 anos", "Preto", chegada: new DateTime(2026, 3, 1),
                   castrado: true, fiv: ResultadoFiv.Negativo, felv: ResultadoFelv.Negativo,
                   historia: "Foi resgatada das ruas depois de ser vista várias vezes procurando comida perto de um mercado. Chegou muito magrinha e desconfiada, mas hoje é dócil, curiosa e adora brincar.",
                   adotante: "Juliana Martins Rocha", telefone: "(41) 99100-0005", email: "juliana.rocha@example.com",
                   endereco: "Rua Itupava, 1500, casa 4 - Alto da XV, Curitiba - PR", dataAdocao: new DateTime(2026, 8, 9),
                   observacoes: "Adotante já tem outro gato em casa.")
        };

        // As primeiras versões da seed gravaram as fotos como img/adocoes/adotadoN.png; a pasta certa é img/adotados/.
        // Corrige os registros que já estão no banco (só os caminhos da seed; fotos enviadas pelo admin em uploads/ ficam intactas).
        var fotosAntigas = await context.AnimalFotos.IgnoreQueryFilters()
            .Where(f => f.Foto.StartsWith("img/adocoes/adotado"))
            .ToListAsync();
        foreach (var foto in fotosAntigas)
            foto.Foto = foto.Foto.Replace("img/adocoes/adotado", "img/adotados/adotado");
        if (fotosAntigas.Count > 0) await context.SaveChangesAsync();

        var novos = seeds.Where(a => !jaAdotados.Contains(SemAcento(a.Animal!.Nome).ToLowerInvariant())).ToList();

        // Cada Adotado leva o Animal e as fotos junto: tudo é gravado no mesmo SaveChanges
        if (novos.Count > 0)
        {
            context.Adotados.AddRange(novos);
            await context.SaveChangesAsync();
        }

        await AnexarTermosAsync(context, env);
    }

    // Anexa o termo de exemplo (wwwroot/img/adotados/termo.png) ao Amadeu e à Daisy, se eles ainda estiverem sem termo.
    // Cada um ganha a sua própria cópia em App_Data/termos (assim, remover o termo de um não quebra o do outro).
    // Se o termo.png ainda não existir na pasta, não faz nada (não deixa link quebrado). Se o admin remover o termo
    // deles pela tela, a seed anexa de novo na próxima inicialização.
    private static async Task AnexarTermosAsync(AppDbContext context, IWebHostEnvironment env)
    {
        var modelo = Path.Combine(env.WebRootPath, "img", "adotados", "termo.png");
        if (!File.Exists(modelo)) return;

        var arquivosPorAnimal = new Dictionary<string, string>
        {
            ["amadeu"] = "termo-amadeu.png",
            ["daisy"] = "termo-daisy.png"
        };

        var adotados = await context.Adotados.IgnoreQueryFilters().Include(a => a.Animal).ToListAsync();
        var pastaTermos = Path.Combine(env.ContentRootPath, "App_Data", "termos");
        var mudou = false;

        foreach (var adotado in adotados)
        {
            if (!string.IsNullOrEmpty(adotado.TermoAssinado)) continue;
            if (!arquivosPorAnimal.TryGetValue(SemAcento(adotado.Animal?.Nome).ToLowerInvariant(), out var arquivo)) continue;

            Directory.CreateDirectory(pastaTermos);
            var destino = Path.Combine(pastaTermos, arquivo);
            if (!File.Exists(destino)) File.Copy(modelo, destino);

            adotado.TermoAssinado = arquivo;   // no banco vai só o nome do arquivo (o formato que o AdotadosController espera)
            mudou = true;
        }

        if (mudou) await context.SaveChangesAsync();
    }

    // Monta um animal já adotado (status Adotado, 1 foto de capa: img/adotados/adotadoN.png) e o registro da adoção dele.
    // Taxa padrão do projeto: R$ 300,00 (ver FAQ). parcelas != null = taxa parcelada nessa quantidade de parcelas.
    private static Adotado Adotar(int numeroFoto, string nome, SexoAnimal sexo, FaixaEtariaAnimal faixa, string idade, string cor,
        DateTime chegada, bool castrado, ResultadoFiv? fiv, ResultadoFelv? felv, string historia,
        string adotante, string telefone, string email, string endereco, DateTime dataAdocao,
        int? parcelas = null, string observacoes = null)
    {
        var animal = new Animal
        {
            Nome = nome,
            Especie = EspecieAnimal.Gato,
            Sexo = sexo,
            Porte = PorteAnimal.Pequeno,
            FaixaEtaria = faixa,
            IdadeEstimada = idade,
            Cor = cor,
            Status = StatusAnimal.Adotado,
            Historia = historia,

            AntipulgasOk = true,
            VermifugadoOk = true,
            VacinadoOk = true,
            CastradoOk = castrado,
            DataChegada = chegada,
            CriadoEm = chegada,

            FivTestado = fiv.HasValue,
            ResultadoFiv = fiv,
            FelvTestado = felv.HasValue,
            ResultadoFelv = felv,

            Fotos = new List<AnimalFoto>
            {
                new AnimalFoto { Foto = $"img/adotados/adotado{numeroFoto}.png", Capa = true }
            }
        };

        return new Adotado
        {
            Animal = animal,
            NomeAdotante = adotante,
            TelefoneAdotante = telefone,
            EmailAdotante = email,
            EnderecoAdotante = endereco,
            DataAdocao = dataAdocao,
            ValorTaxa = 300.00m,
            TaxaParcelada = parcelas.HasValue,
            QtdParcelas = parcelas,
            Observacoes = observacoes,
            CriadoEm = dataAdocao
        };
    }

    // ---------- Transparência ----------

    // Apaga TODOS os lançamentos e cria a seed de novo.
    // Rode com:  dotnet run --refazer-seed-transparencia
    public static async Task RefazerTransparenciaAsync(AppDbContext context)
    {
        context.Transparencias.RemoveRange(await context.Transparencias.ToListAsync());
        await context.SaveChangesAsync();

        await PopularTransparenciaAsync(context);
    }

    // Lançamentos de gastos de teste (só se a tabela estiver vazia).
    // Rode com:  dotnet run --seed-transparencia
    public static async Task PopularTransparenciaAsync(AppDbContext context)
    {
        const string fotoPadrao = "img/adocoes/gato-teste.png";

        if (await context.Transparencias.AnyAsync())
        {
            // A foto do gasto agora é obrigatória: gastos antigos da seed que ficaram sem foto ganham a foto do gato
            var semFoto = await context.Transparencias.Where(t => t.Imagem == null || t.Imagem == "").ToListAsync();
            if (semFoto.Count > 0)
            {
                semFoto.ForEach(t => t.Imagem = fotoPadrao);
                await context.SaveChangesAsync();
            }
            return;
        }

        // Gastos reais de teste da página de Transparência (dados do arquivo transparencia.txt), na ordem do arquivo.
        // Todos usam o mesmo comprovante (menos os marcados abaixo). As fotos ficam em wwwroot/img/transparencia/ e seguem o nome da categoria,
        // minúsculo e sem acento: alimentacao1.png, castracao1.png, medicamentos1.png, estrutura1.png, outros1.png...
        // Exceção: "Potes de alimentação e bebedouros" fica sem comprovante (null), para testar o caso "Comprovante não anexado".
        const string comprovante = "img/transparencia/comprovante.png";

        context.Transparencias.AddRange(
            // Alimentação
            Gasto(CategoriaTransparencia.Alimentacao,  "Ração para gatos adultos (20 kg)",     219.90m, new DateTime(2026, 12, 1),  comprovante, "img/transparencia/alimentacao1.png"),
            Gasto(CategoriaTransparencia.Alimentacao,  "Sachês de alimentação úmida",           49.99m, new DateTime(2026, 12, 2),  comprovante, "img/transparencia/alimentacao2.png"),
            Gasto(CategoriaTransparencia.Alimentacao,  "Leite substituto para filhotes",       139.00m, new DateTime(2026, 11, 29), comprovante, "img/transparencia/alimentacao3.png"),

            // Castração
            Gasto(CategoriaTransparencia.Castracao,    "Castração da July",                    450.00m, new DateTime(2026, 12, 1),  comprovante, "img/transparencia/castracao1.png"),
            Gasto(CategoriaTransparencia.Castracao,    "Castração do Tom",                     300.00m, new DateTime(2026, 11, 4),  comprovante, "img/transparencia/castracao2.png"),

            // Medicamentos
            Gasto(CategoriaTransparencia.Medicamentos, "Suplementos vitamínicos",               34.90m, new DateTime(2026, 11, 3),  comprovante, "img/transparencia/medicamentos1.png"),
            Gasto(CategoriaTransparencia.Medicamentos, "4 Antiparasitário",                    380.00m, new DateTime(2026, 11, 18), comprovante, "img/transparencia/medicamentos2.png"),
            Gasto(CategoriaTransparencia.Medicamentos, "Probiótico veterinário",                59.90m, new DateTime(2026, 11, 18), comprovante, "img/transparencia/medicamentos3.png"),

            // Estrutura
            Gasto(CategoriaTransparencia.Estrutura,    "Caixa de transporte",                   74.90m, new DateTime(2026, 11, 13), comprovante, "img/transparencia/estrutura1.png"),
            Gasto(CategoriaTransparencia.Estrutura,    "Areia higiênica",                       45.00m, new DateTime(2026, 11, 28), comprovante, "img/transparencia/estrutura2.png"),
            Gasto(CategoriaTransparencia.Estrutura,    "Cama para gatos",                       99.90m, new DateTime(2026, 11, 15), comprovante, "img/transparencia/estrutura3.png"),
            Gasto(CategoriaTransparencia.Estrutura,    "Potes de alimentação e bebedouros",     24.90m, new DateTime(2026, 12, 1),  null,        "img/transparencia/estrutura4.png"),

            // Outros
            Gasto(CategoriaTransparencia.Outros,       "Toalhas umedecidas",                    29.90m, new DateTime(2026, 11, 2),  comprovante, "img/transparencia/outros1.png")
        );

        await context.SaveChangesAsync();
    }

    private static Transparencia Gasto(CategoriaTransparencia categoria, string titulo, decimal valor,
        DateTime data, string comprovante = null, string imagem = null)
    {
        return new Transparencia
        {
            Categoria = categoria,
            Titulo = titulo,
            Valor = valor,
            Data = data,
            Comprovante = comprovante,
            Imagem = imagem
        };
    }

    // Remove os acentos de um texto (Amêndoa -> Amendoa). Usado para achar o nome e para montar o nome do arquivo da foto.
    private static string SemAcento(string texto) =>
        new string((texto ?? string.Empty).Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());

    private static Animal Novo(string nome, EspecieAnimal especie, SexoAnimal sexo,
        FaixaEtariaAnimal faixa, string idade, string cor, int mesesNoResgate, StatusAnimal status, string historia,
        bool antipulgas, bool vermifugado, bool vacinado, bool castrado,
        ResultadoFiv? fiv, ResultadoFelv? felv, int qtdFotos = 2)
    {
        var ehGato = especie == EspecieAnimal.Gato;

        // Só mês e ano importam: guarda sempre o dia 1 do mês de chegada (calculado a partir de hoje)
        var hoje = DateTime.Today;
        var dataChegada = new DateTime(hoje.Year, hoje.Month, 1).AddMonths(-mesesNoResgate);

        var animal = new Animal
        {
            Nome = nome,
            Especie = especie,
            Sexo = sexo,
            Porte = PorteAnimal.Pequeno,
            FaixaEtaria = faixa,
            IdadeEstimada = idade,
            Cor = cor,
            Status = status,
            Historia = historia,

            AntipulgasOk = antipulgas,
            VermifugadoOk = vermifugado,
            VacinadoOk = vacinado,
            CastradoOk = castrado,
            DataChegada = dataChegada,

            // FIV/FeLV só para gatos; resultado null = ainda não testado
            FivTestado = ehGato && fiv.HasValue,
            ResultadoFiv = ehGato ? fiv : null,
            FelvTestado = ehGato && felv.HasValue,
            ResultadoFelv = ehGato ? felv : null,

            Fotos = new List<AnimalFoto>()
        };

        // Fotos: img/adocoes/nomedoanimal1.png (capa) e nomedoanimal2.png, se houver (minúsculo e sem acento: Amêndoa -> amendoa1.png).
        // Salvar os arquivos em wwwroot/img/adocoes/
        var semAcento = SemAcento(nome);
        var baseArquivo = semAcento.Replace(" ", "").ToLowerInvariant();
        for (var i = 1; i <= qtdFotos; i++)
            animal.Fotos.Add(new AnimalFoto { Foto = $"img/adocoes/{baseArquivo}{i}.png", Capa = i == 1 });

        return animal;
    }
}