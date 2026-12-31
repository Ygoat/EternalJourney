namespace EternalJourney.TitleDemo.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Godot;

/// <summary>
/// デモの敵の動き方。どれも自機の横だけを使い、前後（自機の上下）には出ない
/// </summary>
public enum DemoMove
{
    /// <summary>
    /// 横に留まり、倒されるまで撃ち合う
    /// </summary>
    Duel,

    /// <summary>
    /// 横に留まって少しの間だけ撃ち合い、来た側へ引き上げる
    /// </summary>
    Raid,

    /// <summary>
    /// 自機の横を、撃ちながら弧を描いて通る
    /// </summary>
    Strafe,

    /// <summary>
    /// 撃たずに、そのまま横を通り過ぎる
    /// </summary>
    Pass,
}

/// <summary>
/// タイトル画面のデモ戦闘ロジックインターフェース
/// </summary>
public interface ITitleDemoLogic : ILogicBlock;

/// <summary>
/// タイトル画面の背景で流すデモ戦闘のロジック。
/// 自機の登場 → 敵の出現・射撃・撃破のタイミングを決める（出発の一掃のほかは効果音を鳴らさない。自機は倒れない）。
/// 出発を求められたら、敵を一掃 → 上へ飛び去る、の順に進める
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
        Set(new TitleDemoState.Charging());
        Set(new TitleDemoState.Blasting());
        Set(new TitleDemoState.Leaving());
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
    /// <param name="MaxFlyers">そのうち、横を通るだけの敵の数</param>
    /// <param name="RaidStay">少しだけ撃ち合う敵が留まる時間（秒）</param>
    /// <param name="PassDuration">通り過ぎる敵が横切る時間（秒）</param>
    /// <param name="StrafeDuration">撃ちながら通る敵が横切る時間（秒）</param>
    /// <param name="BlastDelay">出発を求められてから敵を一掃するまでの時間（秒）</param>
    /// <param name="LeaveDelay">一掃してから飛び去り始めるまでの時間（秒）</param>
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
        int MaxFlyers = 3,
        float RaidStay = 2.4f,
        float PassDuration = 2.2f,
        float StrafeDuration = 3.8f,
        float BlastDelay = 0.3f,
        float LeaveDelay = 0.5f,
        IReadOnlyList<Vector2>? Turrets = null);

    /// <summary>
    /// 弧の上の位置（t は 0〜1）
    /// </summary>
    public static Vector2 PointOn(Vector2 from, Vector2 via, Vector2 to, float t) =>
        from.Lerp(via, t).Lerp(via.Lerp(to, t), t);

    /// <summary>
    /// 留まる位置に近い、左右の画面外の位置
    /// </summary>
    /// <param name="settings">設定</param>
    /// <param name="to">留まる位置</param>
    /// <param name="jitter">-1〜1 のばらつき</param>
    public static Vector2 SpawnPoint(Settings settings, Vector2 to, float jitter)
    {
        float margin = settings.SpawnMargin;
        Vector2 size = settings.ScreenSize;
        float x = to.X < size.X * 0.5f ? -margin : size.X + margin;
        return new Vector2(x, to.Y + jitter * 110f);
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
        /// 出発する
        /// </summary>
        public readonly record struct Depart;

        /// <summary>
        /// 自機が画面の外へ飛び去った
        /// </summary>
        public readonly record struct ShipGone;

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
        /// 敵が画面の外へ去った
        /// </summary>
        public readonly record struct EnemyLeft(int Id);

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
        /// 横に留まる敵を出す
        /// </summary>
        public readonly record struct SpawnEnemy(int Id, Vector2 From, Vector2 To, int Variant);

        /// <summary>
        /// 横を通る敵を出す（From から Via に引かれる弧を描いて To へ抜ける）
        /// </summary>
        /// <param name="FacesShip">自機を向いたまま進むか（そうでなければ進む向き）</param>
        public readonly record struct FlyBy(int Id, Vector2 From, Vector2 Via, Vector2 To, float Duration, bool FacesShip, int Variant);

        /// <summary>
        /// 留まっていた敵が引き上げる
        /// </summary>
        public readonly record struct Retreat(int Id, Vector2 To);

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

        /// <summary>
        /// 自機を置く（登場の前に出発するとき、画面の下から飛ばすため）
        /// </summary>
        public readonly record struct PlaceShip(Vector2 At);

        /// <summary>
        /// 自機の衝撃波で、画面の敵と弾を一掃する
        /// </summary>
        public readonly record struct Blast;

        /// <summary>
        /// 自機が今の位置から加速して飛び去る
        /// </summary>
        public readonly record struct ShipLeave(Vector2 To);

        /// <summary>
        /// 自機が飛び去った
        /// </summary>
        public readonly record struct Departed;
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
    public record Idle : TitleDemoState, IGet<TitleDemoLogic.Input.Begin>, IGet<TitleDemoLogic.Input.Depart>
    {
        public Idle()
        {
            this.OnEnter(() => Output(new TitleDemoLogic.Output.Cleared()));
        }

        public Type On(in TitleDemoLogic.Input.Begin input) => To<ShipEntering>();

        /// <summary>
        /// まだ自機が出ていないので、画面の下から一気に飛び抜ける
        /// </summary>
        public Type On(in TitleDemoLogic.Input.Depart input)
        {
            Output(new TitleDemoLogic.Output.PlaceShip(Get<TitleDemoLogic.Settings>().ShipFrom));
            return To<Leaving>();
        }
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
    public record ShipEntering : Running, IGet<TitleDemoLogic.Input.ShipArrived>, IGet<TitleDemoLogic.Input.Depart>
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

        /// <summary>
        /// まだ敵がいないので、そのまま加速して飛び去る
        /// </summary>
        public Type On(in TitleDemoLogic.Input.Depart input) => To<Leaving>();
    }

    /// <summary>
    /// 戦闘中（敵を少しずつ出し、撃ち合う）
    /// </summary>
    public record Battling : Running,
        IGet<TitleDemoLogic.Input.Tick>,
        IGet<TitleDemoLogic.Input.EnemyArrived>,
        IGet<TitleDemoLogic.Input.EnemyLeft>,
        IGet<TitleDemoLogic.Input.EnemyHit>,
        IGet<TitleDemoLogic.Input.Depart>
    {
        /// <summary>
        /// 出ている敵1体分の状態
        /// </summary>
        private sealed class DemoEnemy
        {
            public int Id;
            public DemoMove Move;
            /// <summary>留まる位置の番号（通るだけの敵は NO_SLOT）</summary>
            public int Slot = NO_SLOT;
            public int Hp;
            /// <summary>撃ち合える所にいるか</summary>
            public bool Engaged;
            public Vector2 Position;
            public float FireTimer;
            /// <summary>現れてから（留まる敵は着いてから）の時間</summary>
            public float Elapsed;
            /// <summary>通る弧と、かける時間</summary>
            public (Vector2 From, Vector2 Via, Vector2 To, float Duration) Path;
            public bool Flies => Move is DemoMove.Strafe or DemoMove.Pass;
        }

        private const int NO_SLOT = -1;

        /// <summary>
        /// 通る敵と撃ち合う区間（弧の始めと終わりは画面の外）
        /// </summary>
        private const float FLY_START = 0.2f;

        private const float FLY_END = 0.8f;

        /// <summary>
        /// 動き方の出やすさ（同じものほど多く入れる）
        /// </summary>
        private static readonly DemoMove[] Moves =
        {
            DemoMove.Duel, DemoMove.Duel, DemoMove.Duel, DemoMove.Raid, DemoMove.Raid,
            DemoMove.Strafe, DemoMove.Strafe, DemoMove.Pass, DemoMove.Pass, DemoMove.Pass,
        };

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

            Advance(settings, rng, input.Delta);

            // 自機: 砲台を順番に使い、それぞれ一番近い敵を狙う
            _shipFireTimer += input.Delta;
            if (_shipFireTimer >= settings.ShipFireInterval)
            {
                DemoEnemy[] targets = _enemies.Where(e => e.Engaged).ToArray();
                if (targets.Length > 0)
                {
                    _shipFireTimer = 0f;
                    int turretCount = Math.Max(1, settings.Turrets?.Count ?? 0);
                    int turret = _turretCursor++ % turretCount;
                    Vector2 from = settings.ShipHome + (settings.Turrets is { Count: > 0 } turrets ? turrets[turret] : Vector2.Zero);
                    DemoEnemy target = targets.MinBy(e => e.Position.DistanceSquaredTo(from))!;
                    Output(new TitleDemoLogic.Output.ShipFire(target.Id, turret));
                }
            }

            // 敵: それぞれの間隔で撃ち返す（通り過ぎるだけの敵は撃たない）
            foreach (DemoEnemy enemy in _enemies.Where(e => e.Engaged && e.Move != DemoMove.Pass))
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

        public Type On(in TitleDemoLogic.Input.Depart input) => To<Charging>();

        public Type On(in TitleDemoLogic.Input.EnemyArrived input)
        {
            int id = input.Id;
            DemoEnemy? enemy = _enemies.Find(e => e.Id == id);
            if (enemy != null)
            {
                enemy.Engaged = true;
                enemy.Elapsed = 0f;
                enemy.FireTimer = NextFireInterval(Get<TitleDemoLogic.Settings>(), Get<Random>()) * 0.5f;
            }
            return ToSelf();
        }

        public Type On(in TitleDemoLogic.Input.EnemyLeft input)
        {
            int id = input.Id;
            _enemies.RemoveAll(e => e.Id == id);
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
        /// 通る敵を弧に沿って進め、少しだけ撃ち合う敵を引き上げさせる
        /// </summary>
        private void Advance(TitleDemoLogic.Settings settings, Random rng, float delta)
        {
            foreach (DemoEnemy enemy in _enemies)
            {
                enemy.Elapsed += delta;
                if (enemy.Flies)
                {
                    float t = Math.Min(1f, enemy.Elapsed / enemy.Path.Duration);
                    enemy.Position = TitleDemoLogic.PointOn(enemy.Path.From, enemy.Path.Via, enemy.Path.To, t);
                    enemy.Engaged = t is >= FLY_START and <= FLY_END;
                }
                else if (enemy.Move == DemoMove.Raid && enemy.Engaged && enemy.Elapsed >= settings.RaidStay)
                {
                    enemy.Engaged = false;
                    Output(new TitleDemoLogic.Output.Retreat(enemy.Id, TitleDemoLogic.SpawnPoint(settings, enemy.Position, Jitter(rng))));
                }
            }
        }

        /// <summary>
        /// 動き方を選び、左右の画面外から敵を出す
        /// </summary>
        private void Spawn(TitleDemoLogic.Settings settings, Random rng)
        {
            var enemy = new DemoEnemy { Id = _nextId, Hp = settings.EnemyHp, Move = Moves[rng.Next(Moves.Length)] };
            int variant = rng.Next(Math.Max(1, settings.EnemyVariants));
            if (enemy.Flies)
            {
                if (_enemies.Count(e => e.Flies) >= settings.MaxFlyers)
                {
                    return;
                }
                enemy.Path = FlightPath(settings, rng, enemy.Move == DemoMove.Pass ? settings.PassDuration : settings.StrafeDuration);
                Output(new TitleDemoLogic.Output.FlyBy(
                    enemy.Id, enemy.Path.From, enemy.Path.Via, enemy.Path.To, enemy.Path.Duration, enemy.Move == DemoMove.Strafe, variant));
            }
            else
            {
                int[] free = Enumerable.Range(0, settings.Slots.Count).Where(slot => _enemies.All(e => e.Slot != slot)).ToArray();
                if (free.Length == 0)
                {
                    return;
                }
                enemy.Slot = free[rng.Next(free.Length)];
                enemy.Position = settings.Slots[enemy.Slot];
                Output(new TitleDemoLogic.Output.SpawnEnemy(
                    enemy.Id, TitleDemoLogic.SpawnPoint(settings, enemy.Position, Jitter(rng)), enemy.Position, variant));
            }
            _nextId++;
            _enemies.Add(enemy);
        }

        /// <summary>
        /// 自機の横を通る弧。左右どちらかの画面外から入り、同じ側へ抜ける（前から後ろ、または後ろから前へ）
        /// </summary>
        private static (Vector2 From, Vector2 Via, Vector2 To, float Duration) FlightPath(
            TitleDemoLogic.Settings settings, Random rng, float duration)
        {
            bool left = rng.Next(2) == 0;
            float outside = left ? -settings.SpawnMargin : settings.ScreenSize.X + settings.SpawnMargin;
            // 弧が一番内側に来ても、船の横に収まる
            float inside = settings.ScreenSize.X * (0.42f + 0.14f * (float)rng.NextDouble());
            float via = left ? inside : settings.ScreenSize.X - inside;
            float reach = (rng.Next(3) == 0 ? -1f : 1f) * (190f + 70f * (float)rng.NextDouble());
            float y = settings.ShipHome.Y;
            return (new Vector2(outside, y - reach), new Vector2(via, y + Jitter(rng) * 40f), new Vector2(outside, y + reach),
                duration * (0.85f + 0.3f * (float)rng.NextDouble()));
        }

        private static float Jitter(Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);

        private static float NextFireInterval(TitleDemoLogic.Settings settings, Random rng) =>
            settings.EnemyFireMin + (float)rng.NextDouble() * (settings.EnemyFireMax - settings.EnemyFireMin);
    }

    /// <summary>
    /// 出発の前の一拍（撃ち合いをやめ、ロゴとボタンが消えるのを待つ）
    /// </summary>
    public record Charging : Running, IGet<TitleDemoLogic.Input.Tick>
    {
        // 可変フィールドは OnEnter で初期化する
        private float _elapsed;

        public Charging()
        {
            this.OnEnter(() => _elapsed = 0f);
        }

        public Type On(in TitleDemoLogic.Input.Tick input)
        {
            _elapsed += input.Delta;
            return _elapsed >= Get<TitleDemoLogic.Settings>().BlastDelay ? To<Blasting>() : ToSelf();
        }
    }

    /// <summary>
    /// 衝撃波で敵を一掃している
    /// </summary>
    public record Blasting : Running, IGet<TitleDemoLogic.Input.Tick>
    {
        // 可変フィールドは OnEnter で初期化する
        private float _elapsed;

        public Blasting()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Output(new TitleDemoLogic.Output.Blast());
            });
        }

        public Type On(in TitleDemoLogic.Input.Tick input)
        {
            _elapsed += input.Delta;
            return _elapsed >= Get<TitleDemoLogic.Settings>().LeaveDelay ? To<Leaving>() : ToSelf();
        }
    }

    /// <summary>
    /// 自機が上へ加速して飛び去っている（飛び去った後は、止められるまでこのまま待つ）
    /// </summary>
    public record Leaving : Running, IGet<TitleDemoLogic.Input.ShipGone>
    {
        public Leaving()
        {
            this.OnEnter(() =>
            {
                TitleDemoLogic.Settings settings = Get<TitleDemoLogic.Settings>();
                // 登場する位置の、画面をはさんだ反対側へ抜ける
                Output(new TitleDemoLogic.Output.ShipLeave(
                    new Vector2(settings.ShipHome.X, settings.ScreenSize.Y - settings.ShipFrom.Y)));
            });
        }

        public Type On(in TitleDemoLogic.Input.ShipGone input)
        {
            Output(new TitleDemoLogic.Output.Departed());
            return ToSelf();
        }
    }
}
