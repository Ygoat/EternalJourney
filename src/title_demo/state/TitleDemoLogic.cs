namespace EternalJourney.TitleDemo.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Godot;

/// <summary>
/// タイトル画面のデモ戦闘ロジックインターフェース
/// </summary>
public interface ITitleDemoLogic : ILogicBlock;

/// <summary>
/// タイトル画面の背景で流すデモ戦闘のロジック。
/// 自機の登場 → 敵の出現・射撃・撃破のタイミングを決める（効果音は鳴らさない。自機は倒れない）
/// </summary>
[Meta]
public partial class TitleDemoLogic : LogicBlock, ITitleDemoLogic
{
    public TitleDemoLogic()
    {
        // ステートを事前確保
        Set(new TitleDemoState.Idle());
        Set(new TitleDemoState.ShipEntering());
        Set(new TitleDemoState.Battling());
    }

    /// <summary>
    /// デモの設定
    /// </summary>
    /// <param name="ScreenSize">画面の大きさ</param>
    /// <param name="ShipFrom">自機の登場開始位置（画面外の下）</param>
    /// <param name="ShipHome">自機の定位置（画面中央）</param>
    /// <param name="Slots">敵が留まる位置</param>
    /// <param name="EnemyVariants">敵の見た目の種類数</param>
    /// <param name="MaxEnemies">同時に出す敵の数</param>
    /// <param name="EnemyHp">敵を倒すのに必要な命中数</param>
    /// <param name="SpawnInterval">敵を出す間隔（秒）</param>
    /// <param name="ShipFireInterval">自機の射撃間隔（秒）</param>
    /// <param name="EnemyFireMin">敵の射撃間隔の最小（秒）</param>
    /// <param name="EnemyFireMax">敵の射撃間隔の最大（秒）</param>
    /// <param name="SpawnMargin">敵を出す位置の画面外への距離</param>
    /// <param name="Turrets">自機の砲台の位置（自機の定位置からの相対位置）。空なら砲台 0 番だけで撃つ</param>
    public sealed record Settings(
        Vector2 ScreenSize,
        Vector2 ShipFrom,
        Vector2 ShipHome,
        IReadOnlyList<Vector2> Slots,
        int EnemyVariants,
        int MaxEnemies = 6,
        int EnemyHp = 8,
        float SpawnInterval = 0.4f,
        float ShipFireInterval = 0.09f,
        float EnemyFireMin = 0.7f,
        float EnemyFireMax = 1.5f,
        float SpawnMargin = 80f,
        IReadOnlyList<Vector2>? Turrets = null);

    /// <summary>
    /// 留まる位置に近い左右の画面外から出す（上寄りの位置なら画面上から）
    /// </summary>
    /// <param name="settings">設定</param>
    /// <param name="to">留まる位置</param>
    /// <param name="jitter">-1〜1 のばらつき</param>
    public static Vector2 SpawnPoint(Settings settings, Vector2 to, float jitter)
    {
        float margin = settings.SpawnMargin;
        Vector2 size = settings.ScreenSize;
        if (to.Y < size.Y * 0.3f)
        {
            return new Vector2(to.X + jitter * 120f, -margin);
        }
        float x = to.X < size.X * 0.5f ? -margin : size.X + margin;
        return new Vector2(x, to.Y + jitter * 160f);
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// デモ開始
        /// </summary>
        public readonly record struct Begin;

        /// <summary>
        /// デモ停止
        /// </summary>
        public readonly record struct Stop;

        /// <summary>
        /// 自機が定位置に着いた
        /// </summary>
        public readonly record struct ShipArrived;

        /// <summary>
        /// 時間経過
        /// </summary>
        public readonly record struct Tick(float Delta);

        /// <summary>
        /// 敵が留まる位置に着いた
        /// </summary>
        public readonly record struct EnemyArrived(int Id);

        /// <summary>
        /// 自機の弾が敵に当たった
        /// </summary>
        public readonly record struct EnemyHit(int Id);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 全部消す
        /// </summary>
        public readonly record struct Cleared;

        /// <summary>
        /// 自機を登場させる
        /// </summary>
        public readonly record struct ShipEnter(Vector2 From, Vector2 To);

        /// <summary>
        /// 敵を出す
        /// </summary>
        public readonly record struct SpawnEnemy(int Id, Vector2 From, Vector2 To, int Variant);

        /// <summary>
        /// 自機の砲台が敵を撃つ
        /// </summary>
        /// <param name="TargetId">狙う敵</param>
        /// <param name="Turret">撃つ砲台の番号</param>
        public readonly record struct ShipFire(int TargetId, int Turret);

        /// <summary>
        /// 敵が自機を撃つ
        /// </summary>
        public readonly record struct EnemyFire(int Id);

        /// <summary>
        /// 敵を撃破する
        /// </summary>
        public readonly record struct DestroyEnemy(int Id);
    }
}

/// <summary>
/// タイトルデモ状態定義
/// </summary>
[StateDiagram]
public abstract partial record TitleDemoState : LogicBlockState
{
    /// <summary>
    /// 停止中
    /// </summary>
    public record Idle : TitleDemoState, IGet<TitleDemoLogic.Input.Begin>
    {
        public Idle()
        {
            this.OnEnter(() => Output(new TitleDemoLogic.Output.Cleared()));
        }

        public Type On(in TitleDemoLogic.Input.Begin input) => To<ShipEntering>();
    }

    /// <summary>
    /// 動作中（いつでも止められる）
    /// </summary>
    public abstract record Running : TitleDemoState, IGet<TitleDemoLogic.Input.Stop>
    {
        public Type On(in TitleDemoLogic.Input.Stop input) => To<Idle>();
    }

