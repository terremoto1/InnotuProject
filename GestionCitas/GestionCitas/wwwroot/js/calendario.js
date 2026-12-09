/* Pantalla principal: trámite → día → hora → reserva. Usa Bootstrap y la API REST (api.js). */
(() => {
    const pad = n => String(n).padStart(2, '0');
    const key = (y, m, d) => `${y}-${pad(m)}-${pad(d)}`;
    const toMin = t => { const [h, m] = t.split(':').map(Number); return h * 60 + m; };
    const toTime = n => `${pad(Math.floor(n / 60))}:${pad(n % 60)}`;
    const makeSlots = rs => [...new Set(rs.flatMap(r => { const o = []; for (let t = toMin(r.from); t + r.step <= toMin(r.to); t += r.step) o.push(toTime(t)); return o; }))].sort();
    const esc = UI.esc;
    const now = new Date();
    const today = key(now.getFullYear(), now.getMonth() + 1, now.getDate());
    const longDate = k => new Date(k + 'T12:00').toLocaleDateString('es-ES', { weekday: 'long', day: 'numeric', month: 'long' });

    const S = {
        step: 'tramites',
        tramites: [],
        tramite: null,
        y: now.getFullYear(),
        m: now.getMonth() + 1,
        avail: [],
        sel: null,
        ranges: [],
        slots: [],
        pick: null,
        admin: false,
        done: null
    };
    const app = document.getElementById('app');
    const modalEl = document.getElementById('reservaModal');
    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    const $ = id => document.getElementById(id);

    /* ---------- vistas ---------- */
    const viewTramites = () => !S.tramites.length
        ? '<div class="alert alert-info">No hay trámites disponibles ahora mismo.</div>'
        : `<h3>¿Qué trámite necesitas?</h3>
           <p class="text-body-secondary mb-4">Elige uno para ver los días y horas disponibles.</p>
           <div class="row row-cols-1 row-cols-md-2 row-cols-lg-3 g-3">${S.tramites.map(t => `
             <div class="col">
                <button type="button" class="card tramite-card h-100 w-100 text-start" data-a="tramite" data-id="${t.id}">
                    <div class="card-body">
                        <span class="chip">${t.duracionMinutos} min</span>
                        <h6 class="mt-2 mb-1">${esc(t.nombre)}</h6>
                        <p class="mb-0 text-body-secondary small">${esc(t.descripcion)}</p>
                    </div>
                </button>
            </div>`).join('')}</div>`;

    function viewCalendar() {
        const first = new Date(S.y, S.m - 1, 1), lead = (first.getDay() + 6) % 7, n = new Date(S.y, S.m, 0).getDate();
        const title = first.toLocaleDateString('es-ES', { month: 'long', year: 'numeric' });
        let cells = ['L', 'M', 'X', 'J', 'V', 'S', 'D'].map(d => `<div class="dow">${d}</div>`).join('') + '<span></span>'.repeat(lead);
        for (let d = 1; d <= n; d++) {
            const k = key(S.y, S.m, d);
            cells += `<button type="button" class="day${S.avail.includes(k) ? ' has' : ''}${k === today ? ' today' : ''}${k === S.sel ? ' sel' : ''}" data-a="day" data-k="${k}" ${k < today && !S.admin ? 'disabled' : ''} aria-label="${d} de ${title}">${d}</button>`;
        }
        return `<div class="d-flex flex-wrap justify-content-between align-items-center mb-2">
        <button type="button" class="btn btn-link px-0" data-a="back">Cambiar de trámite</button>
        ${window.IS_ADMIN ? `<div class="form-check form-switch mb-0"><input class="form-check-input" type="checkbox" role="switch" id="adminSw" data-a="admin" ${S.admin ? 'checked' : ''}><label class="form-check-label" for="adminSw">Modo administrador</label></div>` : ''}
      </div>
      <h3>${esc(S.tramite.nombre)}</h3>
      <p class="text-body-secondary fst-italic mb-3">Descripción del trámite: ${esc(S.tramite.descripcion)}</p>
          <div class="row g-3">
            <div class="col-lg-7">
                <div class="card">
                    <div class="card-body">
                      <div class="d-flex justify-content-between align-items-center mb-3">
                        <button type="button" class="btn btn-outline-secondary btn-sm" data-a="prev" aria-label="Mes anterior">‹</button>
                        <strong class="text-capitalize">${title}</strong>
                        <button type="button" class="btn btn-outline-secondary btn-sm" data-a="next" aria-label="Mes siguiente">›</button>
                      </div>
                    <div class="cal-grid">${cells}</div>
                </div>
            </div>
         </div>
         <div class="col-lg-5"><div class="card"><div class="card-body">${viewDay()}</div></div></div>
      </div>`;
    }

    function viewDay() {
        if (!S.sel) return '<p class="text-body-secondary text-center my-4">Selecciona un día del calendario para ver las horas.</p>';
        const slots = S.slots;
        return `<h5 class="text-capitalize">${longDate(S.sel)}</h5><p class="small text-body-secondary mb-0">Este trámite dura ${S.tramite.duracionMinutos} minutos.</p>` +
            (slots.length
                ? `<div class="slots mt-3">${slots.map(s => `<button type="button" class="slot${S.pick === s.hora ? ' pick' : ''}" data-a="slot" data-t="${s.hora}" ${s.libre ? '' : 'disabled'}>${s.hora}</button>`).join('')}</div>`
                : `<p class="text-body-secondary my-4">No hay horas disponibles este día.${S.admin ? ' Añade una franja abajo.' : ' Prueba con otro día.'}</p>`) +
            (S.admin ? adminBox() : '');
    }

    const adminBox = () => `<hr><h6>Franjas horarias del día</h6>
    <p class="small text-body-secondary">Por defecto, tramos de 15 minutos.</p>
    ${S.ranges.map((r, i) => `<div class="row g-2 mb-2 align-items-center" data-i="${i}">
      <div class="col"><input type="time" class="form-control form-control-sm" value="${r.from}" data-f="from" aria-label="Desde"></div>
      <div class="col"><input type="time" class="form-control form-control-sm" value="${r.to}" data-f="to" aria-label="Hasta"></div>
      <div class="col"><select class="form-select form-select-sm" data-f="step" aria-label="Duración del tramo">${[5, 10, 15, 20, 30, 45, 60].map(s => `<option value="${s}" ${s === r.step ? 'selected' : ''}>${s} min</option>`).join('')}</select></div>
      <div class="col-auto"><button type="button" class="btn btn-sm btn-outline-danger" data-a="delr" data-i="${i}">Quitar</button></div></div>`).join('')}
    <div class="d-flex gap-2 mt-3"><button type="button" class="btn btn-outline-secondary btn-sm" data-a="addr">Añadir franja</button>
    <button type="button" class="btn btn-primary btn-sm" data-a="saver">Guardar horario</button></div>`;

    const viewDone = () => `<div class="card text-center"><div class="card-body py-5"><div class="check">✓</div>
    <h4>Cita reservada</h4>
    <p class="text-body-secondary">${esc(S.done.nombre)}, te esperamos el ${longDate(S.done.fecha)} a las ${S.done.hora}.<br>Trámite: ${esc(S.tramite.nombre)}</p>
    <button type="button" class="btn btn-primary" data-a="restart">Pedir otra cita</button></div></div>`;

    const render = () => {
        app.innerHTML = S.done ? viewDone() : S.step === 'tramites' ? viewTramites() : viewCalendar();
    };

    /* ---------- datos ---------- */
    const loadMonth = async () => { S.avail = await Api.dias(S.y, S.m, S.tramite.duracionMinutos).catch(() => []); };
    async function loadDay(k) {
        S.sel = k; S.pick = null;
        [S.ranges, S.slots] = await Promise.all([Api.rangos(k), Api.slots(k, S.tramite.id)]);
    }

    /* ---------- eventos ---------- */
    app.addEventListener('click', async e => {
        const b = e.target.closest('[data-a]'); if (!b) return;
        const a = b.dataset.a;
        try {
            if (a === 'admin') S.admin = !S.admin;
            else if (a === 'tramite') {
                S.tramite = S.tramites.find(t => t.id == b.dataset.id);
                S.step = 'cal';
                S.sel = null;
                await loadMonth();
            }
            else if (a === 'back') {
                S.step = 'tramites';
                S.sel = null;
            }
            else if (a === 'prev' || a === 'next') {
                S.m += a === 'next' ? 1 : -1;
                if (S.m < 1) { S.m = 12; S.y--; } if (S.m > 12) { S.m = 1; S.y++; }
                S.sel = null; await loadMonth();
            }
            else if (a === 'day') await loadDay(b.dataset.k);
            else if (a === 'slot') { S.pick = b.dataset.t; abrirReserva(); }
            else if (a === 'restart') { S.done = null; S.step = 'tramites'; S.sel = null; S.pick = null; }
            else if (a === 'addr') S.ranges.push({ from: '09:00', to: '14:00', step: 15 });
            else if (a === 'delr') S.ranges.splice(+b.dataset.i, 1);
            else if (a === 'saver') {
                if (S.ranges.some(r => !r.from || !r.to || toMin(r.from) >= toMin(r.to))) return UI.toast('Revisa las franjas: el inicio debe ser anterior al fin.', 'warning');
                const ord = [...S.ranges].sort((x, y) => toMin(x.from) - toMin(y.from));
                if (ord.some((r, i) => i && toMin(r.from) < toMin(ord[i - 1].to))) return UI.toast('Hay franjas que se solapan. Ajusta las horas.', 'warning');

                await Api.guardarRangos(S.sel, S.ranges);
                S.slots = await Api.slots(S.sel, S.tramite.id);

                await loadMonth();
                UI.toast('Horario guardado', 'success');
            }
        } catch (err) { UI.toast(err.message, 'danger'); }
        render();
    });

    app.addEventListener('change', e => {
        const row = e.target.closest('[data-i]'), f = e.target.dataset.f;
        if (row && f) { S.ranges[+row.dataset.i][f] = f === 'step' ? +e.target.value : e.target.value; render(); }
    });

    /* ---------- reserva (modal de Bootstrap) ---------- */
    function abrirReserva() {
        $('rsResumen').textContent = `${S.tramite.nombre} · ${longDate(S.sel)} · ${S.pick}`;
        $('rsError').classList.add('d-none');
        if (!$('rsNombre').value) $('rsNombre').value = window.USER_NAME || '';
        if (!$('rsEmail').value) $('rsEmail').value = window.USER_EMAIL || '';
        $('rsEmail').required = !window.IS_AUTHENTICATED;
        $('rsEmailOptional').classList.toggle('d-none', !window.IS_AUTHENTICATED);
        $('rsCancelHelp').classList.toggle('d-none', window.IS_AUTHENTICATED);
        modal.show();
    }
    modalEl.addEventListener('shown.bs.modal', () => $('rsNombre').focus());
    modalEl.addEventListener('hidden.bs.modal', () => { if (!S.done) { S.pick = null; render(); } });

    $('rsForm').addEventListener('submit', async e => {
        e.preventDefault();
        const cita = {
            fecha: S.sel,
            hora: S.pick,
            nombre: $('rsNombre').value.trim(),
            email: $('rsEmail').value.trim() || null,
            tramiteId: S.tramite.id
        };
        try {
            await Api.reservar(cita);
            S.done = cita;
            modal.hide();
            render();
            UI.toast('Cita reservada', 'success');
        } catch (err) {
            $('rsError').textContent = err.message;
            $('rsError').classList.remove('d-none');
            const pick = S.pick;   // refresca por si la hora acaba de ocuparse, sin perder la hora elegida
            loadDay(S.sel).then(() => { S.pick = pick; render(); }).catch(() => { });
        }
    });

    (async () => {
        try {
            S.tramites = await Api.tramites();
        } catch (err) {
            UI.toast(err.message, 'danger');
        }
        render();
    })();
})();
