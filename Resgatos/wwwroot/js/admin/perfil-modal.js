// Modal "Meu perfil" (Areas/Admin/Views/Shared/_ModalPerfil.cshtml), aberto pela caixa do usuário na sidebar.
//   1. Foto: adicionar/trocar (envia assim que a pessoa escolhe o arquivo) e remover (sem avisos, a foto muda na hora).
//   2. Nome e e-mail: "Editar" troca o texto por um campo; salva ou cancela.
//   3. Senha: "Alterar" abre o formulário com a senha atual e a nova (as regras ficam verdes enquanto a pessoa digita).
//   Tudo confere os campos antes de enviar (mesmas regras do PerfilController) e envia por fetch;
//   os erros do servidor aparecem nos campos e, no sucesso, o modal e a sidebar são atualizados sem recarregar a página.
(function () {
    "use strict";

    var modal = document.getElementById("modal-perfil");
    var botaoAbrir = document.getElementById("perfil-abrir");
    if (!modal || !botaoAbrir) return;

    var TIPOS_FOTO = ["image/jpeg", "image/png", "image/webp"];
    var TAMANHO_MAXIMO = parseInt(modal.getAttribute("data-max-bytes"), 10) || 5 * 1024 * 1024;
    var EMAIL_MAXIMO = 150;
    var SENHA_MINIMA = 8;
    var SENHA_MAXIMA = 100;

    function $(id) { return document.getElementById(id); }

    var token = modal.querySelector('input[name="__RequestVerificationToken"]');
    var aviso = $("perfil-aviso");
    var timerAviso = null;

    // Foto
    var avatarModal = $("perfil-avatar");
    var campoFoto = $("perfil-foto-input");
    var botaoEscolherFoto = $("perfil-foto-escolher");
    var botaoRemoverFoto = $("perfil-foto-remover");
    var erroFoto = $("perfil-foto-erro");

    // Nome
    var linhaNome = $("perfil-nome-ver");
    var botaoEditarNome = $("perfil-nome-editar");
    var formNome = $("perfil-nome-form");
    var campoNome = $("perfil-nome-input");

    // E-mail
    var linhaEmail = $("perfil-email-ver");
    var textoEmail = $("perfil-email-texto");
    var botaoEditarEmail = $("perfil-email-editar");
    var formEmail = $("perfil-email-form");
    var campoEmail = $("perfil-email-input");

    // Senha
    var linhaSenha = $("perfil-senha-ver");
    var botaoEditarSenha = $("perfil-senha-editar");
    var formSenha = $("perfil-senha-form");
    var campoSenhaAtual = $("perfil-senha-atual");
    var campoSenhaNova = $("perfil-senha-nova");
    var regras = {
        tamanho: modal.querySelector('[data-regra="tamanho"]'),
        mistura: modal.querySelector('[data-regra="mistura"]')
    };

    // Sidebar (a caixa do usuário)
    var avatarSidebar = document.querySelector(".sidebar-user [data-perfil-avatar]");
    var emailSidebar = document.querySelector(".sidebar-user [data-perfil-email]");
    var nomeSidebar = document.querySelector(".sidebar-user [data-perfil-nome]");

    /* ============ Auxiliares ============ */
    function nomeAtual() {
        return $("perfil-nome-texto").textContent.trim();
    }

    function emailAtual() {
        return textoEmail.textContent.trim().toLowerCase();
    }

    function mostrarAviso(tipo, texto) {
        clearTimeout(timerAviso);
        aviso.className = "perfil-aviso " + (tipo === "sucesso" ? "is-sucesso" : "is-erro");
        aviso.querySelector("i").className = tipo === "sucesso" ? "fa-solid fa-circle-check" : "fa-solid fa-circle-exclamation";
        aviso.querySelector("span").textContent = texto;
        aviso.hidden = false;

        if (tipo === "sucesso") {
            timerAviso = setTimeout(esconderAviso, 5000);
        }
    }

    function esconderAviso() {
        clearTimeout(timerAviso);
        aviso.hidden = true;
    }

    // Mostra (ou limpa, com texto vazio) o erro de um campo do formulário
    function erroDoCampo(form, nome, texto) {
        var bloco = form.querySelector('[data-campo="' + nome + '"]');
        if (!bloco) return;
        bloco.classList.toggle("has-error", !!texto);
        bloco.querySelector(".field-error").textContent = texto || "";
    }

    function limparErros(form) {
        form.querySelectorAll("[data-campo]").forEach(function (bloco) {
            bloco.classList.remove("has-error");
            bloco.querySelector(".field-error").textContent = "";
        });
    }

    function mostrarErrosDoServidor(form, dados) {
        var erros = dados.erros || {};
        var primeiro = null;

        Object.keys(erros).forEach(function (nome) {
            erroDoCampo(form, nome, erros[nome]);
            if (!primeiro) primeiro = form.querySelector('[data-campo="' + nome + '"] input');
        });

        if (primeiro) primeiro.focus();
        else if (dados.mensagem) mostrarAviso("erro", dados.mensagem);
    }

    // Envia por POST (com o token antifalsificação) e sempre devolve um objeto { ok, ... }
    function enviar(url, dados) {
        dados.append("__RequestVerificationToken", token.value);

        return fetch(url, {
            method: "POST",
            body: dados,
            credentials: "same-origin",
            headers: { "Accept": "application/json" }
        })
            .then(function (resposta) { return resposta.json(); })
            .catch(function () {
                return { ok: false, mensagem: "Não foi possível salvar agora. Atualize a página e tente de novo." };
            });
    }

    function ocupado(botao, textoOcupado, emAndamento) {
        if (emAndamento) {
            botao.setAttribute("data-texto", botao.textContent);
            botao.textContent = textoOcupado;
            botao.disabled = true;
        } else {
            botao.textContent = botao.getAttribute("data-texto") || botao.textContent;
            botao.disabled = false;
        }
    }

    /* ============ Abrir e fechar ============ */
    function abrir() {
        // No celular a sidebar fica aberta por cima da página: fecha para o modal não ficar "atrás" dela
        document.body.classList.remove("sidebar-open");
        var menu = $("admin-menu-toggle");
        if (menu) menu.setAttribute("aria-expanded", "false");

        redefinir();
        document.documentElement.classList.add("modal-aberto");
        modal.showModal();
    }

    function redefinir() {
        esconderAviso();
        erroFoto.textContent = "";
        sairModoNome();
        sairModoEmail();
        sairModoSenha();
    }

    botaoAbrir.addEventListener("click", abrir);

    modal.querySelector("[data-perfil-fechar]").addEventListener("click", function () { modal.close(); });

    // Clicar no fundo escurecido (fora da caixa) fecha, mas só se o clique começou E terminou no fundo
    // (assim um botão que some ou muda de lugar no meio do clique nunca fecha o modal sem querer)
    var comecouNoFundo = false;
    modal.addEventListener("mousedown", function (evento) {
        comecouNoFundo = evento.target === modal;
    });
    modal.addEventListener("click", function (evento) {
        if (evento.target === modal && comecouNoFundo) modal.close();
        comecouNoFundo = false;
    });

    // Vale para o X, Esc e clique no fundo
    modal.addEventListener("close", function () {
        document.documentElement.classList.remove("modal-aberto");
        redefinir();
        botaoAbrir.focus();
    });

    /* ============ Avatar (modal + sidebar) ============ */
    function pintarAvatar(avatar, urlFoto) {
        if (!avatar) return;
        var img = avatar.querySelector(".avatar-img");
        var inicial = avatar.querySelector(".avatar-inicial");

        if (urlFoto) {
            img.src = urlFoto;
            img.hidden = false;
            inicial.hidden = true;
        } else {
            img.removeAttribute("src");
            img.hidden = true;
            inicial.hidden = false;
        }
    }

    function atualizarFoto(urlFoto) {
        pintarAvatar(avatarModal, urlFoto);
        pintarAvatar(avatarSidebar, urlFoto);
        botaoEscolherFoto.querySelector("span").textContent = urlFoto ? "Trocar foto" : "Adicionar foto";
        botaoRemoverFoto.hidden = !urlFoto;
    }

    // Atualiza o nome em todos os lugares (título do modal, linha do nome, sidebar) e a inicial do avatar sem foto
    function atualizarNome(nome) {
        modal.querySelectorAll("[data-perfil-nome]").forEach(function (el) { el.textContent = nome; });
        if (nomeSidebar) nomeSidebar.textContent = nome;
        campoNome.value = nome;

        var inicial = nome.charAt(0).toUpperCase();
        document.querySelectorAll("[data-perfil-avatar] .avatar-inicial").forEach(function (el) { el.textContent = inicial; });
    }

    function atualizarEmail(email) {
        textoEmail.textContent = email;
        campoEmail.value = email;
        if (emailSidebar) emailSidebar.textContent = email;
    }

    /* ============ 1. Foto ============ */
    // Enquanto a foto está sendo enviada/removida, uma flag impede cliques repetidos. Os botões NÃO são
    // desabilitados: desabilitar o botão que está com o foco faz o foco se perder dentro do modal.
    var fotoEmEnvio = false;

    function iniciarEnvioFoto() {
        fotoEmEnvio = true;
        avatarModal.classList.add("is-enviando");
    }

    function terminarEnvioFoto() {
        fotoEmEnvio = false;
        avatarModal.classList.remove("is-enviando");
        campoFoto.value = "";
    }

    // Se o botão "Remover foto" vai sumir, o foco passa antes para o botão de escolher a foto
    function atualizarFotoMantendoFoco(urlFoto) {
        if (document.activeElement === botaoRemoverFoto && !urlFoto) botaoEscolherFoto.focus();
        atualizarFoto(urlFoto);
    }

    botaoEscolherFoto.addEventListener("click", function () {
        if (fotoEmEnvio) return;
        esconderAviso();
        campoFoto.click();
    });

    campoFoto.addEventListener("change", function () {
        var arquivo = campoFoto.files && campoFoto.files[0];
        if (!arquivo || fotoEmEnvio) return;

        erroFoto.textContent = "";

        // Mesmas regras do servidor (o servidor ainda confere o conteúdo real do arquivo)
        if (TIPOS_FOTO.indexOf(arquivo.type) === -1) {
            erroFoto.textContent = "\"" + arquivo.name + "\": precisa ser uma imagem JPG, PNG ou WebP.";
            campoFoto.value = "";
            return;
        }
        if (arquivo.size > TAMANHO_MAXIMO) {
            erroFoto.textContent = "\"" + arquivo.name + "\": passa de 5 MB.";
            campoFoto.value = "";
            return;
        }

        var dados = new FormData();
        dados.append("Foto", arquivo);

        iniciarEnvioFoto();
        enviar(modal.getAttribute("data-url-foto"), dados).then(function (resposta) {
            terminarEnvioFoto();

            if (resposta.ok) {
                atualizarFotoMantendoFoco(resposta.foto);
            } else if (resposta.erros && resposta.erros.Foto) {
                erroFoto.textContent = resposta.erros.Foto;
            } else {
                mostrarAviso("erro", resposta.mensagem);
            }
        });
    });

    botaoRemoverFoto.addEventListener("click", function (evento) {
        evento.preventDefault();
        evento.stopPropagation();
        if (fotoEmEnvio) return;

        esconderAviso();
        erroFoto.textContent = "";

        iniciarEnvioFoto();
        enviar(modal.getAttribute("data-url-remover-foto"), new FormData()).then(function (resposta) {
            terminarEnvioFoto();

            if (resposta.ok) {
                atualizarFotoMantendoFoco(null);
            } else {
                mostrarAviso("erro", resposta.mensagem || "Não foi possível remover a foto.");
            }
        });
    });

    /* ============ 2. Nome ============ */
    function entrarModoNome() {
        sairModoEmail();
        sairModoSenha();
        esconderAviso();
        limparErros(formNome);
        campoNome.value = nomeAtual();
        linhaNome.hidden = true;
        formNome.hidden = false;
        campoNome.focus();
        campoNome.select();
    }

    function sairModoNome() {
        formNome.hidden = true;
        linhaNome.hidden = false;
        limparErros(formNome);
        campoNome.value = nomeAtual();
    }

    function validarNome(valor) {
        valor = valor.trim().replace(/\s+/g, " ");

        if (!valor) return "Informe o nome.";
        if (valor.length < 2) return "O nome precisa ter pelo menos 2 caracteres.";
        if (valor.length > 150) return "O nome pode ter no máximo 150 caracteres.";
        if (!/\p{L}/u.test(valor)) return "Informe um nome válido.";
        if (valor === nomeAtual()) return "Este já é o seu nome atual.";
        return "";
    }

    botaoEditarNome.addEventListener("click", entrarModoNome);

    modal.querySelector('[data-perfil-cancelar="nome"]').addEventListener("click", function () {
        sairModoNome();
        botaoEditarNome.focus();
    });

    campoNome.addEventListener("input", function () { erroDoCampo(formNome, "Nome", ""); });

    formNome.addEventListener("submit", function (evento) {
        evento.preventDefault();

        var erro = validarNome(campoNome.value);
        erroDoCampo(formNome, "Nome", erro);
        if (erro) { campoNome.focus(); return; }

        var botao = formNome.querySelector('button[type="submit"]');
        var dados = new FormData();
        dados.append("Nome", campoNome.value);

        ocupado(botao, "Salvando...", true);
        enviar(formNome.getAttribute("action"), dados).then(function (resposta) {
            ocupado(botao, "", false);

            if (resposta.ok) {
                atualizarNome(resposta.nome);
                sairModoNome();
                botaoEditarNome.focus();
                mostrarAviso("sucesso", resposta.mensagem);
            } else {
                mostrarErrosDoServidor(formNome, resposta);
            }
        });
    });

    /* ============ 3. E-mail ============ */
    function entrarModoEmail() {
        sairModoNome();
        sairModoSenha();
        esconderAviso();
        limparErros(formEmail);
        campoEmail.value = textoEmail.textContent.trim();
        linhaEmail.hidden = true;
        formEmail.hidden = false;
        campoEmail.focus();
        campoEmail.select();
    }

    function sairModoEmail() {
        formEmail.hidden = true;
        linhaEmail.hidden = false;
        limparErros(formEmail);
        campoEmail.value = textoEmail.textContent.trim();
    }

    function validarEmail(valor) {
        valor = valor.trim().toLowerCase();

        if (!valor) return "Informe o e-mail.";
        if (valor.length > EMAIL_MAXIMO) return "O e-mail pode ter no máximo " + EMAIL_MAXIMO + " caracteres.";
        if (!/^[^\s@]+@[^\s@.]+(\.[^\s@.]+)+$/.test(valor)) return "Informe um e-mail válido.";
        if (valor === emailAtual()) return "Este já é o seu e-mail atual.";
        return "";
    }

    botaoEditarEmail.addEventListener("click", entrarModoEmail);

    modal.querySelector('[data-perfil-cancelar="email"]').addEventListener("click", function () {
        sairModoEmail();
        botaoEditarEmail.focus();
    });

    campoEmail.addEventListener("input", function () { erroDoCampo(formEmail, "Email", ""); });

    formEmail.addEventListener("submit", function (evento) {
        evento.preventDefault();

        var erro = validarEmail(campoEmail.value);
        erroDoCampo(formEmail, "Email", erro);
        if (erro) { campoEmail.focus(); return; }

        var botao = formEmail.querySelector('button[type="submit"]');
        var dados = new FormData();
        dados.append("Email", campoEmail.value.trim());

        ocupado(botao, "Salvando...", true);
        enviar(formEmail.getAttribute("action"), dados).then(function (resposta) {
            ocupado(botao, "", false);

            if (resposta.ok) {
                atualizarEmail(resposta.email);
                sairModoEmail();
                botaoEditarEmail.focus();
                mostrarAviso("sucesso", resposta.mensagem);
            } else {
                mostrarErrosDoServidor(formEmail, resposta);
            }
        });
    });

    /* ============ 4. Senha ============ */
    function entrarModoSenha() {
        sairModoNome();
        sairModoEmail();
        esconderAviso();
        limparErros(formSenha);
        linhaSenha.hidden = true;
        formSenha.hidden = false;
        atualizarRegras();
        campoSenhaAtual.focus();
    }

    function sairModoSenha() {
        formSenha.hidden = true;
        linhaSenha.hidden = false;
        formSenha.reset();
        limparErros(formSenha);
        atualizarRegras();

        // Os campos voltam a esconder a senha
        formSenha.querySelectorAll("[data-perfil-olho]").forEach(function (olho) {
            mostrarSenha(olho, false);
        });
    }

    function temLetraENumero(senha) {
        return /\p{L}/u.test(senha) && /\p{Nd}/u.test(senha);
    }

    function validarSenhaAtual(atual) {
        return atual ? "" : "Informe a senha atual.";
    }

    function validarNovaSenha(nova, atual) {
        if (!nova) return "Informe a nova senha.";
        if (nova.length < SENHA_MINIMA) return "A nova senha precisa ter pelo menos " + SENHA_MINIMA + " caracteres.";
        if (nova.length > SENHA_MAXIMA) return "A nova senha pode ter no máximo " + SENHA_MAXIMA + " caracteres.";
        if (!temLetraENumero(nova)) return "A nova senha precisa ter pelo menos uma letra e um número.";
        if (nova === atual) return "A nova senha deve ser diferente da atual.";
        return "";
    }

    // As duas regras ficam verdes (com um check) conforme a pessoa digita
    function atualizarRegras() {
        var nova = campoSenhaNova.value;
        regras.tamanho.classList.toggle("is-ok", nova.length >= SENHA_MINIMA);
        regras.mistura.classList.toggle("is-ok", temLetraENumero(nova));
    }

    function mostrarSenha(botaoOlho, mostrar) {
        var campo = $(botaoOlho.getAttribute("data-perfil-olho"));
        campo.type = mostrar ? "text" : "password";
        botaoOlho.querySelector("i").className = mostrar ? "fa-solid fa-eye-slash" : "fa-solid fa-eye";
        botaoOlho.setAttribute("aria-pressed", mostrar ? "true" : "false");
        botaoOlho.setAttribute("aria-label", mostrar ? "Ocultar senha" : "Mostrar senha");
    }

    formSenha.querySelectorAll("[data-perfil-olho]").forEach(function (olho) {
        olho.addEventListener("click", function () {
            var campo = $(olho.getAttribute("data-perfil-olho"));
            mostrarSenha(olho, campo.type === "password");
            campo.focus();
        });
    });

    botaoEditarSenha.addEventListener("click", entrarModoSenha);

    modal.querySelector('[data-perfil-cancelar="senha"]').addEventListener("click", function () {
        sairModoSenha();
        botaoEditarSenha.focus();
    });

    campoSenhaAtual.addEventListener("input", function () { erroDoCampo(formSenha, "SenhaAtual", ""); });
    campoSenhaNova.addEventListener("input", function () {
        erroDoCampo(formSenha, "NovaSenha", "");
        atualizarRegras();
    });

    formSenha.addEventListener("submit", function (evento) {
        evento.preventDefault();

        var atual = campoSenhaAtual.value;
        var nova = campoSenhaNova.value;

        var erroAtual = validarSenhaAtual(atual);
        var erroNova = validarNovaSenha(nova, atual);
        erroDoCampo(formSenha, "SenhaAtual", erroAtual);
        erroDoCampo(formSenha, "NovaSenha", erroNova);

        if (erroAtual) { campoSenhaAtual.focus(); return; }
        if (erroNova) { campoSenhaNova.focus(); return; }

        var botao = formSenha.querySelector('button[type="submit"]');
        var dados = new FormData();
        dados.append("SenhaAtual", atual);
        dados.append("NovaSenha", nova);

        ocupado(botao, "Salvando...", true);
        enviar(formSenha.getAttribute("action"), dados).then(function (resposta) {
            ocupado(botao, "", false);

            if (resposta.ok) {
                sairModoSenha();
                botaoEditarSenha.focus();
                mostrarAviso("sucesso", resposta.mensagem);
            } else {
                mostrarErrosDoServidor(formSenha, resposta);
            }
        });
    });
})();
