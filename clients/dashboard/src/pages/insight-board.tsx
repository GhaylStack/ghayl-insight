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
  const selected = new Map(rows.map(row => [row.id, row]));
  const chosen = ids.flatMap(id => selected.get(id) ?? []);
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
    <p className="text-sm">{t("product.boardPair")}</p>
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
    {chosen.length === 2 && <RegionalDifferences reference={first} comparison={chosen[1]}
      swap={() => setIds([chosen[1].id, first.id])} />}
  </>;
}

function RegionalDifferences({ reference, comparison, swap }: {
  reference: Report; comparison: Report; swap: () => void;
}) {
  const { t, i18n } = useTranslation("common");
  const count = reference.data.metric === "posted-count-v1";
  // Subtract integer baisa before formatting. An absent region and a reported zero
  // contribute equally to the total, but have different meanings in the table.
  const values = (report: Report) => new Map(report.data.groups.map(g => [g.name, count ? g.count : g.baisa]));
  const left = values(reference);
  const right = values(comparison);
  const regions = [...new Set([...left.keys(), ...right.keys()])].map(name => {
    const a = left.get(name);
    const b = right.get(name);
    return { name, a, b, difference: (b ?? 0) - (a ?? 0) };
  }).sort((a, b) => Math.abs(b.difference) - Math.abs(a.difference) || a.name.localeCompare(b.name, i18n.language));
  const digits = count ? 0 : 3;
  const options = { minimumFractionDigits: digits, maximumFractionDigits: digits };
  const plain = new Intl.NumberFormat(i18n.language, options);
  const signed = new Intl.NumberFormat(i18n.language, { ...options, signDisplay: "exceptZero" });
  const cell = (value?: number, delta = false) => value === undefined ? t("product.boardAbsent") :
    <bdi>{(delta ? signed : plain).format(count ? value : value / 1000)}</bdi>;
  const heading = (report: Report) => <>
    <bdi dir="ltr" className="block">{report.code}</bdi>
    {reference.code === comparison.code && <bdi dir="ltr" className="block text-xs font-normal">{report.id}</bdi>}
  </>;
  const sum = (values: Map<string, number>) => [...values.values()].reduce((total, current) => total + current, 0);
  const a = sum(left);
  const b = sum(right);
  return <section className="grid min-w-0 gap-2 border-t pt-3" aria-label={t("product.boardRegions")}>
    <div className="flex flex-wrap items-center justify-between gap-2">
      <h3 className="font-semibold">{t("product.boardRegions")}</h3>
      <Button type="button" variant="outline" onClick={swap}>{t("product.boardSwap")}</Button>
    </div>
    <p className="text-sm">{t("product.boardExplain")}</p>
    <div className="max-h-96 overflow-auto rounded border" role="region" tabIndex={0} aria-label={t("product.regionChanges")}>
      <table className="w-full text-sm tabular-nums [&_th]:p-2 [&_td]:p-2 [&_td]:text-end [&_th]:text-start">
        <caption className="p-2 text-start font-medium" aria-live="polite">
          {count ? t("product.count") : t("product.revenue") + " (OMR)"} · <bdi dir="ltr">{comparison.code}</bdi> − <bdi dir="ltr">{reference.code}</bdi>
        </caption>
        <thead className="sticky top-0 bg-[var(--color-muted)]"><tr>
          <th scope="col">{t("product.region")}</th>
          <th scope="col">{t("product.boardRef")}{heading(reference)}</th>
          <th scope="col">{t("product.boardOther")}{heading(comparison)}</th>
          <th scope="col">{t("product.boardDelta")}</th>
        </tr></thead>
        <tbody>{regions.map(row => <tr className="border-t" key={row.name}>
          <th className="font-normal" scope="row"><bdi>{row.name}</bdi></th>
          <td className="whitespace-nowrap">{cell(row.a)}</td><td className="whitespace-nowrap">{cell(row.b)}</td>
          <td className="whitespace-nowrap font-medium">{cell(row.difference, true)}</td>
        </tr>)}</tbody>
        <tfoot className="border-t font-semibold"><tr>
          <th scope="row">{t("product.total")}</th><td>{cell(a)}</td><td>{cell(b)}</td><td>{cell(b - a, true)}</td>
        </tr></tfoot>
      </table>
    </div>
  </section>;
}
