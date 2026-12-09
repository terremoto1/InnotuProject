/* Registro de eventos (solo administradores). */
(() => {
    const sel = document.getElementById('filtroTipo');
    const body = document.getElementById('evBody');
    const vacio = document.getElementById('evVacio');

    async function cargar() {
        try {
            const l = await Api.eventos(sel.value);
            vacio.classList.toggle('d-none', l.length > 0);
            body.innerHTML = l.map(e => `
                <tr>
                    <td class="text-nowrap">${new Date(e.fechaUtc).toLocaleString('es-ES')}</td>
                    <td><span class="chip text-bg-secondary">${UI.esc(e.tipo)}</span></td>
                    <td>${UI.esc(e.usuarioEmail || '—')}</td>
                    <td class="text-nowrap">${UI.esc(e.ip || '-')}</td>
                    <td>${UI.esc(e.detalle || '-')}</td>
                </tr>`).join('');
        } catch (err) {
            UI.toast(err.message, 'danger');
        }
    }

    sel.addEventListener('change', cargar);
    (async () => {
        try {
            (await Api.tiposEvento()).forEach(t => sel.add(new Option(t, t)));
        } catch {
            /* el listado funciona igualmente */
        }
        cargar();
    })();
})();
