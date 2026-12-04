// A smoke check of the page in a headless browser: Microsoft Edge or Google Chrome as installed, driven by
// playwright-core (no browser download). Run `npm run smoke`, which builds the page first. It serves dist/, and checks
// that the War of the Ring leads the scenario list and is picked first, with the slices and the Ember War after it. It
// picks the Road to Rivendell, starts a run, plays it at 4× without stopping at turning points, places on Strider joining at Bree while it
// plays, and waits for the end. It checks that the map drew the scenario's places and the run's tokens, that the
// hobbits' company moved on it, that the run opened with a card describing Hobbiton, that picking Weathertop describes
// it, that the portraits were drawn, that the cast lists every character and Frodo's card shows his stats and the Ring,
// that the faction panel shows the Free Peoples and Mordor at their fixed dispositions with no leader and no one
// dominated, that a turning point was laid over the map as a card, that the run ended with a chronicle and a summary,
// that the placement was made on a tick after the first, and that the page stayed responsive meanwhile: no long task (50 ms or more) on the page's main thread, and no gap of MAX_FRAME_GAP_MS (100 ms,
// the delay a person notices) or more between animation frames. It also checks that the runtime was loaded in the
// worker, not on the page.
//
// Then it picks Rohan and the Ents, seed 1, from the scenario list. On day 0 it checks that the map drew Fangorn and
// the Westfold's places, Derndingle and the Western Eaves among them, that picking Derndingle describes it, that the
// faction panel shows Fangorn neutral at +42 and Rohan led by Théoden, dominated by Gríma, that Théoden alone reads as
// dominated by Gríma in the cast and on his card, and that Treebeard and Gríma, who have no portrait yet, show their
// initials. Fate raises Gandalf healing Théoden by 20 on day 0, so that it comes to pass, and the run plays to its end
// while the faction panel and the cast are read on every animation frame. It checks that Fangorn's disposition moved
// from day to day while it was neutral until it joined the good side, that Théoden read as dominated by Gríma until
// the day he was freed and never after, and that the page stayed responsive, as above.
//
// Then it plays Helm's Deep, seed 14, in which the Hornburg is besieged and falls, and checks that each faction leans on
// one bar between good and evil and that the map marked the battle at the Hornburg.
//
// Last it plays the Ember War, the invented test world with three sides, seed 1, as its golden run has it. It checks that
// each faction leans on a bar for each side, in the order the sides are declared, that Quillmere's dispositions moved
// until it joined the Crown, that the Crown and the Marches becoming hostile, and the Marches and the Ashen Horde making
// peace, were laid over the map on a card, and that the map marked no battle where the two allies stood alone together
// at Scorchgate, and one there once they had fallen out. It also checks that the war's verdict had a card of its own and
// that the run went on past it to its ending, whose summary names it. Then it takes the offer to play on, and checks that
// the days go on after the ending, which stands, with the page as responsive as before. That Fate is closed then is the
// core's tests' to check: on this seed every anchor has rolled by the ending, so the page has no button left to look at.
// The Ember War prices Fate's points by the odds, so on day 0 the check also reads Fate's panel: every anchor is there, as
// one group since none has an arc, those that follow from another are folded under it without buttons, and the smoke at
// Scorchgate, the only hinge, alone has any. It places a point against the smoke there, reads both its chances and what a
// withdrawal would return, takes the point back and places it again. While the run plays, the card for Fate's moment may
// offer no other anchor. The smoke doesn't come to pass on this seed with or without the point, so the war goes as ever.
//
// Then it starts the War of the Ring, seed 1, the whole world: with its positions file the real map, without it one laid
// out from the travel days. On day 0 it checks that the map drew its places and armies, that region names show when the
// map is fitted and not up close, that the Galadhrim can be followed, with their strength and morale in the HUD, that the
// faction panel holds the 21 factions in a third of the page's height, and that the map's legend is folded. Then it
// follows the hobbits again and plays the opening weeks at 4×, with the page as responsive as before: four of them, to a
// day from 28 to 34, as the check reads the status only every so often.
import { chromium, type Browser, type Locator } from 'playwright-core';
import { preview } from 'vite';

