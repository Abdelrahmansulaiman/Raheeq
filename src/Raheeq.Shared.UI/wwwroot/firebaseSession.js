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
let resume;
export function observe(reference) {
  stop();
  resume = () => { if (!document.hidden) reference.invokeMethodAsync('SyncWhenForeground').catch(() => {}); };
  window.addEventListener('online', resume);
  document.addEventListener('visibilitychange', resume);
}
export function stop() {
  if (!resume) return;
  window.removeEventListener('online', resume);
  document.removeEventListener('visibilitychange', resume);
  resume = null;
}
