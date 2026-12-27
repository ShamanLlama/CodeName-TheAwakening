// Exercise the actual WebGL bridge with a controlled IndexedDB transaction queue.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';

const bridge = new URL('../unity/Assets/Awakening/Platform/Plugins/WebGL/AwakeningLab.jspre', import.meta.url);
for (const commit of [true, false]) {
  const context = {};
  runInNewContext(readFileSync(bridge, 'utf8'), context);
  const lab = context.AwakeningLab;
  const transactions = [];
  const actions = [];
  lab.db = {
    transaction() {
      const tx = { objectStore: () => ({ put: raw => actions.push(raw) }) };
      transactions.push(tx);
      return tx;
    },
    close: () => actions.push('close'),
  };
  lab.writable = true;
  lab.release = () => actions.push('release');
  lab.save('participating', 1);
  lab.save('withdrawn', 2);
  lab.dispose();
  assert.deepEqual(actions, ['participating']);
  transactions[0].oncomplete();
  assert.deepEqual(actions, ['participating', 'withdrawn']);
  if (commit) transactions[1].oncomplete();
  else transactions[1].onabort();
  assert.deepEqual(actions, ['participating', 'withdrawn', 'close', 'release']);
  assert.equal(lab.saved, commit ? 2 : 1);
  assert.equal(lab.failed, !commit);
  assert.equal(lab.writable, false);
}

// Cancellation can race both a completed fetch and its asynchronous rejection.
for (const cancel of [true, false]) for (const success of [true, false]) {
  let finish;
  const context = { AbortController, setTimeout, clearTimeout,
    fetch: () => new Promise((resolve, reject) => {
      finish = () => success ? resolve({ status: 201, headers: new Map() }) : reject(new Error('aborted'));
    }),
  };
  runInNewContext(readFileSync(bridge, 'utf8'), context);
  const lab = context.AwakeningLab;
  lab.send('old', 'https://example.invalid', '{}');
  if (cancel) lab.cancel();
  finish();
  await new Promise(resolve => setImmediate(resolve));
  assert.deepEqual(JSON.parse(lab.poll()), cancel ? [] : [
    { id: 'old', status: success ? 201 : 0, body: '', retry_after: '' },
  ]);
}

// Closing while IndexedDB opens must not turn a disposed session into the writer.
for (const phase of ['opening', 'reading', 'abort', 'complete']) {
  let released = false;
  const read = { result: 'saved' };
  const tx = { objectStore: () => ({ get: () => read }) };
  const open = { result: { transaction: () => tx, close() {} } };
  const context = {
    navigator: { locks: { request: async (_, options, action) => { await action({}); released = true; } } },
    indexedDB: { open: () => open }, performance, addEventListener() {},
    document: { addEventListener() {}, hasFocus: () => true },
  };
  runInNewContext(readFileSync(bridge, 'utf8'), context);
  const lab = context.AwakeningLab;
  lab.init('test');
  if (phase === 'opening') lab.dispose();
  open.onsuccess();
  await new Promise(resolve => setImmediate(resolve));
  read.onsuccess?.();
  if (phase === 'reading') lab.dispose();
  if (phase === 'abort') tx.onabort();
  else if (phase !== 'opening') tx.oncomplete();
  await new Promise(resolve => setImmediate(resolve));
  if (phase === 'complete') {
    assert.equal(lab.writable, true);
    assert.equal(lab.load(), 'saved');
    assert.equal(released, false);
    lab.dispose();
    await new Promise(resolve => setImmediate(resolve));
  }
  assert.equal(lab.writable, false);
  assert.equal(released, true);
  assert.equal(lab.failed, phase === 'abort');
}
