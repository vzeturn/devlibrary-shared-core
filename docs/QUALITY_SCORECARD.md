# Quality scorecard - shared-core

Rubric: `~/.claude/docs/quality-rubric-100.md` (12 dimensions D1..D12, 100/50/0 % per criterion).

## Re-score 2026-11-25 (RT-1180)

- Total: **68 / 100** (raw 25 / 37 applicable points, re-weighted to 100), band: **< 70, not ready for wide rollout** (rubric band, driven by the very small applicable scope and unproven items).
- Previous: none (first scorecard for this repo). Delta: n/a.
- Commit scored: `25f80b6` (main, 2026-11-18). Next re-score due: 2026-12-09.
- Caps: no Critical money/security gap found, so the 79 cap does not apply. The "no load test / restore drill" cap (89) is moot: the total is below 89 and the repo has no database or service to restore.
- Gate (run in cloud, Go toolchain present): `gofmt -l .` clean; `go vet ./...` clean; `go test -race -count=1 -cover ./...` ok, coverage 98.7 % of statements in `go/vnwords`. Vector regeneration (`cargo run ... --bin vnwords` + `git diff --exit-code vectors/`) not run in cloud: needs a network fetch of the DevLibrary git dependency, and CI job `vectors` covers it.
- Re-weighting: shared-core is a stdlib-only Go library of pure functions with generated test vectors. No database, tenants, service, UI, deploy or runtime. Criteria that cannot apply are N/A and removed from the denominator: D1 exceptions/roles, D2 (all except boundary tests), D3 auth/RLS/secrets/privacy, all of D4, D5 optional config/migrations, D6 DB/E2E, D7 index/frontend/scaling, all of D8, D9 migration/deploy/flags, all of D10, D11 PCI/PDPL, D12 ops docs. Half points are used for 50 % scores.

| Dim | Score / applicable max (rubric max) | Evidence |
|---|---|---|
| D1 Business fit | 6 / 7 (12) | Core: `go/vnwords/vnwords.go`, 8,879 numbers x 2 styles + 12 money lines in `vectors/vnwords.tsv` pass (`TestVectors`). Compat with DevLibrary by vectors. Pilot at a real site: chưa kiểm chứng (0). |
| D2 Money/data integrity | 1 / 1 (12) | Only boundary criterion applies: `go/vnwords/vnwords_test.go:82` tests MinInt64/MaxInt64/-1/1. Rest N/A (no stored money, no writes). |
| D3 Security/privacy | 1.5 / 4 (12) | stdlib only, `permissions: contents: read` in `.github/workflows/ci.yml`; `go vet` only, no SAST (50 %). Supply chain: no `require` in `go/go.mod`, DevLibrary pinned by tag, but `tools/gen-vectors/Cargo.lock` is in `.gitignore`, no SBOM/audit (50 %). No threat model: chưa kiểm chứng (0). |
| D4 Reliability | N/A (10) | No service or external dependency. Library returns error values instead of panicking (CONTRIBUTING rule 4). |
| D5 Architecture/code | 4.5 / 7 (8) | Dependency rule enforced by CI job `policy` (partial, 1/2). gofmt+vet in CI, files <= 193 lines (2/2). No ADR directory, only `CONTRIBUTING.md` rules (0.5/1). Dead code: coverage 98.7 % (1/1). |
| D6 Testing | 5.5 / 7 (9) | Unit tests on real vectors (3/3), `go test -race -count=1` on ubuntu/windows/macos in CI (1/1). Coverage measured 98.7 % but no threshold or ratchet in CI (1/2). No `Fuzz*` tests; differential vectors from independent Rust impl (0.5/1). |
| D7 Performance | 2 / 4 (7) | `BenchmarkVND` at `go/vnwords/vnwords_test.go:101`; README "Performance" table (346 ns, 1 alloc). No stated budget and benchmark not run here: 50 % each (0.5 + 1.5). |
| D8 Observability/ops | N/A (8) | Library, nothing runs. |
| D9 Release | 1 / 2 (6) | Local gate runs (above) but generator not reproducible without lockfile (0.5). `CHANGELOG.md` has 0.2.0 and 0.1.0; git tags not verifiable in the shallow clone (0.5). |
| D10 UX/a11y/i18n | N/A (8) | No UI. |
| D11 Legal | 1 / 2 (4) | Tax-invoice amount in words; vectors from DevLibrary. CONTRIBUTING rule 7 requires a legal source but none is cited in the README or code header: chưa kiểm chứng (50 %). PCI/PDPL N/A. |
| D12 Docs | 2.5 / 3 (4) | `README.md` Development/Usage (1/1), usage with examples as API reference (1/1), `CHANGELOG.md` present but no ADRs (0.5/1). Ops docs N/A. |

### Top 5 gaps (points / effort)

1. Commit `tools/gen-vectors/Cargo.lock` and add `cargo audit`/`govulncheck` (or SBOM) to CI: ~+1 (D3/D9), low effort.
2. Add a coverage threshold step in CI (ratchet at 98 %) and a `FuzzNumber` test for int64 inputs: ~+1.5 (D6), low effort.
3. Cite the legal source for the amount-in-words rule (e.g. in the `vnwords.go` header and README) and start `docs/adr/` with the "Go port vs DevLibrary" decision: ~+1.5 (D11/D5/D12), low effort.
4. Define a benchmark budget (ns/op, allocs/op) and check it in CI with `go test -bench`: ~+1.5 (D7), medium effort.
5. Run a pilot in one Go service and record feedback; add a SAST step (e.g. `staticcheck`/`gosec`): ~+1.5 (D1/D3), medium effort.
