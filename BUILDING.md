# Building Librarian V2.0.0 / 构建说明

公开源码可用于个人研究和编译。运行时资源取自同版 Release 的 `Librarian.pck`。游戏、SDK 和 RitsuLib 另行准备。构建脚本只写入本地隔离目录，不安装到游戏。

## Offline tests

Use .NET SDK 9.0.317 (see `global.json`) and Python 3.11 or newer. Run from the repository root.

```powershell
dotnet run --project tests/Librarian.Core.Tests/Librarian.Core.Tests.csproj -c Release
dotnet run --project tests/Librarian.Progress.Tests/Librarian.Progress.Tests.csproj -c Release
python tests/test_update_note_style.py
python scripts/check_update_notes.py RELEASE_NOTES.txt --version 2.0.0
```

## Windows native build

Use the matching game data from a licensed installation. Place its `data_sts2_windows_x86_64` directory inside the indicated private folder. The project checks the game assembly hash before compiling.

| Branch | Game | Commit | SDK folder | RitsuLib API |
| --- | --- | --- | --- | --- |
| public | 0.111.1 | cc1f9462 | `.research/game-sdk-20261116/steam-0.111.1/` | 0.111.0 |
| public-beta | 0.115.0 | 5b7e59a8 | `.research/game-sdk-20261210/0.115.0/` | 0.114.0 |

Install the full [RitsuLib 0.6.23 bundle](https://github.com/BAKAOLC/STS2-RitsuLib/releases/tag/v0.6.23) in `.research/tools/ritsulib/v0.6.23/` with `RitsuLib.References.props`, `compat` and `shared` at its root. Put the pinned .NET SDK on PATH. NuGet restores Godot.NET.Sdk 4.5.1.

```powershell
python scripts/build_librarian.py 0.111.1
python scripts/build_librarian.py 0.115.0
```

Each command writes a DLL and a game-specific manifest under `.research/build/<game>/code-only/`. To assemble a complete personal build, add `--pck PATH_TO_Librarian.pck` with the [V2.0.0 resource pack](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/Librarian.pck). The script verifies its SHA-256 and writes three files under `.research/build/<game>/Librarian/`. Use an isolated test installation and keep your saves separate.

The public tree contains the production source, embedded motion data and artwork. Localization tables match the standalone PCK. The private art export baseline, diagnostics, game files and third-party binaries stay outside this repository. This build reuses the released resource pack. See [metadata](release-metadata.json) for the original file identities. Local builds can have different DLL hashes.
