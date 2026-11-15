# shared-core

Business rules shared by the hotel, POS and e-invoice applications, implemented once per
language and proven identical by one set of language-neutral test vectors.

- **No third-party dependencies.** Go packages use the standard library only; .NET
  packages have no `PackageReference`; tests use the built-in `testing` package and a
  plain console runner. CI fails if a dependency appears.
- **One source of truth for the rules.** Expected values in `vectors/` are generated from
  the public reference implementation [DevLibrary](https://github.com/vzeturn/DevLibrary)
  (Rust) at a pinned tag, never written by hand and never taken from the code under test.
- **Small and fast.** Every function is allocation-light, never panics or throws on any
  input, and has no global state.

## Layout

```text
vectors/              language-neutral test vectors (TSV, UTF-8, generated)
tools/gen-vectors/    generator: Rust, depends only on DevLibrary at a pinned tag
go/                   Go module github.com/vzeturn/shared-core/go (stdlib only)
  vnwords/            amount in words for invoices
dotnet/
  src/SharedCore.VnWords/      net8.0 + net10.0, AOT/trim compatible
  tests/SharedCore.Tests/      dependency-free test runner (exit code = result)
```

## Packages

| Package | Go | .NET | What it does |
|---|---|---|---|
| vnwords | `go/vnwords` | `SharedCore.VnWords` | Vietnamese number reading for "Số tiền bằng chữ": `1050000` → "Một triệu không trăm năm mươi nghìn đồng"; linh/lẻ, nghìn/ngàn, bốn/tư, tỷ/tỉ; every int64 without panics |

Planned, in priority order from the application audits: `money` (exact VND arithmetic,
VAT per rate group, allocation of discounts so parts sum exactly), `vntime` (+07:00
business dates), `vntax` (MST / CCCD validation), `invoicesymbol` (TT78 ký hiệu),
`canonjson` (canonical JSON hashing for agent payloads), `retry` (jittered backoff), and
`contract/` (the SMILE database contract imported from the PMS schema snapshots).

## Usage

### Go

```go
import "github.com/vzeturn/shared-core/go/vnwords"

vnwords.VND(1_050_000)                         // "Một triệu không trăm năm mươi nghìn đồng"
vnwords.Amount(125, "đô la Mỹ", vnwords.Options{}) // "Một trăm hai mươi lăm đô la Mỹ"
vnwords.Number(105)                            // "một trăm linh năm"
vnwords.NumberWith(105, vnwords.Options{Le: true}) // "một trăm lẻ năm"
```

The module is private. Either set `GOPRIVATE=github.com/vzeturn/*` with a token that can
read this repository, or copy the package with its test and `vectors/` file into the
application (`internal/vnwords`), keeping the "copied from" header. Applications that
copy must not edit the copy; change it here and copy again.

### .NET

```csharp
using SharedCore;

VnWords.Vnd(1_050_000);              // "Một triệu không trăm năm mươi nghìn đồng"
VnWords.Amount(125, "đô la Mỹ");     // "Một trăm hai mươi lăm đô la Mỹ"
VnWords.Number(105, new VnWordsOptions(Le: true)); // "một trăm lẻ năm"
```

Reference the project, or pack it with `dotnet pack -c Release` and publish to the
private feed.

## Development

```sh
# regenerate vectors (needs Rust; output must not change unless DevLibrary's tag is bumped)
cargo run --release --manifest-path tools/gen-vectors/Cargo.toml
# Go
cd go && go vet ./... && go test ./...
# .NET
dotnet run -c Release --project dotnet/tests/SharedCore.Tests
```

## Performance (i7-9850H)

| Function | Go | .NET 10 |
|---|---:|---:|
| `VND(3047619)` | 346 ns, 1 allocation (112 B) | 791 ns, 1 allocation (152 B) |

See [CONTRIBUTING.md](CONTRIBUTING.md) for the rules every package follows.
