# Enemy Architecture Documentation

## 目次
1. [設計思想](#設計思想)
2. [アーキテクチャ図](#アーキテクチャ図)
3. [特別な動きをする雑魚](#特別な動きをする雑魚)
4. [ステージとボス](#ステージとボス)
5. [関連ファイル一覧](#関連ファイル一覧)
6. [エネミーの設定方法](#エネミーの設定方法)
7. [実装・改修ガイド](#実装改修ガイド)

---

## 設計思想

### 概要
エネミーシステムは以下の設計原則に基づいて構築されています：

1. **データ駆動設計（Data-Driven Design）**
   - エネミーの挙動はJSONファイルで定義
   - コードを変更せずに新しいエネミーを追加可能
   - ゲームデザイナーが直接パラメータを調整可能

2. **ストラテジーパターン（Strategy Pattern）**
   - 移動パターンを`IMovementStrategy`として抽象化
   - 実行時に移動戦略を切り替え可能
   - 新しい移動パターンの追加が容易

3. **状態機械（State Machine）**
   - `StandardEnemyLogic`がChickensoft LogicBlocksで状態管理
   - 状態遷移が明確で予測可能
   - 入力と出力を分離し、テスタビリティを向上

4. **オブジェクトプーリング**
   - `EnemyFactory`で200体のエネミーをプール管理
   - GCの負荷を軽減し、パフォーマンスを最適化
   - `IPoolable`インターフェースでライフサイクル管理

5. **継承と合成のバランス**
   - `BaseEnemy` → `StandardEnemy`の継承階層
   - 移動・攻撃は合成（ストラテジーパターン）で実装
   - 共通機能は基底クラス、固有機能は派生クラス

---

## アーキテクチャ図

### 全体構成

```plantuml
@startuml 全体構成
skinparam packageStyle rectangle
skinparam componentStyle rectangle

package "EnemyFactory" {
    [Object Pool\n(200 enemies)] as Pool
    [EnemyConfigReader\n(JSON読み込み)] as Reader
    [Spawn Management\n(生成・配置)] as Spawner

    Reader --> Pool : 設定提供
    Reader --> Spawner : 設定提供
}

package "StandardEnemy" {
    [StandardEnemyLogic\n(状態管理)] as Logic
    [IMovementStrategy\n(移動戦略)] as Strategy
    [Status\n(ステータス)] as Status
    [MovementStrategyFactory] as Factory

    Logic --> Strategy : 使用
    Factory --> Strategy : 生成
}

Pool ..> StandardEnemy : Acquire / Release
@enduml
```

### クラス継承関係

```plantuml
@startuml クラス継承関係
skinparam classAttributeIconSize 0

abstract class BaseEntity {
    共通エンティティ
}

abstract class BaseEnemy {
    エネミー基底
    --
    + Status
    + StatusHost : IStatusTarget
    --
    + Spawn()
    + RemoveSelf()
}

class StandardEnemy {
    標準エネミー
    --
    - _movementStrategy : IMovementStrategy
    - _elapsedTime : float
    + ScoreValue : int
    --
    + Configure(EnemyConfig)
    + OnPhysicsProcess()
}

class GuardianEnemy {
    盾持ち機
}

class LancerEnemy {
    光線砲機
}

class RegeneratorEnemy {
    再生機
}

class LeechEnemy {
    吸着機
}

class BarrageEnemy {
    弾幕型ボス
}

class SummonerEnemy {
    召喚型ボス
}

class CitadelEnemy {
    部位破壊型ボス
}

class BossEnemy {
    特別な兵装を積んだボス
}

class EnemyArm {
    兵装（レーザー・火炎・毒霧）
}

class CitadelPart {
    部位破壊型ボスの砲台
}

interface IPoolable {
    + OnAcquired()
    + OnReleased()
}

interface IStatusTarget {
    状態異常対応
}

interface IStandardEnemy {
    + ScoreValue : int
}

BaseEntity <|-- BaseEnemy
BaseEnemy <|-- StandardEnemy
StandardEnemy <|-- GuardianEnemy
StandardEnemy <|-- LancerEnemy
StandardEnemy <|-- LeechEnemy
StandardEnemy <|-- RegeneratorEnemy
StandardEnemy <|-- BarrageEnemy
StandardEnemy <|-- SummonerEnemy
StandardEnemy <|-- CitadelEnemy
StandardEnemy <|-- BossEnemy
BossEnemy "1" *-- "0..3" EnemyArm
BaseEnemy <|-- CitadelPart
CitadelEnemy "1" *-- "2" CitadelPart

BaseEnemy ..|> IPoolable
BaseEnemy ..|> IStatusTarget
StandardEnemy ..|> IStandardEnemy
@enduml
```

### 状態遷移図

```plantuml
@startuml 状態遷移図
skinparam state {
    BackgroundColor LightBlue
    BorderColor Black
}

[*] --> SpawnWait : 初期状態

state SpawnWait : スポーン待機
state Invading : 侵攻中\n- 移動処理\n- 被弾判定\n- 画面外判定

SpawnWait --> Invading : Input.Spawn\n(スポーン位置・角度)

Invading --> SpawnWait : Output.Destroyed\n(耐久値0)
Invading --> SpawnWait : Input.OutOfArea\n(画面外)
Invading --> Invading : Input.PhysicsProcess\n(移動更新)
Invading --> Invading : Input.BulletHit\n(被弾ダメージ)
@enduml
```

### 移動戦略（Strategy Pattern）

```plantuml
@startuml 移動戦略
skinparam classAttributeIconSize 0

interface IMovementStrategy {
    + Initialize(config, targetPosition)
    + CalculateMovement(currentPos, direction, speed, elapsedTime) : Vector2
    + Reset()
}

class LinearMovementStrategy {
    直線移動
    --
    ターゲットへ直進
}

class SineWaveMovementStrategy {
    サインウェーブ移動
    --
    - amplitude : float
    - frequency : float
    --
    蛇行しながら移動
}

class HomingMovementStrategy {
    ホーミング移動
    --
    - turnSpeed : float
    - maxTurnAngle : float
    --
    プレイヤーを追尾
}

class StopAndGoMovementStrategy {
    停止/移動繰り返し
    --
    - moveDuration : float
    - stopDuration : float
    --
    移動と停止を繰り返し
}

class BossMovementStrategy {
    ボスの移動
    --
    船のまわりの道を緩急をつけて移る
}

class MovementStrategyFactory {
    {static} + Create(type) : IMovementStrategy
}

IMovementStrategy <|.. LinearMovementStrategy
IMovementStrategy <|.. SineWaveMovementStrategy
IMovementStrategy <|.. HomingMovementStrategy
IMovementStrategy <|.. StopAndGoMovementStrategy
IMovementStrategy <|.. BossMovementStrategy

MovementStrategyFactory ..> IMovementStrategy : 生成
@enduml
```

---

## 船体をよける動き

敵の絵が船体に重ならないように、`StandardEnemyLogic` が移動戦略の結果を曲げてから動かす。計算は `src/enemy/strategies/movement/HullAvoidance.cs`、船体の輪郭は `IShip.Hull`（`src/ship/ShipHull.cs`、角の丸い長方形）。

| 敵 | 動き |
| --- | --- |
| 雑魚 | 縁の 90px 手前から曲がり始め、縁に沿って回り込んで抜けていく（`Steer`） |
| ボス | 船体に入る分だけを打ち消す。回り込みはしない（`Block`） |
| 突撃型 | よけない。縁から `RamDistance` まで近づいたら体当たりする。混乱中は体当たりしないのでよける |
| 吸着機 | 回り込まず、縁で止まって取り付く（`GrabsHull`、`Block`） |
| 周回・隊列型 | もともと船体の外（半径 300px 以上）を回るので、よける処理はない |

- 機体の大きさはシーンの `BodyRadius` で決める。新しい敵を足すときは、絵の半径に合わせて設定する
- ボスの道（`BossMovementStrategyResource` の `SideDistance`・`FrontDistance`・`RearDistance`）は、`BodyRadius` が船体に触れない距離にする（触れると手前で押し戻される）

## 敵が落とすもの

倒した敵は、スクラップ（研究の素材）とエナジーコア（SP ゲージが溜まる）を落とす。どちらも小・中・大の3種類があり、1個あたりの量が違う。SP は撃破した瞬間ではなく、エナジーコアを回収したときに溜まる。

敵ごとに「どの大きさを何個落とすか」を `src/cores/models/enemy/EnemyLoot.cs` の表に書く。新しい敵を足すときは、この表にも1行足す。

| 大きさ | スクラップ | エナジーコア（SP） |
| --- | --- | --- |
| 小 | 1 | 1% |
| 中 | 3 | 3% |
| 大 | 8 | 9% |

| 敵 | スクラップ | SP | 考え方 |
| --- | --- | --- | --- |
| 群れ | 1 | 1% | 1体ずつは少なく、まとめて倒すと多い |
| 通常・蛇行 | 1 | 2% | 基準 |
| 突撃 | 1 | 3% | 動力を多く積む機体はエナジーコアに寄せる |
| 追尾 | 2 | 3% | |
| 停止 | 3 | 2% | 部品の多い機体はスクラップに寄せる |
| 周回 | 2 | 4% | |
| 縦列 | 3 | 2% | |
| 重装 | 7 | 7% | 硬いぶん両方多い |
| 編隊・分裂機・分裂体 | 1 | 1% | 数が多いので、1体ずつは少なく |
| 吸着 | 1 | 3% | 奪った SP を返す |
| 盾持ち | 6 | 3% | 盾と装甲のぶん部品が多い |
| 光線砲 | 4 | 6% | 動力を多く積む |
| 疾走 | 1 | 3% | |
| 渦巻 | 2 | 4% | |
| 速射 | 3 | 3% | |
| 砲列 | 6 | 3% | 砲と装甲のぶん部品が多い |
| 重殻 | 7 | 3% | 殻のぶん部品が多い |
| 再生 | 2 | 6% | 修復の動力を多く積む |
| ボスの部位 | 6 | 9% | |
| ボス | 27 | 36% | 大きいものを中心にばらまく |

- 落ちたものは `src/pickup/`（`Pickup` 1つで両方を扱い、`Kind` で分ける）。落とす役は `src/pickup_factory/`
- リペアコアだけは抽選で落ちる。確率は小さな敵 4.5%、ふつうの敵 10.8%、重い敵（重装・盾持ち・砲列・重殻）27%、ボスの部位 50%、ボスは必ず（`EnemyLoot.RepairOf`）
- 磁気パルスか船体に触れると回収される。強化なしでは3割ほど取りこぼし、格納庫の「回収装置」と研究の「回収範囲拡大」でパルスが広がると減る
- 表の SP は脅威レベル0での値。レベルが上がると倒す敵が増えるので、1個で溜まる量を減らし、SPスキルがおよそ1分に1回になるようにしている（`EnemyWave.SpGainMultiplier`）
- 画面の半分より下で倒したときは、真上へ跳ね飛ばす（`PickupFlight`）。高さは船尾から船首の少し上までのランダムで、船体に着けばその場で回収、ほかの所に着けば流れ始める。勢いが緩んだ後はパルスでも集まる
- 落とす量を変えると研究の頻度も変わる。研究のコスト（`BattleRepo.INITIAL_RESEARCH_COST`・`RESEARCH_COST_STEP`）と合わせて調整する

---

## 特別な動きをする雑魚

| 敵 | シーン | 出始める脅威レベル | 決まり |
| --- | --- | --- | --- |
| 盾持ち機 | `14_GuardianEnemy.tscn` | 5 | 盾を構えている間、船の武器に優先して狙われ（`DrawsFire`）、受けるダメージは 0.4 倍。耐久が半分を切ると盾が割れ、どちらも元に戻る |
| 編隊機 | `15_SquadEnemy.tscn` | 3 | 5機で船の前を左右に動き、くさび形 → 横一列 → 逆くさび形と隊形を変える（`SquadFormation`） |
| 分裂機・分裂体 | `16_SplitterEnemy.tscn`・`17_FragmentEnemy.tscn` | 4 | 倒すと3つの分裂体が飛び散り、船へ体当たりしに来る。分裂体は分裂しない |
| 光線砲機 | `18_LancerEnemy.tscn` | 6 | 2.6秒溜めてから 0.9秒の強い光線を撃つ。溜めている間に予告線が出る |
| 吸着機 | `19_LeechEnemy.tscn` | 4 | 船体に取り付き、HP と SP ゲージを減らし続ける。バリアと混乱の間は奪えない |

### 掛け合わせが効く雑魚

特定の掛け合わせを積んだ構成が活きるように、2体ずつ用意してある。どれも防御か耐久が高く、直撃だけでは倒しにくい。

| 効く掛け合わせ | 敵 | シーン | 出始める脅威レベル | 効く理由 |
| --- | --- | --- | --- | --- |
| 延焼（撃つたびに傷つく） | 速射機 | `28_GatlerEnemy.tscn` | 4 | 防御 90。船のそばに居座り、0.14 秒ごとに撃ち続ける |
| 延焼 | 砲列機 | `29_BatteryEnemy.tscn` | 6 | 防御 110。4門の砲がそれぞれ撃つ |
| 崩壊（動くたびに傷つく） | 疾走機 | `30_RunnerEnemy.tscn` | 3 | 速いジグザグで走り、進んだ距離の2倍以上を動く（`ZigzagMovementStrategy`） |
| 崩壊 | 渦巻機 | `31_SpiralEnemy.tscn` | 4 | 画面に沿った縦長の輪を回りながら近づき、24 秒で去る（`SpiralMovementStrategy`） |
| 粉砕（最大HPの割合で砕く） | 重殻機 | `32_BulwarkEnemy.tscn` | 6 | 耐久 150。雑魚でいちばん高い |
| 粉砕 | 再生機 | `33_RegeneratorEnemy.tscn` | 5 | 傷ついている間、1秒に最大耐久の 5% が直る（`src/enemy/regenerator/`） |

- 図鑑の説明文に、効く掛け合わせの名前を書いておく

### 作りの決まり（雑魚）

- 編隊・分裂体は `StandardEnemy` のまま、移動戦略（`SquadMovementStrategy`・`ScatterMovementStrategy`）だけで動く。何番目かは `IMovementStrategy.SetFormation` で受け取る
- 盾・溜め・取り付きのように状態を持つ敵は、ボスと同じく `src/enemy/{型}/state/` に専用の LogicBlock を置く
- 分裂の組み合わせは `EnemyWave.SplitOf` で決める。`EnemySpawner` が撃破を受けて `EnemyFactory.SpawnAt`（決まった位置へすぐに出す）で出す
- 船の武器は、レーダーの中の `DrawsFire` の敵を先に狙い、その中では近い順に狙う（`Radar`）
- 光線など弾以外の攻撃は、`IBattleRepo.NotifyShieldStruck` で当たった位置を伝えると、船のシールドが光る
- 盾の絵は `EnemyShield`（`src/enemy/base/`）。盾持ち機と母艦で使う

### 撃ち始める場所

敵の砲は、機体が**画面に入りきったら**撃ち始め、中心が画面の外へ出たら止まる（`EnemyFireZone`。結果は `IBaseEnemy.InFireZone`）。

- 船を探す範囲は画面全体より広くしてある（`EnemyFireZone.RANGE_SCALE`）。船との距離では決めない
- 狙いは画面の外にいる間から付けておく
- 半径は機体の絵の大きさから決まる。大きすぎて画面に入りきらない敵を作ると一度も撃たないので、ボスを足したら `NewEnemySceneTest` の一覧にも足す
- 光線砲・ボスの兵装・ビームは、それぞれのロジックの時間割で撃つ（この決まりは掛からない）

---

## ステージとボス

ステージは `src/cores/models/stage/StageCatalog.cs` の1行にまとめてある（よく出る敵・ボス・曲・強さ・コアの倍率）。`EnemyWave` は、出現割合と強さをこの行から受け取る。

| ステージ | ボス | シーン | 決まり |
| --- | --- | --- | --- |
| 小惑星帯 | 旗艦 | `06_BossEnemy.tscn` | 撃ち続ける（`StandardEnemy` のまま） |
| 小惑星帯 | 焼却艦 | `20_BurnerBoss.tscn` | 船のそばまで寄り、2門の火炎放射器で焼く。ナパーム弾も撃つ |
| 小惑星帯 | 機雷敷設艦 | `21_MinerBoss.tscn` | 船のまわりを移りながら、機雷とクラスター弾をまく。拡散弾も撃つ |
| 星雲 | 弾幕機 | `11_BarrageBoss.tscn` | 溜め → 輪状の弾を回しながら撃つ、を繰り返す。耐久が半分を切ると、逆回りの輪が1つ増える |
| 星雲 | 光刃機 | `22_PrismBoss.tscn` | 溜めの予告線のあと、2本のレーザーを交差させて薙ぎ払う |
| 星雲 | 雷雲機 | `23_StormBoss.tscn` | 止まらずに回りながら、雷撃弾とプラズマ球を浴びせる |
| 廃船の墓場 | 母艦 | `12_SummonerBoss.tscn` | 盾を張って撃つ（ダメージ半減）→ 盾を下ろして増援を呼ぶ（ダメージ増）、を繰り返す |
| 廃船の墓場 | 死神 | `24_ReaperBoss.tscn` | 何度も後ろへ回り込み、往復する刃と狙撃弾で攻める |
| 廃船の墓場 | 疫病艦 | `25_PlagueBoss.tscn` | 広い毒霧と、追尾するミサイルを使い分ける |
| 敵要塞 | 要塞砲台 | `13_CitadelBoss.tscn` | 左右の砲台が残っている間、本体にはほとんど効かない。すべて壊すと炉心がむき出しになり、本体の砲が撃ち始める |

| 敵要塞 | 主砲艦 | `26_CannonBoss.tscn` | 長く溜めてから、極太のレーザーを撃つ。ミサイルも撃つ |
| 敵要塞 | 皇帝機 | `27_EmperorBoss.tscn` | 火炎・2門のレーザー・ミサイルをすべて積む |

1つのステージにボスは3体いる（`StageDefinition.Bosses`）。戦闘のたびに順番を混ぜ、3体と戦い終えるまで同じボスは出ない（`EnemyWave.ShuffleBosses`）。次に来るボスは警告のときに決まり、`IBattleRepo.CurrentBoss` で分かる。

### ボスの動き

`BossMovementStrategy` が、船を囲む道（`BossCourse`。角の丸い輪）の上で「構える → 移る」を繰り返す。移り方は `BossManeuver` から選び、同じものは続けない。

| 身のこなし | 動き |
| --- | --- |
| `Front` | 正面へ戻る |
| `Corner` | 四隅のどれかへ移る |
| `Flank` | 真横に付ける |
| `Behind` | 少し引いて身構えてから、一気に後ろへ回り込む。後ろにいれば正面へ突き抜ける |
| `Circle` | 船のまわりを1周する |

- `Front`・`Corner`・`Flank` は、ゆっくり移るときと素早く移るときがある
- どれを使うかはシーンの `Maneuvers`、構える長さは `HoldDuration`、全体の速さは `Status.Spd`（1.3 で等倍）で決める
- 速く動いている間は `DashTrail` が残像を出す

### ボスの兵装

ふつうの砲（`StandardWeapon`）のほかに、`src/enemy_arm/` の兵装を子ノードに置ける。`BossEnemy` が拾って動かす。

| 兵装 | シーン | 決まり |
| --- | --- | --- |
| レーザー | `beam/BeamArm.tscn` | 溜めの予告線のあと照射する。`SweepDeg` を入れるとなぎ払う |
| 火炎・毒霧 | `spray/FlameArm.tscn`・`spray/ToxicArm.tscn` | 扇形に届く範囲だけ傷つける。絵は船体の縁で止める |

- 時間割は `EnemyArmLogic`（出現 → 溜め → 照射 → 休み）で共通。長さと威力（1秒あたり）はシーンで決める
- 船体に当たっている間だけ傷つける。向きを変えれば外れるので、機体の向きの速さ（`BodyTurnRate`）も効く

### 作りの決まり

- 移動と被弾は `StandardEnemyLogic` に任せ、**攻撃の時間割だけ**を `src/enemy/{型}/state/{型}EnemyLogic.cs` に書く。`Idle`（出現待ち）を必ず持ち、`Spawned` で始まり `Removed` で戻る（プールで使い回すため）
- 硬さを変えるときは `BaseEnemy.DamageTakenScale` を使う。どの攻撃にも掛かる（掛けるのは `IBattleRepo.HitEnemy` の中だけ）
- 増援は `IBattleRepo.RequestReinforcement` で頼む。`EnemySpawner` はボス戦の間だけ受け付ける
- ボスのゲージは「本体の耐久 ＋ `PartsDur`」。本体が倒れたら、部位が残っていても空にする
- 壊れた部位は消さずに残骸へ差し替え、当たり判定の層を 0、`DamageTakenScale` も 0 にする（狙われ続けたり、残った腐食で減り続けたりしない）

### ステージを足す手順

1. `StageId` と `StageCatalog.All` に1行足す（`StageId` は名前でセーブされる。後から名前を変えない）
2. ボスを足すなら、`BossKind`・`EnemyCatalog.Bosses`・シーン・`EnemySpawner` の工場を足し、`StageCatalog` の `Bosses` に並べる
3. `BgmTrack` と `BgmPlayer` に曲を、`SpaceBackdrop.tscn` の `Themes` に背景を足す（`StageId` と同じ順）
4. 選択画面の絵を `tools/art/stage_thumbs.py` で作る

---

## 被弾・状態異常・掛け合わせ

敵の耐久の計算は、すべて `IBattleRepo.HitEnemy` を通す（弾は `HitEnemy(敵, 弾)`、それ以外は `IBaseEnemy.TakeDamage(量, DamageKind, WeaponSource)`、状態異常は `TakeStatusDamage`）。防御・`DamageTakenScale`・粉砕をここで1回だけ掛ける。

- 決まりは [状態異常仕様](状態異常仕様.md)、数値は `data/masters/StatusConfig.json` にある
- 計算は `src/common/status_effect/domain/`（Godot の描画に依存しない）。`StatusHolder` が敵1体のゲージ・起爆・継続型の反応、`StatusField` が戦場全体（範囲ダメージ・混乱・伝染・漏電・撃破の順番）を受け持つ。`IBattleRepo.Status` から使い、時間は `Battle` が物理フレームごとに進める
- 敵は `Spawn` で `BeginStatus()`、戦場を離れるときに `EndStatus()` を呼ぶ。プールで使い回しても、前の状態は残らない
- 移動には `MoveSpeedFactor` を掛ける。射撃の停止・混乱・発射間隔は、弾のファクトリのロジックが見る
- 状態異常が溜まる先は `StatusHost`（ボスの部位なら本体）
- 見た目は `EnemyStatusVisual`（アイコン・粒・混乱の輪）、文字と光と音は `BattleEffects` が出す
- 防御はすべての攻撃に効く。敵を足すときは `Def` も決める（重装は 100、ボスは 60 が目安）
- **燃焼は撃つたびに自損する**ので、耐久の高い敵に連射させない。ボスの砲は `PelletCount`（まとめて撃つ数）・`Status.Spd`（間隔）で決める
- 敵の弾が船に与える威力は「弾の `Atk` × 砲の `ShipDamageRate`」。大勢で撃つ軍隊型は 0.3 にしてある。`MountAtkMultiplier` とチャージの倍率は**船への威力には掛からない**（混乱や誤射で、ほかの敵に当たったときだけ効く）
- 撃破によらない爆発は `IBattleRepo.RequestBlast` で頼む。ダメージは `ChainBlast`、見た目は `BattleEffects` が受け持つ
- 武器枠ごとのゲージ・Lv・続いている反応・残り時間は、`BaseEnemy.ShowsDebug` を `true` にするとデバッグモードで敵の横に出る（普段は出さない）

### 強さの目安

数値を変えるときは、次の目安から外れていないかを自動プレイで確かめる（Auto・標準型の船）。

| 条件 | 目安 |
| --- | --- |
| 小惑星帯・強化なし | 4〜19 分、中央値 8 分（2構成 × 6試合） |
| 小惑星帯・強化レベル5 | 20〜31 分（3構成、計4試合） |
| 小惑星帯・強化レベル9 | 27〜35 分（2構成、計3試合） |
| 墓場（強化レベル6）・敵要塞（9） | 構成の向き不向きが大きく、3〜21 分（下の倍率が 1.2 倍のときの測定） |

- 敵全体の硬さは `EnemyWave.HP_BASE`（ボスも含めて 1.1 倍）で変える
- 脅威レベルは60秒ごとに上がる。LV 16 まではゆるやかで、その先は1レベルごとに耐久と攻撃力へ 1.08 倍が重なる（`EnemyWave.ENDLESS_LEVEL`・`ENDLESS_GROWTH`）。1.2 倍では、強化レベル5でも9でも 19〜24 分に終わりが揃い、強化した差が出にくかった。掛け算をなくすと、戦闘が終わらない構成が出るおそれがある
- 序盤の伸びを急にすると、強化なしの構成が7〜9分（3〜4体目のボスのころ）で落ちる。1試合ごとの差が大きいので、同じ構成を8試合ほど走らせて比べる
- 武器の威力は `WeaponCatalog` の `AtkMultiplier` で変える。弾や武器のシーンは敵も使うので、そちらは触らない
- 属性のある武器は、直撃を `AtkMultiplier`、状態異常を `StatusConfig.json` の `gain`（溜まる速さ）と `power`（威力）で変える
- 防御の高い敵（重装・盾持ち・縦列）が多いステージでは、HP の倍率を少し上げるだけで倒しきれずに溜まり、一気に難しくなる

### 同時に出る数の上限

雑魚は同時に **40体**まで（`EnemyWave.MAX_ALIVE`）。倒しきれない敵がたまり続けて、処理が重くなるのを防ぐ。

- 上限に達したら、次の敵は**待つ**だけ。空きができたら、選んであった敵がすぐ出る。編隊や群れは途中で切らず、全員が入るまで待つ
- ボスと、分裂機を倒して出る分裂体には掛からない。母艦が呼ぶ増援は、空きの数だけ来る
- 数えるのは `EnemySpawner`（各工場の `ActiveCount` の合計）、判断は `EnemySpawnerLogic`

### 終盤の群れ

脅威レベル 9（画面の表示では LV 10）から、直進・蛇行・追尾・突撃が 2〜4 体の群れになり、軍隊型は最大 13 体に増える（`EnemyWave.GroupSize(kind, level)`）。1体の耐久は数で割り、合計は変えない。直進・蛇行・追尾・突撃の群れは先頭だけが撃つ（弾が増えすぎると処理が重くなるため）。

### 武器の進化

`src/cores/models/research/EvolutionCatalog.cs` に、系統・必要な枚数・強さをまとめてある。系統のカードを 2・3・4 枚集めるごとに、次の研究に進化カード（段階Ⅰ・Ⅱ・Ⅲ）が必ず1枚出る。取らなければ、その次の研究にも出る。

---

## 関連ファイル一覧

### モデルクラス（設定データ構造）
| ファイル | パス | 説明 |
|----------|------|------|
| `EnemyConfig.cs` | `src/cores/models/enemy/` | エネミー設定のルートモデル |
| `EnemyStatusConfig.cs` | `src/cores/models/enemy/` | ステータス設定 |
| `MovementConfig.cs` | `src/cores/models/enemy/` | 移動パターン設定 |
| `AttackConfig.cs` | `src/cores/models/enemy/` | 攻撃パターン設定（将来用） |
| `EnemyConfigRoot.cs` | `src/cores/models/enemy/` | JSONルート構造 |

### リポジトリ（データアクセス）
| ファイル | パス | 説明 |
|----------|------|------|
| `BaseJsonReader.cs` | `src/cores/repositories/base/` | JSON読み込み基底クラス |
| `EnemyConfigReader.cs` | `src/cores/repositories/` | エネミー設定リーダー |

### エネミー本体
| ファイル | パス | 説明 |
|----------|------|------|
| `BaseEnemy.cs` | `src/enemy/base/` | エネミー基底クラス |
| `StandardEnemy.cs` | `src/enemy/standard/` | 標準エネミー実装 |
| `StandardEnemyLogic.cs` | `src/enemy/standard/state/` | 状態管理ロジック |

### 移動戦略
| ファイル | パス | 説明 |
|----------|------|------|
| `IMovementStrategy.cs` | `src/enemy/strategies/movement/` | 移動戦略インターフェース |
| `MovementStrategyFactory.cs` | `src/enemy/strategies/movement/` | 戦略ファクトリ |
| `LinearMovementStrategy.cs` | `src/enemy/strategies/movement/` | 直線移動 |
| `SineWaveMovementStrategy.cs` | `src/enemy/strategies/movement/` | サインウェーブ移動 |
| `HomingMovementStrategy.cs` | `src/enemy/strategies/movement/` | ホーミング移動 |
| `StopAndGoMovementStrategy.cs` | `src/enemy/strategies/movement/` | 停止/移動繰り返し |
| `BossMovementStrategy.cs`・`BossCourse.cs` | `src/enemy/strategies/movement/` | ボスの移動と、船を囲む道 |

### ファクトリ
| ファイル | パス | 説明 |
|----------|------|------|
| `EnemyFactory.cs` | `src/enemy_factory/` | エネミー生成・プール管理 |

### データファイル
| ファイル | パス | 説明 |
|----------|------|------|
| `EnemyConfig.json` | `data/masters/` | エネミー設定JSON |

---

## エネミーの設定方法

### JSON構造

```json
{
  "enemies": [
    {
      "id": "unique_enemy_id",
      "name": "Enemy Display Name",
      "status": {
        "maxDur": 10.0,    // 最大耐久値
        "atk": 1.0,        // 攻撃力
        "spd": 0.7,        // 移動速度
        "def": 0.0,        // 防御力
        "size": 1.0        // サイズ倍率
      },
      "movement": {
        "type": "linear",  // 移動タイプ
        "params": {}       // タイプ固有パラメータ
      },
      "attack": {
        "type": "none",    // 攻撃タイプ（将来実装）
        "params": {}
      },
      "scoreValue": 10     // 撃破時のスコア
    }
  ]
}
```

### 利用可能な移動タイプ

#### 1. `linear` - 直線移動
ターゲットに向かって直線的に移動します。

```json
"movement": {
  "type": "linear",
  "params": {}
}
```

#### 2. `sine_wave` - サインウェーブ移動
蛇行しながら移動します。

```json
"movement": {
  "type": "sine_wave",
  "params": {
    "amplitude": 50.0,   // 振幅（横方向の揺れ幅）
    "frequency": 2.0     // 周波数（揺れの速さ）
  }
}
```

#### 3. `homing` - ホーミング移動
プレイヤーを追尾します。

```json
"movement": {
  "type": "homing",
  "params": {
    "turnSpeed": 1.5,     // 旋回速度
    "maxTurnAngle": 45.0  // 最大旋回角度
  }
}
```

#### 4. `stop_and_go` - 停止/移動の繰り返し
移動と停止を繰り返します。

```json
"movement": {
  "type": "stop_and_go",
  "params": {
    "moveDuration": 1.0,  // 移動時間（秒）
    "stopDuration": 0.5   // 停止時間（秒）
  }
}
```

### エネミーのスポーン方法

```csharp
// EnemyFactoryを取得後
enemyFactory.SpawnEnemy();                    // デフォルト（normal_enemy）
enemyFactory.SpawnEnemy("sine_enemy");        // IDを指定してスポーン
enemyFactory.SpawnEnemy("homing_enemy");
```

---

## 実装・改修ガイド

### 新しいエネミータイプをJSONに追加する

1. `data/masters/EnemyConfig.json`を開く
2. `enemies`配列に新しいエントリを追加

```json
{
  "id": "fast_enemy",
  "name": "Fast Enemy",
  "status": {
    "maxDur": 5.0,
    "atk": 0.5,
    "spd": 1.5,
    "def": 0.0,
    "size": 0.7
  },
  "movement": {
    "type": "linear",
    "params": {}
  },
  "attack": {
    "type": "none",
    "params": {}
  },
  "scoreValue": 15
}
```

### 新しい移動パターンを追加する

#### 手順1: 戦略クラスを作成

`src/enemy/strategies/movement/`に新しいクラスを作成：

```csharp
namespace EternalJourney.Enemy.Strategies.Movement;

using EternalJourney.Cores.Models.Enemy;
using Godot;

public class ZigZagMovementStrategy : IMovementStrategy
{
    private float _zigInterval = 1.0f;
    private float _zigAngle = 45.0f;

    public void Initialize(MovementConfig config, Vector2 targetPosition)
    {
        if (config.Params.TryGetValue("zigInterval", out float zi))
        {
            _zigInterval = zi;
        }
        if (config.Params.TryGetValue("zigAngle", out float za))
        {
            _zigAngle = za;
        }
    }

    public Vector2 CalculateMovement(
        Vector2 currentPosition,
        Vector2 direction,
        float speed,
        float elapsedTime)
    {
        // ジグザグ移動の計算ロジック
        int zigCount = (int)(elapsedTime / _zigInterval);
        float angle = (zigCount % 2 == 0) ? _zigAngle : -_zigAngle;
        Vector2 rotatedDir = direction.Normalized().Rotated(Mathf.DegToRad(angle));
        return rotatedDir * speed;
    }

    public void Reset()
    {
        // 必要に応じてリセット処理
    }
}
```

#### 手順2: ファクトリに登録

`MovementStrategyFactory.cs`を編集：

```csharp
private static readonly Dictionary<string, Func<IMovementStrategy>> _strategies = new()
{
    { "linear", () => new LinearMovementStrategy() },
    { "sine_wave", () => new SineWaveMovementStrategy() },
    { "homing", () => new HomingMovementStrategy() },
    { "stop_and_go", () => new StopAndGoMovementStrategy() },
    { "zigzag", () => new ZigZagMovementStrategy() }  // 追加
};
```

#### 手順3: JSONで使用

```json
"movement": {
  "type": "zigzag",
  "params": {
    "zigInterval": 0.5,
    "zigAngle": 30.0
  }
}
```

### StandardEnemyを継承した新しいエネミークラスを作成する

特殊な挙動が必要な場合：

```csharp
namespace EternalJourney.Enemy;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Enemy.Standard;
using Godot;

[Meta(typeof(IAutoNode))]
public partial class BossEnemy : StandardEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    // ボス固有のフィールド
    private int _phase = 1;

    public override void Setup()
    {
        base.Setup();
        // ボス固有の初期化
    }

    // ボス固有のメソッド
    public void ChangePhase(int phase)
    {
        _phase = phase;
        // フェーズ変更ロジック
    }
}
```

### 攻撃パターンの実装（将来）

攻撃パターンは敵弾ファクトリ作成後に実装予定です。
実装時は移動戦略と同様のストラテジーパターンを使用：

```
src/enemy/strategies/attack/
├── IAttackStrategy.cs
├── AttackStrategyFactory.cs
├── NoAttackStrategy.cs
├── SingleShotStrategy.cs
├── SpreadShotStrategy.cs
└── AimedShotStrategy.cs
```

---

## トラブルシューティング

### エネミーがスポーンしない
1. `EnemyConfig.json`のJSONフォーマットを確認
2. 指定したIDが存在するか確認
3. `EnemyFactory`のプールサイズを確認

### 移動パターンが適用されない
1. `MovementStrategyFactory`に登録されているか確認
2. `movement.type`のスペルを確認
3. パラメータ名が正しいか確認（大文字小文字は区別される）

### ビルドエラー
1. 新しいクラスの名前空間を確認
2. using文が正しいか確認
3. `dotnet build`でエラーメッセージを確認

---

## 関連ドキュメント

- [Chickensoft LogicBlocks](https://chickensoft.games/docs/logic_blocks/)
- [Chickensoft AutoInject](https://chickensoft.games/docs/auto_inject/)
- [Godot C# Documentation](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/)
