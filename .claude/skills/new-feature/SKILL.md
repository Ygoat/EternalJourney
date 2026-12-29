---
name: new-feature
description: EternalJourney に新機能（フィーチャー）を追加する際のスキャフォールド手順。View + LogicBlock + (必要なら) Repo を本プロジェクトの規約どおりに揃える。「新しい敵/スキル/UI/エンティティを追加して」という依頼で使用する。
---

# 新機能追加スキル

EternalJourney の規約に沿って新機能一式を作成する手順。詳細な設計原則は
`docs/ARCHITECTURE_REFERENCE.md`（特に §7 新機能追加の完全な一例）と `CLAUDE.md` を正とする。

## 手順

1. **配置を決める**: `src/{feature}/`（フォルダ名は snake_case）を作成する。
   - View: `src/{feature}/{Feature}.cs` + `{Feature}.tscn`
   - LogicBlock: `src/{feature}/state/{Feature}Logic.cs`（本プロジェクトは全状態を単一ファイルに定義。基底と派生型を持つ場合は `base/` と型ごとのフォルダ `{型}/state/` に分ける。`abstract/` フォルダは作らない）
   - ドメイン横断ルールがあるなら: `src/{feature}/domain/{Feature}Repo.cs`

2. **View を作る**: `docs/ScriptTemplate.md` のテンプレートに従う。必須事項:
   - `public interface I{Feature} : INode2D { }` を必ず定義（I プレフィックス）
   - `[Meta(typeof(IAutoNode))]` + `public override void _Notification(int what) => this.Notify(what);`
   - `#region` は `Signals / State / Exports / Nodes / Provisions / Dependencies` の定型区分のみ
   - 子ノードは `[Node]` + インターフェース型（`ICollisionShape2D` 等、具象型は使わない）
   - Logic はインターフェース型（`I{Feature}Logic`）で保持する
   - **View に条件分岐によるゲームルールを書かない**。判断はすべて LogicBlock へ、横断ルールは Repo へ
   - **表示用データは Logic が作って Output で渡す**。View でマスタ/カタログを参照したり `$"..."` で表示文字列を組み立てたりしない。View の仕事は Godot ノードの生成と Godot 型（`Color` 等）の適用だけ

3. **ライフサイクルの分担を守る**:
   - `Setup()`: Logic の生成・`Bind()`（DI 依存には触らない）
   - `OnResolved()`: `Logic.Set(依存)` → Binding の `.OnState<>()` / `.OnOutput()` / `.OnInput()` 定義 → `Start<XState.Initial>()`
   - `OnExitTree()`（AutoInject が呼ぶ名前。`OnTreeExiting` は呼ばれない）: `LogicBinding.Dispose()` と `Logic.Dispose()` を必ず呼ぶ。プール運用するノードは返却のたびにツリーから外れるため Dispose しない（ファクトリが解放する）。イベント購読があれば解除。Repo を所有しているなら `Repo.Dispose()` も

4. **LogicBlock を作る**: CLAUDE.md「LogicBlocksパターン」のプロジェクト流儀に従う。
   - `[Meta] partial class XLogic : LogicBlock`、ステートは Logic の外に `[StateDiagram] abstract partial record XState : LogicBlockState` として定義し、ctor で `Set(new XState.A())` 事前確保（可変フィールドは `OnEnter` で初期化）
   - Input/Output は `static class Input / Output` 内の `readonly record struct`
   - ハンドラは `public Type On(in XLogic.Input.X input)` で `To<Next>()` / `ToSelf()` を返す
   - `OnEnter` では Repo イベントの購読を**先に**登録してから `Output` する。`OnExit` では `Output` を先にし、購読解除は**最後**にする（逆にすると遷移入力を取りこぼす）
   - `Start<T>()` より前に `Input()` しない（`LogicBlockException`）
   - Repo の観測値は Chickensoft.Sync の `AutoValue<T>` を使う。ステートの `OnEnter` で `Bind().OnValue(...)`（登録時に現在値が即時通知される）、`OnExit` で Binding を `Dispose` する
   - 状態は「ロード中」「攻撃中」「死亡」等をすべて record 状態として列挙する。**bool フラグで状態を持たない**
   - Logic 同士は直接参照しない。他の機能との連携は Repo のイベント経由

5. **DI 接続**: 依存は `[Dependency] ... this.DependOn<T>()`、提供側は `IProvide<T>` + `OnResolved()`（または OnReady）での `this.Provide()`。Provider は必ずシーンツリーの上位に置く。

6. **マスターデータが必要なら**: `data/masters/{Feature}Config.json` + `src/cores/repositories/` の `BaseJsonReader` 派生で読み込む（`BulletConfigReader` が参考実装）。

7. **仕上げ**: `dotnet build` で警告ゼロを確認。`.g.puml` は自動生成されるので手で触らない。

## 参考実装（模範例）

- 最小の LogicBlock 例: `src/common/status_effect/state/TimedEffectLogic.cs`
- View + Logic の分離: `src/ship/Ship.cs` + `src/ship/state/ShipLogic.cs`
- AutoValue 購読（OnEnter/OnExit）: `src/battle_ui/state/BattleUILogic.cs` の `Active` ステート
- 表示用データへの変換: `BattleUILogic.ToRows`（取得カード → `AcquiredCardRow`）と `BattleUI.SetAcquiredCards`
- 遷移前にステートへ値を渡す: `src/bullet/standard/state/BulletLogic.cs`（EmitWait → InFlight）
- Repo イベント連携: `src/battle/domain/BattleRepo.cs` と `src/game/state/GameLogic.cs`
- ストラテジー切替: `src/bullet/strategies/` + `data/masters/BulletConfig.json`
