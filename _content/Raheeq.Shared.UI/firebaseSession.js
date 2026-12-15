const key = 'raheeq-firebase-session-v1';
const pinKey = 'raheeq-firebase-owner-v1';
export function load() { return JSON.parse(localStorage.getItem(key) || 'null'); }
export function save(value) { if (value) localStorage.setItem(key, JSON.stringify(value)); else localStorage.removeItem(key); }
// Once a real ledger is attached, changing accounts must be an explicit migration, not a sign-in side effect.
export function pin(projectId, userId) {
  const value = JSON.stringify([projectId, userId]);
  const old = localStorage.getItem(pinKey);
  if (old && old !== value) return false;
  if (!old) localStorage.setItem(pinKey, value);
  return true;
}
const startKey = 'raheeq-firebase-autostart-v1';
export function wasStarted(projectId, userId) { return localStorage.getItem(startKey) === JSON.stringify([projectId, userId]); }
export function rememberStart(projectId, userId) {
  if (!pin(projectId, userId)) return false;
  localStorage.setItem(startKey, JSON.stringify([projectId, userId]));
  return true;
}
export function canSyncNow() { return !document.hidden && navigator.onLine; }
let resume, localChange, queued;
export function observe(reference) {
  stop();
  resume = () => { if (canSyncNow()) reference.invokeMethodAsync('SyncWhenForeground').catch(() => {}); };
  localChange = event => {
    if (event.detail !== 'orders') return;
    clearTimeout(queued);
    queued = setTimeout(resume, 500);
  };
  window.addEventListener('online', resume);
  document.addEventListener('visibilitychange', resume);
  window.addEventListener('raheeq-local-change', localChange);
}
export function stop() {
  clearTimeout(queued);
  if (!resume) return;
  window.removeEventListener('online', resume);
  document.removeEventListener('visibilitychange', resume);
  window.removeEventListener('raheeq-local-change', localChange);
  resume = localChange = null;
}
export function notifyOrdersChanged() { window.dispatchEvent(new Event('raheeq-cloud-orders-changed')); }
export function subscribeOrderUpdates(reference) {
  const listener = () => reference.invokeMethodAsync('RefreshFromCloud').catch(() => {});
  window.addEventListener('raheeq-cloud-orders-changed', listener);
  return { stop: () => window.removeEventListener('raheeq-cloud-orders-changed', listener) };
}
