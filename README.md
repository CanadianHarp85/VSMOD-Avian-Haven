# Avian Haven

A Vintage Story wildlife and birdkeeping mod: 12 birds, squirrels, feeders, birdhouses, a birdwatching book and a carpenter's workspace.

Idea by SniperGecko. Built with ChatGPT and Claude.

Put the newest ZIP from [releases](releases) in the Vintage Story Mods folder. See [GUIDE.md](GUIDE.md) for crafting and gameplay details and [CHANGELOG.md](CHANGELOG.md) for changes.

The internal mod ID is `owlwood`. Do not change it, or saves lose their animals and blocks.

![Birds and blocks](preview.png)

## Build

Requires .NET 10, Python with Pillow, and an installed Vintage Story.

1. `dotnet build -c Release` (add `-p:GameDir=<game folder>` if the game is not in %APPDATA%/Vintagestory)
2. `python build.py` generates the assets and the ZIP in releases/
3. `python validate.py` checks the package
4. `tests/run.sh <game folder>` runs the server tests (Linux)

The version in modinfo.json sets the DLL and ZIP names. Raise it for every build: the game cannot load two DLLs with the same name in one session.

## License

See [LICENSE](LICENSE). Anyone may update the mod for newer game versions with credit.
