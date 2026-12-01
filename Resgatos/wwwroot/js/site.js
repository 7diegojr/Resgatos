// JavaScript comum a todas as páginas públicas.
//
// - Resgatos.mostrarAviso(mensagem, tipo): aviso rápido no canto da tela (igual ao do painel). tipo = "sucesso" (padrão) ou "erro".
// - Resgatos.copiarTexto(texto): copia para a área de transferência. Devolve uma Promise com true/false.
// - Qualquer elemento com data-copiar="texto" copia esse texto ao ser clicado e mostra o aviso
//   (data-copiar-aviso = mensagem do aviso).
(function () {
    "use strict";

    var Resgatos = (window.Resgatos = window.Resgatos || {});
    var TEMPO_AVISO = 4000; // some sozinho depois de 4 segundos

    // ---------- Aviso rápido ----------
    var area = null;

    function areaDeAvisos() {
        if (!area) {
            // Região "viva": leitores de tela anunciam os avisos que aparecem aqui dentro
            area = document.createElement("div");
            area.className = "site-toast-area";
            area.setAttribute("aria-live", "polite");
            document.body.appendChild(area);
        }
        return area;
    }

    function fecharAviso(aviso) {
        if (!aviso.parentNode) return;
        aviso.classList.add("is-saindo");
        setTimeout(function () { aviso.remove(); }, 300);
    }

    Resgatos.mostrarAviso = function (mensagem, tipo) {
        var erro = tipo === "erro";
        var contador = areaDeAvisos();

        // Um aviso de cada vez: clicar de novo troca o aviso em vez de empilhar
        contador.innerHTML = "";

        var aviso = document.createElement("div");
        aviso.className = "site-toast" + (erro ? " site-toast-erro" : "");

        var icone = document.createElement("i");
        icone.className = "fa-solid " + (erro ? "fa-circle-exclamation" : "fa-circle-check");
        icone.setAttribute("aria-hidden", "true");

        var texto = document.createElement("span");
        texto.textContent = mensagem; // textContent: nunca interpreta HTML

        var fechar = document.createElement("button");
        fechar.type = "button";
        fechar.className = "site-toast-fechar";
        fechar.setAttribute("aria-label", "Fechar aviso");
        fechar.innerHTML = '<i class="fa-solid fa-xmark" aria-hidden="true"></i>';
        fechar.addEventListener("click", function () { fecharAviso(aviso); });

        aviso.appendChild(icone);
        aviso.appendChild(texto);
        aviso.appendChild(fechar);
        contador.appendChild(aviso);

        setTimeout(function () { fecharAviso(aviso); }, TEMPO_AVISO);
    };

    // ---------- Copiar ----------
    // Plano B para quando o site não está em HTTPS/localhost (a API moderna exige contexto seguro)
    function copiarComTextarea(texto) {
        var anterior = document.activeElement;
        var campo = document.createElement("textarea");
        campo.value = texto;
        campo.setAttribute("readonly", "");
        campo.style.position = "fixed";
        campo.style.opacity = "0";
        document.body.appendChild(campo);
        campo.select();

        var copiou = false;
        try { copiou = document.execCommand("copy"); } catch (e) { copiou = false; }

        document.body.removeChild(campo);
        if (anterior && typeof anterior.focus === "function") anterior.focus(); // devolve o foco
        return copiou;
    }

    Resgatos.copiarTexto = function (texto) {
        if (navigator.clipboard && window.isSecureContext) {
            return navigator.clipboard.writeText(texto).then(
                function () { return true; },
                function () { return copiarComTextarea(texto); }
            );
        }
        return Promise.resolve(copiarComTextarea(texto));
    };

    document.addEventListener("click", function (evento) {
        var alvo = evento.target.closest("[data-copiar]");
        if (!alvo) return;

        evento.preventDefault();
        Resgatos.copiarTexto(alvo.getAttribute("data-copiar")).then(function (copiou) {
            if (copiou) {
                Resgatos.mostrarAviso(alvo.getAttribute("data-copiar-aviso") || "Copiado!");
            } else {
                Resgatos.mostrarAviso("Não foi possível copiar. Tente selecionar o texto e copiar manualmente.", "erro");
            }
        });
    });
})();
