import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { test } from 'node:test';

const source = await readFile(new URL('../../src/Raheeq.Shared.UI/wwwroot/firebaseSession.js', import.meta.url), 'utf8');
const session = await import(`data:text/javascript;base64,${Buffer.from(source).toString('base64')}`);

test('one-time activation is bound to the same owner without saving a password', () => {
  const values = new Map();
  globalThis.localStorage = {
    getItem: k => values.get(k) ?? null,
    setItem: (k, v) => values.set(k, v),
    removeItem: k => values.delete(k)
  };
  assert.equal(session.wasStarted('project', 'owner'), false);
  assert.equal(session.rememberStart('project', 'owner'), true);
  assert.equal(session.wasStarted('project', 'owner'), true);
  assert.equal(session.rememberStart('project', 'different'), false);
  assert.equal(session.wasStarted('project', 'different'), false);
  session.save(null);
  assert.equal(session.load(), null);
  assert.equal(session.wasStarted('project', 'owner'), true);
});

test('saved orders coalesce into one sync, offline waits for reconnect, downloads refresh separately', () => {
  const fakeWindow = new EventTarget(), fakeDocument = new EventTarget();
  fakeDocument.hidden = false;
  globalThis.window = fakeWindow;
  globalThis.document = fakeDocument;
  Object.defineProperty(globalThis, 'navigator', { configurable: true, value: { onLine: true } });
  const originalSet = globalThis.setTimeout, originalClear = globalThis.clearTimeout;
  const jobs = new Map();
  let id = 0, syncs = 0, refreshes = 0;
  globalThis.setTimeout = fn => (jobs.set(++id, fn), id);
  globalThis.clearTimeout = key => jobs.delete(key);
  const flush = () => { const pending = [...jobs.values()]; jobs.clear(); pending.forEach(fn => fn()); };
  const change = detail => { const e = new Event('raheeq-local-change'); e.detail = detail; fakeWindow.dispatchEvent(e); };
  const ref = { invokeMethodAsync: name => { assert.equal(name, 'SyncWhenForeground'); syncs++; return Promise.resolve(); } };
  const view = { invokeMethodAsync: name => { assert.equal(name, 'RefreshFromCloud'); refreshes++; return Promise.resolve(); } };
  const subscription = session.subscribeOrderUpdates(view);
  try {
    session.observe(ref);
    change('expenses');
    flush();
    assert.equal(syncs, 0);
    change('orders');
    change('orders');
    flush();
    assert.equal(syncs, 1);
    navigator.onLine = false;
    change('orders');
    flush();
    assert.equal(syncs, 1);
    navigator.onLine = true;
    fakeWindow.dispatchEvent(new Event('online'));
    assert.equal(syncs, 2);
    fakeDocument.hidden = true;
    fakeDocument.dispatchEvent(new Event('visibilitychange'));
    assert.equal(syncs, 2);
    fakeDocument.hidden = false;
    fakeDocument.dispatchEvent(new Event('visibilitychange'));
    assert.equal(syncs, 3);
    session.notifyOrdersChanged();
    assert.equal(refreshes, 1);
    assert.equal(syncs, 3);
    session.stop();
    subscription.stop();
    change('orders');
    session.notifyOrdersChanged();
    flush();
    assert.equal(syncs, 3);
    assert.equal(refreshes, 1);
  } finally {
    session.stop();
    subscription.stop();
    globalThis.setTimeout = originalSet;
    globalThis.clearTimeout = originalClear;
  }
});
