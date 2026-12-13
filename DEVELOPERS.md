# Developers Guide

This guide explains the Delta.Imaging project structure and how to contribute to it.

## Project Overview

**Delta.Imaging** is a C# library for biometric image processing, with WSQ (Wavelet Scalar Quantization) codec support.

```
Delta.Imaging/
├── Delta.Wsq/              # Main WSQ codec library
│   ├── Delta.Wsq/          # Managed C# wrapper
│   │   ├── NativeMethods.cs    # P/Invoke declarations
│   │   ├── WsqCodec.cs         # Public API
│   │   ├── RawImageData.cs     # Image data struct
│   │   ├── Conversions.*.cs    # GDI+/WPF converters
│   │   └── WsqCodec.helpers.cs # Implementation details
│   ├── nbis/               # Native DLL project
│   │   ├── nbis.vcxproj    # MSVC project (DLL build)
│   │   ├── mingw_shim.cpp  # MinGW runtime compatibility
│   │   ├── nistwsq.cpp     # DLL exports
│   │   └── BUILDING.md     # Manual build instructions
│   ├── tests/              # Test projects
│   │   ├── Delta.Wsq.Tests/      # Unit tests (xUnit)
│   │   └── TestApplication/      # Manual test GUI
│   ├── PdnWsq/             # Paint.NET file type plugin
│   ├── dependencies/       # External libraries (Paint.NET DLLs); nbis DLLs go here
│   └── images/             # Test WSQ files
├── Delta.ImageRenameTool/  # Image renaming utility
├── .github/workflows/      # CI/CD automation
│   ├── ci.yml              # Lint → build DLL → tests + SonarCloud
│   ├── build-nbis-dll.yml  # Build nbis DLLs (reusable; optional NBIS source build)
│   └── release.yml         # Attach DLLs + static libs to GitHub Releases
└── Documentation/
    ├── README.md           # Project overview
    ├── CHANGELOG.md        # Version history
    └── DEVELOPERS.md       # This file
```

## Technology Stack

- **Language:** C# (.NET 8.0)
- **Test Framework:** xUnit.net
- **Native Build:** MSYS2 MinGW-w64 (GCC 14+), MSVC 2022
- **CI/CD:** GitHub Actions
- **WSQ Codec:** NIST NBIS library (~2010)

## NBIS DLL Compilation

### Why Custom DLLs?

The NIST NBIS library is from ~2010 and uses:
- Old GCC code patterns (triggers GCC 10+ warnings)
- MinGW runtime functions (requires shims for MSVC linking)
- Manual build process not suitable for CI

Our solution: Automated build via GitHub Actions + compatibility layer

### Build Flow

```
1. Clone NBIS source (github.com/lessandro/nbis)
2. Run MSYS2 MinGW-w64 build
   - setup.sh: Configure for MinGW32/MinGW64
   - Patch rules.mak: Add -fcommon (GCC 10+ compat)
   - make: Compile → static .a libraries
3. Link in MSVC
   - Read .a files as object files
   - Add mingw_shim.cpp: Provide missing runtime functions
   - Link → nbis32.dll / nbis64.dll
```

### MinGW Shim Pattern

NBIS compiled with MinGW-w64 calls internal MinGW runtime functions like:
```c
__mingw_fprintf()   // MinGW's printf variant
__mingw_sprintf()   // MinGW's sprintf variant
```

These don't exist in MSVC. We provide implementations:

```cpp
int __cdecl __mingw_fprintf(FILE* file, const char* fmt, ...) {
    va_list args;
    va_start(args, fmt);
    int result = vfprintf_s(file, fmt, args);  // Use MSVC equivalent
    va_end(args);
    return result;
}
```

**Location:** `Delta.Wsq/nbis/mingw_shim.cpp`
**Current shims:** `__mingw_fprintf`, `__mingw_sprintf`, `__mingw_sscanf` (+ variadic versions)

### Building Locally

See [Delta.Wsq/nbis/BUILDING.md](./Delta.Wsq/nbis/BUILDING.md) for manual build instructions.

## Testing

### Unit Tests (xUnit)

Location: `Delta.Wsq/tests/Delta.Wsq.Tests/WsqCodecTests.cs`

Current coverage:
- Decode functionality
- Encode with various bitrates
- Round-trip preservation
- Comment handling
- Edge cases (small/large images, corruption)

Run tests:
```bash
cd Delta.Wsq
dotnet test tests/Delta.Wsq.Tests/Delta.Wsq.Tests.csproj --configuration Release
```

### Automated Testing

