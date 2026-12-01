# cache-build-testing

Dummy-but-realistic projects for measuring **CI build times with and without caching**
on GitHub Actions. Each stack's workflow runs the *same* build twice in parallel, as
a matrix of `uncached` and `cached`, then a `report` job pulls per-step durations
from the Actions API and writes a comparison table to the run summary.

| Stack | Directory | What gets built | What the `cached` variant caches |
|---|---|---|---|
| Tauri 2 + gRPC | [`tauri-grpc/`](tauri-grpc) | Vite/TS frontend, Rust backend with an embedded **tonic** gRPC server (health, reflection, streaming) + tonic client, `cargo test`, `tauri build --bundles deb` | `~/.npm`, Cargo registry + `target/` via `Swatinem/rust-cache` |
| .NET 10 | [`dotnet/`](dotnet) | 11 projects: Domain / Application / Infrastructure (EF Core + SQLite) layers, Web API, gRPC service, shared gRPC contracts, Worker (gRPC client), Blazor Web App (server + WASM client), Razor class library, MVC, plus xUnit unit + integration tests; `dotnet publish` of the Blazor app | NuGet packages folder, keyed on `packages.lock.json` |
| Node 22 | [`node/`](node) | npm-workspaces monorepo: Next.js 16 app (57 prerendered routes), Vite + React app, Express 5 + `@grpc/grpc-js` API, shared `zod` lib and React UI lib; lint, build, vitest | `~/.npm`, Next.js `.next/cache` (Turbopack build cache) |

## Workflows

- `.github/workflows/tauri.yml`, `dotnet.yml`, `node.yml`: run on pushes/PRs that touch
  the stack, or manually (`workflow_dispatch`).
- `.github/workflows/bench-all.yml`: runs all three at once (manually or weekly).
- `.github/scripts/timing_report.py`: builds the comparison table and uploads a
  `timings-<stack>` JSON artifact so you can collect results across runs.

Both matrix legs run identical steps with identical names. The only difference is
that cache steps (`if: matrix.cache == 'cached'`) are skipped in the `uncached` leg.
`setup-node`'s automatic package-manager cache is turned off in both, so the only
caching is the caching set up explicitly in the workflow.

### Measuring cold vs warm cache

1. **First run** with a cache key: the `cached` leg finds nothing to restore and
   pays to save the cache in its post steps. This is your *cold* number.
2. **Re-run** (or push again): the `cached` leg restores the cache. This is your
   *warm* number.
3. To force a cold run again, dispatch the workflow with a new `cache-version`
   (e.g. `v2`), or delete the caches under **Actions → Caches**.

Caches are scoped per branch (a PR can read caches from its base branch), so
compare runs on the same branch.

## Running locally

```bash
# Tauri (needs the webkit2gtk/libappindicator/librsvg system packages on Linux)
cd tauri-grpc && npm ci && (cd src-tauri && cargo test) && npx tauri build --bundles deb
```

```bash
cd dotnet && dotnet test CacheBench.slnx
```

```bash
cd node && npm ci && npm run lint && npm run build && npm test
```

The Tauri backend also ships a headless `grpc-server` binary
(`cargo run --bin grpc-server`, listens on `127.0.0.1:50051`, reflection enabled) for poking
with `grpcurl`.

## Reference numbers (local, 4 vCPU, warm network)

| Stack | Cold build |
|---|---|
| Tauri: `tauri build` (release, deps already downloaded) | ~3m 30s |
| .NET: restore (empty NuGet cache) | ~23s |
| Node: `npm install` (empty npm cache) / `npm run build` | ~34s / ~12s |

GitHub-hosted runners will differ. Use the workflow summaries as the real numbers.
