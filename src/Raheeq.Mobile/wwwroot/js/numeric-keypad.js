(() => {
  const mobile = () => matchMedia('(max-width: 700px) and (pointer: coarse)').matches;
  let active = null, sheet = null;
  const normalize = v => String(v ?? '').replace(/[٠-٩]/g, c => '٠١٢٣٤٥٦٧٨٩'.indexOf(c)).replace(/[۰-۹]/g, c => '۰۱۲۳۴۵۶۷۸۹'.indexOf(c)).replace(/[٫]/g,'.').replace(/[٬]/g,'');
  const emit = () => { active.value = normalize(active.value); active.dispatchEvent(new Event('input', {bubbles:true})); active.dispatchEvent(new Event('change', {bubbles:true})); };
  const close = () => { if (!active) return; active.readOnly=false; active.blur(); sheet?.remove(); sheet=null; active=null; };
  const press = key => {
    if (!active) return;
    if (key === 'done') return close();
    if (key === 'clear') active.value='';
    else if (key === 'back') active.value=active.value.slice(0,-1);
    else if (key === '.' && active.value.includes('.')) return;
    else active.value += key;
    emit();
  };
  const open = input => {
    if (!mobile() || active === input) return;
    close(); active=input; input.readOnly=true; input.setAttribute('inputmode','none');
    sheet=document.createElement('section'); sheet.className='numeric-keypad'; sheet.setAttribute('role','dialog'); sheet.setAttribute('aria-label','لوحة الأرقام');
    sheet.innerHTML='<div class="numeric-keypad-head"><b>إدخال رقم</b><button type="button" data-key="done">تم</button></div><div class="numeric-keypad-grid">'+['1','2','3','4','5','6','7','8','9','.','0','back'].map(k=>`<button type="button" data-key="${k}">${k==='back'?'⌫':k}</button>`).join('')+'</div><button type="button" class="numeric-keypad-clear" data-key="clear">مسح</button>';
    sheet.addEventListener('click', e => { const b=e.target.closest('[data-key]'); if(b) press(b.dataset.key); }); document.body.appendChild(sheet);
  };
  const wire = () => document.querySelectorAll('input[type="number"]').forEach(i => { i.lang='en-US'; i.dir='ltr'; i.style.fontSize='16px'; if (!i.dataset.customKeypad) { i.dataset.customKeypad='1'; i.readOnly=true; i.setAttribute('inputmode','none'); i.addEventListener('focus', () => { if (!active) open(i); }); } });
  document.addEventListener('pointerdown', e => { const i=e.target.closest?.('input[type="number"]'); if (i && mobile()) { e.preventDefault(); open(i); } }, true);
  new MutationObserver(wire).observe(document.documentElement,{childList:true,subtree:true}); wire();
})();
