// A smoke check of the page in a headless browser: Microsoft Edge or Google Chrome as installed, driven by
// playwright-core (no browser download). Run `npm run smoke`, which builds the page first. It serves dist/, starts a
// Road to Rivendell run, plays it, places on Strider joining at Bree while it plays, and waits for the end. It checks
// that the run ended with a chronicle, that the placement was made on a tick after the first, and that the page stayed
// responsive meanwhile: no long task (50 ms or more) on the page's main thread, and no gap of MAX_FRAME_GAP_MS (100 ms,
// the delay a person notices) or more between animation frames. It also checks that the runtime was loaded in the
// worker, not on the page.
import { chromium, type Browser } from 'playwright-core';
import { preview } from 'vite';

const MAX_FRAME_GAP_MS = 100;

const server = await preview({ preview: { port: 0, strictPort: false }, logLevel: 'warn' });
const url = server.resolvedUrls?.local[0];
if (url === undefined) {
  throw new Error('vite preview did not say where it serves the page.');
}

let browser: Browser | undefined;
for (const channel of ['msedge', 'chrome']) {
  try {
    browser = await chromium.launch({ channel, headless: true });
    break;
  } catch {
    // Try the next browser.
  }
}

if (browser === undefined) {
  console.log('FAIL  no Microsoft Edge or Google Chrome found for playwright-core to drive.');
  await server.close();
  process.exit(1);
}

const failures: string[] = [];
const check = (ok: boolean, what: string) => {
  console.log(`${ok ? 'ok  ' : 'FAIL'}  ${what}`);
  if (!ok) {
    failures.push(what);
  }
};

try {
  const page = await browser.newPage();
  page.on('pageerror', (e) => failures.push(`page error: ${e.message}`));
  await page.addInitScript(() => {
    const w = window as unknown as { longTasks: number[]; maxFrameGap: number; watching: boolean };
    w.longTasks = [];
    w.maxFrameGap = 0;
    w.watching = false;
    new PerformanceObserver((list) => {
      for (const entry of list.getEntries()) {
        if (w.watching) {
          w.longTasks.push(entry.duration);
        }
      }
    }).observe({ type: 'longtask', buffered: false });
    let last = performance.now();
    const frame = (now: number) => {
      if (w.watching) {
        w.maxFrameGap = Math.max(w.maxFrameGap, now - last);
      }
      last = now;
      requestAnimationFrame(frame);
    };
    requestAnimationFrame(frame);
  });

  await page.goto(url);
  await page.getByRole('button', { name: 'Start' }).waitFor({ timeout: 30_000 });
  await page.getByRole('button', { name: 'Start' }).click();
  await page.getByTestId('status').waitFor();

  await page.evaluate(() => ((window as unknown as { watching: boolean }).watching = true));
  const started = Date.now();
  await page.getByRole('button', { name: 'Play' }).click();
  await page.getByTestId('status').filter({ hasText: /^Tick [1-9]\d*, .*playing/ }).waitFor();
  const strider = page.locator('tr[data-anchor="strider-joins-at-bree"]');
  await strider.getByRole('button', { name: 'Place' }).click();
  await strider.getByRole('cell', { name: /\+10@[1-9]\d* / }).waitFor();
  await page.getByTestId('status').filter({ hasText: 'Ended by' }).waitFor({ timeout: 60_000 });
  const playedMs = Date.now() - started;

  const { longTasks, maxFrameGap } = await page.evaluate(() => {
    const w = window as unknown as { longTasks: number[]; maxFrameGap: number; watching: boolean };
    w.watching = false;
    return { longTasks: w.longTasks, maxFrameGap: w.maxFrameGap };
  });
  const status = await page.getByTestId('status').textContent();
  const entries = await page.getByTestId('chronicle').locator('li').count();
  const placements = await strider.locator('td').nth(3).textContent();
  const runtimeOnPage = await page.evaluate(() =>
    performance.getEntriesByType('resource').some((r) => r.name.includes('dotnet.native.wasm')),
  );

  console.log(`      ${status} ${entries} chronicle entries; Strider joining at Bree: ${placements}; played in ${playedMs} ms.`);
  check(/Ended by \S+\./.test(status ?? ''), 'the run played to its end');
  check(entries > 0, 'the page lists the chronicle');
  check(/\+10@[1-9]\d* /.test(placements ?? ''), 'Fate placed on an anchor while the run played');
  check(longTasks.length === 0, `no long task on the page while the run played (${longTasks.map(Math.round).join(', ') || 'none'})`);
  check(maxFrameGap < MAX_FRAME_GAP_MS, `animation frames kept coming (longest gap ${Math.round(maxFrameGap)} ms, under ${MAX_FRAME_GAP_MS})`);
  check(!runtimeOnPage, 'the runtime was loaded by the worker, not the page');
} finally {
  await browser.close();
  await server.close();
}

console.log(failures.length === 0 ? 'The page works.' : `${failures.length} checks failed: ${failures.join('; ')}`);
process.exit(failures.length === 0 ? 0 : 1);
