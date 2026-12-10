document.addEventListener('DOMContentLoaded', function () {
    const teclasNavegacao = [
        'Backspace', 'Delete', 'Tab', 'Escape', 'Enter',
        'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Home', 'End'
    ];

    function bloquearTeclasInteiro(event) {
        if (teclasNavegacao.includes(event.key) || event.ctrlKey || event.metaKey) {
            return;
        }
        if (!/^[0-9]$/.test(event.key)) {
            event.preventDefault();
        }
    }

    function filtrarInteiro(input, maximo) {
        let valor = input.value.replace(/[^0-9]/g, '');
        if (maximo !== null && valor !== '' && parseInt(valor, 10) > maximo) {
            valor = maximo.toString();
        }
        input.value = valor;
    }

    function bloquearTeclasPreco(event, input) {
        if (teclasNavegacao.includes(event.key) || event.ctrlKey || event.metaKey) {
            return;
        }
        if (event.key === ',' || event.key === '.') {
            const inicio = input.selectionStart ?? 0;
            const fim = input.selectionEnd ?? 0;
            const textoRestante = input.value.slice(0, inicio) + input.value.slice(fim);
            if (/[.,]/.test(textoRestante)) {
                event.preventDefault();
            }
            return;
        }
        if (!/^[0-9]$/.test(event.key)) {
            event.preventDefault();
        }
    }

    function filtrarPreco(input) {
        let valor = input.value.replace(/[^0-9.,]/g, '');
        const matchSeparador = valor.match(/[.,]/);
        if (matchSeparador) {
            const idx = matchSeparador.index;
            const sep = matchSeparador[0];
            const parteInteira = valor.slice(0, idx).replace(/[.,]/g, '');
            const parteDecimal = valor.slice(idx + 1).replace(/[.,]/g, '').slice(0, 2);
            valor = (parteInteira || '0') + sep + parteDecimal;
        }
        input.value = valor;
    }

    function prepararEnvioPreco(form, separadorServidor) {
        const campoVisivel = form.querySelector('.js-input-preco');
        const campoOculto = form.querySelector('input[name="preco"]');
        if (!campoVisivel || !campoOculto) {
            return false;
        }
        let valor = campoVisivel.value.trim();
        if (!valor) {
            return false;
        }
        if (valor.endsWith(',') || valor.endsWith('.')) {
            valor = valor.slice(0, -1);
        }
        campoOculto.value = valor.replace(/[.,]/g, separadorServidor);
        return true;
    }

    document.querySelectorAll('.js-alternar-form').forEach(function (botao) {
        botao.addEventListener('click', function (event) {
            event.preventDefault();
            const formAbrir = document.getElementById(botao.dataset.abrir);
            const formFechar = document.getElementById(botao.dataset.fechar);
            if (formFechar) {
                formFechar.classList.add('d-none');
            }
            if (formAbrir) {
                formAbrir.classList.toggle('d-none');
            }
        });
    });

    document.querySelectorAll('.js-submit-ao-alterar').forEach(function (elemento) {
        elemento.addEventListener('change', function () {
            if (elemento.form) {
                elemento.form.submit();
            }
        });
    });

    document.querySelectorAll('.js-select-sinal').forEach(function (select) {
        select.addEventListener('change', function () {
            const form = select.form;
            if (!form) {
                return;
            }
            const campoPercentual = form.querySelector('input[name="percentualSinal"]');
            if (select.value !== 'NENHUM' && campoPercentual && parseFloat(campoPercentual.value || '0') <= 0) {
                campoPercentual.value = select.dataset.percentualPadrao || '50';
            }
            form.submit();
        });
    });

    document.querySelectorAll('.js-input-inteiro').forEach(function (input) {
        input.addEventListener('keydown', bloquearTeclasInteiro);
        input.addEventListener('input', function () {
            const maximo = input.dataset.maximo ? parseInt(input.dataset.maximo, 10) : null;
            filtrarInteiro(input, maximo);
        });
    });

    document.querySelectorAll('.js-input-preco').forEach(function (input) {
        input.addEventListener('keydown', function (event) {
            bloquearTeclasPreco(event, input);
        });
        input.addEventListener('input', function () {
            filtrarPreco(input);
        });
    });

    document.querySelectorAll('.js-form-preco').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            const separadorServidor = form.dataset.separadorServidor || ',';
            if (!prepararEnvioPreco(form, separadorServidor)) {
                event.preventDefault();
            }
        });
    });
});