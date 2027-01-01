const notice = document.querySelector('#notice');
const state = document.querySelector('#cache');
const update = document.querySelector('#update');
const clear = document.querySelector('#clear');
let pending = false;
const network = () => {
  notice.textContent = navigator.onLine ? (pending ? 'New version available. Open Offline access below to update.' : '') : 'Offline · Saved records may be out of date. External sources require a connection.';
};
network();
addEventListener('online', network);
addEventListener('offline', network);
const failed = () => { state.textContent = 'Unable to refresh. Saved records may be out of date.'; };
async function enable() {
  let controlled = Boolean(navigator.serviceWorker.controller);
  navigator.serviceWorker.addEventListener('controllerchange', () => {
    if (controlled && navigator.serviceWorker.controller) location.reload();
    controlled = Boolean(navigator.serviceWorker.controller);
  });
  const current = await navigator.serviceWorker.getRegistration('/');
  const registration = current ?? await navigator.serviceWorker.register('/sw.js', { updateViaCache: 'none' });
  const offer = () => {
    state.textContent = 'New catalogue available.';
    pending = true;
    network();
    update.textContent = 'Apply update';
  };
  const observe = worker => {
    if (!worker) return;
    const changed = () => {
      if (worker.state === 'installed' && registration.active) offer();
      if (worker.state === 'redundant') failed();
    };
    worker.addEventListener('statechange', changed);
    changed();
  };
  registration.onupdatefound = () => observe(registration.installing);
  observe(registration.installing);
  if (registration.waiting) offer();
  update.onclick = async () => {
    try {
      if (registration.waiting) {
        registration.waiting.postMessage('apply');
      } else {
        await registration.update();
        state.textContent = registration.installing ? 'Downloading…' : 'No update found.';
      }
    } catch { failed(); }
  };
  clear.onclick = async () => {
    try {
      await registration.unregister();
      await Promise.all((await caches.keys()).filter(k=>k.startsWith('wzc-public-')).map(k=>caches.delete(k)));
      pending = false;
      network();
      localStorage.setItem('wzc-disabled','yes');
      state.textContent = 'Offline storage cleared. Reload when connected.';
      update.textContent = 'Enable offline access';
      update.onclick = resume;
      clear.disabled = true;
    } catch { state.textContent = 'Unable to clear offline storage. Try Clear offline data again.'; }
  };
  if (!registration.active) await navigator.serviceWorker.ready;
  if (!registration.waiting && !clear.disabled) state.textContent = 'Catalogue saved for offline use.';
}
function resume() {
  localStorage.removeItem('wzc-disabled');
  location.reload();
}
try {
  if (localStorage.getItem('wzc-disabled')) {
    update.textContent = 'Enable offline access';
    update.onclick = resume;
    clear.disabled = true;
  } else enable().catch(failed);
} catch { failed(); }
