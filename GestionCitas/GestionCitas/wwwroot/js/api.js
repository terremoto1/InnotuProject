/* Cliente de la API REST. Es el único sitio donde viven las URLs. */
const Api = (() => {
    const BASE = ''; // Si la API estuviera en otro dominio: 'https://servidor/'

    async function req(method, url, body) {
        const response = await fetch(BASE + url, {
            method,
            headers: body !== undefined ? { 'Content-Type': 'application/json' } : {},
            body: body !== undefined ? JSON.stringify(body) : undefined
        });

        let data = null;
        try {
            data = await response.json();
        } catch {
            // 204 sin contenido.
        }

        if (!response.ok) {
            const mensaje = data?.error
                || (response.status === 401
                    ? 'Inicia sesión para continuar.'
                    : response.status === 403
                        ? 'No tienes permiso para hacer esto.'
                        : 'No se pudo completar la acción. Inténtalo de nuevo.');
            throw new Error(mensaje);
        }
        return data;
    }

    return {
        // Trámites
        tramites: (todos = false) => req(
            'GET',
            '/api/tramites' + (todos ? '?todos=true' : '')
        ),
        crearTramite: tramite => req(
            'POST',
            '/api/tramites', tramite),
        editarTramite: (id, tramite) => req('PUT', `/api/tramites/${id}`, tramite),
        borrarTramite: id => req('DELETE', `/api/tramites/${id}`),
        // Horarios
        rangos: fecha => req('GET', `/api/horarios/${fecha}`),
        guardarRangos: (fecha, rangos) => req(
            'PUT',
            `/api/horarios/${fecha}`,
            rangos
        ),
        dias: (year, month, duracionMinutos = 1) => req(
            'GET',
            `/api/horarios/disponibilidad?year=${year}&month=${month}&duracionMinutos=${duracionMinutos}`
        ),
        // Citas
        slots: (fecha, tramiteId) => req(
            'GET',
            `/api/citas/disponibilidad?fecha=${fecha}&tramiteId=${tramiteId}`
        ),
        reservar: cita => req('POST', '/api/citas', cita),
        misCitas: () => req('GET', '/api/citas/mias'),
        citas: fecha => req(
            'GET',
            '/api/citas' + (fecha ? `?fecha=${fecha}` : '')
        ),
        cancelar: id => req('DELETE', `/api/citas/${id}`),
        // Registro de eventos (admin)
        eventos: tipo => req('GET', '/api/eventos' + (tipo ? `?tipo=${encodeURIComponent(tipo)}` : '')),
        tiposEvento: () => req('GET', '/api/eventos/tipos')
    };
})();
