# Contributing

## Rules

1. **No third-party dependencies**, in libraries or tests. Go: no `require` in
   `go/go.mod`. .NET: no `PackageReference` anywhere under `dotnet/`. CI enforces both.
2. **Vectors first.** A rule enters `vectors/` through `tools/gen-vectors` (generated from
   DevLibrary at a pinned tag, or from a cited standard), then every language implements
   it until its tests pass. Never edit a vector file by hand, and never use the output of
   the code under test as the expected value.
3. **Same behaviour in every language.** A package exists in each language that needs it,
   with the same names (Go `VND`, .NET `Vnd`) and the same results for every vector.
4. **Never panic or throw on input.** Every integer value, every string, empty and
   oversized inputs are handled. Invalid input returns an error value.
5. **Lean.** No reflection, no global mutable state, no I/O in library code; measure
   allocations in tests or benchmarks and keep them at the minimum.
6. **Neutral names.** Package and type names describe the function (`vnwords`, `money`),
   never a product or brand.
7. **Documented.** Every exported item has a doc comment with an example of its output.
   Legal or regulatory rules cite their source.

## Changing a rule

1. Change the generator (or bump the DevLibrary tag) and regenerate `vectors/`.
2. Update every implementation until its tests pass.
3. In each application that copies a package, copy the new files in one commit.
4. Note the change and its legal impact in `CHANGELOG.md`.
