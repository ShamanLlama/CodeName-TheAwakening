// Use an isolated Chromium profile and a synthetic origin. All requests stay inside Playwright.
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { chromium } from '@playwright/test';

const bridge = fileURLToPath(new URL('../unity/Assets/Awakening/Platform/Plugins/WebGL/AwakeningLab.jspre', import.meta.url));
const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_EXECUTABLE });
try {
  const context = await browser.newContext();
  await context.route('**/*', route => route.fulfill({ contentType: 'text/html', body: '<title>Save test</title>' }));

  async function openTab() {
    const page = await context.newPage();
    await page.goto('https://awakening.test/');
    await page.addScriptTag({ path: bridge });
    await page.evaluate(() => AwakeningLab.init('user://save-v2.json'));
    await page.waitForFunction(() => AwakeningLab.ready);
    assert.equal(await page.evaluate(() => AwakeningLab.failed), false);
    return page;
  }

  const owner = await openTab();
  const other = await openTab();
  assert.equal(await owner.evaluate(() => AwakeningLab.writable), true);
  assert.equal(await other.evaluate(() => AwakeningLab.writable), false);
  await other.evaluate(() => AwakeningLab.save('wrong writer', 1));
  assert.equal(await other.evaluate(() => AwakeningLab.saved), 0);
  await owner.evaluate(() => {
    AwakeningLab.save('participating', 1);
    AwakeningLab.save('withdrawn', 2);
    AwakeningLab.dispose();
  });
  await owner.waitForFunction(() => !AwakeningLab.release);
  assert.equal(await owner.evaluate(() => AwakeningLab.saved), 2);
  const next = await openTab();
  assert.equal(await next.evaluate(() => AwakeningLab.writable), true);
  assert.equal(await next.evaluate(() => AwakeningLab.load()), 'withdrawn');
  await next.close();
  await other.waitForFunction(async () => !(await navigator.locks.query()).held.length);
  const recovered = await openTab();
  assert.equal(await recovered.evaluate(() => AwakeningLab.load()), 'withdrawn');
  console.log('PASS Chromium IndexedDB, exclusive writer, queued withdrawal, release and recovery');

  // A schema change invalidates the old writer even if its tab stays open.
  await recovered.evaluate(() => new Promise((resolve, reject) => {
    const drop = indexedDB.deleteDatabase('lucid-awakening-save-v1');
    drop.onsuccess = () => resolve();
    drop.onerror = () => reject(drop.error);
  }));
  assert.equal(await recovered.evaluate(() => AwakeningLab.failed && !AwakeningLab.writable), true);
  await other.waitForFunction(async () => !(await navigator.locks.query()).held.length);
  const replacement = await openTab();
  assert.equal(await replacement.evaluate(() => AwakeningLab.writable), true);
  assert.equal(await replacement.evaluate(() => AwakeningLab.load()), null);
  console.log('PASS Chromium writer handoff after database deletion');
} finally {
  await browser.close();
}
