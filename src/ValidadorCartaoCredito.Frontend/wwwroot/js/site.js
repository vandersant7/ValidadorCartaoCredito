(function () {
    "use strict";

    var input = document.getElementById("numero-cartao");
    var form = document.getElementById("form-validacao");
    var botao = document.getElementById("botao-validar");
    var resultado = document.getElementById("resultado");

    function formatar(valor) {
        var digitos = valor.replace(/\D/g, "").slice(0, 19);
        return digitos.replace(/(\d{4})(?=\d)/g, "$1 ");
    }

    if (input) {
        input.addEventListener("input", function () {
            input.value = formatar(input.value);
        });
    }

    document.querySelectorAll(".chip[data-numero]").forEach(function (chip) {
        chip.addEventListener("click", function () {
            if (!input) return;
            input.value = formatar(chip.getAttribute("data-numero"));
            input.focus();
        });
    });

    if (form && botao) {
        form.addEventListener("submit", function () {
            botao.disabled = true;
            botao.textContent = "Validando...";
        });
    }

    if (resultado) {
        resultado.focus({ preventScroll: false });
    }
})();