    /// <summary>
    /// 自機が画面下から登場中
    /// </summary>
    public record ShipEntering : Running, IGet<TitleDemoLogic.Input.ShipArrived>
    {
        public ShipEntering()
        {
            this.OnEnter(() =>
            {
                TitleDemoLogic.Settings settings = Get<TitleDemoLogic.Settings>();
                Output(new TitleDemoLogic.Output.ShipEnter(settings.ShipFrom, settings.ShipHome));
            });
        }

        public Type On(in TitleDemoLogic.Input.ShipArrived input) => To<Battling>();
    }

    /// <summary>
    /// 戦闘中（敵を少しずつ出し、撃ち合う）
    /// </summary>
    public record Battling : Running,
        IGet<TitleDemoLogic.Input.Tick>,
        IGet<TitleDemoLogic.Input.EnemyArrived>,
        IGet<TitleDemoLogic.Input.EnemyHit>
    {
        /// <summary>
        /// 出ている敵1体分の状態
        /// </summary>
        private sealed class DemoEnemy
        {
            public int Id;
            public int Slot;
            public int Hp;
            public bool Arrived;
            public float FireTimer;
        }

        // 可変フィールドは OnEnter で初期化する
        private readonly List<DemoEnemy> _enemies = new();
        private int _nextId;
        private float _spawnTimer;
        private float _shipFireTimer;
        private int _turretCursor;

        public Battling()
        {
            this.OnEnter(() =>
            {
                _enemies.Clear();
                _nextId = 0;
                // 最初の敵はすぐに出す
                _spawnTimer = Get<TitleDemoLogic.Settings>().SpawnInterval;
                _shipFireTimer = 0f;
                _turretCursor = 0;
            });
        }

        /// <summary>
        /// 出ている敵の数（テスト用）
        /// </summary>
        public int EnemyCount => _enemies.Count;

        public Type On(in TitleDemoLogic.Input.Tick input)
        {
            TitleDemoLogic.Settings settings = Get<TitleDemoLogic.Settings>();
            Random rng = Get<Random>();

            _spawnTimer += input.Delta;
            if (_spawnTimer >= settings.SpawnInterval && _enemies.Count < settings.MaxEnemies)
            {
                _spawnTimer = 0f;
                Spawn(settings, rng);
            }

            // 自機: 砲台を順番に使い、それぞれ一番近い敵を狙う
            _shipFireTimer += input.Delta;
            if (_shipFireTimer >= settings.ShipFireInterval)
            {
                DemoEnemy[] targets = _enemies.Where(e => e.Arrived).ToArray();
                if (targets.Length > 0)
                {
                    _shipFireTimer = 0f;
                    int turretCount = Math.Max(1, settings.Turrets?.Count ?? 0);
                    int turret = _turretCursor++ % turretCount;
                    Vector2 from = settings.ShipHome + (settings.Turrets is { Count: > 0 } turrets ? turrets[turret] : Vector2.Zero);
                    DemoEnemy target = targets.MinBy(e => settings.Slots[e.Slot].DistanceSquaredTo(from))!;
                    Output(new TitleDemoLogic.Output.ShipFire(target.Id, turret));
                }
            }

            // 敵: それぞれの間隔で撃ち返す
            foreach (DemoEnemy enemy in _enemies.Where(e => e.Arrived))
            {
                enemy.FireTimer -= input.Delta;
                if (enemy.FireTimer <= 0f)
                {
                    enemy.FireTimer = NextFireInterval(settings, rng);
                    Output(new TitleDemoLogic.Output.EnemyFire(enemy.Id));
                }
            }
            return ToSelf();
        }

        public Type On(in TitleDemoLogic.Input.EnemyArrived input)
        {
            int id = input.Id;
            DemoEnemy? enemy = _enemies.Find(e => e.Id == id);
            if (enemy != null)
            {
                enemy.Arrived = true;
                enemy.FireTimer = NextFireInterval(Get<TitleDemoLogic.Settings>(), Get<Random>()) * 0.5f;
            }
            return ToSelf();
        }

        public Type On(in TitleDemoLogic.Input.EnemyHit input)
        {
            int id = input.Id;
            DemoEnemy? enemy = _enemies.Find(e => e.Id == id);
            if (enemy == null)
            {
                // すでに倒した敵への命中は無視する
                return ToSelf();
            }
            enemy.Hp--;
            if (enemy.Hp <= 0)
            {
                _enemies.Remove(enemy);
                Output(new TitleDemoLogic.Output.DestroyEnemy(enemy.Id));
            }
            return ToSelf();
        }

        /// <summary>
        /// 空いている位置に、近い画面端から敵を出す
        /// </summary>
        private void Spawn(TitleDemoLogic.Settings settings, Random rng)
        {
            int[] free = Enumerable.Range(0, settings.Slots.Count)
                .Where(slot => _enemies.All(e => e.Slot != slot))
                .ToArray();
            if (free.Length == 0)
            {
                return;
            }
            int slot = free[rng.Next(free.Length)];
            Vector2 to = settings.Slots[slot];
            Vector2 from = TitleDemoLogic.SpawnPoint(settings, to, (float)(rng.NextDouble() * 2.0 - 1.0));
            var enemy = new DemoEnemy { Id = _nextId++, Slot = slot, Hp = settings.EnemyHp };
            _enemies.Add(enemy);
            Output(new TitleDemoLogic.Output.SpawnEnemy(enemy.Id, from, to, rng.Next(Math.Max(1, settings.EnemyVariants))));
        }

        private static float NextFireInterval(TitleDemoLogic.Settings settings, Random rng) =>
            settings.EnemyFireMin + (float)rng.NextDouble() * (settings.EnemyFireMax - settings.EnemyFireMin);
    }
}
