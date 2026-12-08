# ToolCore

監視・差分収集の共通処理、Windows入出力、通信定義の解析・コーデック、および共通UI部品を管理します。アプリや利用者データは置きません。

- `src/Core`：プラットフォームに依存しない共通処理
- `src/Windows`：Windows API・SQLite・ネットワーク記録の入口
- `src/TrafficLab/src/Core`：通信定義、シーケンス、コーデック
- `avalonia`：共有UI部品とWindowsデスクトップ用のビルド設定

[通信定義JSONの仕様](docs/PROTOCOL-JSON.md)

## ビルドと試験
Windows x64 と .NET 10 SDK を使用します。

```powershell
dotnet build src/Windows/Kawattayo.Windows.csproj -c Release
dotnet build src/TrafficLab/src/Core/TrafficLab.Core.csproj -c Release
dotnet test tests/Unit/ToolCore.Tests.csproj -c Release -p:KawattayoLocalRestore=true
```

### 出力先

- 各プロジェクトの `build/`：復元・コンパイル時の中間ファイル。リポジトリ直下の `build/` は試験や配布パッケージ組み立ての作業領域にも使用します。
- 各プロジェクトの `bin/`：通常ビルドの EXE・DLL。
- `dotnet publish` を直接実行した場合の出力先は、対象プロジェクトの `publish/<構成>/<フレームワーク>/<RID>/` です（RID 未指定時は RID の階層なし）。ToolCore 自体にデスクトップ配布用のスクリプトはありません。

生成物は Git に登録しません。
