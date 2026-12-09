/* Listado de citas: "Mis citas" (data-modo="mias") y administración (data-modo="admin"). */
(() => {
    const admin = document.getElementById('citas').dataset.modo === 'admin';
    const body = document.getElementById('citasBody');
    const vacio = document.getElementById('citasVacio');
    const filtro = document.getElementById('filtroFecha');
    const nDate = new Date();
    const hoy = `${nDate.getFullYear()}-${String(nDate.getMonth() + 1).padStart(2, '0')}-${String(nDate.getDate()).padStart(2, '0')}`;
    const largo = k => new Date(k + 'T12:00').toLocaleDateString('es-ES', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });

    function pintar(lista) {
        vacio.classList.toggle('d-none', lista.length > 0);
        body.innerHTML = lista.map(c => `
            <tr>
                <td class="text-capitalize">${largo(c.fecha)}</td>
                <td>${c.hora}–${c.horaFin}</td><td>${UI.esc(c.tramite)}</td>
                ${admin ? `<td>${UI.esc(c.nombre)}</td><td>${UI.esc(c.email)}</td>` : ''}
                <td class="text-end">${admin || c.fecha >= hoy ? `<button class="btn btn-sm btn-outline-danger" data-id="${c.id}">Cancelar</button>` : ''}</td>
            </tr>`).join('');
    }

    async function cargar() {
        try { pintar(admin ? await Api.citas(filtro.value) : await Api.misCitas()); }
        catch (e) { UI.toast(e.message, 'danger'); }
    }

    body.addEventListener('click', async e => {
        const b = e.target.closest('button[data-id]');
        if (!b || !await UI.confirm('Cancelar cita', '¿Seguro que quieres cancelar esta cita?', 'Sí, cancelar')) return;
        try {
            await Api.cancelar(b.dataset.id);
            UI.toast('Cita cancelada', 'danger');
            cargar();
        }
        catch (err) {
            UI.toast(err.message, 'danger');
        }
    });
    if (filtro) filtro.addEventListener('change', cargar);
    cargar();
})();
