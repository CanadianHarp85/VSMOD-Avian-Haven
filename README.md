# Avian Haven

A Vintage Story wildlife and birdkeeping mod.

Install the release ZIP in the Vintage Story Mods folder. See [GUIDE.md](GUIDE.md) for crafting and gameplay details.

## Build

Requires .NET 10, Python with Pillow, and the installed Vintage Story assemblies. Set APPDATA normally on Windows or adjust Owl.csproj for your installation.

Run `dotnet build -c Release`, then `python build.py` to generate the assets and release ZIP. Run `python validate.py` to validate the package.
