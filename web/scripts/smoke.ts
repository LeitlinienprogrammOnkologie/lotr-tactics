// A smoke check of the page in a headless browser: Microsoft Edge or Google Chrome as installed, driven by
// playwright-core (no browser download). Run `npm run smoke`, which builds the page first. It serves dist/, starts a
// Road to Rivendell run, plays it at 4× without stopping at turning points, places on Strider joining at Bree while it
// plays, and waits for the end. It checks that the map drew the scenario's places and the run's tokens, that the
// hobbits' company moved on it, that the run opened with a card describing Hobbiton, that picking Weathertop describes
// it, that the portraits were drawn, that the cast lists every character and Frodo's card shows his stats and the Ring,
// that the faction panel shows the Free Peoples and Mordor at their fixed dispositions with no leader and no one
// dominated, that a turning point was laid over the map as a card, that the run ended with a chronicle and a summary,
// that the placement was made on a tick after the first, and that the page stayed responsive meanwhile: no long task (50 ms or more) on the page's main thread, and no gap of MAX_FRAME_GAP_MS (100 ms,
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
  await page.locator('[data-token="hobbits"]').waitFor();
  const placesDrawn = await page.locator('[data-place]').count();
  const charactersDrawn = await page.locator('[data-character]').count();
  const hobbitsAt = () => page.locator('[data-token="hobbits"]').evaluate((g) => (g as SVGGElement).style.transform);
  const hobbitsAtStart = await hobbitsAt();
  const opening = (await page.getByTestId('card').first().textContent()) ?? '';
  await page.locator('[data-place="weathertop"] .place-hit').dispatchEvent('pointerdown');
  const placeCard = (await page.getByTestId('place-card').textContent()) ?? '';
  await page.getByTestId('place-card').getByRole('button', { name: 'Close' }).click();
  const portraitsDrawn = await page.locator('[data-character] image').count();
  await page.locator('.cast').getByRole('button', { name: 'Frodo' }).click();
  const frodoCard = (await page.getByTestId('character-card').textContent()) ?? '';
  await page.getByTestId('character-card').getByRole('button', { name: 'Close' }).click();
  const castShown = await page.locator('.cast-member').count();
  const factionPanel = (await page.getByTestId('factions').innerText()).replace(/\s+/g, ' ').trim();
  const needles = await page.locator('[data-faction] .needle').count();
  const dominated = await page.locator('.cast-note').count();

  await page.getByRole('checkbox', { name: 'Stop at turning points' }).uncheck();
  await page.getByRole('group', { name: 'Speed' }).getByRole('button', { name: '4×' }).click();
  await page.evaluate(() => ((window as unknown as { watching: boolean }).watching = true));
  const started = Date.now();
  let cardSeen = false;
  const watchCards = (async () => {
    try {
      await page.locator('[data-testid="card"][aria-label^="Day "]').first().waitFor({ timeout: 90_000 });
      cardSeen = true;
    } catch {
      // Checked below.
    }
  })();
  await page.getByRole('button', { name: 'Play' }).click();
  await page.getByTestId('status').filter({ hasText: /^Day [1-9]\d* · .*playing/ }).waitFor();
  const strider = page.locator('[data-anchor="strider-joins-at-bree"]');
  await strider.getByRole('button', { name: '+10' }).click();
  await strider.getByTestId('placements').filter({ hasText: /\+10 on day [1-9]\d* / }).waitFor();
  await page.getByTestId('status').filter({ hasText: 'Ended by' }).waitFor({ timeout: 90_000 });
  const playedMs = Date.now() - started;
  await watchCards;

  const { longTasks, maxFrameGap } = await page.evaluate(() => {
    const w = window as unknown as { longTasks: number[]; maxFrameGap: number; watching: boolean };
    w.watching = false;
    return { longTasks: w.longTasks, maxFrameGap: w.maxFrameGap };
  });
  const status = await page.getByTestId('status').textContent();
  const hobbitsAtEnd = await hobbitsAt();
  const entries = await page.getByTestId('chronicle').locator('li').count();
  const placements = await strider.getByTestId('placements').textContent();
  const summary = await page.getByTestId('summary').count();
  const runtimeOnPage = await page.evaluate(() =>
    performance.getEntriesByType('resource').some((r) => r.name.includes('dotnet.native.wasm')),
  );

  console.log(`      ${status} ${entries} chronicle entries; Strider joining at Bree: ${placements}; played in ${playedMs} ms.`);
  check(placesDrawn >= 10, `the map drew the scenario's places (${placesDrawn})`);
  check(charactersDrawn >= 10, `the map drew a token for each character in a company (${charactersDrawn})`);
  check(hobbitsAtEnd !== hobbitsAtStart, `the hobbits' company moved on the map (${hobbitsAtStart} to ${hobbitsAtEnd})`);
  check(/Hobbiton.*Bag End/.test(opening), 'the run opens with a card describing where the followed company starts');
  check(/Weathertop.*Amon Sûl.*Ways on: /.test(placeCard), 'picking a place on the map describes it');
  check(castShown >= 10, `the cast lists every named character (${castShown})`);
  check(
    /Frodo.*The Free Peoples.*One Ring.*Will\d+Hope\d+Prowess3Stealth7Perception6Leadership4Persuasion5/.test(frodoCard),
    "a character's card shows their faction, the items they hold, their will and hope and their ratings",
  );
  check(
    /^The Free Peoples good side \+100 No leader Mordor evil side −100 No leader$/.test(factionPanel) && needles === 2,
    `the faction panel shows each faction's fixed disposition on a bar, its side and that it has no leader (${factionPanel})`,
  );
  check(dominated === 0, 'no one in the cast is dominated');
  check(portraitsDrawn >= 4, `the map drew the characters' portraits (${portraitsDrawn})`);
  check(cardSeen, 'a turning point was laid over the map as a card while the run played');
  check(/Ended by \S+\./.test(status ?? ''), 'the run played to its end');
  check(entries > 0, 'the page lists the chronicle');
  check(summary === 1, 'the end of the run is summed up');
  check(/\+10 on day [1-9]\d* /.test(placements ?? ''), 'Fate placed on an anchor while the run played');
  check(longTasks.length === 0, `no long task on the page while the run played (${longTasks.map(Math.round).join(', ') || 'none'})`);
  check(maxFrameGap < MAX_FRAME_GAP_MS, `animation frames kept coming (longest gap ${Math.round(maxFrameGap)} ms, under ${MAX_FRAME_GAP_MS})`);
  check(!runtimeOnPage, 'the runtime was loaded by the worker, not the page');
} finally {
  await browser.close();
  await server.close();
}

console.log(failures.length === 0 ? 'The page works.' : `${failures.length} checks failed: ${failures.join('; ')}`);
process.exit(failures.length === 0 ? 0 : 1);
