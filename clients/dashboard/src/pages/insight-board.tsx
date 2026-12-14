import { useState } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import type { Report } from "@/api/insight";

type Unit = { id: string; name: string };
const limit = 4;

function basis({ data }: Report) {
  return JSON.stringify([data.dimension, data.metric, data.from, data.until, data.region ?? ""]);
}

// Store only IDs. Every render resolves values against this page's current authorized list.
export function ReportBoard({ units, reports, pending }: { units: Unit[]; reports: Report[]; pending: boolean }) {
  const { t } = useTranslation("common");
  const [unit, setUnit] = useState("");
  const eligible = reports.filter(r => !r.refreshFailed && !r.data.feed?.fault && r.data.groups.length &&
    r.data.dimension === "region" && ["posted-omr-v1", "posted-count-v1"].includes(r.data.metric));
  const options = units.filter(u => eligible.some(r => r.unitId === u.id));
  const active = options.find(u => u.id === unit) ?? options[0];
  if (!active) return null;
  const rows = eligible.filter(r => r.unitId === active.id);
  // Losing a row or changing its comparison basis resets selection. A new revision
  // with the same basis updates values and provenance without retaining a snapshot.
  const key = JSON.stringify([active.id, rows.map(r => [r.id, basis(r)])]);
  return <section aria-label={t("product.board")} aria-busy={pending}
    className="grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4 wrap-anywhere">
    <h2 className="font-semibold">{t("product.board")}</h2>
    <p className="text-sm">{t("product.boardHint")}</p>
    <label>{t("product.unit")}
      <select className="block w-full rounded border bg-[var(--color-card)] p-2"
        disabled={pending} value={active.id} onChange={event => setUnit(event.target.value)}>
        {options.map(u => <option key={u.id} value={u.id}>{u.name}</option>)}
      </select>
    </label>
    <Selection key={key} rows={rows} pending={pending} />
  </section>;
}

function Selection({ rows, pending }: { rows: Report[]; pending: boolean }) {
  const { t, i18n } = useTranslation("common");
  const [ids, setIds] = useState<string[]>([]);
  const chosen = rows.filter(r => ids.includes(r.id));
  const first = chosen[0];
  // A code may be shared by different owners. Use the authorized report ID without exposing the owner.
  const name = (r: Report) => <bdi>{r.code}{rows.some(other => other.id !== r.id && other.code === r.code) &&
    <span dir="ltr" className="text-sm"> · {r.id}</span>}</bdi>;
  const label = (r: Report) => r.data.metric === "posted-count-v1" ? t("product.count") : t("product.revenue") + " (OMR)";
  const count = first?.data.metric === "posted-count-v1";
  const format = new Intl.NumberFormat(i18n.language, count ? {} : { minimumFractionDigits: 3, maximumFractionDigits: 3 });
  const values = chosen.map(r => count ? r.data.groups.reduce((sum, g) => sum + g.count, 0) : r.data.totalBaisa / 1000);
  const maximum = Math.max(0, ...values);
  if (pending) return <p role="status">{t("product.loading")}</p>;
  return <>
    <fieldset className="grid min-w-0 gap-2 sm:grid-cols-2">
      <legend className="mb-2">{t("product.boardPick")}</legend>
      {rows.map(row => {
        const checked = ids.includes(row.id);
        const disabled = !checked && (ids.length >= limit || (first && basis(first) !== basis(row)));
        return <label key={row.id} className="flex min-w-0 items-start gap-2 rounded border p-2">
          <input type="checkbox" className="mt-1" checked={checked} disabled={disabled}
            onChange={() => setIds(checked ? ids.filter(id => id !== row.id) : [...ids, row.id])} />
          <span><span className="font-semibold">{name(row)}</span> · {label(row)}
            <span className="block text-sm">{t("product.from")} <bdi>{row.data.from}</bdi> · {t("product.until")} <bdi>{row.data.until}</bdi>
              {row.data.region && <> · <bdi>{row.data.region}</bdi></>}</span>
          </span>
        </label>;
      })}
    </fieldset>
    <div className="flex flex-wrap items-center gap-3">
      <span role="status">{t("product.boardSelected")} <bdi>{chosen.length} / {limit}</bdi></span>
      <Button type="button" variant="outline" disabled={!chosen.length} onClick={() => setIds([])}>{t("product.boardClear")}</Button>
    </div>
    {first && <figure className="grid min-w-0 gap-3">
      <figcaption className="font-semibold">{t("product.total")} · {label(first)}</figcaption>
      <dl className="grid min-w-0 gap-3">
        {chosen.map((row, index) => <div key={row.id}>
          <dt>{name(row)} · {t("product.latest")} {row.version} · {t("product.version")} <bdi title={row.data.datasetVersion}>{row.data.datasetVersion.slice(0, 12)}</bdi></dt>
          <dd className="font-semibold tabular-nums"><bdi>{format.format(values[index])}</bdi>
            <div aria-hidden="true" className="h-3 rounded bg-[var(--color-primary)]"
              style={{ width: (maximum ? values[index] / maximum * 100 : 0) + "%" }} />
          </dd>
        </div>)}
      </dl>
    </figure>}
  </>;
}
