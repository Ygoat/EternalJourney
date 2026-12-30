# 画風の決まり

ドット絵と HD2D の質感を揃えるための基準。絵は `tools/art/` のスクリプトで作り、`assets/pixel/` に書き出す。

## ドット

- **1ドット = 2px**（基準 720×1280）。既定の窓 360×640 では 1ドットが画面の 1px になる。例外は指揮官用AIの顔だけ（1ドット = 4px）
- スプライトは `scale = (2, 2)`、`texture_filter = Nearest`。光のにじみ（`*_g.png`）だけ `Linear`
- 敵の絵は機首を下、砲は砲口を下に描く（シーン側で 90° 回している）
- 当たり判定は絵に合わせて変えない。大きさは元の表示に合わせる
- 既定のフィルターは Nearest（`project.godot`）。なめらかに見せたい光・グラデーションだけ、ノードごとに `texture_filter = Linear` にする
- 敵は色違いではなく輪郭で見分けられるようにする。1〜2ドットの細い部分には輪郭線を付けない（潰れて黒くなるため）

## 効果（爆発・煙・火花）

- 画像は `assets/pixel/fx/`。512px の平らな形で描き、材質 `fx_mix.tres`（通常）／`fx_add.tres`（加算）のシェーダーが、**表示の倍率に関係なく 2px のドットに揃える**
- コードで線や円を描くときは `PixelFx`（`src/common/effects/PixelFx.cs`）の `DrawDot`・`DrawDisc`・`DrawRing` を使う。`DrawCircle`・`DrawArc` は使わない

- SP スキルの衝撃波の輪は、効果で色を分ける（`SpTone`）: 攻撃=橙、凍結・スタン=水色、毒=緑、妨害=紫、感電=黄、吸収=赤、強化と守り=金
- SP が満タンの知らせは `ShineFx`（`src/common/effects/ShineFx.cs`）を重ねて輝かせる。点滅はさせない

### 研究コア（船の中央の LAB）

- プラズマと稲妻は `src/research_lab/plasma_core.gdshader` が 2px の格子に描く。1秒に14コマのコマ送りで動かす
- 溜まり具合（`charge`）で中心核と稲妻の本数が増える。**研究できるとき（`ready`）だけ**色を藍からシアンに変え、稲妻を器の外まで走らせ、点光源で船体も照らす。溜まる途中では色を変えない（ひと目で区別するため）

### 回収物

- スクラップ = 明るい銀色（材質 `silver`）の金属片。小はナット、中は歯車、大は装甲板に部品が付いた塊
- エナジーコア = 光を抱えた金色の球（材質 `orb` と発光の `ggold`）。小は球だけ、中は輪が1本、大は輪に4つの光が付く
- どちらも小・中・大の3種類（`*_small`・`*_medium`・`*_large`）。拡大して使い回さず、別の絵を用意する。大きさは1個あたりの量を表す

## 出撃ムービー

- `src/launch_movie/`。360×640 の `SubViewport` に 3D で描き、Nearest で2倍に拡大する（ほかの絵と同じ 1ドット = 2px）
- 光の強さを `assets/launch/ramps.png` の5色に落とし、境目を市松で混ぜる。行番号は `LaunchLook.cs` の `LaunchRow` と揃える
- 半透明は使わない。画面全体のぼかしが半透明より先に描かれ、上書きされるため。薄くするときは市松で抜く
- **ムービーの船には天井を付ける**。バトル中は中が見えるように外して見せているだけ
- 船の立体モデルは船の種類ごとにある（`assets/launch/ship.glb`・`ship_heavy.glb`・`ship_assault.glb`）。どれを使うかは `ShipCatalog` の `ModelPath` で決まる
- 景色を足すときは `LaunchScene`（種類）・`LaunchLook`（色）・`LaunchPlan`（動きとカメラ）に1つずつ足す。最後のカットは共通で、真上からの眺めで船が画面の上へ飛び去る。続くバトルでは、船が画面の下から入ってくる（`src/battle_opening/`）

## 船の種類

- 標準型・重装型・強襲型の3種。`models.py` の `ship()`・`ship_heavy()`・`ship_assault()` が、同じ船体に装甲板や翼を足して作る
- **部屋・砲座・中央の丸い窓の位置は変えない**。クルーの立ち位置・砲の取り付け位置・当たり判定は3種で共通のため
- 種類を足すときは `ShipCatalog`（性能と絵の場所）と `ProgressCatalog`（値段）に1行ずつ足す

## ステージの背景

背景は `SpaceBackdrop.tscn` の `Themes` で切り替える。ステージごとに**主な色を1つ**に絞り、ひと目で区別できるようにする。

| ステージ | 色 | 大きなもの | 漂うもの |
| --- | --- | --- | --- |
| 小惑星帯 | 紺・青 | 青い惑星 | 小惑星 |
| 星雲 | 紫・桃 | なし（雲を濃く） | 小さな小惑星を少し |
| 廃船の墓場 | 暗い緑 | 緑がかった死んだ星 | 折れた船体・骨組み・外板 |
| 敵要塞 | 赤・橙 | 赤い恒星 | 桁・塔・砲座（回さず、画面の端に寄せる） |