CI workflow (`ci.yml`) — see [CI/CD Workflows](#cicd-workflows).

## CI/CD Workflows

Design goal: **fail early**. Cheap checks run first and every stage only
starts when the previous one passed, so a broken change is reported in
seconds instead of after a full Windows build.

### ci.yml

**Trigger:** Push to `master`, every PR (a newer push cancels the running PR pipeline)
**Stages:**
1. `lint` (ubuntu, seconds) — actionlint; every NBIS `.a` referenced by `nbis.vcxproj`
   exists and none references the legacy CRT (`__imp___iob` / `msvcr100.dll`)
2. `build-dll` — `build-nbis-dll.yml` against the **committed** static libraries
3. `test` — build, xUnit tests with Coverlet (OpenCover) coverage, SonarCloud analysis
   (skipped if `SONAR_TOKEN` is unavailable), results published as GitHub Checks.
   The suite then runs twice more: in Debug configuration, and as a **32-bit process**
   against `nbis32.dll` (the 32-bit .NET runtimes are installed side by side for this)

In parallel with stages 2 and 3, `build-all` compiles everything the test job does not:
`Delta.Wsq.sln` through `build.cmd` (all four configurations, including the Paint.NET
plugin and the test application), `Delta.ImageRenameTool.sln`, and a build of
`Delta.Wsq.dll` with an explicit version to check the release version stamping.

### build-nbis-dll.yml

Reusable DLL build. Input `libs`:
- `committed` — link against `Delta.Wsq/nbis/lib32|lib64` (fast, no MSYS2)
- `source` — first rebuild the NBIS static libraries with MSYS2 + MinGW-w64
  (see [BUILDING.md](Delta.Wsq/nbis/BUILDING.md))

Then: MSVC build (Win32 + x64), verify no CRT dependencies, upload `nbis-dll` and
`nbis-static-libs` (the libraries that were linked) artifacts.

**Source build runs:** on PRs that change this workflow, weekly (Mon 05:00 UTC, catches
runner / MSYS2 drift) and on manual dispatch.

### release.yml

**Trigger:** GitHub Release created (or manual run with an existing tag)
**Steps:**
1. Build the native DLLs via `build-nbis-dll.yml` with the committed libraries (same as CI tested)
2. Build `Delta.Wsq.dll` with the version of the release tag (the tag must be `vX.Y.Z`)
3. Package and attach to the release:
   - `nbis32.dll`, `nbis64.dll`
   - `Delta.Wsq-X.Y.Z.zip` — the .NET library (DLL, PDB, XML documentation) with both native DLLs
   - `nbis-lib32.zip`, `nbis-lib64.zip` — the NBIS static libraries

Only the attach job has `contents: write`; everything else runs read-only.

To try a change to this workflow without touching a release, run it manually with
`dry_run`: it builds and packages everything and uploads the assets as the
`release-assets-dry-run` workflow artifact instead.

```bash
gh workflow run release.yml --ref <branch> -f tag=v1.3.3 -f dry_run=true
```

### Versioning

The version of `Delta.Wsq.dll` comes from the release tag; nothing in the repository
needs to be edited for a release. Builds from source are versioned `0.0.0-dev`.
For tags older than this scheme (up to v1.3.3) the library cannot be stamped, so a manual
re-run of `release.yml` on such a tag attaches the native assets only.

## Code Style

No official style guide yet, but follow C# conventions:
- PascalCase for public types/methods
- camelCase for local variables
- Avoid `var` where type isn't obvious
- Comments for non-obvious logic only

## Common Tasks

### Adding a New Test

```csharp
[Fact]
public void SomeFeature_Condition_ExpectedOutcome()
{
    // Arrange
    var input = ...;
    
    // Act
    var result = SomeMethod(input);
    
    // Assert
    Assert.Equal(expected, result);
}
```

Add to `WsqCodecTests.cs` and run `dotnet test`.

### Updating NBIS Build

If NBIS source needs updating:
1. Update GitHub remote in `build-nbis-dll.yml`
2. Test in PR (workflow will attempt new build)
3. If new MinGW shims needed, update `mingw_shim.cpp`
4. Document in BUILDING.md

### Releasing a New Version

1. Update `CHANGELOG.md` (move the Unreleased entries under the new version) and merge it
2. Create a GitHub Release with a new tag `vX.Y.Z` on `master`
   (`gh release create vX.Y.Z --generate-notes`, or in the web UI)
3. `release.yml` builds the assets, stamps `Delta.Wsq.dll` with `X.Y.Z` and attaches
   them to the release

## Troubleshooting

### Linker error: unresolved external symbol `__mingw_*`

**Cause:** MinGW NBIS uses internal runtime functions not available in MSVC

**Solution:** Add shim in `mingw_shim.cpp`, following existing pattern

### Build fails with `-fcommon` or multiple definition errors

**Cause:** GCC 10+ changed default to `-fno-common`; NBIS has globals in headers

**Solution:** Patch `rules.mak` in build workflow (already done)

### Tests fail: "Unable to load DLL 'nbis64.dll'"

**Cause:** DLL path wrong or artifact not downloaded

**Solution:** Check the `test` job in `ci.yml` flattens the artifact structure correctly.
Locally, put the DLLs in `Delta.Wsq/dependencies/` before building the test project.

### "Node.js 20 actions are deprecated" warnings

**Cause:** Actions running on old Node.js runtime

**Solution:** Set `FORCE_JAVASCRIPT_ACTIONS_TO_NODE24: true` in workflow env

## Performance & Memory

- WSQ encoding is CPU-bound (no optimizations yet)
- No known memory leaks
- Large images (> 5000x5000) untested

Future: Add benchmarking with BenchmarkDotNet

## Security

- No external dependencies on suspicious packages
- Dependabot alerts depend on the repository settings; there is no
  `.github/dependabot.yml`, so no automated update PRs are configured
- No hardcoded secrets
- MSVC uses `/SDL` (security enhancements) flag

## Resources

- [NIST NBIS GitHub](https://github.com/lessandro/nbis)
- [WSQ Format Spec](https://nvlpubs.nist.gov/nistpubs/Legacy/IR/nistir6844.pdf)
- [C# Interop](https://learn.microsoft.com/dotnet/standard/native-interop/pinvoke)
- [GitHub Actions](https://docs.github.com/actions)

## Questions?

Open an issue or discussion on GitHub!
