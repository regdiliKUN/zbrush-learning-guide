[简体中文](README.md) | [English](README.en.md) | **日本語**

# ZBrush 学習ガイド（ZBGuide）

> ZBrush の任意のボタンにマウスを乗せて **Shift+Q** を押すと、分かりやすい説明がポップアップします。

> **注意：** 内蔵のナレッジベースは現在 **中国語** で書かれています。プラグイン自体は英語 / 中国語 / 日本語など、どの UI 言語の ZBrush でも動作し、ナレッジベースはプレーンテキストなので翻訳の協力を歓迎します（「参加する」を参照）。

ZBrush 標準のツールチップはたいてい一言だけ（例：「編集中のオブジェクトを移動」）で、初心者には何をするものか、いつ使うのか、どんな落とし穴があるのかが分かりません。このプラグインはナレッジベースを内蔵し、機能の目的・よくある使い方・注意点・ショートカットを、マウスを乗せるだけで表示します。

![Move ボタンの説明](docs/images/Transform_Move_Edit.png)

| | |
|---|---|
| ![DynaMesh](docs/images/Tool_Geometry_DynaMesh.png) | ![ZRemesher](docs/images/Tool_Geometry_ZRemesher.png) |
| ![Extract](docs/images/Tool_SubTool_Extract.png) | ![Mask By Cavity](docs/images/Tool_Masking_Mask_By_Cavity.png) |

> 便利だと思ったら ⭐ Star で応援してください！

## 機能

- **マウスオーバー + ショートカット**：ボタン・スライダー・ブラシアイコンにマウスを乗せて Shift+Q を押すと、横に説明ウィンドウが出ます。マウスを離す、クリック、Esc で閉じます。ZBrush のフォーカスは奪いません。
- **約 760 項目の説明**：サブツール、ジオメトリ編集（DynaMesh、ZRemesher、ダイナミックサブディビジョン、Panel Loops、クリース）、マスク、ポリグループ、デフォーメーション、UV / テクスチャベイク、トランスフォーム、描画、ブラシとストローク、Alpha、マテリアル、レンダリング（BPR）、環境設定、よく使う ZPlugin をカバー。ZBrush 2022 の約 3000 の UI 要素のうち約 1250 に専用の説明があり、残りは所属パレットの紹介を表示します。
- **UI 言語を問わず使える**：ZBrush 内部の英語のボタンパスで識別するので、UI の言語に関係ありません。
- **IME が有効でも使える**：IME がオンだと文字キーが IME に横取りされますが、プラグインは低レベルキーボードフックで IME より先にショートカットを受け取るので、入力方法を切り替える必要はありません。
- **オン / オフ可能**：ZPlugin › 学习指南（学習ガイド）› 有効化。オフにするとショートカットは ZBrush に戻ります。
- **ショートカット変更可能**：「ショートカット設定」ウィンドウで組み合わせキーを押すだけ。ZBrush 標準のショートカットや保存済みのショートカットとの衝突を自動でチェックします。
- **ナレッジベースを自分で編集可能**：説明は普通のテキストファイルで、保存するとすぐ反映されます。形式は [`kb/00_格式说明.txt`](kb/00_格式说明.txt)（中国語）を参照。

**ZBrush 2022 / 2024 / 2025 / 2026（Windows）** に対応。Python などのランタイムは不要です（使用する .NET Framework 4 は Windows 10/11 に標準搭載）。

## インストール

1. [Releases](../../releases) から最新の `ZBGuide-*.zip` をダウンロードして解凍します（またはリポジトリをクローン。インストール時にツールチップ用プログラムが自動でコンパイルされます）。
2. **ZBrush を閉じて** `install.bat` をダブルクリックします。プログラムとナレッジベースを `C:\ZBGuide` に入れ、見つかったすべての ZBrush の `ZStartup\ZPlugs64`（ZBrush 2026 は `ZData\ZPlugs64`）にプラグインを入れます。見つからない場合は、ZBrush のインストールフォルダを `install.bat` にドラッグして実行し直してください。
3. ZBrush のバージョンごとに一度だけ：ZBrush を開く → **ZScript › Load** → `ZStartup\ZPlugs64\zz_ZBGuide.txt`（ZBrush 2026 は `ZData\ZPlugs64\zz_ZBGuide.txt`）を選びます。以後は ZBrush 起動時に自動で読み込まれます。旧バージョンからのアップグレードならこの手順は不要で、次回の ZBrush 起動時に自動更新されます。

アンインストール：`uninstall.bat` をダブルクリックし、必要なら `C:\ZBGuide` を削除します。

## 既知の制限

- ZBrush が前面にある間は Shift+Q がプラグインに使われます（例：ZBrush のテキスト欄で大文字の Q が打てない）。「ショートカット設定」で別のキーに変えられます。
- ショートカットに Ctrl は使えません。Ctrl を押したままマウスを乗せると ZBrush が独自のツールチップを出してキーを奪うためです。F キーも非対応です。
- パレットのタイトル（「SubTool」など）自体は識別できる UI 要素ではないため、そこでキーを押すと「識別できるボタンがありません」と表示されます。
- 説明は作者が使用経験から整理したもので、不正確な部分があるかもしれません。Issue や PR での修正を歓迎します。

## 仕組み

```
Shift+Q を押す
  └─ ZBGuide.exe（常駐、低レベルキーボードフック）が IME より先にキーを受け取り、
     プラグインのボタンに実際に割り当てた内部の組み合わせ Ctrl+Alt+Shift+K を送る
       └─ ZScript プラグインのボタンが発動 → [Sleep] でキーアップ / マウス移動イベントを待つ
          → イベントが「マウス下の UI 要素 ID」を返す → [IGetTitle,id,1] で英語のパスを取得
          → C:\ZBGuide\q.txt に書き込む
            └─ ZBGuide.exe がナレッジベースを引き、マウスの横に説明ウィンドウを描く
```

開発中に見つけた ZScript の細部（Sleep イベント、ホットキーの符号化、ボタンの再実行、IME など）は [`docs/开发笔记.md`](docs/开发笔记.md)（中国語）に記録しています。

## 構成

| パス | 内容 |
|---|---|
| `zscript/generate_plugin.py` | ZScript プラグインを生成（純 ASCII、中国語は実行時に StrFromAsc で組み立て） |
| `build/2025`、`build/2022` | 生成済みプラグイン `zz_ZBGuide.txt` |
| `helper/ZBGuide.cs` | ツールチップ用プログラム（C#、`build_helper.bat` でシステム付属の csc を使ってコンパイル） |
| `helper/default_hotkeys.txt` | ZBrush 既定のショートカット表。衝突チェックに使用 |
| `kb/` | ナレッジベース（中国語） |
| `docs/manual.html` | 使い方 |
| `data/`、`tools/coverage.py` | ZBrush 2022 の UI 要素一覧とナレッジベースのカバー率集計 |
| `extras/bevelpro_zh/` | おまけツール：ZBrush 2025 の BevelPro プラグインを中国語 UI で表示 |

## 参加する

説明の追加や修正を歓迎します。[`kb/00_格式说明.txt`](kb/00_格式说明.txt) の形式に従って `kb/*.txt` を編集し、PR を送ってください。日本語などへのナレッジベースの翻訳も歓迎します。

## ライセンス

[AGPL-3.0](LICENSE)。ZBrush は Maxon の商標です。本プロジェクトは Maxon とは無関係です。
