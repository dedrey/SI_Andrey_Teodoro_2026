window.atalhosTeclado = (function () {
    const registros = {};
    let proximo = 0;

    return {
        registrar: function (tecla, referencia) {
            const id = ++proximo;
            registros[id] = function (e) {
                if (e.key !== tecla) return;
                e.preventDefault();
                referencia.invokeMethodAsync('AtalhoPressionado', tecla);
            };
            document.addEventListener('keydown', registros[id]);
            return id;
        },
        remover: function (id) {
            if (!registros[id]) return;
            document.removeEventListener('keydown', registros[id]);
            delete registros[id];
        }
    };
})();
