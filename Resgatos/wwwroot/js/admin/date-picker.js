// Seletor de data próprio do painel (mesmo visual das caixas de seleção).
// Todo <input type="date"> do admin é trocado automaticamente por ele: não precisa mudar nada no HTML.
// O <input> original continua na página, escondido: é ele que vai no formulário (valor sempre "aaaa-mm-dd"),
// que dispara "input" e "change" e que o resto do código lê e grava (campo.value, campo.max...).
// Para manter o calendário nativo em algum caso, use <input type="date" data-native>.
(function () {
    "use strict";

    var MESES = ["janeiro", "fevereiro", "março", "abril", "maio", "junho",
        "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];
    var MESES_CURTOS = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];
    var DIAS_SEMANA = ["D", "S", "T", "Q", "Q", "S", "S"];

    var contador = 0;
    var descritorValor = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, "value");

    // ---------- Datas (sempre no horário local, sem fuso) ----------
    function dois(n) { return (n < 10 ? "0" : "") + n; }

    function paraIso(d) { return d.getFullYear() + "-" + dois(d.getMonth() + 1) + "-" + dois(d.getDate()); }

    function deIso(texto) {
        var partes = /^(\d{4})-(\d{2})-(\d{2})$/.exec(texto || "");
        if (!partes) return null;
        var d = new Date(parseInt(partes[1], 10), parseInt(partes[2], 10) - 1, parseInt(partes[3], 10));
        return isNaN(d.getTime()) ? null : d;
    }

    function paraBr(d) { return dois(d.getDate()) + "/" + dois(d.getMonth() + 1) + "/" + d.getFullYear(); }

    function semHora(d) { return new Date(d.getFullYear(), d.getMonth(), d.getDate()); }

    function mesmoDia(a, b) {
        return a && b && a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();
    }

    function somarDias(d, n) { return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n); }

    function somarMeses(d, n) {
        // Dia 31 + 1 mês não pode "pular" para o mês seguinte: usa o último dia do mês de destino
        var alvo = new Date(d.getFullYear(), d.getMonth() + n, 1);
        var ultimo = new Date(alvo.getFullYear(), alvo.getMonth() + 1, 0).getDate();
        return new Date(alvo.getFullYear(), alvo.getMonth(), Math.min(d.getDate(), ultimo));
    }

    function criar(tag, classe, texto) {
        var el = document.createElement(tag);
        if (classe) el.className = classe;
        if (texto) el.textContent = texto;
        return el;
    }

    function botao(classe, texto, rotulo) {
        var b = criar("button", classe, texto);
        b.type = "button";
        b.tabIndex = -1;                      // o foco fica na caixa; o teclado é tratado nela
        if (rotulo) b.setAttribute("aria-label", rotulo);
        return b;
    }

    function melhorar(input) {
        if (input.hasAttribute("data-native") || input.closest(".form-select-wrapper")) return;

        contador++;
        var base = "dp" + contador;

        var wrapper = criar("div", "form-select-wrapper date-wrapper");

        var gatilho = criar("div", "form-select-trigger date-trigger");
        gatilho.tabIndex = 0;
        gatilho.setAttribute("role", "combobox");
        gatilho.setAttribute("aria-haspopup", "dialog");
        gatilho.setAttribute("aria-expanded", "false");

        var valorTexto = criar("span", "form-select-value");
        valorTexto.id = base + "-value";
        var icone = criar("i", "fa-regular fa-calendar date-icone");
        icone.setAttribute("aria-hidden", "true");
        gatilho.appendChild(valorTexto);
        gatilho.appendChild(icone);

        var popup = criar("div", "date-popup");
        popup.id = base + "-popup";
        popup.setAttribute("role", "dialog");
        gatilho.setAttribute("aria-controls", popup.id);

        // Rótulo: clicar nele foca a caixa nova, não o input escondido
        var rotulo = input.id ? document.querySelector('label[for="' + input.id + '"]') : null;
        if (rotulo) {
            if (!rotulo.id) rotulo.id = base + "-label";
            gatilho.setAttribute("aria-labelledby", rotulo.id + " " + valorTexto.id);
            popup.setAttribute("aria-labelledby", rotulo.id);
            rotulo.addEventListener("click", function (evento) {
                evento.preventDefault();
                gatilho.focus();
            });
        }

        // Troca o input pelo conjunto novo; o input vai para dentro, escondido
        input.parentNode.insertBefore(wrapper, input);
        wrapper.appendChild(gatilho);
        wrapper.appendChild(popup);
        wrapper.appendChild(input);
        input.classList.add("visually-hidden");
        input.tabIndex = -1;
        input.setAttribute("aria-hidden", "true");

        var visao = "dias";          // "dias" ou "meses"
        var mesExibido = new Date(); // mês que o calendário mostra (dia 1)
        mesExibido = new Date(mesExibido.getFullYear(), mesExibido.getMonth(), 1);
        var anoExibido = mesExibido.getFullYear();   // ano mostrado na visão de meses
        var ativo = null;            // dia destacado pelo teclado
        var pendente = null;         // dia clicado, ainda não confirmado (só vai para o campo ao apertar em Confirmar)

        function escolhida() { return deIso(descritorValor.get.call(input)); }
        function minima() { return deIso(input.min); }
        function maxima() { return deIso(input.max); }

        function foraDoLimite(d) {
            var min = minima(), max = maxima();
            return (min && d < min) || (max && d > max);
        }

        function aberto() { return wrapper.classList.contains("is-open"); }

        // Mostra no gatilho a data escolhida (ou o texto de "vazio")
        function sincronizar() {
            var d = escolhida();
            valorTexto.textContent = d ? paraBr(d) : "Selecione a data";
            valorTexto.classList.toggle("is-placeholder", !d);
        }

        // ---------- Desenho ----------
        function desenharDias() {
            popup.innerHTML = "";

            var topo = criar("div", "date-topo");
            var anterior = botao("date-nav", "", "Mês anterior");
            anterior.innerHTML = '<i class="fa-solid fa-chevron-left" aria-hidden="true"></i>';
            var titulo = botao("date-titulo", MESES[mesExibido.getMonth()] + " de " + mesExibido.getFullYear(), "Escolher mês e ano");
            var proximo = botao("date-nav", "", "Próximo mês");
            proximo.innerHTML = '<i class="fa-solid fa-chevron-right" aria-hidden="true"></i>';
            topo.appendChild(anterior);
            topo.appendChild(titulo);
            topo.appendChild(proximo);
            popup.appendChild(topo);

            anterior.addEventListener("click", function () { mesExibido = somarMeses(mesExibido, -1); desenhar(); });
            proximo.addEventListener("click", function () { mesExibido = somarMeses(mesExibido, 1); desenhar(); });
            titulo.addEventListener("click", function () { anoExibido = mesExibido.getFullYear(); visao = "meses"; desenhar(); });

            var semana = criar("div", "date-semana");
            semana.setAttribute("aria-hidden", "true");
            DIAS_SEMANA.forEach(function (letra) { semana.appendChild(criar("span", "", letra)); });
            popup.appendChild(semana);

            var grade = criar("div", "date-dias");
            grade.setAttribute("role", "grid");
            popup.appendChild(grade);

            // 6 semanas completas, começando no domingo da semana do dia 1
            var primeiro = new Date(mesExibido.getFullYear(), mesExibido.getMonth(), 1);
            var inicio = somarDias(primeiro, -primeiro.getDay());
            var hoje = semHora(new Date());
            var marcada = pendente;

            for (var i = 0; i < 42; i++) {
                var dia = somarDias(inicio, i);
                // Dias de outros meses não aparecem: fica só o espaço vazio para manter a grade alinhada
                if (dia.getMonth() !== mesExibido.getMonth()) {
                    var vazio = criar("span", "date-vazio");
                    vazio.setAttribute("aria-hidden", "true");
                    grade.appendChild(vazio);
                    continue;
                }
                var b = botao("date-dia", String(dia.getDate()));
                b.id = base + "-d" + paraIso(dia);
                b.setAttribute("aria-label", dia.getDate() + " de " + MESES[dia.getMonth()] + " de " + dia.getFullYear());
                if (mesmoDia(dia, hoje)) b.classList.add("is-hoje");
                if (mesmoDia(dia, marcada)) { b.classList.add("is-escolhido"); b.setAttribute("aria-selected", "true"); }
                if (mesmoDia(dia, ativo)) b.classList.add("is-active");
                if (foraDoLimite(dia)) b.disabled = true;
                b.setAttribute("data-iso", paraIso(dia));
                grade.appendChild(b);
            }

            // Clicar num dia só o marca; quem grava no campo e fecha é o botão Confirmar
            grade.addEventListener("click", function (evento) {
                var alvo = evento.target.closest(".date-dia");
                if (alvo && !alvo.disabled) marcar(deIso(alvo.getAttribute("data-iso")));
            });

            var rodape = criar("div", "date-rodape");
            var botaoHoje = botao("date-acao", "Hoje");
            var confirmar = botao("date-acao date-confirmar", "Confirmar");
            botaoHoje.disabled = foraDoLimite(hoje);
            confirmar.disabled = !pendente;
            rodape.appendChild(botaoHoje);
            rodape.appendChild(confirmar);
            popup.appendChild(rodape);

            // Hoje também só marca (e mostra o mês de hoje); o calendário continua aberto
            botaoHoje.addEventListener("click", function () { if (!botaoHoje.disabled) marcar(hoje); });
            confirmar.addEventListener("click", function () { if (pendente) escolher(pendente); });
        }

        function desenharMeses() {
            popup.innerHTML = "";

            var topo = criar("div", "date-topo");
            var anterior = botao("date-nav", "", "Ano anterior");
            anterior.innerHTML = '<i class="fa-solid fa-chevron-left" aria-hidden="true"></i>';
            var titulo = botao("date-titulo", String(anoExibido), "Voltar para os dias");
            var proximo = botao("date-nav", "", "Próximo ano");
            proximo.innerHTML = '<i class="fa-solid fa-chevron-right" aria-hidden="true"></i>';
            topo.appendChild(anterior);
            topo.appendChild(titulo);
            topo.appendChild(proximo);
            popup.appendChild(topo);

            anterior.addEventListener("click", function () { anoExibido--; desenhar(); });
            proximo.addEventListener("click", function () { anoExibido++; desenhar(); });
            titulo.addEventListener("click", function () { visao = "dias"; desenhar(); });

            var grade = criar("div", "date-meses");
            popup.appendChild(grade);

            var marcada = pendente;
            var hoje = new Date();
            var min = minima(), max = maxima();

            MESES_CURTOS.forEach(function (nome, indice) {
                var b = botao("date-mes", nome);
                b.setAttribute("aria-label", MESES[indice] + " de " + anoExibido);
                if (marcada && marcada.getFullYear() === anoExibido && marcada.getMonth() === indice) b.classList.add("is-escolhido");
                if (hoje.getFullYear() === anoExibido && hoje.getMonth() === indice) b.classList.add("is-hoje");

                // Mês inteiro fora do limite: desabilitado
                var primeiroDia = new Date(anoExibido, indice, 1);
                var ultimoDia = new Date(anoExibido, indice + 1, 0);
                if ((min && ultimoDia < min) || (max && primeiroDia > max)) b.disabled = true;

                b.addEventListener("click", function () {
                    mesExibido = new Date(anoExibido, indice, 1);
                    visao = "dias";
                    desenhar();
                });
                grade.appendChild(b);
            });
        }

        // Marca um dia (sem gravar no campo) e mostra o mês dele
        function marcar(data) {
            pendente = data;
            ativo = data;
            mesExibido = new Date(data.getFullYear(), data.getMonth(), 1);
            visao = "dias";
            desenhar();
        }

        function desenhar() {
            if (visao === "meses") desenharMeses(); else desenharDias();
        }

        // ---------- Abrir / fechar / escolher ----------
        function abrir() {
            var atual = escolhida();
            var base0 = atual || semHora(new Date());
            mesExibido = new Date(base0.getFullYear(), base0.getMonth(), 1);
            ativo = atual || null;
            pendente = atual || null;
            visao = "dias";
            desenhar();

            // Se não cabe embaixo, abre para cima (quando há espaço lá)
            popup.classList.remove("abre-acima");
            wrapper.classList.add("is-open");
            gatilho.setAttribute("aria-expanded", "true");
            var caixa = popup.getBoundingClientRect();
            var gat = gatilho.getBoundingClientRect();
            if (caixa.bottom > window.innerHeight - 8 && gat.top > caixa.height + 16) popup.classList.add("abre-acima");
        }

        function fechar() {
            wrapper.classList.remove("is-open");
            gatilho.setAttribute("aria-expanded", "false");
            gatilho.removeAttribute("aria-activedescendant");
            ativo = null;
            pendente = null;
        }

        // Grava no input e avisa o resto da página (validação, limpar erro...)
        function escolher(data) {
            var novo = data ? paraIso(data) : "";
            var mudou = descritorValor.get.call(input) !== novo;
            descritorValor.set.call(input, novo);
            sincronizar();
            fechar();
            if (mudou) {
                input.dispatchEvent(new Event("input", { bubbles: true }));
                input.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }

        // O resto do código faz campo.value = "..." e campo.focus(): os dois passam a atualizar/focar a caixa nova
        Object.defineProperty(input, "value", {
            configurable: true,
            get: function () { return descritorValor.get.call(input); },
            set: function (v) { descritorValor.set.call(input, v); sincronizar(); }
        });
        input.focus = function (opcoes) { gatilho.focus(opcoes); };

        // ---------- Mouse ----------
        gatilho.addEventListener("click", function () {
            if (aberto()) fechar(); else abrir();
        });

        // O mousedown não deixa o foco sair da caixa ao clicar dentro do calendário
        popup.addEventListener("mousedown", function (evento) { evento.preventDefault(); });

        document.addEventListener("click", function (evento) {
            // composedPath: ao trocar de mês o botão clicado já saiu da página (o calendário é redesenhado),
            // então wrapper.contains(alvo) daria falso e fecharia a caixa sem querer
            var caminho = evento.composedPath ? evento.composedPath() : [];
            if (caminho.indexOf(wrapper) === -1 && !wrapper.contains(evento.target)) fechar();
        });

        // ---------- Teclado (o foco fica na caixa; as setas movem o dia destacado) ----------
        function moverAtivo(novo) {
            ativo = novo;
            if (novo.getFullYear() !== mesExibido.getFullYear() || novo.getMonth() !== mesExibido.getMonth()) {
                mesExibido = new Date(novo.getFullYear(), novo.getMonth(), 1);
            }
            visao = "dias";
            desenhar();
            var celula = document.getElementById(base + "-d" + paraIso(novo));
            if (celula) gatilho.setAttribute("aria-activedescendant", celula.id);
        }

        gatilho.addEventListener("keydown", function (evento) {
            var tecla = evento.key;

            if (!aberto()) {
                if (tecla === "Enter" || tecla === " " || tecla === "ArrowDown") {
                    evento.preventDefault();
                    abrir();
                    moverAtivo(ativo || semHora(new Date()));
                }
                return;
            }

            var ref = ativo || escolhida() || semHora(new Date());
            switch (tecla) {
                case "ArrowLeft": evento.preventDefault(); moverAtivo(somarDias(ref, -1)); break;
                case "ArrowRight": evento.preventDefault(); moverAtivo(somarDias(ref, 1)); break;
                case "ArrowUp": evento.preventDefault(); moverAtivo(somarDias(ref, -7)); break;
                case "ArrowDown": evento.preventDefault(); moverAtivo(somarDias(ref, 7)); break;
                case "PageUp": evento.preventDefault(); moverAtivo(somarMeses(ref, -1)); break;
                case "PageDown": evento.preventDefault(); moverAtivo(somarMeses(ref, 1)); break;
                case "Home": evento.preventDefault(); moverAtivo(somarDias(ref, -ref.getDay())); break;
                case "End": evento.preventDefault(); moverAtivo(somarDias(ref, 6 - ref.getDay())); break;
                case "Enter":
                case " ":
                    evento.preventDefault();
                    // Enter confirma o dia destacado
                    if (ativo && !foraDoLimite(ativo)) escolher(ativo); else fechar();
                    break;
                case "Escape":
                    evento.preventDefault();
                    // Dentro de um <dialog>, o Esc só fecha o calendário (não o modal inteiro)
                    evento.stopPropagation();
                    fechar();
                    break;
                case "Tab":
                    fechar();
                    break;
            }
        });

        // Se o valor mudar por fora (formulário resetado, JS que preenche), a caixa acompanha
        input.addEventListener("change", sincronizar);
        if (input.form) input.form.addEventListener("reset", function () { setTimeout(sincronizar, 0); });

        sincronizar();
    }

    Array.prototype.forEach.call(document.querySelectorAll('input[type="date"]'), melhorar);
})();
