// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("form").forEach(function (form) {
        form.addEventListener("submit", function () {
            var cpf = form.querySelector('[name="Cpf"], [name$=".Cpf"]');
            var telefone = form.querySelector('[name="Telefone"], [name$=".Telefone"]');

            if (cpf) {
                cpf.value = cpf.value.replace(/\D/g, "");
            }

            if (telefone) {
                var valor = telefone.value.trim();

                if (valor.startsWith("+55")) {
                    valor = valor.substring(3);
                }

                telefone.value = valor.replace(/\D/g, "");
            }
        }, true);
    });
});