- 戦闘が読みにくくなるので、雲は中間より明るくしない。惑星と恒星は `Haze` で沈める
- 漂うものの形は `src/space_backdrop/DebrisMesh.cs` でコードから作る。金属の面は `Bumps` を小さくする（岩と同じ値だと木目に見える）
- ボスはステージごとに色を変える: 旗艦 = 赤と骨の色、弾幕機 = 紫、母艦 = 緑、要塞砲台 = 鋼と赤

## UI

- 枠・ゲージ・アイコンは等倍で表示される。2倍に拡大済みの画像（1ドット = 2px）を `assets/pixel/ui/` に置く。`expand_icon` は拡大率が半端になるので使わない
- アイコンは 18×18 ドットの白。色はテーマの文字色が掛かる。参照先は今までどおり `assets/icons/ui/*.tres`
- コアと鍵は色付きの絵（`assets/pixel/ui/core.png`・`lock.png`）。未解放のタイルは `TileLock`（`src/ui_fx/`）で暗くし、左上に鍵を付ける
- 図鑑の敵の絵（`enemy_*.png`）は、戦闘の絵と発光を重ねて2倍にしたもの。まだ載っていないものは `Codex` の `ShadowColor` で塗りつぶし、影だけ見せる
- 文字は Kenney Mini Square、日本語は DotGothic16（OFL、`assets/fonts/DotGothic16-OFL.txt`）

### ボタン

テーマの種類（`theme_type_variation`）で使い分ける。絵は `tools/art/buttons.py` が作る。

| 種類 | 使う場所 | 見た目 |
| --- | --- | --- |
| 指定なし | 戻る・ランダム・メニューなど | 金属の枠と左右の発光ライン |
| `WideButton` | 左にアイコンが付く幅広のボタン | 指定なしと同じ絵で、内側の余白が広い |
| `PrimaryButton` | その画面で先へ進むボタン | 金の枠と左右の斜線 |
| `SlimButton` | 戦闘画面の SP ボタン | ゲージと同じくらい薄い板（高さ 18 ドット固定）。アイコンは入れない |
| `TileButton` | スキル・武器・クルー・銃座の選択 | 暗い面。選ぶと枠が金になり、右上の灯が点く |

- 角は固定し、辺の飾りと面の模様は 8 ドット単位のくり返しで伸ばす。引き伸ばすとドットが崩れる
- 押すと下端の厚み（3 ドット）が消え、板がそのぶん下がる

### 研究カード

- 3枚を横いっぱいに並べる（1枚 216×432px）。部品は `ResearchCardPanel`（`src/research_ui/`）で、後光 → 窓の背景 → 紋章 → 本体 → 文字の順に重ねる
- 本体（`card_*`）と紋章（`emblem_*`、強化対象ごと）は `tools/art/card_models.py` の立体モデルから作る。原点はカードの中心で、冠や翼は枠の外へはみ出してよい
- 立体感は `card_body.gdshader` が法線に動く光を当てて出す。窓の中は `card_window.gdshader`、後光は `card_aura.gdshader`。どれも 1ドット = 2px で、明るさを段に分ける
- 輝きは `ResearchCardStyle.Shine` の表で決める。上のレアリティほど必ず派手にする

| レアリティ | 本体 | 輝き |
| --- | --- | --- |
| Common | 鋼の枠 | 縁がわずかに光るだけ |
| Rare | 青い枠と角の宝石 | 青い光が脈打ち、ときどき照り返しが走る |
| Epic | 紫の枠と金の刃 | 紫の炎がゆらめき、縁を光が走る |
| Legendary | 金の枠・翼・王冠 | 金の光線が回り、きらめきが舞い続ける |
| Evolution | 緑の枠と二重らせん | 後光と照り返しが虹色に変わる |

- 文字の上にきらめきを重ねない（読めなくなる）。効果量は大きく、何に効くかはその下に小さく出す

## クルー

- 1人 16×20 ドット、横に6コマ（待機2・歩行2・作業2）。`tools/art/crew.py` の `CREW` に髪・服・小物を足すと増やせる
- 首元の色は個性を表す（臆病 = 水色、普通 = 白、勇敢 = 橙）

### 指揮官用AI（ポラリス）

- このゲームの顔になる、ただ1人の案内役。選択画面の上部（`NavigatorGuide`）と、戦闘中の通信（`NavigatorTalk`）に出す。クルーには立ち絵を作らない
- 顔は必ず枠の中のモニター（`NavigatorScreen`）に映す。44×44 ドットを4倍で表示し、ほかの絵より粗い **1ドット = 4px** にする
- 元の絵は `tools/art/source/navigator.png`。`tools/art/navigator.py` が背景を抜き、3×3 ドットを代表の1色にまとめ、目と口は手で打ったドット（`PARTS`）を重ねる
- 画面らしさは `navigator_screen.gdshader` で付ける: 走査線・流れる格子と光の帯・ちらつき・ときどき起きる映像のずれ。話し始めに一瞬乱れ、現れるときは中央の横線から上下に開く
- 名前と言葉は `NavigatorCatalog`。2行まで、1行は戦闘中15文字・選択画面18文字まで。文の切れ目で改行する

