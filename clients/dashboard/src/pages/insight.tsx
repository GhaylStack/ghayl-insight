import { useEffect, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { ReportBoard } from "./insight-board";
import { download, getRecords, readReport, saveRecord, previewFeed, type Change, type Details, type Period, type Report } from "@/api/insight";

const panel = "grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const subtle = "text-sm text-[var(--color-muted-foreground)]";
const select = "block w-full rounded-md border bg-[var(--color-card)] p-2";
const actions = "flex flex-wrap items-center gap-2";

export function InsightPage() {
  const { t } = useTranslation("common");
  const { user, permissionsHydrated, impersonation } = useAuth();
  if (!permissionsHydrated) return <p role="status">{t("product.loading")}</p>;
  if (impersonation || !user?.permissions.includes("Permissions.Insight.Records.View"))
    return <p role="alert">{t("product.denied")}</p>;
  const scope = JSON.stringify([user.tenant, user.id]);
  return <Workspace key={scope} scope={scope} edit={user.permissions.includes("Permissions.Insight.Records.Manage")} />;
}

function period(form: FormData) {
  return { from: String(form.get("from")), until: String(form.get("until")), region: String(form.get("region")).trim() };
}

function Dates({ defaults }: { defaults?: Period }) {
  const { t } = useTranslation("common");
  return <>
    <label>{t("product.from")}<Input name="from" type="date" required defaultValue={defaults?.from} /></label>
    <label>{t("product.until")}<Input name="until" type="date" required defaultValue={defaults?.until} /></label>
    <label>{t("product.region")} · {t("product.optional")}<Input name="region" maxLength={160} defaultValue={defaults?.region ?? ""} /></label>
  </>;
}

function Workspace({ scope, edit }: { scope: string; edit: boolean }) {
  const { t, i18n } = useTranslation("common");
  const [page, setPage] = useState(1);
  const [editing, setEditing] = useState("");
  const client = useQueryClient();
  const id = new URLSearchParams(location.search).get("report");
  const list = useQuery({
    queryKey: ["insight", scope, "list", id, page], queryFn: () => getRecords(page, id),
    retry: false, gcTime: 0, refetchOnMount: "always", refetchInterval: 60000,
  });
  const items = list.isError ? [] : list.data?.items ?? [];
  const current = items.find(x => x.id === editing);
  const mutation = useMutation({
    mutationFn: saveRecord,
    onSuccess: () => { setEditing(""); return client.invalidateQueries({ queryKey: ["insight", scope] }); },
    onError: error => {
      if (error instanceof ApiRequestError && [401, 403, 404].includes(error.status)) {
        void client.resetQueries({ queryKey: ["insight", scope] });
      } else if (error instanceof ApiRequestError && error.status === 422) {
        // Keep the draft for correction and show the newly recorded failure.
        void client.invalidateQueries({ queryKey: ["insight", scope, "list"] });
      }
    },
    retry: false, gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const filters = period(data);
    const source = data.get("sourceAt");
    mutation.mutate({
      ...filters, region: filters.region || undefined,
      action: current ? "refresh" : "save", code: current?.code ?? String(data.get("code")),
      unitId: current?.unitId ?? String(data.get("unitId")), version: current?.version ?? 0,
      shared: data.has("shared"), sourceAt: source ? source + ":00+04:00" : undefined,
      note: String(data.get("note")).trim() || undefined, text: String(data.get("text")),
      metric: String(data.get("metric")), dimension: "region",
    }, { onSuccess: () => form.reset() });
  }

  const error = list.error ?? mutation.error;
  const status = error instanceof ApiRequestError ? error.status : 0;
  const busy = mutation.isPending;
  const denied = status === 401 || status === 403;
  const unitName = (unit: {name: string; arabicName?: string}) =>
    i18n.dir() === "rtl" && unit.arabicName ? unit.arabicName : unit.name;
  return (
    <section className="mx-auto grid min-w-0 max-w-5xl gap-5 text-[var(--color-foreground)]">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-bold">{t("product.title")}</h1>
          <p className={subtle}>{t("product.summary")}</p>
        </div>
        {id && <a href="/insight">{t("product.all")}</a>}
        <Button variant="outline" onClick={() => { mutation.reset(); void list.refetch(); }}>{t("product.retry")}</Button>
      </header>
      {error && <p role="alert" className="text-[var(--color-destructive)]">
        {denied ? t("product.denied") : status === 409 ? t("product.conflict")
          : status === 400 || status === 422 ? t("product.invalid") : t("product.failure")}
      </p>}
      {mutation.isSuccess && <p role="status">{t("product.saved")}</p>}
      {edit && !denied && list.data?.feedEnabled && !list.isError && <Connector
        key={JSON.stringify([id, page, items.map(x => [x.id, x.version]), list.data.units.map(u => u.id)])}
        units={list.data.units.map(u => ({ id: u.id, name: unitName(u) }))}
        items={items.filter(r => r.owned && !r.shared)} busy={busy}
        save={change => mutation.mutate(change)}
        denied={() => void client.resetQueries({ queryKey: ["insight", scope] })} />}
      {edit && !denied && !list.isError && <form className={panel} key={current ? current.id + ":" + current.version : "create"} onSubmit={submit}>
        <h2 className="font-semibold">{current ? t("product.run") : t("product.save")}</h2>
        <p className={subtle}>{t("product.format")}</p>
        <div className="grid min-w-0 gap-3 sm:grid-cols-2">
          <label>{t("product.code")}<Input name="code" required maxLength={64} dir="ltr" readOnly={!!current} defaultValue={current?.code} /></label>
          <label>{t("product.unit")}<select className={select} name="unitId" required disabled={!!current} defaultValue={current?.unitId ?? ""}>
            <option value="">{t("product.choose")}</option>
            {list.data?.units?.map(u => <option key={u.id} value={u.id}>{unitName(u)}</option>)}
          </select></label>
          <Dates defaults={current?.data} />
          <label>{t("product.sourceAt")}<Input type="datetime-local" name="sourceAt" /></label>
          <label>{t("product.metric")}<select className={select} name="metric" defaultValue={current?.data.metric}>
            <option value="posted-omr-v1">{t("product.revenue")}</option>
            <option value="posted-count-v1">{t("product.count")}</option>
          </select></label>
          <label>{t("product.note")}<Input name="note" maxLength={160} defaultValue={current?.data.note ?? ""} /></label>
          <label className="grid gap-2 sm:col-span-2">
            {t("product.source")}
            <span className={subtle}>{t("product.formatRows")}</span>
            <textarea name="text" rows={5} maxLength={64000} dir="ltr" required
              className="w-full rounded-md border border-[var(--color-border)] bg-transparent p-3 font-mono text-sm"
              placeholder="2026-06-01,Muscat,posted,OMR,1250" />
          </label>
        </div>
        <label><input type="checkbox" required /> {t("product.approval")}</label>
        <label><input type="checkbox" name="shared" defaultChecked={current?.shared} /> {t("product.share")}</label>
        <div className={actions}>
          <Button disabled={busy} type="submit">{current ? t("product.refresh") : t("product.save")}</Button>
          {current && <Button type="button" variant="outline" onClick={() => setEditing("")}>{t("product.cancel")}</Button>}
        </div>
      </form>}
      {list.isPending && <p role="status">{t("product.loading")}</p>}
      {!denied && !list.isError && list.data && <>
        {!items.length && <p>{t("product.empty")}</p>}
        {!id && items.length > 1 && <ReportBoard key={JSON.stringify([page, edit, list.data.units.map(u => u.id)])}
          units={list.data.units.map(u => ({ id: u.id, name: unitName(u) }))} reports={items}
          pending={list.isFetching} />}
        {new Set(items.map(x => x.data.datasetVersion)).size > 1 && <p role="status">{t("product.mix")}</p>}
        {items.map(report => {
          const unit = list.data?.units.find(u => u.id === report.unitId);
          return <article className={panel + " wrap-anywhere"} key={report.id + ":" + report.version}>
            <div className={actions}>
              <h2 className="font-mono text-lg font-semibold"><bdi>{report.code}</bdi></h2>
              {unit && <bdi>{unitName(unit)}</bdi>}
              <span>{report.shared ? t("product.shared") : t("product.private")}</span>
              <a className="underline" href={"/insight?report=" + report.id}>{t("product.open")}</a>
            </div>
            {edit && report.owned && !!report.data.feed?.intervalHours && <Button className="justify-self-start"
              disabled={busy} variant="outline" onClick={() => mutation.mutate({
                action: "pause", code: report.code, unitId: report.unitId, version: report.version, shared: false,
              })}>{t("product.pauseFeed")}</Button>}
            {edit && report.owned && !report.data.feed?.intervalHours && <div className={actions}>
              <Button variant="outline" disabled={busy} onClick={() => {
                setEditing(report.id);
                requestAnimationFrame(() => document.querySelector<HTMLInputElement>('input[name="code"]')?.focus());
              }}>{t("product.refresh")}</Button>
              <Button variant="outline" disabled={busy} onClick={() => mutation.mutate({
                action: "share", code: report.code, unitId: report.unitId, version: report.version, shared: !report.shared,
              })}>{report.shared ? t("product.unshare") : t("product.share")}</Button>
            </div>}
            <Tiles report={report} scope={scope} />
          </article>;
        })}
      </>}
      {(page > 1 || list.data?.more) && <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="outline" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>
        <span>{t("product.page")} {page}</span>
        <Button variant="outline" disabled={busy || !list.data?.more} onClick={() => setPage(page + 1)}>{t("product.next")}</Button>
      </div>}
    </section>
  );
}

function RevisionComparison({ before, after, revision, report }: {
  before: Details; after: Details; revision: number; report: Report;
}) {
  const { t, i18n } = useTranslation("common");
  if (before.from !== after.from || before.until !== after.until ||
    (before.region ?? "") !== (after.region ?? "") || before.dimension !== after.dimension ||
    before.metric !== after.metric || after.datasetVersion !== report.data.datasetVersion) {
    return <p role="alert">{t("product.compareMismatch")}</p>;
  }

  const options: Intl.NumberFormatOptions = {
    style: "currency", currency: "OMR", minimumFractionDigits: 3, maximumFractionDigits: 3,
  };
  const money = new Intl.NumberFormat(i18n.language, options);
  const change = new Intl.NumberFormat(i18n.language, { ...options, signDisplay: "exceptZero" });
  const rows = (data: Details) => data.groups.reduce((sum, group) => sum + group.count, 0);
  const difference = (value: number) => value.toLocaleString(i18n.language, { signDisplay: "exceptZero" });
  const previous = new Map(before.groups.map(g => [g.name, g]));
  const current = new Map(after.groups.map(g => [g.name, g]));
  const regions = [...new Set([...previous.keys(), ...current.keys()])].map(name => {
    const old = previous.get(name);
    const next = current.get(name);
    return {
      name, added: !old, removed: !next,
      baisa: (next?.baisa ?? 0) - (old?.baisa ?? 0),
      count: (next?.count ?? 0) - (old?.count ?? 0),
    };
  }).filter(g => g.baisa || g.count).sort((a, b) => Math.abs(b.baisa) - Math.abs(a.baisa));
  return <section className={panel} aria-label={t("product.compare")} aria-live="polite">
    <h3 className="font-semibold">{t("product.change")}</h3>
    <p className={subtle}>{t("product.comparePeriod")} <bdi>{before.from}</bdi> · {t("product.until")} <bdi>{before.until}</bdi>
      {before.region && <> · <bdi>{before.region}</bdi></>}</p>
    <div className="grid gap-3 sm:grid-cols-2">
      <div className="grid gap-1">
        <span>{t("product.revenue")}</span>
        <strong className="text-xl tabular-nums"><bdi>{change.format((after.totalBaisa - before.totalBaisa) / 1000)}</bdi></strong>
      </div>
      <div className="grid gap-1">
        <span>{t("product.count")}</span>
        <strong className="text-xl tabular-nums"><bdi>{difference(rows(after) - rows(before))}</bdi></strong>
      </div>
    </div>
    <dl className="grid gap-2 text-sm">
      {([[revision, before], [report.version, after]] as const).map(([version, data]) => (
        <div key={version} className="flex flex-wrap justify-between gap-2 border-t border-[var(--color-border)] pt-2">
          <dt>{version === revision ? t("product.selected") : t("product.latest")} · {version}</dt>
          <dd><bdi>{money.format(data.totalBaisa / 1000)}</bdi> · {rows(data).toLocaleString(i18n.language)} {t("product.count")}</dd>
        </div>
      ))}
    </dl>
    {regions.length === 0 ? <p className={subtle}>{t("product.unchanged")}</p> :
      <details>
        <summary className="cursor-pointer">{t("product.regionChanges")} ({regions.length.toLocaleString(i18n.language)})</summary>
        <ul className="mt-2 grid gap-2 text-sm">
          {regions.map(g => <li key={g.name} className="flex flex-wrap justify-between gap-2 border-t border-[var(--color-border)] pt-2">
            <span><bdi>{g.name}</bdi> {g.added ? t("product.added") : g.removed ? t("product.removed") : ""}</span>
            <span><bdi>{change.format(g.baisa / 1000)}</bdi> · <bdi>{difference(g.count)}</bdi> {t("product.count")}</span>
          </li>)}
        </ul>
      </details>}
  </section>;
}

function Tiles({ report, scope }: { report: Report; scope: string }) {
  const { t, i18n } = useTranslation("common");
  const [filters, setFilters] = useState<Period>();
  const [revision, setRevision] = useState(report.version);
  const [comparing, setComparing] = useState(false);
  const historical = revision !== report.version;
  const view = useQuery({
    queryKey: ["insight", scope, report.id, revision, filters],
    queryFn: () => readReport(report.id, revision, filters),
    enabled: historical || !!filters, retry: false, gcTime: 0,
  });
  const file = useMutation({ mutationFn: () => download(report, filters), retry: false, gcTime: 0 });
  const data = historical || filters ? view.data : report.data;
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Muscat" });
  const currency = new Intl.NumberFormat(i18n.language, {
    style: "currency", currency: "OMR", minimumFractionDigits: 3, maximumFractionDigits: 3,
  });
  const count = data?.groups.reduce((n, g) => n + g.count, 0) ?? 0;
  const byCount = data?.metric === "posted-count-v1";
  const compatible = data?.dimension === "region" && (byCount || data.metric === "posted-omr-v1");
  const periodToCompare = comparing && historical && report.owned && compatible && !view.isError
    ? { from: data.from, until: data.until, region: data.region ?? "" } : undefined;
  const comparison = useQuery({
    queryKey: ["insight", scope, report.id, "compare", revision, report.version, periodToCompare],
    queryFn: () => readReport(report.id, report.version, periodToCompare),
    enabled: !!periodToCompare, retry: false, gcTime: 0,
  });
  const client = useQueryClient();
  const failed = file.error ?? view.error;
  const denied = [file.error, view.error, comparison.error].some(error =>
    error instanceof ApiRequestError && [401, 403, 404].includes(error.status));
  useEffect(() => {
    // Clear cached report names and unit labels before fetching the authorized list again.
    if (denied) void client.resetQueries({ queryKey: ["insight", scope, "list"] });
  }, [client, denied, scope]);
  if (denied) return <p role="alert">{t("product.denied")}</p>;
  return <>
    {report.refreshFailed && <p role="alert">{t("product.invalidRun")}</p>}
    {report.owned && <label>{t("product.history")}
      <select className={select} value={revision} onChange={e => { setComparing(false); setFilters(undefined); setRevision(Number(e.target.value)); }}>
        <option value={report.version}>{t("product.latest")} · {report.version}</option>
        {report.history.filter(e => e.version !== report.version && ["refresh", "save", "scheduled", "pause"].includes(e.action)).map(e =>
          <option key={e.version} value={e.version}>{e.version} · {date.format(new Date(e.at))}</option>)}
      </select>
    </label>}
    {historical && report.owned && compatible && !view.isError && <>
      <Button variant="outline" className="justify-self-start" aria-expanded={comparing}
        onClick={() => setComparing(!comparing)}>{t("product.compare")}</Button>
      {comparing && (comparison.isError ? <p role="alert">{t("product.failure")}</p>
        : comparison.isFetching || !comparison.data ? <p role="status">{t("product.loading")}</p>
        : <RevisionComparison before={data} after={comparison.data} revision={revision} report={report} />)}
    </>}
    {report.owned && report.history.length > 0 && <details>
      <summary className="cursor-pointer">{t("product.runs")}</summary>
      <ol className="grid gap-1 text-sm">
        {report.history.map((event, index) => (
          <li key={event.at + ":" + index}>
            <bdi>{date.format(new Date(event.at))}</bdi> · {event.version} · {event.action === "invalid"
              ? t(event.reason === "size" ? "product.badSize" : event.reason === "regions" ? "product.badRegions"
                : event.reason === "row" ? "product.badRow" : "product.invalid")
              : event.action === "scheduled" ? t("product.scheduled") : event.action === "pause" ? t("product.paused") : t("product.saved")}
          </li>
        ))}
      </ol>
    </details>}
    {report.owned && data?.feed && <details>
      <summary className="cursor-pointer">{t("product.feed")} · {data.feed.automatic ? t("product.scheduled") : t("product.reviewed")}</summary>
      <p>{t("product.reviewed")} <bdi>{date.format(new Date(data.feed.reviewedAt))}</bdi></p>
      <p>{t("product.sourceDigest")} <bdi>{data.feed.sourceHash}</bdi></p>
      <p>{t("product.mapDigest")} <bdi>{data.feed.mappingHash}</bdi></p>
    </details>}
    {report.owned && report.data.feed && <div role="status">
      {report.data.feed.fault && <p>{t(report.data.feed.fault === "mapping" ? "product.changedMap" :
        report.data.feed.fault === "denied" ? "product.denied" : "product.feedError")} · {report.data.feed.attempts}</p>}
      {report.data.feed.nextAt ? <p>{t("product.nextRun")} <bdi>{date.format(new Date(report.data.feed.nextAt))}</bdi></p> : t("product.paused")}
    </div>}
    {failed && <p role="alert">{t("product.invalid")}</p>}
    {view.isFetching && <p role="status">{t("product.loading")}</p>}
    {!historical && <form key={JSON.stringify(filters)} className={actions} onSubmit={e => {
      e.preventDefault(); file.reset(); setFilters(period(new FormData(e.currentTarget)));
    }}>
      <Dates defaults={filters ?? report.data} />
      <Button type="submit">{t("product.apply")}</Button>
      <Button type="reset" variant="outline" onClick={() => { file.reset(); setFilters(undefined); }}>{t("product.reset")}</Button>
    </form>}
    {data && !compatible && <p role="alert">{t("product.incompatible")}</p>}
    {data && compatible && !view.isError && <>
      <p className={subtle}>{t("product.version")} · <bdi title={data.datasetVersion}>{data.datasetVersion.slice(0, 12)}</bdi> · <bdi>{data.metric}</bdi></p>
      <p className={subtle}>{data.sourceAt ? t("product.sourceAt") + " · " + date.format(new Date(data.sourceAt)) : t("product.unknown")}</p>
      {data.note && <p dir="auto">{data.note}</p>}
          <p className={subtle}>{t("product.imported")} · {date.format(new Date(data.importedAt))} · {data.sourceRows} {t("product.source")}</p>
          <p>{t("product.from")} <bdi>{data.from}</bdi> · {t("product.until")} <bdi>{data.until}</bdi></p>
          {data.groups.length === 0 ? <p>{t("product.noResults")}</p> : <>
            <div className="grid gap-3 sm:grid-cols-2">
              <strong className={panel + (byCount ? " order-last" : "")}>{t("product.revenue")}<bdi className="text-2xl">{currency.format(data.totalBaisa / 1000)}</bdi></strong>
              <strong className={panel}>{t("product.count")}<bdi className="text-2xl">{count.toLocaleString(i18n.language)}</bdi></strong>
            </div>
            <div className="overflow-x-auto">
              <table aria-label={t("product.filters")} className="w-full text-start text-sm">
                <thead><tr>
                  <th scope="col" className="text-start">{t("product.region")}</th>
                  <th scope="col" className="text-end">{t("product.count")}</th>
                  <th scope="col" className="text-end">{t("product.revenue")}</th>
                </tr></thead>
                <tbody>{data.groups.map(group => (
                  <tr key={group.name} className="border-t border-[var(--color-border)]">
                    <th scope="row" className="py-3 text-start"><bdi>{group.name}</bdi>
                      <div aria-hidden="true" className="mt-1 h-2 rounded bg-[var(--color-primary)]"
                        style={{ width: ((byCount ? group.count : group.baisa) / Math.max(1, byCount ? count : data.totalBaisa) * 100) + "%" }} />
                    </th>
                    <td className="text-end">{group.count}</td>
                    <td className="text-end tabular-nums"><bdi>{currency.format(group.baisa / 1000)}</bdi></td>
                  </tr>
                ))}</tbody>
              </table>
            </div>
          </>}
      {data.region && <p>{t("product.region")} · <bdi>{data.region}</bdi></p>}
      {!historical && <Button className="justify-self-start" variant="outline" disabled={file.isPending}
        onClick={() => file.mutate()}>{t("product.csv")}</Button>}
    </>}
  </>;
}

function Connector({ units, items, busy, save, denied }: {
  units: { id: string; name: string }[]; items: Report[]; busy: boolean;
  save: (change: Change) => void; denied: () => void;
}) {
  const { t, i18n } = useTranslation("common");
  const [target, setTarget] = useState("");
  const current = items.find(x => x.id === target);
  const preview = useMutation({
    mutationFn: previewFeed, retry: false, gcTime: 0,
    onError(error) {
      if (error instanceof ApiRequestError && [401, 403, 404].includes(error.status)) denied();
    },
  });
  const result = preview.data;
  const amount = new Intl.NumberFormat(i18n.language, { style: "currency", currency: "OMR" });
  function review(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = new FormData(e.currentTarget);
    const filters = period(form);
    preview.mutate({
      ...filters, region: filters.region || undefined, shared: false, feed: true,
      code: current?.code ?? String(form.get("code")), unitId: current?.unitId ?? String(form.get("unitId")),
      version: current?.version ?? 0, action: current ? "refresh" : "save",
      metric: current?.data.metric ?? "posted-omr-v1", dimension: "region", note: current?.data.note ?? undefined,
      intervalHours: Number(form.get("intervalHours")),
    });
  }
  return <details className={panel}>
    <summary className="cursor-pointer font-semibold">{t("product.feed")}</summary>
    <p className={subtle}>{t("product.feedHelp")}</p>
    <form className="grid gap-3" onSubmit={review} onChange={() => preview.reset()}>
      <fieldset className="grid min-w-0 gap-3 sm:grid-cols-2" disabled={preview.isPending || busy}>
        <label>{t("product.destination")}
          <select className={select} value={target} onChange={e => setTarget(e.target.value)}>
            <option value="">{t("product.newFeed")}</option>
            {items.map(r => <option key={r.id} value={r.id}>{r.code}</option>)}
          </select>
        </label>
        <label>{t("product.frequency")}
          <select className={select} name="intervalHours" key={target} defaultValue={current?.data.feed?.intervalHours ?? 0}>
            <option value="0">{t("product.once")}</option><option value="1">{t("product.hourly")}</option>
            <option value="24">{t("product.daily")}</option><option value="168">{t("product.weekly")}</option>
          </select>
        </label>
        {!current && <>
          <label>{t("product.code")}<Input required name="code" maxLength={64} dir="ltr" /></label>
          <label>{t("product.unit")}<select className={select} name="unitId" required defaultValue="">
            <option value="">{t("product.choose")}</option>
            {units.map(u => <option key={u.id} value={u.id}>{u.name}</option>)}
          </select></label>
        </>}
        <Dates key={"period-" + target} defaults={current?.data} />
        <Button type="submit" className="self-end">{t(preview.isPending ? "product.loading" : "product.reviewJoin")}</Button>
      </fieldset>
    </form>
    {preview.isError && <p role="alert">{t("product.feedError")}</p>}
    {result && <section className="grid gap-2 wrap-anywhere" aria-label={t("product.reviewJoin")}>
      <p>{t("product.matched")} · {result.data.sourceRows}</p>
      <ul>{Object.entries(result.mapping).map(([key, label]) =>
        <li key={key}><bdi>{key}</bdi> → <bdi>{label}</bdi></li>)}</ul>
      <p>{t("product.revenue")} <bdi>{amount.format(result.data.totalBaisa / 1000)}</bdi> · {t("product.count")} {result.data.groups.reduce((n, g) => n + g.count, 0)}</p>
      <Button disabled={busy} className="justify-self-start" onClick={() => {
        save({ ...preview.variables, approval: result.approval });
        preview.reset();
      }}>{t("product.approveFeed")}</Button>
    </section>}
  </details>;
}
