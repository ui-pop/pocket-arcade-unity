# Pocket Arcade (隙間時間 2D & 3D ミニゲーム集)

Unity（2022.3 LTS / Unity 6 対応）で動作する、隙間時間にサクッと遊べる **5種類の2D/3Dミニゲーム集アプリ** です。  
外部アセットやプレハブ参照に依存せず、**プロジェクトを開いて Play ボタンを押すだけ**で自動起動（`AppBootstrapper`）し、プロシージャルな3Dモデル・UI・効果音（シンセサイザー）ですぐにプレイできます。

---

## 収録ミニゲーム一覧

| ゲーム | 形式 | 特徴・遊び方 |
| :--- | :---: | :--- |
| **1. ブロックブラスト** | 2D UI | 8×8盤面に3つのポリオミノを配置し、縦横一列を同時消し＆コンボ倍率でハイスコアを狙うパズル。タップ配置・ドラッグ＆ドロップ両対応。 |
| **2. 数独 (SUDOKU)** | 2D UI | バックトラッキング生成の9×9数独。難易度3段階（かんたん/ふつう/むずかしい）、メモモード、ヒント、ハイライト、ミス判定、タイマー付き。 |
| **3. スイカゲーム 3D** | 3D物理 | 3Dシェーディングのフルーツ球体（全11段階：さくらんぼ→スイカ）を落として合体！狙いガイド、NEXT表示、あふれライン警告付き。 |
| **4. ネオンピンボール 3D** | 3D物理 | 3Dのネオン盤面・HingeJoint駆動フリッパー・発光バンパー・プランジャー発射・3球ライフ制。キーボード＆画面タッチ両対応。 |
| **5. たまご泥棒 3D (EGG HEIST)** | 3Dアクション | Roblox風のブロックキャラクターを操作し、視界コーン＆レイキャスト検知を持つ3D警備員の目を盗んでレア卵（通常 / 黄金 / レインボー）を緑の拠点へ持ち帰るステルスアクション！ジャンプパッド・スピードブースト・バーチャルスティック対応。 |

---

## Unityでの起動手順

1. **Unity Hub** を開き、「**追加 (Add)**」→「**ディスクからプロジェクトを追加**」で `PocketArcadeUnity` フォルダを選択します（推奨バージョン: Unity 2022.3 LTS 以降 / Unity 6）。
2. プロジェクトが開いたら `Assets/Scenes/Main.unity` を開きます（または上部メニュー `Tools > Pocket Arcade > Setup Main Scene & Build Settings` を実行）。
3. **Play (▶)** ボタンを押すだけで、自動的に Hub 画面が起動します。
4. PC（マウス＆キーボード）でも、スマホ縦画面比率（1080×1920 基準の `CanvasScaler`）でも快適に遊べます。

> **レンダリングパイプライン対応**: Built-in Render Pipeline と URP（Universal Render Pipeline）の両方を自動判別して適切なシェーダーを割り当てます。

---

## 操作方法まとめ

- **共通**: `ESC` キーまたは左上の `◀ HUB` ボタンでいつでもハブ画面に戻れます。右上の `↻` でリスタート、`🔊` で効果音ミュート切替。
- **ブロックブラスト**: 下のブロックをドラッグ＆ドロップ、またはタップ選択→盤面タップで配置。
- **数独**: マスをクリック→下の数字ボタンまたはキーボード `1〜9` / `Backspace`。
- **スイカゲーム 3D**: マウス移動 / ドラッグ（または `A`/`D`・左右キー）で狙い、クリックまたは `Space` で落下。
- **ネオンピンボール 3D**: `Space`（または中央 `LAUNCH` ボタン）長押しで発射、`A`/`D`・左右キー（または画面左右ボタン）でフリッパー。
- **たまご泥棒 3D**: `WASD` / 矢印キー（または左下バーチャルスティック）で移動、`Space` / `JUMP` でジャンプ、`Shift` / `DASH` でダッシュ。

---

## プロジェクト構成

```text
PocketArcadeUnity/
├── Packages/manifest.json
├── ProjectSettings/
└── Assets/
    ├── Scenes/Main.unity
    ├── Editor/PocketArcadeSetup.cs
    └── Scripts/
        ├── Core/
        │   ├── AppBootstrapper.cs   # 自動起動エントリポイント
        │   ├── GameManager.cs       # ゲーム切替・スコア・カメラ管理
        │   ├── HubUI.cs             # ハブランチャー・HUD・リザルト画面
        │   ├── IMiniGame.cs         # ミニゲーム共通インターフェース
        │   ├── MaterialHelper.cs    # Built-in/URP両対応マテリアル＆スプライト生成
        │   ├── ProceduralAudio.cs   # プロシージャル効果音シンセ
        │   ├── SaveManager.cs       # ハイスコア・コイン・プレイ回数保存
        │   └── UIBuilder.cs         # uGUI構築ヘルパー（日本語OSフォント自動選択）
        └── Games/
            ├── BlockBlast/          # BlockBlastLogic.cs / BlockBlastGame.cs
            ├── Sudoku/              # SudokuLogic.cs / SudokuGame.cs
            ├── Suika/               # SuikaConfig.cs / SuikaFruit.cs / SuikaGame.cs
            ├── Pinball/             # PinballFlipper.cs / PinballBumper.cs / PinballGame.cs
            └── EggHeist3D/          # EggItem.cs / EggHeistPlayer.cs / EggHeistGuard.cs / EggHeistGame.cs
```
