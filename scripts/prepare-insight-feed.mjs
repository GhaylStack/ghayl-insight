// Run outside the API process. Refuse to overwrite an operator's extract.
import { createHash } from "node:crypto";
import { mkdirSync, writeFileSync } from "node:fs";
import { isAbsolute, join } from "node:path";

const [directory, tenant, unit] = process.argv.slice(2);
if (!directory || !isAbsolute(directory) || !tenant || !/^[\da-f]{8}-(?:[\da-f]{4}-){3}[\da-f]{12}$/i.test(unit)) {
  throw Error("Expected absolute-directory tenant-id unit-uuid");
}
const prefix = createHash("sha256").update(tenant).digest("hex").toUpperCase();
const stem = join(directory, prefix + "-" + unit.replaceAll("-", "").toLowerCase());
mkdirSync(directory, { recursive: true });
writeFileSync(stem + ".sales.csv", [
  "2026-06-03,M1,posted,OMR,1250000",
  "2026-06-04,D1,posted,OMR,780000",
  "2026-06-06,M2,posted,OMR,250000",
  "2026-06-07,S1,posted,OMR,450000",
  "2026-06-10,M1,draft,OMR,900000",
].join("\n"), { flag: "wx" });
writeFileSync(stem + ".regions.csv", "M1,Muscat\nM2,Muscat\nD1,Dhofar\nS1,Sur\n", { flag: "wx" });
console.log("June 2026 · 4 posted rows · 3 regions · OMR 2730.000");
