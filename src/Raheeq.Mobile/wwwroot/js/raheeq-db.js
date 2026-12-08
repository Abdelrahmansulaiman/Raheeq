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
      // Incident safety rule: remote absence is never deletion and a remote row never
      // replaces an existing mobile row automatically. Existing differences are conflicts.
      if (!current) await putInternal(store, incoming, false);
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
  // Automatic network synchronization is intentionally held during the recovery incident.
  const startAutoSync = () => {};

  let recoveryPlan = null;
  const readDatabase = (name, version) => new Promise(resolve => {
    const request = indexedDB.open(name, version);
    request.onerror = () => resolve([]);
    request.onupgradeneeded = event => { event.target.transaction.abort(); };
    request.onsuccess = async () => {
      const db = request.result, result = [];
      for (const storeName of Array.from(db.objectStoreNames)) {
        try {
          const rows = await new Promise((ok, no) => { const t = db.transaction(storeName, 'readonly'), q = t.objectStore(storeName).getAll(); q.onsuccess = () => ok(q.result || []); q.onerror = () => no(q.error); });
          result.push({ database: name, store: storeName, rows });
        } catch { }
      }
      db.close(); resolve(result);
    };
  });
  const discoverDatabaseNames = async () => {
    const known = new Map([['raheeq', undefined], ['Raheeq', undefined], ['raheeq-mobile', undefined], ['raheeq-db', undefined]]);
    try { if (indexedDB.databases) for (const item of await indexedDB.databases()) if (item.name) known.set(item.name, item.version); } catch { }
    return [...known].filter(x => x[0] !== 'raheeq-recovery-backups');
  };
  const classifyRows = sources => {
    const found = { orders: [], expenses: [], purchases: [] };
    const add = (kind, row, source) => { if (!row || !row.id) return; found[kind].push({ row, source }); };
    for (const source of sources) for (const row of source.rows || []) {
      const name = source.store.toLowerCase();
      if (name.includes('order') || Array.isArray(row?.lines)) add('orders', row, `${source.database}/${source.store}`);
      else if (name.includes('expense') || (row?.amount != null && row?.category != null)) add('expenses', row, `${source.database}/${source.store}`);
      else if (name.includes('purchase') || row?.quantityKg != null) add('purchases', row, `${source.database}/${source.store}`);
    }
    try { for (let i = 0; i < localStorage.length; i++) {
      const key = localStorage.key(i); try { const value = JSON.parse(localStorage.getItem(key)); const rows = Array.isArray(value) ? value : [value]; for (const row of rows) { if (Array.isArray(row?.lines)) add('orders', row, `localStorage/${key}`); else if (row?.amount != null && row?.category != null) add('expenses', row, `localStorage/${key}`); } } catch { }
    } } catch { }
    return found;
  };
  const uniqueById = entries => [...new Map(entries.map(x => [String(x.row.id).toLowerCase(), x])).values()];
  const previewRecovery = async () => {
    const sources = [];
    for (const [name, version] of await discoverDatabaseNames()) sources.push(...await readDatabase(name, version));
    const found = classifyRows(sources);
    for (const kind of Object.keys(found)) found[kind] = uniqueById(found[kind]);
    const primary = { orders: await getAll('orders'), expenses: await getAll('expenses'), purchases: await getAll('purchases') };
    const preview = { discovered: 0, recoverable: 0, skipped: 0, conflicted: 0, ordersDiscovered: found.orders.length, sources: [...new Set(Object.values(found).flat().map(x => x.source))] };
    for (const kind of Object.keys(found)) for (const entry of found[kind]) {
      preview.discovered++; const current = primary[kind].find(x => String(x.id).toLowerCase() === String(entry.row.id).toLowerCase());
      if (!current) preview.recoverable++; else if (JSON.stringify(current) === JSON.stringify(entry.row)) preview.skipped++; else preview.conflicted++;
    }
    recoveryPlan = { found, primary, preview, createdAt: new Date().toISOString() }; return preview;
  };
  const stageRecoveryJson = async (json, fileName) => {
    const data = JSON.parse(json), payload = data.payload || data.plan?.found || data;
    const found = { orders: [], expenses: [], purchases: [] };
    for (const kind of Object.keys(found)) for (const item of payload[kind] || []) { const row = item.row || item; if (row?.id) found[kind].push({ row, source: `file/${fileName}` }); }
    const primary = { orders: await getAll('orders'), expenses: await getAll('expenses'), purchases: await getAll('purchases') };
    const preview = { discovered: 0, recoverable: 0, skipped: 0, conflicted: 0, ordersDiscovered: found.orders.length, sources: [`file/${fileName}`] };
    for (const kind of Object.keys(found)) for (const entry of found[kind]) { preview.discovered++; const current = primary[kind].find(x => String(x.id).toLowerCase() === String(entry.row.id).toLowerCase()); if (!current) preview.recoverable++; else if (JSON.stringify(current) === JSON.stringify(entry.row)) preview.skipped++; else preview.conflicted++; }
    recoveryPlan = { found, primary, preview, createdAt: new Date().toISOString() }; return preview;
  };
  const backupRecoveryPlan = plan => new Promise((resolve, reject) => {
    const request = indexedDB.open('raheeq-recovery-backups', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('backups', { keyPath: 'id' });
    request.onerror = () => reject(request.error);
    request.onsuccess = () => { const db = request.result, tx = db.transaction('backups', 'readwrite'); tx.objectStore('backups').put({ id: crypto.randomUUID(), createdAt: plan.createdAt, snapshot: plan }); tx.oncomplete = () => { db.close(); resolve(); }; tx.onerror = () => reject(tx.error); };
  });
  const commitRecovery = async () => {
    if (!recoveryPlan) throw new Error('RECOVERY_PREVIEW_REQUIRED');
    await backupRecoveryPlan(recoveryPlan);
    const result = { recovered: 0, skipped: 0, conflicted: 0 };
    for (const kind of ['orders', 'expenses', 'purchases']) for (const entry of recoveryPlan.found[kind]) {
      const current = await get(kind, entry.row.id);
      if (!current) { await putInternal(kind, { ...entry.row, recoveredAt: new Date().toISOString(), recoverySource: entry.source, synced: false }, true); result.recovered++; }
      else if (JSON.stringify(current) === JSON.stringify(entry.row)) result.skipped++; else result.conflicted++;
    }
    recoveryPlan = null; return result;
  };
  const exportRecoveryBackup = async () => {
    const preview = recoveryPlan ? recoveryPlan.preview : await previewRecovery();
    const blob = new Blob([JSON.stringify({ format: 'raheeq-recovery-preview-v1', createdAt: new Date().toISOString(), preview, plan: recoveryPlan }, null, 2)], { type: 'application/json' });
    const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `raheeq-recovery-backup-${new Date().toISOString().replace(/[:.]/g, '-')}.json`; a.click(); setTimeout(() => URL.revokeObjectURL(a.href), 2000);
  };
  return { put: (s, v) => putInternal(s, v, true).then(x => { dispatchEvent(new Event('raheeq-local-change')); return x; }), getAll, getSettings: () => get('settings', 'business'), putSettings: v => putInternal('settings', { ...v, id: 'business', updatedAt: new Date().toISOString() }, true).then(x => { dispatchEvent(new Event('raheeq-local-change')); return x; }), pendingCount, exportPending, pair, syncNow, config, startAutoSync, previewRecovery, stageRecoveryJson, commitRecovery, exportRecoveryBackup };
})();
