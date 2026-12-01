// Copia a chave PIX ao clicar no botão do card de Doação por PIX e avisa que copiou.
// (Resgatos.copiarTexto e Resgatos.mostrarAviso vêm do site.js, carregado em todas as páginas.)
document.addEventListener("DOMContentLoaded", function () {
    var button = document.querySelector(".copy-pix");
    if (!button) return;

    button.addEventListener("click", function () {
        var key = document.querySelector(".pix-value strong").textContent.trim();

        Resgatos.copiarTexto(key).then(function (copiou) {
            if (copiou) {
                Resgatos.mostrarAviso("Chave PIX copiada!");
            } else {
                Resgatos.mostrarAviso("Não foi possível copiar a chave. Selecione e copie manualmente.", "erro");
            }
        });
    });
});
