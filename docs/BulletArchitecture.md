# Bullet Architecture Documentation

## 目次
1. [設計思想](#設計思想)
2. [アーキテクチャ図](#アーキテクチャ図)
3. [関連ファイル一覧](#関連ファイル一覧)
4. [弾丸の設定方法](#弾丸の設定方法)
5. [実装・改修ガイド](#実装改修ガイド)

---

## 武器と弾を増やすとき（現在の作り）

> 以下の章にある JSON 設定（`BulletConfig.json`）は、いまは使っていない。弾の設定はシーン（`.tscn`）に直接持たせている。

1. **弾**: `src/bullet/NN_名前Bullet.tscn` を `StandardBullet.tscn` の派生で作る。**爆発する弾は `src/bullet/blast/BlastBullet.tscn` の派生**にする（違えると `BulletPoolSceneTest` が見つける）
   - 動き: `MovementStrategyResource`（直線 `Linear`・追尾 `Homing`・往復 `Boomerang`・うねり `Wave`）
   - 当たり方: `CollisionStrategyResource`（通常・爆発）
   - 特別な働き: `PerkConfig`（吸収・稲妻・跳ね返り・クラスター・周りを焼く・寿命）
2. **武器**: `src/weapon/NN_名前Weapon.tscn` を、撃つ武器は `StandardWeapon.tscn`、照射する武器は `LaserWeapon.tscn` か `SprayWeapon.tscn` の派生で作る。撃つ間隔は `Status.Spd`（秒。0 なら既定の 0.1 秒）
3. **カタログ**: `WeaponCatalog` に1行足す。威力・間隔・働き（`WeaponEffect`）はシーンと同じ値にする（`WeaponSpecTest` と `WeaponCatalogTest` がずれを見つける）。相性の説明・研究カードの優先度・進化の対象は、この行から自動で決まる
4. **値段と音**: `ProgressCatalog.UnlockPrices` と `WeaponSoundCatalog` に足す。音量は `python tools/sound/loudness.py` で測る
5. **絵**: `tools/art/arsenal.py` に砲と弾を足して書き出す（`docs/ART_STYLE.md`）

## 弾を軽く保つ決まり

終盤は画面に数百発が並び、待機中の弾も同じくらいある。弾1発のノードが1つ増えるだけで、全体では千ほど増える。

- 爆発しない弾は **5ノードまで**（本体・当たり判定・絵・光・画面外の通知）。爆風の絵・判定・タイマーは `BlastBullet` だけが持つ
- 明滅はノードではなく、材質（`assets/pixel/fx/flicker_shot.tres`・`flicker_glow.tres`）で行う。全部の弾で1つを共有する
- 弾道の尾は、速くなった弾が初めて使うときに作る
- 弾は**撃つ砲ごと**のプールに置く。先に作らず、足りなければその場で作るので、弾が出なくなることはない（数の上限も付けない）
- 使わなくなった弾は `PoolTrimmer` が見分ける。最近の「同時に使った最大数」より多く持っていたら、戻ってきた弾を解放する

## 射線（研究「多連射」）

決まりは `src/cores/models/research/ShotLines.cs` にまとめてある。弾・爆発・レーザーに効く（放射には効かない）。

- 1枚目で3本、2枚目で5本。**5本が上限**（`MAX_LINES`）で、本線の間隔は変わらない
- 増えた射線は、威力が本線の 30〜60%（取った中で一番高いレアリティで決まる）で、本線が2回撃つごとに1回だけ撃つ（`SIDE_INTERVAL`）
- 3枚目からは本数の代わりに、すべての射線の弾が強く大きくなる。もともと5発撃つ武器（拡散弾・多連装ミサイル）は、1枚目からこちらになる

---

## 設計思想

### 概要
弾丸システムは以下の設計原則に基づいて構築されています：

1. **データ駆動設計（Data-Driven Design）**
   - 弾丸の挙動はJSONファイルで定義
   - コードを変更せずに新しい弾丸タイプを追加可能
   - ゲームデザイナーが直接パラメータを調整可能

2. **ストラテジーパターン（Strategy Pattern）**
   - 移動パターンを`IBulletMovementStrategy`として抽象化
   - 衝突パターンを`IBulletCollisionStrategy`として抽象化
   - 実行時に戦略を切り替え可能、新しいパターンの追加が容易

3. **統一状態機械（Unified State Machine）**
   - `BulletLogic`がChickensoft LogicBlocksで全弾丸タイプの状態を統一管理
   - 通常弾と爆発弾で同一のロジックブロックを共有
   - 衝突ストラテジーの`GetOnDepletedAction()`で耐久値枯渇時の分岐（Collapse / Blast）を決定

4. **オブジェクトプーリング**
   - `StandardBulletFactory`（`BaseFactory<Node2D>`継承）でプール管理
   - GCの負荷を軽減し、パフォーマンスを最適化
   - `IPoolable`インターフェースでライフサイクル管理

5. **クラスとシーンの分け方**
   - `BaseBullet` → `StandardBullet`（爆発しない弾）→ `BlastBullet`（爆発する弾）
   - 爆風のノードと処理は `BlastBullet` だけが持つ
   - 移動・衝突は合成（ストラテジーパターン）で実装
   - シーンファイルが弾丸のビジュアル・ノード構成を決定

---

## アーキテクチャ図

### 全体構成

```plantuml
@startuml 全体構成
skinparam packageStyle rectangle
skinparam componentStyle rectangle

package "StandardBulletFactory" {
    [Object Pool\n(BaseFactory<Node2D>)] as Pool
    [BulletConfigReader\n(JSON読み込み)] as Reader
    [BulletEmit\n(生成・射出)] as Emitter

    Reader --> Pool : 設定提供
    Reader --> Emitter : 設定提供
}

package "Bullet" {
    [BulletLogic\n(統一状態管理)] as Logic
    [IBulletMovementStrategy\n(移動戦略)] as MoveStrategy
    [IBulletCollisionStrategy\n(衝突戦略)] as CollisionStrategy
    [Status\n(ステータス)] as Status

    Logic --> MoveStrategy : 移動計算委譲
    Logic --> CollisionStrategy : 衝突処理委譲
}

Pool ..> Bullet : Acquire / Release
@enduml
```

### クラス継承関係

```plantuml
@startuml クラス継承関係
skinparam classAttributeIconSize 0

abstract class BaseEntity {
    共通エンティティ
    --
    + Status
}

abstract class BaseBullet {
    弾丸基底
    --
    + Direction : Vector2
    + MovementStrategy : IBulletMovementStrategy
    + CollisionStrategy : IBulletCollisionStrategy
    + ElapsedTime : float
    + Source : WeaponSource
    --
    + Configure(BulletConfig)
    + Emit(Vector2, float)
    + RemoveSelf()
    + InitializeBullet()
}

class StandardBullet {
    爆発しない弾
    --
    + BulletLogic
    + BulletCollisionShape2D
    + BulletSprite2D
    --
    + OnPhysicsProcess()
    - OnAreaEntered()
    - OnScreenExited()
}

class BlastBullet {
    爆発する弾
    --
    + BlastTimer
    + BlastCollisionShape2D
    + BlastSprite2D
    --
    - OnBlastTimerTimeout()
}

interface IPoolable {
    + OnAcquired()
    + OnReleased()
}

interface IBaseBullet {
    弾丸インターフェース
}

interface IStandardBullet

BaseEntity <|-- BaseBullet
BaseBullet <|-- StandardBullet
StandardBullet <|-- BlastBullet

BaseBullet ..|> IPoolable
BaseBullet ..|> IBaseBullet
StandardBullet ..|> IStandardBullet
@enduml
```

### 状態遷移図（BulletLogic）

```plantuml
@startuml 状態遷移図
skinparam state {
    BackgroundColor LightBlue
    BorderColor Black
}

[*] --> EmitWait : 初期状態

state EmitWait : 射出待機

state InFlight : 飛翔中\n- 移動処理（MovementStrategy）\n- 被弾判定\n- 画面外判定

state Blast : 爆風フェーズ\n- 爆風当たり判定\n- タイマーで終了

EmitWait --> InFlight : Input.Emit\n(射出位置・角度)

InFlight --> InFlight : Input.PhysicsProcess\n(移動更新)
InFlight --> InFlight : Input.EnemyHit\n(耐久値残存)

InFlight --> EmitWait : Input.EnemyHit\n(耐久値枯渇 + Collapse)\n→ Output.Collapse
InFlight --> EmitWait : Input.Miss\n(画面外)\n→ Output.Collapse

InFlight --> Blast : Input.EnemyHit\n(耐久値枯渇 + Blast)\n→ Output.Collapse

Blast --> Blast : Input.EnemyHit\n(爆風中の追加ヒット)
Blast --> EmitWait : Input.BlastTimerTimeout\n→ Output.RemoveSelf
@enduml
```

### 移動戦略（Strategy Pattern）

```plantuml
@startuml 移動戦略
skinparam classAttributeIconSize 0

interface IBulletMovementStrategy {
    + Initialize(BulletMovementConfig)
    + CalculateMovement(currentPos, direction, speed, elapsedTime) : Vector2
    + Reset()
}

class LinearBulletMovement {
    直線移動
    --
    direction.Normalized() * speed
}

class "将来実装" as Future1 {
    ホーミング弾等
}

class BulletMovementStrategyFactory {
    {static} + Create(type) : IBulletMovementStrategy
}

IBulletMovementStrategy <|.. LinearBulletMovement
IBulletMovementStrategy <|.. Future1

BulletMovementStrategyFactory ..> IBulletMovementStrategy : 生成
@enduml
```

### 衝突戦略（Strategy Pattern）

```plantuml
@startuml 衝突戦略
skinparam classAttributeIconSize 0

enum OnDepletedAction {
    Collapse : 即座に除去
    Blast : 爆風フェーズに遷移
}

interface IBulletCollisionStrategy {
    + Initialize(BulletCollisionConfig)
    + GetDurabilityCost() : float
    + GetOnDepletedAction() : OnDepletedAction
    + Reset()
}

class NormalCollisionStrategy {
    通常衝突
    --
    耐久コスト: 1.0
    状態異常: 適用する
    枯渇時: Collapse
}

class ExplosionCollisionStrategy {
    爆発衝突
    --
    - BlastDuration : float
    --
    耐久コスト: 1.0
    状態異常: 適用しない
    枯渇時: Blast
}

class BulletCollisionStrategyFactory {
    {static} + Create(type) : IBulletCollisionStrategy
}

IBulletCollisionStrategy <|.. NormalCollisionStrategy
IBulletCollisionStrategy <|.. ExplosionCollisionStrategy

BulletCollisionStrategyFactory ..> IBulletCollisionStrategy : 生成
@enduml
```

---

## 関連ファイル一覧

### モデルクラス（設定データ構造）
| ファイル | パス | 説明 |
|----------|------|------|
| `BulletConfig.cs` | `src/cores/models/bullet/` | 弾丸設定のルートモデル |
| `BulletConfigRoot.cs` | `src/cores/models/bullet/` | JSONルート構造 |
| `BulletStatusConfig.cs` | `src/cores/models/bullet/` | ステータス設定 |
| `BulletStatusEffectConfig.cs` | `src/cores/models/bullet/` | 状態異常設定 |
| `BulletMovementConfig.cs` | `src/cores/models/bullet/` | 移動パターン設定 |
| `BulletCollisionConfig.cs` | `src/cores/models/bullet/` | 衝突パターン設定 |

### リポジトリ（データアクセス）
| ファイル | パス | 説明 |
|----------|------|------|
| `BaseJsonReader.cs` | `src/cores/repositories/base/` | JSON読み込み基底クラス |
| `BulletConfigReader.cs` | `src/cores/repositories/` | 弾丸設定リーダー |

### 弾丸本体
| ファイル | パス | 説明 |
|----------|------|------|
| `BaseBullet.cs` | `src/bullet/base/` | 弾丸基底クラス |
| `StandardBullet.cs` | `src/bullet/standard/` | 統一弾丸クラス（全タイプ対応） |
| `BulletLogic.cs` | `src/bullet/standard/state/` | 統一状態管理ロジック |

### 移動戦略
| ファイル | パス | 説明 |
|----------|------|------|
| `IBulletMovementStrategy.cs` | `src/bullet/strategies/movement/` | 移動戦略インターフェース |
| `BulletMovementStrategyFactory.cs` | `src/bullet/strategies/movement/` | 戦略ファクトリ |
| `LinearBulletMovement.cs` | `src/bullet/strategies/movement/` | 直線移動 |

### 衝突戦略
| ファイル | パス | 説明 |
|----------|------|------|
| `IBulletCollisionStrategy.cs` | `src/bullet/strategies/collision/` | 衝突戦略インターフェース（`OnDepletedAction`列挙体含む） |
| `BulletCollisionStrategyFactory.cs` | `src/bullet/strategies/collision/` | 戦略ファクトリ |
| `NormalCollisionStrategy.cs` | `src/bullet/strategies/collision/` | 通常衝突（Collapse） |
| `ExplosionCollisionStrategy.cs` | `src/bullet/strategies/collision/` | 爆発衝突（Blast） |

### ファクトリ
| ファイル | パス | 説明 |
|----------|------|------|
| `StandardBulletFactory.cs` | `src/bullet_factory/standard/` | 弾丸生成・プール管理 |

### データファイル
| ファイル | パス | 説明 |
|----------|------|------|
| `BulletConfig.json` | `data/masters/` | 弾丸設定JSON |

### シーンファイル
| ファイル | パス | 説明 |
|----------|------|------|
| `BaseBullet.tscn` | `src/bullet/base/` | 弾丸基底シーン |
| `StandardBullet.tscn` | `src/bullet/standard/` | 通常弾シーン（爆風ノードなし） |
| `ExplosionBullet.tscn` | `src/bullet/standard/` | 爆発弾シーン（爆風ノードあり、スクリプトはStandardBullet.cs） |
| `01_NormalBullet.tscn` | `src/bullet/` | NormalBullet実体シーン |
| `02_PenetrateBullet.tscn` | `src/bullet/` | PenetrateBullet実体シーン |
| `03_ExplosionBullet.tscn` | `src/bullet/` | ExplosionBullet実体シーン |

---

## 弾丸の設定方法

### JSON構造

```json
{
  "bullets": [
    {
      "id": "unique_bullet_id",
      "name": "Bullet Display Name",
      "status": {
        "maxDur": 1.0,     // 最大耐久値（ヒット可能回数に影響）
        "atk": 2.0,        // 攻撃力
        "spd": 10.0,       // 移動速度
        "def": 0.0,        // 防御力
        "size": 1.0         // サイズ倍率
      },
      "statusEffects": [
        { "type": "poison", "enabled": true }
      ],
      "movement": {
        "type": "linear",   // 移動タイプ
        "params": {}         // タイプ固有パラメータ
      },
      "collision": {
        "type": "normal",    // 衝突タイプ
        "params": {}         // タイプ固有パラメータ
      }
    }
  ]
}
```

### 利用可能な移動タイプ

#### 1. `linear` - 直線移動
発射方向に向かって直線的に移動します。

```json
"movement": {
  "type": "linear",
  "params": {}
}
```

### 利用可能な衝突タイプ

#### 1. `normal` - 通常衝突
エネミーにヒットすると耐久値が減少し、ステータスエフェクトを適用します。耐久値が0になると即座に除去（Collapse）されます。

```json
"collision": {
  "type": "normal",
  "params": {}
}
```

#### 2. `explosion` - 爆発衝突
エネミーにヒットすると耐久値が減少しますが、ステータスエフェクトは適用しません。耐久値が0になると爆風フェーズ（Blast）に遷移し、一定時間範囲ダメージを与えます。

```json
"collision": {
  "type": "explosion",
  "params": {
    "blastDuration": 0.5   // 爆風持続時間（秒）
  }
}
```

### 既存の弾丸設定例

#### Normal Bullet（通常弾）
- 耐久値1（1ヒットで消滅）。状態異常は弾ではなく、撃った武器（`Source`）の属性で決まる
```json
{
  "id": "normal_bullet",
  "status": { "maxDur": 1.0, "atk": 2.0, "spd": 10.0 },
  "statusEffects": [{ "type": "poison", "enabled": true }],
  "movement": { "type": "linear", "params": {} },
  "collision": { "type": "normal", "params": {} }
}
```

#### Penetrate Bullet（貫通弾）
- 耐久値10（複数のエネミーを貫通）
```json
{
  "id": "penetrate_bullet",
  "status": { "maxDur": 10.0, "atk": 1.0, "spd": 5.0 },
  "statusEffects": [],
  "movement": { "type": "linear", "params": {} },
  "collision": { "type": "normal", "params": {} }
}
```

#### Explosion Bullet（爆発弾）
- 耐久値1で爆風に遷移、爆風持続0.5秒
```json
{
  "id": "explosion_bullet",
  "status": { "maxDur": 1.0, "atk": 4.0, "spd": 8.0 },
  "statusEffects": [],
  "movement": { "type": "linear", "params": {} },
  "collision": { "type": "explosion", "params": { "blastDuration": 0.5 } }
}
```

### 弾丸の射出方法

```csharp
// StandardBulletFactoryのBulletIdにJSON上のIDを設定（エディタのExport）
// ファクトリが自動でConfigを読み込み、弾丸に適用
bulletFactory.GenerateBullet();
```

---

## 実装・改修ガイド

### 新しい弾丸タイプをJSONに追加する

1. `data/masters/BulletConfig.json`を開く
2. `bullets`配列に新しいエントリを追加

```json
{
  "id": "rapid_bullet",
  "name": "Rapid Bullet",
  "status": {
    "maxDur": 1.0,
    "atk": 0.5,
    "spd": 20.0,
    "def": 0.0,
    "size": 0.5
  },
  "statusEffects": [],
  "movement": {
    "type": "linear",
    "params": {}
  },
  "collision": {
    "type": "normal",
    "params": {}
  }
}
```

### 新しい移動パターンを追加する

#### 手順1: 戦略クラスを作成

`src/bullet/strategies/movement/`に新しいクラスを作成：

```csharp
namespace EternalJourney.Bullet.Strategies.Movement;

using EternalJourney.Cores.Models.Bullet;
using Godot;

/// <summary>
/// サインウェーブ移動（蛇行しながら飛翔）
/// </summary>
public class SineWaveBulletMovement : IBulletMovementStrategy
{
    private float _amplitude = 50.0f;
    private float _frequency = 2.0f;

    public void Initialize(BulletMovementConfig config)
    {
        if (config.Params.TryGetValue("amplitude", out float amp))
        {
            _amplitude = amp;
        }
        if (config.Params.TryGetValue("frequency", out float freq))
        {
            _frequency = freq;
        }
    }

    public Vector2 CalculateMovement(
        Vector2 currentPosition,
        Vector2 direction,
        float speed,
        float elapsedTime)
    {
        Vector2 forward = direction.Normalized() * speed;
        Vector2 perpendicular = new Vector2(-forward.Y, forward.X).Normalized();
        float wave = Mathf.Cos(elapsedTime * _frequency * Mathf.Tau) * _amplitude;
        return forward + perpendicular * wave;
    }

    public void Reset()
    {
    }
}
```

#### 手順2: ファクトリに登録

`BulletMovementStrategyFactory.cs`を編集：

```csharp
private static readonly Dictionary<string, Func<IBulletMovementStrategy>> _strategies = new()
{
    { "linear", () => new LinearBulletMovement() },
    { "sine_wave", () => new SineWaveBulletMovement() }  // 追加
};
```

#### 手順3: JSONで使用

```json
"movement": {
  "type": "sine_wave",
  "params": {
    "amplitude": 30.0,
    "frequency": 3.0
  }
}
```

### 新しい衝突パターンを追加する

#### 手順1: 戦略クラスを作成

`src/bullet/strategies/collision/`に新しいクラスを作成：

```csharp
namespace EternalJourney.Bullet.Strategies.Collision;

using EternalJourney.Cores.Models.Bullet;

/// <summary>
/// バウンス衝突（ヒット時に消滅せず跳ね返る）
/// </summary>
public class BounceCollisionStrategy : IBulletCollisionStrategy
{
    public void Initialize(BulletCollisionConfig config)
    {
    }

    public float GetDurabilityCost() => 0.0f;  // 耐久値を消費しない

    public OnDepletedAction GetOnDepletedAction() => OnDepletedAction.Collapse;

    public void Reset()
    {
    }
}
```

#### 手順2: ファクトリに登録

`BulletCollisionStrategyFactory.cs`を編集：

```csharp
private static readonly Dictionary<string, Func<IBulletCollisionStrategy>> _strategies = new()
{
    { "normal", () => new NormalCollisionStrategy() },
    { "explosion", () => new ExplosionCollisionStrategy() },
    { "bounce", () => new BounceCollisionStrategy() }  // 追加
};
```

#### 手順3: JSONで使用

```json
"collision": {
  "type": "bounce",
  "params": {}
}
```

### 新しい弾丸シーンを作成する（爆風機能付き）

爆風機能を持つ新しい弾丸は、`src/bullet/blast/BlastBullet.tscn` の派生で作ります。次のノードはすでに入っているので、形と大きさだけを変えます：

| ノード名 | 型 | 用途 |
| ---------- | ------ | ------ |
| `BlastTimer` | Timer | 爆風持続時間制御 |
| `BulletCollisionShape2D` | CollisionShape2D | 弾丸フェーズの当たり判定 |
| `BulletSprite2D` | Sprite2D | 弾丸フェーズのビジュアル |
| `BlastCollisionShape2D` | CollisionShape2D | 爆風フェーズの当たり判定 |
| `BlastSprite2D` | Sprite2D | 爆風フェーズのビジュアル |
| `VisibleOnScreenNotifier2D` | VisibleOnScreenNotifier2D | 画面外検知 |

スクリプトは `BlastBullet.cs`、`CollisionStrategyResource` は `ExplosionCollisionStrategyResource` を使います。

---

## トラブルシューティング

### 弾丸が射出されない
1. `BulletConfig.json`のJSONフォーマットを確認
2. `StandardBulletFactory`の`BulletId`が存在するIDか確認
3. ファクトリの`BulletScene`が正しく設定されているか確認

### 移動・衝突パターンが適用されない
1. ファクトリクラス（`BulletMovementStrategyFactory` / `BulletCollisionStrategyFactory`）に登録されているか確認
2. `movement.type` / `collision.type`のスペルを確認
3. パラメータ名が正しいか確認（大文字小文字は区別される）

### 爆発弾の爆風が表示されない

1. シーンが`BlastBullet.tscn`の派生になっているか確認
2. `CollisionStrategyResource`が`ExplosionCollisionStrategyResource`になっているか確認
3. `BlastDuration`が正の値か確認

### ビルドエラー
1. 新しいクラスの名前空間を確認
2. using文が正しいか確認
3. `dotnet build`でエラーメッセージを確認

---

## 関連ドキュメント

- [Enemy Architecture](EnemyArchitecture.md)
- [Chickensoft LogicBlocks](https://chickensoft.games/docs/logic_blocks/)
- [Chickensoft AutoInject](https://chickensoft.games/docs/auto_inject/)
- [Godot C# Documentation](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/)
