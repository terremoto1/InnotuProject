/* Administración de trámites: tabla + modal de Bootstrap, todo contra /api/tramites. */
(() => {
    const $ = id => document.getElementById(id);
    const modal = bootstrap.Modal.getOrCreateInstance($('tramiteModal'));
    let lista = [];

    function pintar() {
        $('trBody').innerHTML = lista.map(t => `
        <tr>
              <td>${UI.esc(t.nombre)}
                <div class="small text-body-secondary">${UI.esc(t.descripcion)}</div>
              </td>
              <td>${t.duracionMinutos} min</td>
              <td>${t.activo ? '<span class="badge text-bg-success">Activo</span>' : '<span class="badge text-bg-secondary">Inactivo</span>'}</td>
              <td class="text-end text-nowrap">
                <button class="btn btn-sm btn-outline-secondary" data-edit="${t.id}">Editar</button>
                <button class="btn btn-sm btn-outline-danger" data-del="${t.id}">Eliminar</button>
              </td>
        </tr>`).join('');
    }

    async function cargar() {
        try {
            lista = await Api.tramites(true);
            pintar();
        } catch (e) {
            UI.toast(e.message, 'danger');
        }
    }

    function abrir(t) {
        $('trForm').reset();
        $('trError').classList.add('d-none');
        $('trId').value = t ? t.id : '';
        $('trTitulo').textContent = t ? 'Editar trámite' : 'Nuevo trámite';
        if (t) {
            $('trNombre').value = t.nombre;
            $('trDescripcion').value = t.descripcion;
            $('trDuracion').value = t.duracionMinutos;
            $('trActivo').checked = t.activo;
        }
        modal.show();
    }

    $('btnNuevo').addEventListener('click', () => abrir());

    $('trBody').addEventListener('click', async e => {
        const ed = e.target.closest('[data-edit]'), del = e.target.closest('[data-del]');
        if (ed) abrir(lista.find(t => t.id == ed.dataset.edit));
        if (del && await UI.confirm('Eliminar trámite', 'Si el trámite ya tiene citas se desactivará en lugar de borrarse. ¿Continuar?', 'Eliminar')) {
            try {
                await Api.borrarTramite(del.dataset.del);
                UI.toast('Trámite eliminado', 'danger');
                cargar();
            }
            catch (err) {
                UI.toast(err.message, 'danger');
            }
        }
    });

    $('trForm').addEventListener('submit', async e => {
        e.preventDefault();
        const datos = {
            nombre: $('trNombre').value,
            descripcion: $('trDescripcion').value,
            duracionMinutos: +$('trDuracion').value,
            activo: $('trActivo').checked
        };
        try {
            const id = $('trId').value;
            await (id ? Api.editarTramite(id, datos) : Api.crearTramite(datos));
            modal.hide();
            UI.toast('Trámite guardado', 'success');
            cargar();
        } catch (err) {
            $('trError').textContent = err.message;
            $('trError').classList.remove('d-none');
        }
    });

    cargar();
})();
