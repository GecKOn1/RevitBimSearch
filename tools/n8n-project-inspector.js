#!/usr/bin/env node
/**
 * n8n REST API — Project Inspector
 * Domain: alexkoning.app.n8n.cloud
 * Auth:   X-N8N-API-KEY (env: N8N_API_KEY)
 */

const BASE_URL = "https://alexkoning.app.n8n.cloud/api/v1";
const API_KEY  = process.env.N8N_API_KEY;

if (!API_KEY) {
  console.error("❌  N8N_API_KEY is not set. Export it first:\n   export N8N_API_KEY=your_key_here");
  process.exit(1);
}

const headers = {
  "X-N8N-API-KEY": API_KEY,
  "Content-Type":  "application/json",
};

// ── helpers ──────────────────────────────────────────────────────────────────

async function apiFetch(path) {
  const url = `${BASE_URL}${path}`;
  const res = await fetch(url, { headers });

  if (res.status === 401) throw new Error("401 Unauthorized — check your API key");
  if (res.status === 403) throw new Error("403 Forbidden — insufficient permissions");
  if (res.status === 404) throw new Error(`404 Not Found — ${url}`);
  if (!res.ok)            throw new Error(`HTTP ${res.status} — ${await res.text()}`);

  return res.json();
}

function pad(str, len) {
  return String(str ?? "").padEnd(len).slice(0, len);
}

// ── main ──────────────────────────────────────────────────────────────────────

async function main() {
  console.log("━".repeat(60));
  console.log("  n8n Project Inspector — alexkoning.app.n8n.cloud");
  console.log("━".repeat(60));

  // 1. List all workflows
  const { data: workflows } = await apiFetch("/workflows?limit=100");

  if (!workflows?.length) {
    console.log("⚠  No workflows found.");
    return;
  }

  // 2. Collect execution stats per workflow
  const execMap = {};
  await Promise.all(
    workflows.map(async (wf) => {
      try {
        const { data: execs } = await apiFetch(
          `/executions?workflowId=${wf.id}&limit=1&status=all`
        );
        execMap[wf.id] = execs?.[0] ?? null;
      } catch {
        execMap[wf.id] = null;
      }
    })
  );

  // 3. Print summary table
  const active   = workflows.filter(w => w.active);
  const inactive = workflows.filter(w => !w.active);

  console.log(`\n  Total: ${workflows.length}  •  Active: ${active.length}  •  Inactive: ${inactive.length}\n`);
  console.log(
    pad("ID",    8) + " " +
    pad("STATUS",  9) + " " +
    pad("LAST RUN", 22) + " " +
    pad("RESULT",  10) + " " +
    "NAME"
  );
  console.log("─".repeat(80));

  for (const wf of workflows) {
    const exec    = execMap[wf.id];
    const status  = wf.active ? "✅ active" : "⏸ off";
    const lastRun = exec
      ? new Date(exec.startedAt).toLocaleString("nl-NL")
      : "—";
    const result  = exec?.status ?? "—";

    console.log(
      pad(wf.id,   8) + " " +
      pad(status,    9) + " " +
      pad(lastRun, 22) + " " +
      pad(result,  10) + " " +
      wf.name
    );
  }

  // 4. Tags overview
  const tagMap = {};
  for (const wf of workflows) {
    for (const tag of wf.tags ?? []) {
      tagMap[tag.name] = (tagMap[tag.name] ?? 0) + 1;
    }
  }
  if (Object.keys(tagMap).length) {
    console.log("\n  Tags:");
    for (const [tag, count] of Object.entries(tagMap)) {
      console.log(`    • ${tag} (${count})`);
    }
  }

  // 5. Flag any workflows with recent errors
  const failed = workflows.filter(wf => execMap[wf.id]?.status === "error");
  if (failed.length) {
    console.log("\n⚠  Workflows with last execution ERROR:");
    failed.forEach(wf => console.log(`    ❌ [${wf.id}] ${wf.name}`));
  }

  console.log("\n" + "━".repeat(60));
  console.log("  Done.");
  console.log("━".repeat(60));
}

main().catch(err => {
  console.error(`\n❌  ${err.message}`);
  process.exit(1);
});