const MAX_FRAME_GAP_MS = 100;

/** What the check keeps on the page's window while a run plays. */
interface Watched {
  longTasks: number[];
  maxFrameGap: number;
  watching: boolean;
  /** Reads the page on each animation frame, given what it returned for the same day before. */
  look: ((before: unknown) => unknown) | null;
  days: Record<number, unknown>;
}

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
    const w = window as unknown as Watched;
    w.longTasks = [];
    w.maxFrameGap = 0;
    w.watching = false;
    w.look = null;
    w.days = {};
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
      const day = /^Day (\d+) /.exec(document.querySelector('[data-testid="status"]')?.textContent ?? '');
      if (w.watching && w.look !== null && day !== null) {
        w.days[Number(day[1])] = w.look(w.days[Number(day[1])]);
      }
      requestAnimationFrame(frame);
    };
    requestAnimationFrame(frame);
  });

  /** Picks a scenario and a seed and starts the run, waiting until its day 0, dated `date`, and its map are drawn. */
  const startRun = async (scenario: string, seed: string, date: string, place: string) => {
    await page.getByLabel('Scenario').selectOption(scenario);
    await page.getByLabel('Seed').fill(seed);
    await page.getByRole('button', { name: 'Start' }).click();
    await page.getByTestId('status').filter({ hasText: `Day 0 · ${date}` }).waitFor();
    await page.locator(`[data-place="${place}"]`).waitFor();
  };

  /**
   * Plays the run with the button `play` until its status matches `until`, watching the page's responsiveness, and returns
   * what `w.look`, set on the page beforehand, saw on each day: it is called on every animation frame with what it last
   * returned for that day.
   */
  const playUntil = async <Seen>(play: Locator, until: RegExp) => {
    await page.evaluate(() => {
      const w = window as unknown as Watched;
      w.longTasks = [];
      w.maxFrameGap = 0;
      w.days = {};
      w.watching = true;
    });
    await play.click();
    await page.getByTestId('status').filter({ hasText: until }).waitFor({ timeout: 90_000 });
    const { longTasks, maxFrameGap, days } = await page.evaluate(() => {
      const w = window as unknown as Watched;
      w.watching = false;
      w.look = null;
      return { longTasks: w.longTasks, maxFrameGap: w.maxFrameGap, days: w.days };
    });
    return {
      longTasks,
      maxFrameGap,
      status: (await page.getByTestId('status').textContent()) ?? '',
      days: Object.entries(days as Record<string, Seen>)
        .map(([day, seen]) => ({ day: Number(day), ...seen }))
        .sort((a, b) => a.day - b.day),
    };
  };

  /** Plays the run that has been started to its end (`playUntil`). */
  const playToEnd = <Seen>() => playUntil<Seen>(page.getByRole('button', { name: 'Play', exact: true }), /Ended by/);

  const checkResponsive = ({ longTasks, maxFrameGap }: { longTasks: number[]; maxFrameGap: number }) => {
    check(longTasks.length === 0, `no long task on the page while it played (${longTasks.map(Math.round).join(', ') || 'none'})`);
    check(maxFrameGap < MAX_FRAME_GAP_MS, `animation frames kept coming (longest gap ${Math.round(maxFrameGap)} ms, under ${MAX_FRAME_GAP_MS})`);
  };

  await page.goto(url);
  await page.getByRole('button', { name: 'Start' }).waitFor({ timeout: 30_000 });
  const offeredInOrder = await page.getByLabel('Scenario').locator('option').evaluateAll((options) => options.map((o) => (o as HTMLOptionElement).value));
  const pickedFirst = await page.getByLabel('Scenario').inputValue();
  check(
    offeredInOrder.join(' ') === 'war-of-the-ring road-to-rivendell helms-deep rohan-and-the-ents the-ember-war' && pickedFirst === 'war-of-the-ring',
    `the War of the Ring leads the scenario list and is picked first, with the slices and the Ember War after it (${offeredInOrder.join(', ')})`,
  );
  await page.getByLabel('Scenario').selectOption('road-to-rivendell');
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

  // Rohan and the Ents, seed 1, with Fate raising the healing of Théoden to a certainty on day 0, so that both the
  // Entmoot and the king's freeing are seen: the map, the faction panel and Théoden's domination on day 0, then the
  // faction panel and the cast as they stood on each day while the run played.
  const offered = await page.getByLabel('Scenario').locator('option[value="rohan-and-the-ents"]').count();
  check(offered === 1, 'Rohan and the Ents is in the scenario list');
  if (offered === 1) {
    await startRun('rohan-and-the-ents', '1', '30 February 3019', 'derndingle');
    const rohanPlaces = await page.locator('[data-place]').count();
    const newPlaces = await page.locator('[data-place="derndingle"], [data-place="western-eaves"]').count();
    await page.locator('[data-place="derndingle"] .place-hit').dispatchEvent('pointerdown');
    const derndingle = (await page.getByTestId('place-card').textContent()) ?? '';
    await page.getByTestId('place-card').getByRole('button', { name: 'Close' }).click();
    const dayZeroFactions = (await page.getByTestId('factions').innerText()).replace(/\s+/g, ' ').trim();
    const dayZeroNeedles = await page.locator('[data-faction] .needle').count();
    const dayZeroNotes = await page.locator('.cast-note').allTextContents();
    await page.locator('.cast').getByRole('button', { name: 'Théoden' }).click();
    const theodenState = (await page.getByTestId('character-state').textContent()) ?? '';
    await page.getByTestId('character-card').getByRole('button', { name: 'Close' }).click();
    const placeholder = async (id: string) => ({
      map: (await page.locator(`[data-character="${id}"] text.initials`).textContent()) ?? '',
      mapImages: await page.locator(`[data-character="${id}"] image`).count(),
    });
    const treebeard = await placeholder('treebeard');
    const grima = await placeholder('grima');
    const castPlaceholders = await page.locator('.cast-member .cast-portrait.placeholder').allTextContents();

    const healing = page.locator('[data-anchor="gandalf-heals-theoden"]');
    await healing.getByRole('button', { name: '+20' }).click();
    await healing.getByTestId('placements').filter({ hasText: /\+20 on day 0 / }).waitFor();

    // How the faction panel and the cast stood on each day, read on every animation frame while the run plays.
    await page.evaluate(() => {
      const text = (selector: string) => document.querySelector(selector)?.textContent ?? '';
      (window as unknown as Watched).look = () => {
        const theoden = [...document.querySelectorAll('.cast-member')].find((b) => b.querySelector('.cast-name')?.textContent === 'Théoden');
        return {
          fangorn: `${text('[data-faction="fangorn"] .disposition')} ${text('[data-faction="fangorn"] .faction-side')}`,
          rohanLeader: text('[data-faction="rohan"] .faction-leader'),
          theoden: theoden?.querySelector('.cast-note')?.textContent ?? '',
        };
      };
    });
    const watched = await playToEnd<{ fangorn: string; rohanLeader: string; theoden: string }>();
    const { status: rohanStatus, days } = watched;
    const joined = days.findIndex((d) => d.fangorn.endsWith('good side'));
    const fangornMoved = new Set(days.map((d) => d.fangorn)).size;
    const freed = days.findIndex((d) => d.theoden === '');
    const dominated = (d: (typeof days)[number]) => d.theoden === 'dominated by Gríma' && d.rohanLeader === 'Led by Théoden, dominated by Gríma';

    console.log(`      ${rohanStatus} Fangorn day by day: ${days.map((d) => `${d.day}: ${d.fangorn}`).join('; ')}.`);
    console.log(`      Théoden day by day: ${days.map((d) => `${d.day}: ${d.theoden || 'free'}`).join('; ')}.`);
    check(rohanPlaces >= 11 && newPlaces === 2, `the map drew Fangorn and the Westfold's places, Derndingle and the Western Eaves among them (${rohanPlaces})`);
    check(/Derndingle.*Ents gather here.*Ways on: /.test(derndingle), 'picking Derndingle on the map describes it');
    check(
      dayZeroFactions ===
        'Rohan good side +80 Led by Théoden, dominated by Gríma The Free Peoples good side +100 No leader Isengard evil side −100 Led by Saruman Fangorn neutral +42 Led by Treebeard' &&
        dayZeroNeedles === 4,
      `on day 0 the faction panel shows Fangorn neutral and Rohan led by a dominated Théoden (${dayZeroFactions})`,
    );
    check(
      dayZeroNotes.join() === 'dominated by Gríma' && theodenState === 'dominated by Gríma',
      `on day 0 Théoden, and only he, reads as dominated by Gríma in the cast and on his card (${dayZeroNotes.join(', ')}; ${theodenState})`,
    );
    check(
      treebeard.map === 'T' && treebeard.mapImages === 0 && grima.map === 'G' && grima.mapImages === 0 && castPlaceholders.includes('T') && castPlaceholders.includes('G'),
      `Treebeard and Gríma, who have no portrait yet, show their initials on the map and in the cast (${castPlaceholders.join(', ')})`,
    );
    check(days[0]?.day === 0 && days.length >= 3, `each day of the run was seen (${days.map((d) => d.day).join(', ')})`);
    check(
      days[0]?.fangorn === '+42 neutral' && joined > 0 && days.slice(0, joined).every((d) => d.fangorn.endsWith('neutral')) && fangornMoved >= 3,
      `the faction panel showed Fangorn's disposition moving through the Entmoot until it joined the good side (on day ${days[joined]?.day})`,
    );
    check(
      freed > 0 &&
        days.slice(0, freed).every(dominated) &&
        days.slice(freed).every((d) => d.theoden === '' && !d.rohanLeader.includes('dominated')),
      `Théoden read as dominated by Gríma until he was freed (on day ${days[freed]?.day}), and not after`,
    );
    check(/Ended by \S+\./.test(rohanStatus), 'Rohan and the Ents played to its end');
    checkResponsive(watched);
  }

  // Helm's Deep, seed 14: the Hornburg is besieged and falls.
  await startRun('helms-deep', '14', '2 March 3019', 'hornburg');
  const deepFactions = await page.locator('[data-faction]').count();
  const deepBars = await page.locator('[data-faction] .disposition-bar.between').count();
  const deepSideBars = await page.locator('.side-bar').count();
  await page.evaluate(() => {
    (window as unknown as Watched).look = () => ({ battle: document.querySelector('[data-place="hornburg"] .battle') !== null });
  });
  const deep = await playToEnd<{ battle: boolean }>();
  console.log(`      ${deep.status} A battle marked at the Hornburg on days ${deep.days.filter((d) => d.battle).map((d) => d.day).join(', ')}.`);
  check(deepFactions === 4 && deepBars === 4 && deepSideBars === 0, `in Helm's Deep each faction leans on one bar between good and evil (${deepBars} of ${deepFactions})`);
  check(deep.days[0]?.battle === false && deep.days.some((d) => d.battle), 'the map marked the battle at the Hornburg, and none there on day 0');
  check(deep.status.includes('Ended by hornburg-falls.'), "Helm's Deep played to its end");
  checkResponsive(deep);

  // The Ember War, seed 1: three sides, two of them allies who fall out partway through.
  await startRun('the-ember-war', '1', '1 Sowing 412', 'scorchgate');
  const bars = await page.locator('[data-faction]').evaluateAll((factions) =>
    factions.map((f) => {
      const read = (bar: Element) => `${bar.querySelector('.side-name')?.textContent} ${bar.querySelector('.disposition')?.textContent}${bar.classList.contains('on') ? ' on' : ''}`;
      return `${f.querySelector('.faction-name')?.textContent}: ${[...f.querySelectorAll('.side-bar')].map(read).join(', ')}`;
    }),
  );
  const oneBar = await page.locator('.disposition-bar.between').count();

  // Fate's panel there: what it lists and where it has buttons, and then a point on its only hinge.
  const war = page.locator('.fate-section .war');
  const listed = await war.locator('[data-anchor]').evaluateAll((anchors) =>
    anchors.map((a) => ({
      id: (a as HTMLElement).dataset.anchor,
      under: a.parentElement?.closest<HTMLElement>('[data-anchor]')?.dataset.anchor ?? null,
      folded: a.closest('details:not([open])') !== null,
      buttons: [...a.querySelectorAll('button')].map((b) => b.textContent).join(', '),
    })),
  );
  const arcs = await war.locator('.arc').count();
  const smoke = war.locator('[data-anchor="the-smoke-at-scorchgate"]');
  const smokeSays = (await smoke.textContent()) ?? '';
  const against = smoke.getByRole('button', { name: '−1 less likely' });
  const withdraw = smoke.getByRole('button', { name: /^Withdraw/ });
  const points = page.locator('.fate-section').getByTestId('fate');
  await against.click();
  await smoke.getByTestId('chances').waitFor();
  const chances = (await smoke.getByTestId('chances').textContent()) ?? '';
  const otherWay = await smoke.getByRole('button', { name: '+1 more likely' }).isDisabled();
  const offersBack = (await withdraw.textContent()) ?? '';
  const pointsPlaced = (await points.textContent()) ?? '';
  await withdraw.click();
  await points.filter({ hasText: '12 of 12 fate points free' }).waitFor();
  await against.click();
  await points.filter({ hasText: '11 of 12 fate points free' }).waitFor();

  await page.evaluate(() => {
    (window as unknown as Watched).look = (before) => {
      // A card can go before its day does, so what the day's cards have said, and the anchors Fate's moment offered, are kept.
      const { cards: said, offered } = (before as { cards: string; offered: string[] } | undefined) ?? { cards: '', offered: [] };
      const moment = [...document.querySelectorAll('[aria-label="Fate\'s moment"] .roll-name')].map((n) => n.textContent ?? '');
      const now = [...document.querySelectorAll('[data-testid="card"], [data-testid="verdict-card"]')].map((c) => c.textContent ?? '').join(' ');
      const quillmere = document.querySelector('[data-faction="quillmere"]');
      return {
        quillmere: `${[...(quillmere?.querySelectorAll('.disposition') ?? [])].map((d) => d.textContent).join(' ')} ${quillmere?.querySelector('.faction-side')?.textContent}`,
        battle: document.querySelector('[data-place="scorchgate"] .battle') !== null,
        cards: said.includes(now) ? said : `${said} ${now}`,
        offered: [...new Set([...offered, ...moment])],
      };
    };
  });
  const ember = await playToEnd<{ quillmere: string; battle: boolean; cards: string; offered: string[] }>();
  const smokePlacements = (await smoke.getByTestId('placements').textContent()) ?? '';
  const momentsOffered = ember.days.flatMap((d) => d.offered.map((name) => `${name} on day ${d.day}`));
  const joinedCrown = ember.days.findIndex((d) => d.quillmere.endsWith('the Crown side'));
  const fellOut = ember.days.findIndex((d) => /the Crown and the Marches are friends no longer/.test(d.cards));
  const besieged = ember.days.findIndex((d) => d.battle);
  const allied = ember.days.findIndex((d, i) => i > besieged && !d.battle);
  const fought = ember.days.findIndex((d, i) => i > allied && d.battle);

  console.log(`      ${ember.status} Quillmere day by day: ${ember.days.map((d) => `${d.day}: ${d.quillmere}`).join('; ')}.`);
  console.log(`      A battle marked at Scorchgate on days ${ember.days.filter((d) => d.battle).map((d) => d.day).join(', ')}.`);
  check(
    bars.length === 4 && oneBar === 0 && bars.every((b) => /: the Crown \S+( on)?, the Marches \S+( on)?, the Ashen Horde \S+( on)?$/.test(b)),
    `in the Ember War each faction leans on a bar for each of the three sides (${bars.join('; ')})`,
  );
  check(
    bars[3] === 'Quillmere: the Crown +20, the Marches +10, the Ashen Horde 0' && bars[0].startsWith('Vellmark: the Crown +100 on, '),
    'on day 0 Quillmere is on no side, and Vellmark on the Crown',
  );
  check(
    joinedCrown > 0 && ember.days.slice(0, joinedCrown).every((d) => d.quillmere.endsWith('neutral')) && new Set(ember.days.map((d) => d.quillmere)).size >= 3,
    `the faction panel showed Quillmere's dispositions moving until it joined the Crown (on day ${ember.days[joinedCrown]?.day})`,
  );
  check(
    fellOut > 0 && /the Marches and the Ashen Horde lay down their quarrel/.test(ember.days[fellOut].cards),
    `the allies falling out, and the peace with the horde, were laid over the map on a card (on day ${ember.days[fellOut]?.day})`,
  );
  check(
    besieged > 0 && allied > besieged && fought === fellOut && fought === allied + 1,
    `the map marked no battle where the allies stood together at Scorchgate (day ${ember.days[allied]?.day}), and one once they had fallen out (day ${ember.days[fought]?.day})`,
  );
  check(
    arcs === 0 &&
      listed.length === 9 &&
      listed
        .filter((a) => a.under !== null)
        .map((a) => `${a.id} under ${a.under}`)
        .sort()
        .join() === 'the-lamp-goes-out under quillmere-rises,the-margrave-yields under the-margraves-bargain,word-of-the-bargain under the-margraves-bargain' &&
      listed.every((a) => a.folded === (a.under !== null)),
    `Fate's panel lists every anchor of the Ember War on day 0 in one group, with those that follow from another folded under it (${listed.length})`,
  );
  check(
    listed
      .filter((a) => a.buttons !== '')
      .map((a) => `${a.id}: ${a.buttons}`)
      .join() === 'the-smoke-at-scorchgate: −1 less likely, +1 more likely, Withdraw' && /50%Not before day 7 · a fire song of the horde/.test(smokeSays),
    `only its hinge has buttons, for a point against it and one for it, and it says its source (${smokeSays})`,
  );
  check(
    chances === '33.3% now, 26.1% once every point on it counts as early, from day 5' &&
      otherWay &&
      offersBack === 'Withdraw: returns 1' &&
      pointsPlaced.trim() === '11 of 12 fate points free',
    `with a point against it, it says both chances and what a withdrawal would return, and takes none for it (${chances}; ${offersBack}; ${pointsPlaced.trim()})`,
  );
  check(
    smokePlacements === '-1 on day 0 · refunded, -1 on day 0 · spent',
    `the point was taken back in full on its day, placed again, and spent when the smoke rolled (${smokePlacements})`,
  );
  check(
    momentsOffered.length === 1 && momentsOffered[0].startsWith('The smoke at Scorchgate on day '),
    `the card for Fate's moment offered the hinge and no other anchor (${momentsOffered.join(', ') || 'none'})`,
  );
  check(ember.status.includes('Ended by crown-wins.'), 'the Ember War played to its end');
  checkResponsive(ember);

  // Its verdict, some days before its ending, and then the days after that, which the page plays only when asked to.
  const verdictCard = ember.days.map((d) => /The war is decided · day (\d+) · .*For the Crown side/.exec(d.cards)).find((m) => m !== null);
  const verdictOn = Number(verdictCard?.[1]);
  const endedOn = ember.days[ember.days.length - 1].day;
  const summed = (await page.getByTestId('summary-verdict').textContent()) ?? '';
  check(
    verdictOn > 0 && verdictOn < endedOn && summed === `The war was decided for the Crown side, by horde-broken on day ${verdictOn}.`,
    `the war's verdict had a card of its own (on day ${verdictOn}), and the run went on past it to its ending (on day ${endedOn}), whose summary names it`,
  );
  const laterDays = new RegExp(`^Day (${[4, 5, 6, 7, 8, 9].map((n) => endedOn + n).join('|')}) `);
  const after = await playUntil(page.getByTestId('summary').getByRole('button', { name: 'Play on' }), laterDays);
  await page.getByRole('button', { name: 'Pause' }).click();
  await page.getByTestId('status').filter({ hasText: /· paused$/ }).waitFor();
  const endings = await page.getByTestId('chronicle').locator('li.tone-end').count();
  console.log(`      ${after.status} ${endings} entries for its verdict and its ending.`);
  check(
    laterDays.test(after.status) && after.status.endsWith(`· Ended by crown-wins on day ${endedOn} · playing on…`) && endings === 2,
    'asked to, the run played on past its ending, which stands, and nothing ended or decided it again',
  );
  checkResponsive(after);

  // The War of the Ring, seed 1: the whole world on day 0, an army followed, then the opening weeks played at 4×.
  await startRun('war-of-the-ring', '1', '23 September 3018', 'hobbiton');
  const warPlaces = await page.locator('[data-place]').count();
  const warArmies = await page.locator('[data-token][data-kind="army"]').count();
  const regionsFollowing = await page.locator('[data-region]').count();
  await page.getByRole('button', { name: 'Fit' }).click();
  await page.locator('[data-region]').first().waitFor();
  const regionsFitted = await page.locator('[data-region]').allTextContents();
  const legendFolded = await page.getByTestId('legend').evaluate((legend) => legend instanceof HTMLDetailsElement && !legend.open);
  const factionLines = await page.locator('[data-faction]').count();
  const factionsHeight = (await page.getByTestId('factions').boundingBox())?.height ?? Infinity;
  const viewportHeight = page.viewportSize()?.height ?? 0;
  await page.locator('[data-token="galadhrim"]').dispatchEvent('pointerdown');
  await page.getByTestId('hud-army').waitFor();
  const armyHud = (await page.getByTestId('hud').innerText()).replace(/\s+/g, ' ').trim();
  const armyFollowed = await page.locator('[data-token="galadhrim"] .army-frame.followed').count();
  await page.locator('[data-token="hobbits"]').dispatchEvent('pointerdown');
  await page.locator('[data-testid="hud"][data-kind="company"]').waitFor();
  await page.getByRole('button', { name: 'Follow' }).click();
  console.log(`      The War on day 0: ${warPlaces} places, ${warArmies} armies, regions at Fit: ${regionsFitted.join(', ')}.`);
  check(warPlaces >= 100 && warArmies >= 20, `the map drew the whole world's places and armies (${warPlaces} places, ${warArmies} armies)`);
  check(regionsFollowing === 0 && regionsFitted.length >= 5, `region names show when zoomed out, and not up close (${regionsFitted.length} at Fit)`);
  check(
    /^The Galadhrim .*Lórien · strength 3,000 · morale \d+/.test(armyHud) && armyFollowed === 1,
    `an army can be followed as a company can, and the HUD tells its strength and morale (${armyHud})`,
  );
  check(
    factionLines === 21 && factionsHeight <= viewportHeight * 0.35 && legendFolded,
    `the faction panel holds the War's ${factionLines} factions in ${Math.round(factionsHeight)} px of ${viewportHeight}, and the map's legend is folded`,
  );
  const stopAtTurningPoints = page.getByRole('checkbox', { name: 'Stop at turning points' });
  if (await stopAtTurningPoints.isChecked()) {
    await stopAtTurningPoints.uncheck();
  }

  const hobbitsAtDayZero = await hobbitsAt();
  const firstWeeks = await playUntil(page.getByRole('button', { name: 'Play', exact: true }), /^Day (2[89]|3[0-4]) /);
  await page.getByRole('button', { name: 'Pause' }).click();
  console.log(`      ${firstWeeks.status}; longest frame gap ${Math.round(firstWeeks.maxFrameGap)} ms.`);
  check((await hobbitsAt()) !== hobbitsAtDayZero, 'the War played its opening weeks, and the hobbits moved on the map');
  checkResponsive(firstWeeks);
} finally {
  await browser.close();
  await server.close();
}

console.log(failures.length === 0 ? 'The page works.' : `${failures.length} checks failed: ${failures.join('; ')}`);
process.exit(failures.length === 0 ? 0 : 1);
