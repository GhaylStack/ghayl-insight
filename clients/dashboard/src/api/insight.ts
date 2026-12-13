import { apiFetch } from "@/lib/api-client";

type Action = "save";
type Details = {
  from: string; until: string; importedAt: string; sourceRows: number; totalBaisa: number;
  groups: { name: string; count: number; baisa: number }[];
};

export type Change = { code: string; version: number; action: Action; text?: string; due?: string;
  control?: string; location?: string; from?: string; until?: string; metric?: string; dimension?: string };
type Page = { items: { code: string; version: number; data: Details }[]; more: boolean; today: string };

export function getRecords(page: number) {
  return apiFetch<Page>("/api/v1/insight/records?page=" + page);
}

export function saveRecord(change: Change) {
  return apiFetch<{ code: string; version: number }>("/api/v1/insight/records", {
    method: "POST", body: JSON.stringify(change),
  });
}
