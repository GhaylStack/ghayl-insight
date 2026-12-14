import { apiFetch } from "@/lib/api-client";

const path = "/api/v1/insight/records";
export type Period = { from: string; until: string; region: string };
export type FeedReceipt = {
  sourceHash: string; mappingHash: string; reviewedAt: string; intervalHours: number; nextAt: string | null;
  attempts: number; fault: string | null; automatic: boolean;
};
export type Details = Period & {
  feed?: FeedReceipt | null;
  importedAt: string; sourceAt: string | null; sourceRows: number; totalBaisa: number;
  metric: string; dimension: string; datasetVersion: string; note: string | null;
  groups: { name: string; count: number; baisa: number }[];
};
export type Report = {
  id: string; code: string; version: number; unitId: string; shared: boolean; owned: boolean;
  data: Details; refreshFailed: boolean; history: { at: string; version: number; action: string; reason?: string; actorId: string }[];
};
export type Change = Pick<Report, "code" | "version" | "unitId" | "shared"> & {
  action: "save" | "refresh" | "share" | "pause";
  feed?: boolean; approval?: string; intervalHours?: number; text?: string; from?: string; until?: string;
  region?: string; metric?: string; dimension?: string; sourceAt?: string; note?: string;
};
type Page = { feedEnabled?: boolean; items: Report[]; units: { id: string; name: string; arabicName?: string }[]; more: boolean };

export function getRecords(page: number, id: string | null) {
  const query = new URLSearchParams({ page: String(page) });
  if (id) query.set("reportId", id);
  return apiFetch<Page>(path + "?" + query, { cache: "no-store" });
}

export function previewFeed(change: Change) {
  return apiFetch<{ data: Details; mapping: Record<string, string>; approval: string }>(path, {
    method: "POST", body: JSON.stringify(change),
  });
}

export function saveRecord(change: Change) {
  return apiFetch<{ id: string; code: string; version: number }>(path, {
    method: "POST", body: JSON.stringify(change),
  });
}

function query(revision: number, filters?: Period) {
  return new URLSearchParams({ revision: String(revision), ...filters });
}

export function readReport(id: string, revision: number, filters?: Period) {
  return apiFetch<Details>(path + "/" + id + "?" + query(revision, filters), { cache: "no-store" });
}

export async function download(report: Report, filters?: Period) {
  const blob = await apiFetch<Blob>(path + "/" + report.id + "/csv?" + query(report.version, filters),
    { responseType: "blob", cache: "no-store" });
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = "insight-" + report.code + ".csv";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}
