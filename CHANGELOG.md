# Changelog

## 0.2.0 - 2026-11-15

- Removed the .NET port `SharedCore.VnWords`. .NET applications use the `DevLibrary`
  NuGet package (`DevLibrary.VnWords`), which calls the Rust implementation directly.
- Generator pinned to DevLibrary v0.2.1 and split into one binary per package
  (`--bin vnwords`); it now depends on `dl-vn` and `dl-rand` only. The vectors are
  unchanged apart from the header comment.
- CI checks that the generator depends on DevLibrary crates only.

## 0.1.0 - 2026-11-15

- `vnwords` (Go, .NET): Vietnamese number and amount reading, generated vectors from
  DevLibrary dl-vn v0.1.0 (8,879 numbers × 2 styles, 12 money lines).
  Replaces readers that dropped "mươi" in inner groups 010–099
  (1 050 000 → "một triệu không trăm năm nghìn") and panicked above 999 tỷ.
