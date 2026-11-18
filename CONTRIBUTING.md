# Contributing

## Rules

1. **Rules are written in DevLibrary first.** A package here is a Go port of a DevLibrary
   function, for Go services that cannot link the native library. Other languages use
   DevLibrary bindings; do not add C#, TypeScript or other ports here.
2. **No third-party dependencies**, in libraries or tests. Go: no `require` in
   `go/go.mod`. Generator: DevLibrary crates only. CI enforces both.
3. **Vectors first.** A rule enters `vectors/` through `tools/gen-vectors` (generated from
   DevLibrary at a pinned tag), then the Go port is written until its tests pass. Never
   edit a vector file by hand, and never use the output of the code under test as the
   expected value.
4. **Never panic on input.** Every integer value, every string, empty and oversized inputs
   are handled. Invalid input returns an error value.
5. **Lean.** No reflection, no global mutable state, no I/O in library code; measure
   allocations in tests or benchmarks and keep them at the minimum.
6. **Neutral names.** Package and type names describe the function (`vnwords`, `money`),
   never a product or brand.
7. **Documented.** Every exported item has a doc comment with an example of its output.
   Legal or regulatory rules cite their source.

## Changing a rule

1. Change the rule in DevLibrary and release a tag.
2. Bump the tag in `tools/gen-vectors/Cargo.toml` and regenerate `vectors/`.
3. Update the Go port until its tests pass.
4. In each application that copies a package, copy the new files in one commit.
5. Note the change and its legal impact in `CHANGELOG.md`.
