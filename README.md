# shared-core

Business rules for the hotel, POS and e-invoice applications that cannot call
[DevLibrary](https://github.com/vzeturn/devlibrary) directly, plus the test vectors that
prove they give the same results as DevLibrary.

- **DevLibrary (Rust) is the only implementation of a rule.** .NET applications use the
  `DevLibrary` NuGet package (a thin binding over the native library). They do not get a
  C# copy here.
- **Go is the exception, for now.** The Go services build static binaries and
  cross-compile a Windows agent, which cgo would break. So `go/` holds standard-library
  ports, and each one must pass every vector generated from DevLibrary. A port is removed
  once its service moves to Rust.
- **No third-party dependencies.** Go packages use the standard library only, and the
  generator depends on DevLibrary crates only. CI fails if anything else appears.

## Layout

```text
vectors/              language-neutral test vectors (TSV, UTF-8, generated, never edited)
tools/gen-vectors/    Rust generator, one binary per package, DevLibrary at a pinned tag
go/                   Go module github.com/vzeturn/devlibrary-shared-core/go (stdlib only)
  vnwords/            amount in words for invoices
```

## Packages

| Package | Go | Other languages | What it does |
|---|---|---|---|
| vnwords | `go/vnwords` | DevLibrary `dl-vn` (Rust), `DevLibrary.VnWords` (.NET) | Vietnamese number reading for "Số tiền bằng chữ": `1050000` → "Một triệu không trăm năm mươi nghìn đồng"; linh/lẻ, nghìn/ngàn, bốn/tư; every int64 without panics |

Planned, in priority order from the application audits, and only where a Go service
needs them before it moves to Rust: `money` (exact VND arithmetic, VAT per rate group,
discount allocation whose parts sum exactly), `vntime` (+07:00 business dates),
`invoicesymbol` (TT78 ký hiệu), `canonjson` (canonical JSON hashing for agent payloads),
and `contract/` (the SMILE database contract imported from the PMS schema snapshots).

## Usage (Go)

```go
import "github.com/vzeturn/devlibrary-shared-core/go/vnwords"

vnwords.VND(1_050_000)                             // "Một triệu không trăm năm mươi nghìn đồng"
vnwords.Amount(125, "đô la Mỹ", vnwords.Options{}) // "Một trăm hai mươi lăm đô la Mỹ"
vnwords.Number(105)                                // "một trăm linh năm"
vnwords.NumberWith(105, vnwords.Options{Le: true}) // "một trăm lẻ năm"
```

The module is private. Copy the package with its test and the `vectors/` file into the
application (`internal/vnwords`), keeping the "copied from" header, or set
`GOPRIVATE=github.com/vzeturn/*` with a token that can read this repository. Applications
must not edit a copy; change it here and copy again.

## Development

```sh
# regenerate vectors (needs Rust); the output must not change unless the DevLibrary tag is bumped
cargo run --release --manifest-path tools/gen-vectors/Cargo.toml --bin vnwords
git diff --exit-code vectors/
# Go
cd go && gofmt -l . && go vet ./... && go test -race ./...
```

## Performance (i7-9850H)

| Function | Go | DevLibrary from .NET 10 |
|---|---:|---:|
| `VND(3047619)` | 346 ns, 1 allocation (112 B) | 600–800 ns, 152 B |

See [CONTRIBUTING.md](CONTRIBUTING.md) for the rules every package follows.
