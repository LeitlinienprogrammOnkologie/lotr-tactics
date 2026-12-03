// The chronicle as the viewer shows it: one heading for each day, and under it that day's entries, coloured by their
// tone. "Key events" folds away the setting out of companies and armies, which is most of the chronicle on a journey,
// and greys their arrivals, so sightings, anchors and battles stand out (as match engines offer key highlights or all).
import { useEffect, useRef } from 'react';
import type { ChronicleEntry, SideSnapshot } from '../core/types.ts';
import { isTravel, severityOf, toneOf, withoutDate } from './pacing.ts';

export type Detail = 'key' | 'all';

const shown = (entry: ChronicleEntry, detail: Detail) => detail === 'all' || !isTravel(entry.kind) || entry.kind.endsWith('rrival');

export function Chronicle({ entries, detail, sides }: { entries: ChronicleEntry[]; detail: Detail; sides: readonly SideSnapshot[] }) {
  const end = useRef<HTMLDivElement>(null);
  useEffect(() => {
    end.current?.scrollIntoView({ block: 'nearest' });
  }, [entries, detail]);

  const days: { tick: number; date: string; entries: ChronicleEntry[] }[] = [];
  for (const entry of entries) {
    if (!shown(entry, detail)) {
      continue;
    }

    const last = days[days.length - 1];
    if (last !== undefined && last.tick === entry.tick) {
      last.entries.push(entry);
    } else {
      days.push({ tick: entry.tick, date: entry.date, entries: [entry] });
    }
  }

  const latest = entries.length > 0 ? entries[entries.length - 1].tick : -1;
  return (
    <div className="chronicle" data-testid="chronicle">
      {days.map((day) => (
        <section key={day.tick} className={`day${day.tick === latest ? ' latest' : ''}`}>
          <h3>
            <span className="day-number">Day {day.tick}</span> {day.date}
          </h3>
          <ol>
            {day.entries.map((entry, i) => (
              <li key={i} className={`tone-${toneOf(entry.kind, sides)} severity-${severityOf(entry.kind)}${isTravel(entry.kind) ? ' travel' : ''}`}>
                {withoutDate(entry)}
              </li>
            ))}
          </ol>
        </section>
      ))}
      <div ref={end} />
    </div>
  );
}
