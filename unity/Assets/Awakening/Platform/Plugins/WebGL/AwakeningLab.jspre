/* global performance, document, navigator, addEventListener, indexedDB, AbortController, setTimeout, clearTimeout, fetch, TextDecoder */
/* Port of godot/core/playtest_browser.js, unchanged in behaviour so the Unity build shares the
 * Godot build's save: database lucid-awakening-save-v1, store snapshots, key = save path.
 * The game envelope and outbox share one IndexedDB transaction. A completed transaction,
 * not a filesystem flush, gates POSTs. */
(() => {
  if (globalThis.AwakeningLab) return;
  globalThis.AwakeningLab = {
    ready: false, writable: false, failed: false, saved: 0, raw: null,
    visibility: [], responses: [], request: null, db: null, release: null,
    pending: null, writing: false, closing: false,
    now: () => Math.floor(performance.now()),
    status() { return JSON.stringify({ready:this.ready,writable:this.writable,failed:this.failed,saved:this.saved}); },
    load() { return this.raw; },
    recordVisibility() {
      const state={at:this.now(),focused:document.hasFocus(),visible:!document.hidden};
      if(this.lastVisibility?.focused===state.focused && this.lastVisibility?.visible===state.visible)return;
      this.lastVisibility=state;this.visibility.push(state);
    },
    takeVisibility() { this.recordVisibility();return JSON.stringify(this.visibility.splice(0)); },
    poll() { return JSON.stringify(this.responses.splice(0)); },
    init(key) {
      this.key = key;
      const record = () => this.recordVisibility();
      addEventListener('focus', record); addEventListener('blur', record);
      document.addEventListener('visibilitychange', record); record();
      if (!navigator.locks || !globalThis.indexedDB) { this.failed=true; this.ready=true; return; }
      navigator.locks.request('lucid-awakening:' + key, {ifAvailable:true}, async lock => {
        if (!lock || this.closing) { this.ready=true; return; }
        try {
          this.db = await new Promise((resolve,reject) => {
            const req=indexedDB.open('lucid-awakening-save-v1',1);
            req.onupgradeneeded=()=>req.result.createObjectStore('snapshots');
            req.onsuccess=()=>this.failed ? req.result.close() : resolve(req.result);
            req.onerror=()=>reject(req.error);
            req.onblocked=()=>reject(new Error('Storage blocked'));
          });
          if (this.closing) { this.db.close(); return; }
          this.db.onversionchange=()=>this.storageFailed();
          this.db.onclose=()=>this.storageFailed();
          this.raw = await new Promise((resolve,reject)=>{
            const tx=this.db.transaction('snapshots','readonly');
            const req=tx.objectStore('snapshots').get(key);
            tx.oncomplete=()=>resolve(req.result ?? null);
            tx.onabort=()=>reject(tx.error);
          });
        } catch { this.failed=true; }
        this.ready=true;
        if (this.failed || this.closing) { this.db?.close(); return; }
        this.writable=true;
        await new Promise(resolve=>this.release=resolve);
      }).catch(()=>{this.failed=true;this.ready=true;});
    },
    save(raw,generation) {
      if (!this.writable || this.failed) return;
      this.pending={raw,generation}; this.flush();
    },
    flush() {
      if (this.writing || !this.pending || this.failed) return;
      const entry=this.pending; this.pending=null; this.writing=true;
      try {
        const tx=this.db.transaction('snapshots','readwrite');
        tx.objectStore('snapshots').put(entry.raw,this.key);
        tx.oncomplete=()=>{this.saved=entry.generation;this.raw=entry.raw;this.finishWrite(true);};
        tx.onabort=()=>this.finishWrite(false);
      } catch { this.finishWrite(false); }
    },
    storageFailed() {
      // A closed database cannot flush a pending snapshot. Yield the lock once
      // any in-flight transaction settles, including during a schema change.
      this.failed=true; this.pending=null; this.dispose();
    },
    finishWrite(ok) {
      this.writing=false;
      if (!ok) this.storageFailed();
      else if (this.pending) this.flush();
      else if (this.closing) this.dispose();
    },
    send(id,url,body) {
      const controller=new AbortController(); this.request=controller;
      const respond=(status,body,retry_after)=>{
        if(this.request===controller)this.responses.push({id,status,body,retry_after});
      };
      const timeout=setTimeout(()=>controller.abort(),10000);
      fetch(url,{method:'POST',headers:{'Content-Type':'application/json'},body,
        credentials:'omit',cache:'no-store',redirect:'error',signal:controller.signal})
        .then(async response=>{
          let text='',size=0; const reader=response.body?.getReader();
          if(reader) { const decoder=new TextDecoder(); for (;;) {
            const chunk=await reader.read(); if(chunk.done) break;
            size+=chunk.value.byteLength; if(size>16384) {await reader.cancel();throw new Error('Response too large');}
            text+=decoder.decode(chunk.value,{stream:true});
          } text+=decoder.decode(); }
          respond(response.status,text,response.headers.get('Retry-After') ?? '');
        }).catch(()=>respond(0,'',''))
        .finally(()=>{clearTimeout(timeout);if(this.request===controller)this.request=null;});
    },
    cancel() { this.request?.abort(); this.request=null;this.responses=[]; },
    dispose() {
      this.cancel(); this.writable=false; this.closing=true;
      // A withdrawal may be queued behind another write. Keep the Web Lock until both finish.
      if (this.writing) return;
      this.db?.close(); this.release?.(); this.release=null;
    },
    download(text, filename, type) {
      const url = URL.createObjectURL(new Blob([text], {type}));
      const link = document.createElement('a');
      link.href = url; link.download = filename; document.body.appendChild(link); link.click(); link.remove();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
    touchScreen() { return (navigator.maxTouchPoints || 0) > 0 || 'ontouchstart' in globalThis; },
  };
})();
