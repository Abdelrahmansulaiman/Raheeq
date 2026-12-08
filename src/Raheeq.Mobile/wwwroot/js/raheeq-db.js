window.raheeqSyncHealth = async url => {
  try { return (await fetch(url.replace(/\/$/, '') + '/api/sync/health', { cache: 'no-store' })).ok; }
  catch { return false; }
};

window.raheeqDb = (() => {
  const stores = ['orders', 'expenses', 'purchases', 'settings', 'products', 'sync'];
  const open = () => new Promise((resolve, reject) => {
    const request = indexedDB.open('raheeq', 3);
    request.onupgradeneeded = () => { for (const name of stores) if (!request.result.objectStoreNames.contains(name)) request.result.createObjectStore(name, { keyPath: 'id' }); };
    request.onsuccess = () => resolve(request.result); request.onerror = () => reject(request.error);
  });
  const transaction = async (store, mode, action) => {
    const db = await open();
    return new Promise((resolve, reject) => {
      const tx = db.transaction(store, mode), request = action(tx.objectStore(store));
      request.onsuccess = () => resolve(request.result); request.onerror = () => reject(request.error);
      tx.oncomplete = () => db.close(); tx.onerror = () => reject(tx.error);
    });
  };
  const getAll = store => transaction(store, 'readonly', x => x.getAll());
  const get = async (store, id) => (await getAll(store)).find(x => x.id === id) || null;
  const putInternal = (store, value, dirty) => transaction(store, 'readwrite', x => x.put({ ...value, synced: !dirty }));
  const config = () => get('sync', 'config');
  const saveConfig = value => transaction('sync', 'readwrite', x => x.put({ ...value, id: 'config' }));
  const uuid = () => crypto.randomUUID();

  const pair = async (url, token) => {
    url = url.replace(/\/$/, ''); const current = await config() || { deviceId: uuid() };
    const response = await fetch(url + '/api/sync/pair', { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ protocol: 2, deviceId: current.deviceId, deviceName: navigator.userAgent.includes('iPhone') ? 'iPhone' : 'Mobile PWA', token }) });
    if (!response.ok) throw new Error('PAIRING_DENIED');
    const result = await response.json(); const updated = { ...current, url, deviceId: result.deviceId, accessToken: result.accessToken, serverName: result.serverName, lastError: null };
    await saveConfig(updated); return updated;
  };
  const headers = c => ({ 'content-type': 'application/json', authorization: 'Bearer ' + c.accessToken });
  const settingsPayload = async () => {
    const s = await get('settings', 'business'); if (!s) return null;
    return { id: 1, businessName: 'رحيق', currency: 'ILS', timeZone: 'Asia/Hebron', defaultAcquisitionCost: s.acquisitionCostPerKg, dailyAdvertisingBudget: s.dailyAdvertisingBudget, packagingCost: 0, version: s.version || 1, updatedAt: s.updatedAt || new Date().toISOString() };
  };
  const productsPayload = async () => {
    const s = await get('settings', 'business'); if (!s) return [];
    const make = (id, name, retail, wholesale) => ({ id, name, acquisitionCostPerKg: s.acquisitionCostPerKg, retailPricePerKg: retail, wholesalePricePerKg: wholesale, inventoryKg: 0, isActive: true, version: s.version || 1, updatedAt: s.updatedAt, isDeleted: false });
    return [make('00000000-0000-0000-0000-000000000001', 'عسل جبلي', s.mountainRetailPrice, s.mountainWholesalePrice), make('00000000-0000-0000-0000-000000000002', 'عسل زهور', s.wildflowerRetailPrice, s.wildflowerWholesalePrice)];
  };
  const pendingPayload = async () => ({ orders: (await getAll('orders')).filter(x => !x.synced), expenses: (await getAll('expenses')).filter(x => !x.synced), purchases: (await getAll('purchases')).filter(x => !x.synced), products: await productsPayload(), settings: await settingsPayload(), cursor: null });
  const markAcknowledged = async ids => {
    const acknowledged = new Set(ids.map(x => String(x).toLowerCase()));
    for (const store of ['orders', 'expenses', 'purchases']) for (const row of await getAll(store)) if (acknowledged.has(String(row.id).toLowerCase())) await putInternal(store, row, false);
  };
  const applyPull = async payload => {
    for (const store of ['orders', 'expenses', 'purchases']) for (const incoming of payload[store] || []) {
      const current = await get(store, incoming.id);
      const conflict = current && !current.synced && (current.version || 0) === (incoming.version || 0) && JSON.stringify(current) !== JSON.stringify(incoming);
      if (!conflict && (!current || (incoming.version || 0) > (current.version || 0) || current.synced)) await putInternal(store, incoming, false);
    }
    const bs = payload.settings, products = payload.products || [], mobile = await get('settings', 'business');
    if (bs && (!mobile || (bs.version || 0) > (mobile.version || 0))) {
      const mountain = products.find(x => x.id?.endsWith('1')), flower = products.find(x => x.id?.endsWith('2'));
      await putInternal('settings', { ...(mobile || {}), id: 'business', acquisitionCostPerKg: bs.defaultAcquisitionCost, dailyAdvertisingBudget: bs.dailyAdvertisingBudget, mountainRetailPrice: mountain?.retailPricePerKg ?? mobile?.mountainRetailPrice, mountainWholesalePrice: mountain?.wholesalePricePerKg ?? mobile?.mountainWholesalePrice, wildflowerRetailPrice: flower?.retailPricePerKg ?? mobile?.wildflowerRetailPrice, wildflowerWholesalePrice: flower?.wholesalePricePerKg ?? mobile?.wildflowerWholesalePrice, version: bs.version, updatedAt: bs.updatedAt }, false);
    }
  };
  const syncNow = async () => {
    const c = await config(); if (!c?.accessToken) throw new Error('NOT_PAIRED');
    try {
      const push = await fetch(c.url + '/api/sync/push', { method: 'POST', headers: headers(c), body: JSON.stringify({ protocol: 2, deviceId: c.deviceId, requestId: uuid(), payload: await pendingPayload() }) });
      if (!push.ok) throw new Error('PUSH_' + push.status); const pushed = await push.json(); await markAcknowledged(pushed.acknowledged || []);
      const pull = await fetch(c.url + '/api/sync/pull', { method: 'POST', headers: headers(c), body: JSON.stringify({ protocol: 2, deviceId: c.deviceId, requestId: uuid(), cursor: c.cursor || null }) });
      if (!pull.ok) throw new Error('PULL_' + pull.status); const pulled = await pull.json(); await applyPull(pulled.payload);
      Object.assign(c, { cursor: pulled.cursor, lastSuccess: new Date().toISOString(), lastError: null, sent: (pushed.acknowledged || []).length, received: ['orders', 'expenses', 'purchases', 'products'].reduce((n, s) => n + (pulled.payload[s]?.length || 0), 0), conflicts: pushed.conflicts || [] });
      await saveConfig(c); dispatchEvent(new CustomEvent('raheeq-synced')); return c;
    } catch (error) { c.lastError = String(error.message || error); await saveConfig(c); throw error; }
  };
  const pendingCount = async () => { let count = 0; for (const name of ['orders', 'expenses', 'purchases', 'settings']) count += (await getAll(name)).filter(x => !x.synced).length; return count; };
  const exportPending = async () => { const blob = new Blob([JSON.stringify(await pendingPayload(), null, 2)], { type: 'application/json' }), a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `raheeq-pending-${new Date().toISOString().slice(0, 10)}.json`; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 2000); };
  let timer; const startAutoSync = () => { const run = () => syncNow().catch(() => {}); addEventListener('online', run); document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') run(); }); addEventListener('raheeq-local-change', run); clearInterval(timer); timer = setInterval(run, 60000); setTimeout(run, 1500); };
  return { put: (s, v) => putInternal(s, v, true).then(x => { dispatchEvent(new Event('raheeq-local-change')); return x; }), getAll, getSettings: () => get('settings', 'business'), putSettings: v => putInternal('settings', { ...v, id: 'business', updatedAt: new Date().toISOString() }, true).then(x => { dispatchEvent(new Event('raheeq-local-change')); return x; }), pendingCount, exportPending, pair, syncNow, config, startAutoSync };
})();