## 色

- 共通パレット `tools/art/palette.py` の色だけを使う。1つの材質は暗い順に5色
- 味方 = 白・青・シアン、敵 = 紫・赤・緑・橙、資源 = 金
- 輪郭線は外周1ドットを、その材質の一番暗い色にする
- 背景は暗く沈め、ぼかす。くっきりしたドットは戦闘に関わるものだけに使う

## 光

- 船など回転しないものは、左上からの光を絵に焼き込む。敵と砲は回転するので正面からの光にする
- 画面の端は `src/space_backdrop/edge_focus.gdshader` で背景だけをぼかして暗くする（船・敵・UI には掛けない）
- 爆発・発射・レーザーの着弾の光は `FlashLights`（点光源、同時10個まで）。当てたいスプライトの `light_mask` を `2` にし、法線つきの `*.tres` を使う
- 発光部分は `*_g.png` を加算で重ねる（ノード名 `PixelGlow`、材質 `assets/pixel/glow_material.tres`）

## 使わないもの（試して分かったこと）

- `WorldEnvironment` の光彩: 透過の `GameView` に掛けると、船や敵が半透明になる
- `DirectionalLight2D`: `range_item_cull_mask` が効かず、UI まで照らされる
- `CameraAttributes` の被写界深度: この構成では効かない。代わりに `src/space_backdrop/depth_blur.gdshader` を使う

## 音

- 出撃ムービーの轟音は `tools/sound/synth.py` で合成する（`assets/sounds/synth/`）。`python tools/sound/synth.py` で作り直せる
- 轟音は途切れさせない。強さを周期的に上下させるとヘリコプターの羽音に聞こえるので、うねりは不規則で浅くする
- 曲は `tools/bgm/generate_bgm.py` で作る。戦闘曲はステージごとに1つ（`python tools/bgm/generate_bgm.py nebula` のように曲名で選べる）。取り込みの設定で `loop` を有効にする
- 射撃音・照射音は `tools/sound/synth.py` で作り、武器ごとの組み合わせと音量は `src/cores/models/audio/` の `WeaponSoundCatalog` に置く。高さが滑り落ちる「ピュン」という音は使わない
- 武器どうしの音量は、耳に聞こえる大きさ（LUFS）でそろえる。波形の大きさや1発だけの音量で比べると、連射する武器が大きくなりすぎる。`python tools/sound/loudness.py` で測り、1挺で撃ち続けたときの平均を -18 LUFS 前後にする
- 音の出口（バス）は `Master` の下に `BGM` と `SE`、`SE` の下に `Fanfare` を置く。効果音を足すときは必ず `SE` に出す（名前は `src/cores/consts/AudioBus.cs`）。`Master` に直接出すと、オプションの SE の音量が効かない
- 弾が敵に当たった音は `assets/sounds/impact/` の `footstep_snow_000`〜`004` からランダムに鳴らす（`assets/sounds/sets/hit.tres`）
- 小さなスピーカーでも聞こえるよう、低音だけに寄せず 250Hz 以上も鳴らす

## 作り直し方

```bash
python -m pip install -r tools/art/requirements.txt
tools/art/build.sh              # 全部
tools/art/build.sh ship         # 指定した絵だけ
```

| ファイル | 作るもの |
| --- | --- |
| `models.py` | 船・敵・砲・弾（Blender で描き出してドットに変換） |
| `arsenal.py` | 武器22種の砲と弾14種の立体モデル（`models.py` から呼ばれる） |
| `arsenal_icons.py` | スキルと SP スキルのアイコン43種（`ui.py` から呼ばれる） |
| `card_models.py` | 研究カードの本体と紋章（`models.py` から呼ばれる） |
| `stage_thumbs.py` | ステージ選択画面の絵（背景だけを撮った画像から切り出す） |
| `fx.py` | 爆発・煙・火花・バリアなどの効果 |
| `crew.py` | クルー |
| `navigator.py` | 指揮官用AIの顔（元の絵から背景を抜き、粗いドットにする） |
| `ui.py` | 枠・ゲージ・アイコン・ロゴ・図鑑の敵の絵 |
| `buttons.py` | ボタン（`ui.py` から呼ばれる） |
| `launch.py` | 出撃ムービーの色の表・煙・雲（`assets/launch/`） |
| `launch_ship.py` | 出撃ムービーの船の立体モデル（3種）。`models.py` の船に天井と船底を足す |

`fx.py`・`crew.py`・`navigator.py`・`ui.py` は、名前を指定したときも毎回すべて作り直す。
