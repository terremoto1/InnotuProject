/* Utilidades de interfaz con Bootstrap: avisos (toasts) y modal de confirmación. */
const UI = {
  esc: s => String(s ?? '').replace(/[&<>"']/g, character => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;'
  }[character])),

  /** Aviso temporal. tipo: success | danger | warning | info */
  toast(msg, tipo = 'success') {
    const el = document.createElement('div');
    el.className = `toast align-items-center text-bg-${tipo} border-0`;
    el.setAttribute('role', 'alert');
    el.innerHTML = `
      <div class="d-flex">
        <div class="toast-body"></div>
        <button type="button"
                class="btn-close btn-close-white me-2 m-auto"
                data-bs-dismiss="toast"
                aria-label="Cerrar"></button>
      </div>`;
    el.querySelector('.toast-body').textContent = msg;
    document.getElementById('toasts').appendChild(el);
    el.addEventListener('hidden.bs.toast', () => el.remove());
    new bootstrap.Toast(el, { delay: 2000 }).show();
  },

  /** Modal de confirmación. Devuelve una promesa con true/false. */
  confirm(titulo, mensaje, textoOk = 'Aceptar') {
    return new Promise(resolve => {
      const el = document.getElementById('confirmModal');
      const modal = bootstrap.Modal.getOrCreateInstance(el);
      let ok = false;
      document.getElementById('confirmTitle').textContent = titulo;
      document.getElementById('confirmBody').textContent = mensaje;
      const btn = document.getElementById('confirmOk');
      btn.textContent = textoOk;
      btn.onclick = () => {
        ok = true;
        modal.hide();
      };
      el.addEventListener('hidden.bs.modal', () => resolve(ok), { once: true });
      modal.show();
    });
  }
};
