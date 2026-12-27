# Releasing and validation

The package ID and executable are both `autodoc-net`. The project targets `net10.0`; use a .NET 10 SDK or newer.

```bash
dotnet restore autodoc-net.slnx
dotnet build autodoc-net.slnx -c Release
dotnet test autodoc-net.slnx -c Release
dotnet pack src/AutodocNet.Cli/AutodocNet.Cli.csproj -c Release -o artifacts/packages
```

Install from a local feed to validate the packaged command:

```bash
dotnet tool install --global autodoc-net --version 0.1.2 --add-source ./artifacts/packages
autodoc-net --version
```

If it is already installed, use `dotnet tool update --global autodoc-net --version 0.1.2 --add-source ./artifacts/packages`. CI uses a temporary tool path and a local-only NuGet config for the package acceptance test. Browser tests require a local Playwright Chromium installation; install it with `pwsh tests/AutodocNet.Browser/bin/Release/net10.0/playwright.ps1 install chromium` after building (or use the corresponding `playwright.sh` script on Unix).

Publication is an explicit maintainer action, not an automatic step. Once credentials and publication policy are confirmed, push the NuGet package from `artifacts/packages` to the intended feed. No license or NuGet publishing policy is assumed by this repository.
