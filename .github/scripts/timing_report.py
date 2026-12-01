#!/usr/bin/env python3
"""Compare step durations of the cached vs uncached jobs in the current workflow run.

Reads job/step timings from the GitHub Actions REST API (no instrumentation needed),
writes a Markdown comparison table to $GITHUB_STEP_SUMMARY and a JSON file for
collecting results across many runs.

Usage: timing_report.py --stack tauri [--out timings.json]
       timing_report.py --stack tauri --jobs-json fixture.json   # offline testing
"""
from __future__ import annotations

import argparse
import json
import os
import sys
import urllib.request
from datetime import datetime

VARIANTS = ("uncached", "cached")


def parse_ts(ts: str | None) -> datetime | None:
    return datetime.fromisoformat(ts.replace("Z", "+00:00")) if ts else None


def secs(start: str | None, end: str | None) -> float | None:
    s, e = parse_ts(start), parse_ts(end)
    return (e - s).total_seconds() if s and e else None


def fetch_jobs() -> list[dict]:
    api = os.environ.get("GITHUB_API_URL", "https://api.github.com")
    repo = os.environ["GITHUB_REPOSITORY"]
    run_id = os.environ["GITHUB_RUN_ID"]
    attempt = os.environ.get("GITHUB_RUN_ATTEMPT", "1")
    token = os.environ["GH_TOKEN"]
    jobs, page = [], 1
    while True:
        url = f"{api}/repos/{repo}/actions/runs/{run_id}/attempts/{attempt}/jobs?per_page=100&page={page}"
        req = urllib.request.Request(url, headers={
            "Authorization": f"Bearer {token}",
            "Accept": "application/vnd.github+json",
            "X-GitHub-Api-Version": "2022-11-28",
        })
        with urllib.request.urlopen(req) as resp:
            batch = json.load(resp)["jobs"]
        jobs += batch
        if len(batch) < 100:
            return jobs
        page += 1


def variant_of(job_name: str, stack: str) -> str | None:
    # Matrix job names look like "tauri (cached)", or "bench / tauri (cached)" when
    # invoked through a reusable workflow.
    leaf = job_name.split(" / ")[-1]
    for v in VARIANTS:
        if leaf == f"{stack} ({v})":
            return v
    return None


def fmt(v: float | None) -> str:
    if v is None:
        return "–"
    m, s = divmod(int(round(v)), 60)
    return f"{m}m {s:02d}s" if m else f"{s}s"


def fmt_delta(a: float | None, b: float | None) -> str:
    if a is None or b is None:
        return "–"
    d = b - a
    pct = f" ({d / a * 100:+.0f}%)" if a > 0 else ""
    return f"{'+' if d >= 0 else '-'}{fmt(abs(d))}{pct}"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--stack", required=True)
    ap.add_argument("--out", default="timings.json")
    ap.add_argument("--jobs-json", help="read jobs from a file instead of the API")
    args = ap.parse_args()

    jobs = json.load(open(args.jobs_json))["jobs"] if args.jobs_json else fetch_jobs()

    results: dict[str, dict] = {}
    for job in jobs:
        v = variant_of(job["name"], args.stack)
        if not v:
            continue
        steps = {
            s["name"]: secs(s.get("started_at"), s.get("completed_at"))
            for s in job.get("steps", [])
            if s.get("conclusion") not in (None, "skipped")
        }
        results[v] = {
            "job": job["name"],
            "conclusion": job.get("conclusion"),
            "runner": job.get("runner_name"),
            "total_seconds": secs(job.get("started_at"), job.get("completed_at")),
            "steps": steps,
        }

    if not results:
        print(f"No '{args.stack} (uncached|cached)' jobs found in this run", file=sys.stderr)
        return 1

    # Step order follows the cached job (a superset); uncached-only steps slot in after
    # whichever step preceded them.
    order = list(results.get("cached", {}).get("steps", {}))
    prev = None
    for name in results.get("uncached", {}).get("steps", {}):
        if name not in order:
            order.insert(order.index(prev) + 1 if prev in order else len(order), name)
        prev = name

    u, c = results.get("uncached", {}), results.get("cached", {})
    lines = [
        f"## ⏱ {args.stack}: build time with vs without caching",
        "",
        f"| | uncached | cached | Δ |",
        f"|---|---:|---:|---:|",
        f"| **Job total** | **{fmt(u.get('total_seconds'))}** | **{fmt(c.get('total_seconds'))}** "
        f"| **{fmt_delta(u.get('total_seconds'), c.get('total_seconds'))}** |",
    ]
    for name in order:
        a, b = u.get("steps", {}).get(name), c.get("steps", {}).get(name)
        lines.append(f"| {name} | {fmt(a)} | {fmt(b)} | {fmt_delta(a, b)} |")
    lines += [
        "",
        "> The first run with a new cache key is a *cold* cached run (it pays for saving the cache). "
        "Re-run the workflow to measure a *warm* cache.",
        "",
    ]
    md = "\n".join(lines)
    print(md)
    if path := os.environ.get("GITHUB_STEP_SUMMARY"):
        with open(path, "a") as f:
            f.write(md + "\n")

    payload = {
        "stack": args.stack,
        "run_id": os.environ.get("GITHUB_RUN_ID"),
        "run_attempt": os.environ.get("GITHUB_RUN_ATTEMPT"),
        "sha": os.environ.get("GITHUB_SHA"),
        "results": results,
    }
    with open(args.out, "w") as f:
        json.dump(payload, f, indent=2)
    return 0


if __name__ == "__main__":
    sys.exit(main())
