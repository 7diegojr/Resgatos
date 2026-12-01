// Adoções: modal de detalhes do animal.
// Clicar num card busca o miolo do modal no servidor (HomeController.DetalhesAnimal) e SÓ DEPOIS abre
// o <dialog>: assim ele aparece sempre já pronto, sem tela de "carregando".
// O <dialog> aberto com showModal() cuida do fundo travado, do foco preso e do Esc; aqui só fazemos
// o que ele não faz: travar a rolagem, buscar o conteúdo e a galeria.
document.addEventListener("DOMContentLoaded", function () {
    var modal = document.getElementById("animal-modal");
    var conteudo = document.getElementById("animal-modal-conteudo");
    if (!modal || !conteudo || typeof modal.showModal !== "function") return;

    var raiz = document.documentElement;
    var numeroDoPedido = 0;   // só o pedido mais recente abre o modal (cliques seguidos em cards diferentes)
    var guardados = {};       // endereço -> { quando, promessa }: detalhes já buscados
    var VALIDADE = 30000;     // 30 s: depois disso busca de novo, para não mostrar dado velho

    // ---------- Busca dos detalhes ----------
    // Também é chamada ao passar o mouse (ou tocar) no card: quando a pessoa clica, o conteúdo
    // normalmente já chegou e o modal abre na hora.
    function buscar(url) {
        var guardado = guardados[url];
        if (guardado && Date.now() - guardado.quando < VALIDADE) return guardado.promessa;

        var promessa = fetch(url).then(function (resposta) {
            if (resposta.status === 404) throw new Error("nao-encontrado");
            if (!resposta.ok) throw new Error("Resposta " + resposta.status);
            return resposta.text();
        });

        guardados[url] = { quando: Date.now(), promessa: promessa };
        promessa.catch(function () { delete guardados[url]; }); // erro não fica guardado
        return promessa;
    }

    // ---------- Erro ----------
    function mostrarErro(titulo, texto) {
        conteudo.innerHTML =
            '<div class="animal-modal-status">' +
            '<i class="fa-solid fa-paw" aria-hidden="true"></i>' +
            "<h2>" + titulo + "</h2>" +
            "<p>" + texto + "</p>" +
            '<button type="button" class="animal-card-button" data-fechar-modal>' +
            '<i class="fa-solid fa-xmark" aria-hidden="true"></i><span>Fechar</span></button>' +
            "</div>";
    }

    // ---------- Abrir ----------
    function abrirModal() {
        if (modal.open) return;
        modal.showModal();
        raiz.classList.add("modal-aberto"); // trava a rolagem da página
    }

    function mostrar(html) {
        conteudo.innerHTML = html;
        conteudo.scrollTop = 0;
        abrirModal();

        // Já deixa as outras fotos carregando, para a troca pelas setas ser instantânea
        var galeria = conteudo.querySelector("[data-galeria]");
        if (galeria) fotosDa(galeria).forEach(function (endereco) { new Image().src = endereco; });
    }

    function abrir(url) {
        var meuPedido = ++numeroDoPedido;

        buscar(url)
            .then(function (html) {
                if (meuPedido !== numeroDoPedido) return; // a pessoa já clicou em outro card
                mostrar(html);
            })
            .catch(function (erro) {
                if (meuPedido !== numeroDoPedido) return;

                if (erro.message === "nao-encontrado") {
                    // Pode acontecer se o animal foi adotado enquanto a pessoa olhava a página
                    mostrarErro("Esse bichinho não está mais aqui",
                        "Ele pode já ter encontrado um lar! Veja os outros animais disponíveis.");
                } else {
                    mostrarErro("Não conseguimos carregar",
                        "Algo deu errado ao buscar os detalhes. Tente novamente em instantes.");
                }
                abrirModal();
            });
    }

    // ---------- Aberto por link (?abrir=ID), como o que vem dos cards da Home ----------
    // Tira o ?abrir= do endereço quando o modal fecha: assim, atualizar a página não o reabre.
    function limparAbrirDaUrl() {
        var parametros = new URLSearchParams(window.location.search);
        if (!parametros.has("abrir")) return;
        parametros.delete("abrir");
        var query = parametros.toString();
        history.replaceState(null, "", window.location.pathname + (query ? "?" + query : "") + window.location.hash);
    }

    // ---------- Fechar ----------
    // O evento "close" dispara de qualquer jeito que o modal fecha (Esc, botão X, clique fora)
    modal.addEventListener("close", function () {
        limparAbrirDaUrl();
        raiz.classList.remove("modal-aberto"); // destrava a rolagem
        conteudo.innerHTML = "";
    });

    // Clique no fundo escurecido: o clique "cai" no próprio <dialog> (o conteúdo ocupa toda a caixa,
    // então clicar dentro dela atinge sempre um elemento filho). Conferimos também onde o clique
    // COMEÇOU, para não fechar quando a pessoa seleciona um texto e solta o mouse do lado de fora.
    var cliqueComecouNoFundo = false;

    modal.addEventListener("mousedown", function (evento) {
        cliqueComecouNoFundo = evento.target === modal;
    });

    modal.addEventListener("click", function (evento) {
        if (evento.target === modal && cliqueComecouNoFundo) {
            modal.close();
            return;
        }
        if (evento.target.closest("[data-fechar-modal]")) modal.close();
    });

    // ---------- Abrir pelo card ----------
    // Delegação de evento: os cards são recriados a cada filtro, então o ouvinte fica no document
    document.addEventListener("click", function (evento) {
        var botao = evento.target.closest("[data-detalhes-url]");
        if (!botao) return;
        abrir(botao.getAttribute("data-detalhes-url"));
    });

    // Adianta a busca assim que o mouse chega no card, o foco chega nele ou o dedo encosta
    function adiantarBusca(evento) {
        var botao = evento.target.closest && evento.target.closest("[data-detalhes-url]");
        if (!botao) return;
        buscar(botao.getAttribute("data-detalhes-url")).catch(function () { /* o erro aparece no clique */ });
    }

    document.addEventListener("mouseover", adiantarBusca);
    document.addEventListener("focusin", adiantarBusca);
    document.addEventListener("touchstart", adiantarBusca, { passive: true });

    // ---------- Galeria de fotos ----------
    // Os endereços das fotos vêm em data-fotos (JSON) e o contador/ alt são montados aqui
    function fotosDa(galeria) {
        try {
            return JSON.parse(galeria.getAttribute("data-fotos") || "[]");
        } catch (e) {
            return [];
        }
    }

    function irParaFoto(galeria, indice) {
        var fotos = fotosDa(galeria);
        var total = fotos.length;
        if (total < 2) return;

        indice = (indice + total) % total; // dá a volta: depois da última vem a primeira

        var imagem = galeria.querySelector("[data-galeria-imagem]");
        imagem.src = fotos[indice];
        imagem.alt = "Foto " + (indice + 1) + " de " + galeria.getAttribute("data-nome");

        var contador = galeria.querySelector("[data-galeria-contador]");
        if (contador) contador.textContent = indice + 1 + " / " + total;

        galeria.setAttribute("data-indice", indice);
    }

    function indiceAtual(galeria) {
        return parseInt(galeria.getAttribute("data-indice"), 10) || 0;
    }

    conteudo.addEventListener("click", function (evento) {
        var galeria = evento.target.closest("[data-galeria]");
        if (!galeria) return;

        if (evento.target.closest("[data-foto-anterior]")) {
            irParaFoto(galeria, indiceAtual(galeria) - 1);
        } else if (evento.target.closest("[data-foto-proxima]")) {
            irParaFoto(galeria, indiceAtual(galeria) + 1);
        }
    });

    // Se a página foi aberta com ?abrir=ID, já abre o modal desse animal
    var base = modal.getAttribute("data-detalhes-base");
    var idParaAbrir = parseInt(new URLSearchParams(window.location.search).get("abrir"), 10);
    if (base && idParaAbrir > 0) abrir(base + "?id=" + idParaAbrir);

    // Setas do teclado também passam as fotos
    modal.addEventListener("keydown", function (evento) {
        if (evento.key !== "ArrowLeft" && evento.key !== "ArrowRight") return;

        var galeria = conteudo.querySelector("[data-galeria]");
        if (!galeria) return;

        irParaFoto(galeria, indiceAtual(galeria) + (evento.key === "ArrowRight" ? 1 : -1));
    });
});
