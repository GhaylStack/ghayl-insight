import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { getRecords, saveRecord, type Change } from "@/api/insight";

const panel = "grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const subtle = "text-sm text-[var(--color-muted-foreground)]";

export function InsightPage() {
  const { t, i18n } = useTranslation("common");
  const { user, permissionsHydrated, impersonation } = useAuth();
  const [page, setPage] = useState(1);
  const client = useQueryClient();
  const canView = !!user?.permissions.includes("Permissions.Insight.Records.View");
  const canEdit = !impersonation && !!user?.permissions.includes("Permissions.Insight.Records.Manage");
  const scope = ["insight", user?.tenant, user?.id] as const;
  const list = useQuery({
    queryKey: [...scope, page], queryFn: () => getRecords(page),
    enabled: canView && permissionsHydrated, retry: false, gcTime: 0,
  });
  const mutation = useMutation({
    mutationFn: saveRecord,
    onSuccess: () => client.invalidateQueries({ queryKey: scope }),
    retry: false, gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>, action: Change["action"], code?: string, version = 0) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = Object.fromEntries(Array.from(new FormData(form), ([key, value]) => [key, String(value)] as const));
    mutation.mutate({
      ...fields, code: code ?? String(fields.code), version, action, metric: "posted-omr-v1", dimension: "region",
    }, { onSuccess: () => form.reset() });
  }

  if (!permissionsHydrated) return <p role="status">{t("product.loading")}</p>;
  if (!canView) return <p role="alert">{t("product.denied")}</p>;
  const error = list.error ?? mutation.error;
  const status = error instanceof ApiRequestError ? error.status : 0;
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeZone: "Asia/Muscat" });
  const busy = mutation.isPending;
  const currency = new Intl.NumberFormat(i18n.language, {
    style: "currency", currency: "OMR", minimumFractionDigits: 3, maximumFractionDigits: 3,
  });
  return (
    <section className="mx-auto grid max-w-5xl gap-5 text-[var(--color-foreground)]">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-bold">{t("product.title")}</h1>
          <p className={subtle}>{t("product.summary")}</p>
        </div>
        <Button variant="outline" onClick={() => { mutation.reset(); void list.refetch(); }}>{t("product.retry")}</Button>
      </header>
      {error && <p role="alert" className="text-[var(--color-destructive)]">
        {status === 403 || status === 401 ? t("product.denied") : status === 409 ? t("product.conflict")
          : status === 400 || status === 422 ? t("product.invalid") : t("product.failure")}
      </p>}
      {mutation.isSuccess && <p role="status">{t("product.saved")}</p>}
      {canEdit && !list.isError && <form className={panel} onSubmit={e => submit(e, "save")}>
        <p className={subtle}>{t("product.format")}</p>
        <div className="grid gap-3 sm:grid-cols-2">
          <label>{t("product.code")}<Input name="code" required maxLength={64} dir="ltr" /></label>
          <label>{t("product.from")}<Input name="from" type="date" required /></label>
          <label>{t("product.until")}<Input name="until" type="date" required /></label>
          <label className="grid gap-2 sm:col-span-2">
            {t("product.source")}
            <span className={subtle}>{t("product.formatRows")}</span>
            <textarea name="text" rows={5} maxLength={64000} dir="ltr" required
              className="w-full rounded-md border border-[var(--color-border)] bg-transparent p-3 font-mono text-sm"
              placeholder="2026-06-01,Muscat,posted,OMR,1250" />
          </label>
        </div>
        <Button className="justify-self-start" disabled={busy} type="submit">{t("product.save")}</Button>
      </form>}
      {list.isPending && <p role="status">{t("product.loading")}</p>}
      {!list.isError && list.data?.items.length === 0 && <p>{t("product.empty")}</p>}
      {!list.isError && list.data?.items.map(({ code, version, data }) => (
        <article className={panel + " wrap-anywhere"} key={code + ":" + version}>
          <h2 className="font-mono text-lg font-semibold"><bdi dir="ltr">{code}</bdi></h2>
          <p className={subtle}>{t("product.imported")} · {date.format(new Date(data.importedAt))} · {data.sourceRows} {t("product.source")}</p>
          <p>{t("product.from")} <bdi>{data.from}</bdi> · {t("product.until")} <bdi>{data.until}</bdi></p>
          {data.groups.length === 0 ? <p>{t("product.noResults")}</p> : <>
            <strong className="font-display text-2xl">{t("product.total")} · <bdi>{currency.format(data.totalBaisa / 1000)}</bdi></strong>
            <div className="overflow-x-auto">
              <table className="w-full text-start text-sm">
                <thead><tr>
                  <th scope="col" className="text-start">{t("product.region")}</th>
                  <th scope="col" className="text-end">{t("product.count")}</th>
                  <th scope="col" className="text-end">{t("product.revenue")}</th>
                </tr></thead>
                <tbody>{data.groups.map(group => (
                  <tr key={group.name} className="border-t border-[var(--color-border)]">
                    <th scope="row" className="py-3 text-start"><bdi>{group.name}</bdi>
                      <div aria-hidden="true" className="mt-1 h-2 rounded bg-[var(--color-primary)]"
                        style={{ width: (group.baisa / Math.max(1, data.totalBaisa) * 100) + "%" }} />
                    </th>
                    <td className="text-end">{group.count}</td>
                    <td className="text-end tabular-nums"><bdi>{currency.format(group.baisa / 1000)}</bdi></td>
                  </tr>
                ))}</tbody>
              </table>
            </div>
          </>}
        </article>
      ))}
      {(page > 1 || list.data?.more) && <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="outline" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>
        <span>{t("product.page")} {page}</span>
        <Button variant="outline" disabled={busy || !list.data?.more} onClick={() => setPage(page + 1)}>{t("product.next")}</Button>
      </div>}
    </section>
  );
}
