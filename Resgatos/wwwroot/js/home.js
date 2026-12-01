// Home: carrossel "Conheça nossos gatinhos".
// - Anda sozinho a cada poucos segundos e dá a volta (depois do último vem o primeiro).
// - Setas passam os cards manualmente.
// - Pausa enquanto o mouse está em cima do carrossel (e quando um card recebe foco pelo teclado).
// - Quantos cards aparecem de uma vez vem do CSS (--por-vista); se todos cabem, vira uma fileira parada.
document.addEventListener("DOMContentLoaded", function () {
    var carrossel = document.querySelector("[data-carrossel]");
    if (!carrossel) return;

    var janela = carrossel.querySelector("[data-carrossel-janela]");
    var faixa = carrossel.querySelector("[data-carrossel-faixa]");
    var botaoEsquerda = carrossel.querySelector("[data-carrossel-esquerda]");
    var botaoDireita = carrossel.querySelector("[data-carrossel-direita]");

    var INTERVALO = 4000; // tempo entre uma passada e outra (ms)

    var originais = Array.prototype.slice.call(faixa.children);
    var total = originais.length;

    var semMovimento = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    var indice = 0;        // posição do primeiro card visível
    var visiveis = 3;      // quantos cards aparecem de uma vez
    var passo = 0;         // largura de um card + espaço (px)
    var estatico = false;  // true quando todos os cards cabem na tela
    var animando = false;
    var mouseEmCima = false;
    var focoNoTeclado = false;
    var timer = null;
    var seguranca = null;

    function lerVisiveis() {
        return parseInt(getComputedStyle(carrossel).getPropertyValue("--por-vista"), 10) || 3;
    }

    function medir() {
        passo = faixa.children.length > 1 ? faixa.children[1].offsetLeft - faixa.children[0].offsetLeft : 0;
    }

    function posicionar(comTransicao) {
        faixa.style.transition = comTransicao ? "" : "none";
        faixa.style.transform = "translateX(" + (-indice * passo) + "px)";
        if (!comTransicao) faixa.getBoundingClientRect(); // força o navegador a aplicar sem animar
        atualizarFoco();
    }

    // Só os cards visíveis (e que não são cópias) entram na ordem do Tab
    function atualizarFoco() {
        Array.prototype.forEach.call(faixa.children, function (card, i) {
            var visivel = estatico || (i >= indice && i < indice + visiveis);
            card.toggleAttribute("inert", !visivel || card.hasAttribute("data-clone"));
        });
    }

    // Para dar a volta sem "pulo", cópias dos primeiros cards ficam no fim da faixa.
    // Ao chegar nelas, voltamos para o início sem animar (a tela fica idêntica).
    function montar() {
        Array.prototype.forEach.call(faixa.querySelectorAll("[data-clone]"), function (c) { c.remove(); });

        visiveis = lerVisiveis();
        estatico = total <= visiveis;
        carrossel.classList.toggle("is-estatico", estatico);

        if (!estatico) {
            for (var i = 0; i < visiveis; i++) {
                var copia = originais[i].cloneNode(true);
                copia.setAttribute("data-clone", "");
                copia.setAttribute("aria-hidden", "true");
                faixa.appendChild(copia);
            }
        }

        indice = estatico ? 0 : indice % total;
        animando = false;
        medir();
        posicionar(false);
    }

    function terminar() {
        if (!animando) return;
        animando = false;
        clearTimeout(seguranca);
        if (indice >= total) {   // chegou nas cópias: volta ao início sem animar
            indice = 0;
            posicionar(false);
        }
    }

    function andar(sentido) {
        if (estatico || animando) return;

        if (sentido < 0 && indice === 0) {   // voltar do primeiro: salta para as cópias e anda daí
            indice = total;
            posicionar(false);
        }

        indice += sentido;
        animando = true;
        posicionar(true);

        if (semMovimento) {
            terminar();
        } else {
            // Garantia: se o navegador não avisar o fim da animação (ex.: aba em segundo plano)
            clearTimeout(seguranca);
            seguranca = setTimeout(terminar, 900);
        }
    }

    faixa.addEventListener("transitionend", function (evento) {
        if (evento.target === faixa && evento.propertyName === "transform") terminar();
    });

    // ---------- Andar sozinho ----------
    function pausado() {
        return mouseEmCima || focoNoTeclado || document.hidden;
    }

    function parar() {
        clearInterval(timer);
        timer = null;
    }

    function iniciar() {
        parar();
        // Quem pede menos movimento no sistema não recebe o carrossel andando sozinho (as setas continuam)
        if (estatico || semMovimento || pausado()) return;
        timer = setInterval(function () { andar(1); }, INTERVALO);
    }

    carrossel.addEventListener("mouseenter", function () { mouseEmCima = true; parar(); });
    carrossel.addEventListener("mouseleave", function () { mouseEmCima = false; iniciar(); });

    // Foco só conta quando vem do teclado (clicar numa seta com o mouse não deve travar o carrossel)
    carrossel.addEventListener("focusin", function (evento) {
        if (evento.target.matches(":focus-visible")) { focoNoTeclado = true; parar(); }
    });
    carrossel.addEventListener("focusout", function () { focoNoTeclado = false; iniciar(); });

    document.addEventListener("visibilitychange", iniciar);

    // ---------- Setas ----------
    // A seta empurra os cards para o lado dela: a da esquerda leva os cards para a esquerda
    // (aparecem os próximos), a da direita leva os cards para a direita (voltam os anteriores).
    botaoEsquerda.addEventListener("click", function () { andar(1); iniciar(); });
    botaoDireita.addEventListener("click", function () { andar(-1); iniciar(); });

    // O navegador rola a janela sozinho quando um card escondido ganha foco: desfazemos
    janela.addEventListener("scroll", function () { janela.scrollLeft = 0; });

    // ---------- Tamanho da tela mudou ----------
    var redimensionando = null;
    window.addEventListener("resize", function () {
        clearTimeout(redimensionando);
        redimensionando = setTimeout(function () { montar(); iniciar(); }, 150);
    });

    montar();
    iniciar();
});
