namespace EternalJourney.TitleDemo;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.Effects;
using EternalJourney.TitleDemo.State;
using Godot;

/// <summary>
/// タイトルデモインターフェース
/// </summary>
public interface ITitleDemo : INode2D
{
    /// <summary>
    /// デモを始める（自機の登場から）
    /// </summary>
    void Begin();

    /// <summary>
    /// デモを止めて全部消す
    /// </summary>
    void Stop();

    /// <summary>
    /// 自機が敵を一掃し、上へ飛び去る
    /// </summary>
    void Depart();

    /// <summary>
    /// 自機が画面の外へ飛び去ったイベント
    /// </summary>
    event Action? Departed;
}

/// <summary>
/// タイトル画面の背景で流すデモ戦闘の表示。
/// いつ何を出すかは TitleDemoLogic が決め、ここでは動き（移動・弾の飛行・爆発）だけを描く
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class TitleDemo : Node2D, ITitleDemo
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ITitleDemoLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 画面の大きさ
    /// </summary>
    [Export]
    public Vector2 ScreenSize { get; set; } = new(720f, 1280f);

    /// <summary>
    /// 自機の定位置
    /// </summary>
    [Export]
    public Vector2 ShipHome { get; set; } = new(360f, 650f);

    /// <summary>
    /// 敵が留まる位置（自機の前後は空け、左右だけに置く）
    /// </summary>
    [Export]
    public Vector2[] Slots { get; set; } =
    {
        new(112f, 460f), new(608f, 478f), new(86f, 650f), new(634f, 636f), new(120f, 836f), new(600f, 826f),
    };

    /// <summary>
    /// 敵の見た目
    /// </summary>
    [Export]
    public Texture2D[] EnemyTextures { get; set; } = Array.Empty<Texture2D>();

    /// <summary>
    /// 自機の登場にかける時間（秒）
    /// </summary>
    [Export]
    public float ShipEnterDuration { get; set; } = 1.6f;

    /// <summary>
    /// 敵が留まる位置まで来る時間（秒）
    /// </summary>
    [Export]
    public float EnemyEnterDuration { get; set; } = 0.9f;

    /// <summary>
    /// 自機の弾の速さ（px/秒）
    /// </summary>
    [Export]
    public float PlayerBulletSpeed { get; set; } = 900f;

    /// <summary>
    /// 敵の弾の速さ（px/秒）
    /// </summary>
    [Export]
    public float EnemyBulletSpeed { get; set; } = 420f;

    /// <summary>
    /// 砲台の数（Ship の子 Turret0〜）
    /// </summary>
    [Export]
    public int TurretCount { get; set; } = 4;

    /// <summary>
    /// 砲台の中心から銃口までの距離（自機の縮尺を掛ける前）
    /// </summary>
    [Export]
    public float MuzzleDistance { get; set; } = 60f;

    /// <summary>
    /// 命中の火花のテクスチャ
    /// </summary>
    [Export]
    public Texture2D? HitTexture { get; set; }

    /// <summary>
    /// 爆発の大きさ
    /// </summary>
    [Export]
    public float ExplosionSize { get; set; } = 1.1f;

    /// <summary>
    /// 出発の一掃の衝撃波が広がる速さ（px/秒）
    /// </summary>
    [Export]
    public float WaveSpeed { get; set; } = 1500f;

    /// <summary>
    /// 自機が飛び去る時間（秒）
    /// </summary>
    [Export]
    public float ShipLeaveDuration { get; set; } = 0.75f;

    /// <summary>
    /// 飛び去るときの噴射炎の大きさ（もとの何倍か）
    /// </summary>
    [Export]
    public Vector2 LeaveFlameScale { get; set; } = new(1.4f, 2.4f);

    /// <summary>
    /// 衝撃波の輪のテクスチャ
    /// </summary>
    [Export]
    public Texture2D? RingTexture { get; set; }

    [Export]
    public Texture2D? SmokeTexture { get; set; }

    [Export]
    public Texture2D? FireTexture { get; set; }

    [Export]
    public Texture2D? SparkTexture { get; set; }

    [Export]
    public Texture2D? FlashTexture { get; set; }
    #endregion Exports

    #region Nodes
    [Node]
    public Node2D Ship { get; set; } = default!;

    [Node]
    public Node2D EnemyTemplate { get; set; } = default!;

    [Node]
    public Node2D PlayerBulletTemplate { get; set; } = default!;

    [Node]
    public Node2D EnemyBulletTemplate { get; set; } = default!;

    [Node]
    public Node2D Actors { get; set; } = default!;

    /// <summary>
    /// 衝撃波で画面が光る幕
    /// </summary>
    [Node]
    public ColorRect BlastFlash { get; set; } = default!;

    [Node]
    public AudioStreamPlayer BlastSound { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 飛んでいる弾
    /// </summary>
    private sealed class Shot
    {
        public Node2D Node = default!;
        /// <summary>狙っている敵（自機を狙う弾は -1）</summary>
        public int TargetId;
        public Vector2 Velocity;
        public float Speed;
    }

    private const int SHIP_TARGET = -1;

    private const float HIT_RADIUS = 18f;

    /// <summary>
    /// 衝撃波の色
    /// </summary>
    private static readonly Color WaveColor = new(0.55f, 0.9f, 1f);

    private readonly Dictionary<int, Node2D> _enemies = new();

    private readonly Dictionary<int, float> _arrived = new();

    /// <summary>
    /// 自機ではなく、進む向きに機首を向けている敵
    /// </summary>
    private readonly HashSet<int> _cruising = new();

    private readonly List<Shot> _shots = new();

    /// <summary>
    /// 砲台と、それぞれが最後に狙った敵
    /// </summary>
    private Node2D[] _turrets = Array.Empty<Node2D>();

    private int[] _turretTargets = Array.Empty<int>();

    private float _time;

    /// <summary>
    /// 自機が定位置に着いた時刻（着いていなければ null）
    /// </summary>
    private float? _shipArrivedAt;

    private Tween? _shipTween;

    /// <summary>
    /// 船体の絵と、その不透明な部分（弾が当たる形）
    /// </summary>
    private Sprite2D _hull = default!;

    private readonly Bitmap _hullShape = new();

    /// <summary>
    /// 噴射炎と、もとの大きさ
    /// </summary>
    private readonly Dictionary<Node2D, Vector2> _flames = new();

    /// <summary>
    /// 広がっている衝撃波の中心と半径（出ていなければ null）
    /// </summary>
    private (Vector2 Center, float Radius)? _wave;

    private Tween? _blastTween;

    public event Action? Departed;

    public void OnReady()
    {
        _turrets = new Node2D[TurretCount];
        _turretTargets = new int[TurretCount];
        for (int i = 0; i < TurretCount; i++)
        {
            _turrets[i] = Ship.GetNode<Node2D>($"Turret{i}");
            _turretTargets[i] = SHIP_TARGET;
        }
        _hull = Ship.GetNode<Sprite2D>("Sprite2D");
        _hullShape.CreateFromImageAlpha(_hull.Texture.GetImage());
        foreach (string name in new[] { "ThrusterLeft", "ThrusterRight", "ThrusterMain" })
        {
            var flame = Ship.GetNode<Node2D>(name);
            _flames[flame] = flame.Scale;
        }
        SetProcess(true);
    }

    public void Setup()
    {
        Logic = new TitleDemoLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        var turretOffsets = new Vector2[_turrets.Length];
        for (int i = 0; i < _turrets.Length; i++)
        {
            turretOffsets[i] = _turrets[i].Position * Ship.Scale;
        }
        Logic.Set(new TitleDemoLogic.Settings(
            ScreenSize,
            new Vector2(ShipHome.X, ScreenSize.Y + 260f),
            ShipHome,
            Slots,
            EnemyTextures.Length,
            Turrets: turretOffsets));
        Logic.Set(new Random());

        Binding
            .OnOutput((in TitleDemoLogic.Output.Cleared _) => ClearAll())
            .OnOutput((in TitleDemoLogic.Output.ShipEnter output) => EnterShip(output.From, output.To))
            .OnOutput((in TitleDemoLogic.Output.SpawnEnemy output) =>
                SpawnEnemy(output.Id, output.From, output.To, output.Variant))
            .OnOutput((in TitleDemoLogic.Output.FlyBy output) => FlyBy(output))
            .OnOutput((in TitleDemoLogic.Output.Retreat output) => Retreat(output.Id, output.To))
            .OnOutput((in TitleDemoLogic.Output.ShipFire output) => FireFromShip(output.TargetId, output.Turret))
            .OnOutput((in TitleDemoLogic.Output.EnemyFire output) => FireFromEnemy(output.Id))
            .OnOutput((in TitleDemoLogic.Output.DestroyEnemy output) => DestroyEnemy(output.Id))
            .OnOutput((in TitleDemoLogic.Output.PlaceShip output) =>
            {
                Ship.Position = output.At;
                Ship.Visible = true;
            })
            .OnOutput((in TitleDemoLogic.Output.Blast _) => Blast())
            .OnOutput((in TitleDemoLogic.Output.ShipLeave output) => LeaveShip(output.To))
            .OnOutput((in TitleDemoLogic.Output.Departed _) => Departed?.Invoke());

        Logic.Start<TitleDemoState.Idle>();
    }

    public void Begin() => Logic.Input(new TitleDemoLogic.Input.Begin());

    public void Stop() => Logic.Input(new TitleDemoLogic.Input.Stop());

    public void Depart() => Logic.Input(new TitleDemoLogic.Input.Depart());

    public void OnProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        Logic.Input(new TitleDemoLogic.Input.Tick(dt));

        if (_shipArrivedAt is float shipArrivedAt)
        {
            // 定位置でゆったり揺れる
            Ship.Position = ShipHome + DemoSway.Ship(_time - shipArrivedAt);
        }
        foreach ((int id, Node2D enemy) in _enemies)
        {
            if (_arrived.TryGetValue(id, out float arrivedAt))
            {
                Vector2 home = (Vector2)enemy.GetMeta("home");
                enemy.Position = home + DemoSway.Enemy(_time - arrivedAt, id * 1.3f);
            }
            // 機首（+X）を自機へ向ける
            if (!_cruising.Contains(id))
            {
                enemy.Rotation = (Ship.Position - enemy.Position).Angle();
            }
        }
        AimTurrets(dt);
        UpdateShots(dt);
        SpreadWave(dt);
    }

    /// <summary>
    /// 衝撃波を出す（画面が光り、輪が2つ広がる）
    /// </summary>
    private void Blast()
    {
        Vector2 center = Ship.Position;
        _wave = (center, 0f);
        BlastSound.Play();
        BlastFlash.Visible = true;
        BlastFlash.Modulate = Colors.White;
        _blastTween?.Kill();
        _blastTween = CreateTween();
        _blastTween.TweenProperty(BlastFlash, "modulate:a", 0f, 0.35f);
        _blastTween.TweenCallback(Callable.From(() => BlastFlash.Visible = false));
        SpawnRing(center, WaveColor, 0f);
        SpawnRing(center, new Color(WaveColor, 0.7f), 0.08f);
        SparkBurst.Spawn(Actors, Ship.GlobalPosition, WaveColor,
            count: 28, speed: 900f, lifetime: 0.6f, width: 3f, flashRadius: 60f);
        FlashShip();
    }

    private void SpawnRing(Vector2 center, Color color, float delay)
    {
        float duration = ScreenSize.Y / WaveSpeed;
        var ring = new Sprite2D
        {
            Texture = RingTexture,
            Material = PixelFx.Add,
            Position = center,
            Scale = Vector2.Zero,
            Modulate = color,
        };
        Actors.AddChild(ring);
        Tween tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * (ScreenSize.Y * 2f / (RingTexture?.GetWidth() ?? 1)), duration).SetDelay(delay);
        tween.TweenProperty(ring, "modulate:a", 0f, duration).SetDelay(delay)
            .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    /// <summary>
    /// 衝撃波を広げ、届いた敵と敵の弾を消す
    /// </summary>
    private void SpreadWave(float dt)
    {
        if (_wave is not (Vector2 center, float radius))
        {
            return;
        }
        radius += WaveSpeed * dt;
        _wave = radius < ScreenSize.Y ? (center, radius) : null;
        foreach (int id in _enemies.Where(e => e.Value.Position.DistanceTo(center) <= radius).Select(e => e.Key).ToArray())
        {
            DestroyEnemy(id);
        }
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            if (_shots[i].TargetId == SHIP_TARGET && _shots[i].Node.Position.DistanceTo(center) <= radius)
            {
                SpawnSpark(_shots[i].Node.Position, WaveColor, 0.05f);
                RemoveShot(i);
            }
        }
    }

    /// <summary>
    /// 噴射を強め、今の位置から加速して飛び去る
    /// </summary>
    private void LeaveShip(Vector2 to)
    {
        _shipArrivedAt = null;
        _shipTween?.Kill();
        _shipTween = CreateTween().SetParallel();
        _shipTween.TweenProperty(Ship, "position", to, ShipLeaveDuration)
            .SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
        foreach ((Node2D flame, Vector2 scale) in _flames)
        {
            _shipTween.TweenProperty(flame, "scale", scale * LeaveFlameScale, 0.2f);
        }
        // Input は状態を返すので、式で書くと Godot がその値を受け取ろうとして失敗する
        _shipTween.Chain().TweenCallback(Callable.From(() =>
        {
            Logic.Input(new TitleDemoLogic.Input.ShipGone());
        }));
    }

    /// <summary>
    /// 砲台を最後に狙った敵の方へ滑らかに向け続ける
    /// </summary>
    private void AimTurrets(float dt)
    {
        for (int i = 0; i < _turrets.Length; i++)
        {
            if (!_enemies.TryGetValue(_turretTargets[i], out Node2D? target))
            {
                continue;
            }
            float angle = (target.GlobalPosition - _turrets[i].GlobalPosition).Angle();
            _turrets[i].GlobalRotation = Mathf.LerpAngle(_turrets[i].GlobalRotation, angle, Mathf.Min(1f, 14f * dt));
        }
    }

    private void EnterShip(Vector2 from, Vector2 to)
    {
        _shipArrivedAt = null;
        Ship.Position = from;
        Ship.Visible = true;
        _shipTween?.Kill();
        _shipTween = CreateTween();
        _shipTween.TweenProperty(Ship, "position", to, ShipEnterDuration)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _shipTween.TweenCallback(Callable.From(() =>
        {
            _shipArrivedAt = _time;
            Logic.Input(new TitleDemoLogic.Input.ShipArrived());
        }));
    }

    private Node2D AddEnemy(int id, Vector2 from, int variant)
    {
        var enemy = (Node2D)EnemyTemplate.Duplicate();
        enemy.Visible = true;
        enemy.Position = from;
        if (EnemyTextures.Length > 0)
        {
            enemy.GetNode<Sprite2D>("Hull").Texture = EnemyTextures[variant % EnemyTextures.Length];
        }
        Actors.AddChild(enemy);
        _enemies[id] = enemy;
        return enemy;
    }

    /// <summary>
    /// 横に留まる敵を出す
    /// </summary>
    private void SpawnEnemy(int id, Vector2 from, Vector2 to, int variant)
    {
        Node2D enemy = AddEnemy(id, from, variant);
        enemy.SetMeta("home", to);
        Tween tween = enemy.CreateTween();
        tween.TweenProperty(enemy, "position", to, EnemyEnterDuration)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenCallback(Callable.From(() =>
        {
            _arrived[id] = _time;
            Logic.Input(new TitleDemoLogic.Input.EnemyArrived(id));
        }));
    }

    /// <summary>
    /// 横を弧に沿って通り、画面の外へ抜ける敵を出す
    /// </summary>
    private void FlyBy(TitleDemoLogic.Output.FlyBy flight)
    {
        int id = flight.Id;
        Node2D enemy = AddEnemy(id, flight.From, flight.Variant);
        if (!flight.FacesShip)
        {
            _cruising.Add(id);
            enemy.Rotation = (flight.Via - flight.From).Angle();
        }
        Tween tween = enemy.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            Vector2 next = TitleDemoLogic.PointOn(flight.From, flight.Via, flight.To, t);
            if (!flight.FacesShip && next.DistanceSquaredTo(enemy.Position) > 0.01f)
            {
                enemy.Rotation = (next - enemy.Position).Angle();
            }
            enemy.Position = next;
        }), 0f, 1f, flight.Duration);
        tween.TweenCallback(Callable.From(() => RemoveEnemy(id)));
    }

    /// <summary>
    /// 留まっていた敵が向きを変えて、画面の外へ引き上げる
    /// </summary>
    private void Retreat(int id, Vector2 to)
    {
        if (!_enemies.TryGetValue(id, out Node2D? enemy))
        {
            return;
        }
        _arrived.Remove(id);
        _cruising.Add(id);
        float heading = enemy.Rotation + Mathf.AngleDifference(enemy.Rotation, (to - enemy.Position).Angle());
        Tween tween = enemy.CreateTween();
        tween.TweenProperty(enemy, "rotation", heading, 0.35f);
        tween.TweenProperty(enemy, "position", to, 0.8f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        tween.TweenCallback(Callable.From(() => RemoveEnemy(id)));
    }

    /// <summary>
    /// 画面の外へ去った敵を片付ける
    /// </summary>
    private void RemoveEnemy(int id)
    {
        if (_enemies.Remove(id, out Node2D? enemy))
        {
            enemy.QueueFree();
        }
        _cruising.Remove(id);
        Logic.Input(new TitleDemoLogic.Input.EnemyLeft(id));
    }

    private void FireFromShip(int targetId, int turretIndex)
    {
        if (!_enemies.TryGetValue(targetId, out Node2D? target) || _turrets.Length == 0)
        {
            return;
        }
        Node2D turret = _turrets[turretIndex % _turrets.Length];
        _turretTargets[turretIndex % _turrets.Length] = targetId;
        Vector2 direction = (target.GlobalPosition - turret.GlobalPosition).Normalized();
        turret.GlobalRotation = direction.Angle();
        Vector2 muzzle = turret.GlobalPosition + direction * MuzzleDistance * Ship.Scale.X;
        AddShot(PlayerBulletTemplate, muzzle, target.Position, targetId, PlayerBulletSpeed);

        // 銃口を一瞬光らせる
        var flash = turret.GetNode<CanvasItem>("Flash");
        flash.Visible = true;
        flash.GetTree().CreateTimer(0.05).Timeout += () =>
        {
            if (IsInstanceValid(flash))
            {
                flash.Visible = false;
            }
        };
    }

    private void FireFromEnemy(int id)
    {
        if (!_enemies.TryGetValue(id, out Node2D? enemy))
        {
            return;
        }
        Vector2 direction = (Ship.Position - enemy.Position).Normalized();
        AddShot(EnemyBulletTemplate, enemy.Position + direction * 22f, Ship.Position, SHIP_TARGET, EnemyBulletSpeed);
    }

    private void AddShot(Node2D template, Vector2 from, Vector2 to, int targetId, float speed)
    {
        var node = (Node2D)template.Duplicate();
        node.Visible = true;
        node.Position = from;
        Vector2 velocity = (to - from).Normalized() * speed;
        node.Rotation = velocity.Angle() + Mathf.Pi / 2f;
        Actors.AddChild(node);
        _shots.Add(new Shot { Node = node, TargetId = targetId, Velocity = velocity, Speed = speed });
    }

    /// <summary>
    /// 弾を進め、狙った相手に届いたら命中させる（狙った敵が先に倒れたらそのまま飛び去る）
    /// </summary>
    private void UpdateShots(float dt)
    {
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            Shot shot = _shots[i];
            Vector2? target = shot.TargetId == SHIP_TARGET
                ? Ship.Position
                : _enemies.TryGetValue(shot.TargetId, out Node2D? enemy) ? enemy.Position : null;
            if (target is Vector2 aim)
            {
                shot.Velocity = (aim - shot.Node.Position).Normalized() * shot.Speed;
                shot.Node.Rotation = shot.Velocity.Angle() + Mathf.Pi / 2f;
            }
            shot.Node.Position += shot.Velocity * dt;

            // 自機には船体の外側で、敵には中心の近くで当たる
            bool hit = shot.TargetId == SHIP_TARGET
                ? HitsHull(shot.Node.Position)
                : target is Vector2 hitAt && shot.Node.Position.DistanceTo(hitAt) <= HIT_RADIUS;
            if (hit)
            {
                RemoveShot(i);
                if (shot.TargetId == SHIP_TARGET)
                {
                    SpawnSpark(shot.Node.Position, new Color(1f, 0.45f, 0.3f), 0.07f);
                    FlashShip();
                }
                else
                {
                    SpawnSpark(shot.Node.Position, new Color(0.6f, 0.9f, 1f), 0.05f);
                    if (_enemies.TryGetValue(shot.TargetId, out Node2D? hitEnemy))
                    {
                        FlashNode(hitEnemy);
                    }
                    Logic.Input(new TitleDemoLogic.Input.EnemyHit(shot.TargetId));
                }
                continue;
            }
            if (!new Rect2(-100f, -100f, ScreenSize.X + 200f, ScreenSize.Y + 200f).HasPoint(shot.Node.Position))
            {
                RemoveShot(i);
            }
        }
    }

    /// <summary>
    /// 船体の絵の、不透明な部分に重なっているか
    /// </summary>
    private bool HitsHull(Vector2 position)
    {
        var dot = (Vector2I)(_hull.ToLocal(Actors.ToGlobal(position)) + _hull.Texture.GetSize() / 2f).Floor();
        return new Rect2I(Vector2I.Zero, _hullShape.GetSize()).HasPoint(dot) && _hullShape.GetBitv(dot);
    }

    private void RemoveShot(int index)
    {
        _shots[index].Node.QueueFree();
        _shots.RemoveAt(index);
    }

    private void FlashShip() => FlashNode(Ship);

    /// <summary>
    /// 被弾した機体を一瞬白く光らせる
    /// </summary>
    private static void FlashNode(Node2D node)
    {
        node.Modulate = new Color(2f, 1.8f, 1.8f);
        node.CreateTween().TweenProperty(node, "modulate", Colors.White, 0.12f);
    }

    /// <summary>
    /// 命中した場所に小さな火花を出す
    /// </summary>
    private void SpawnSpark(Vector2 position, Color color, float scale)
    {
        var spark = new Sprite2D
        {
            Texture = HitTexture,
            Material = PixelFx.Add,
            Position = position,
            Scale = Vector2.One * scale,
            Modulate = color,
            Rotation = (float)GD.RandRange(0, Mathf.Tau),
        };
        Actors.AddChild(spark);
        Tween tween = spark.CreateTween().SetParallel();
        tween.TweenProperty(spark, "scale", Vector2.One * scale * 1.8f, 0.12f);
        tween.TweenProperty(spark, "modulate:a", 0f, 0.12f);
        tween.Chain().TweenCallback(Callable.From(spark.QueueFree));
    }

    private void DestroyEnemy(int id)
    {
        if (!_enemies.Remove(id, out Node2D? enemy))
        {
            return;
        }
        _arrived.Remove(id);
        _cruising.Remove(id);
        ExplosionFx.Spawn(Actors, enemy.GlobalPosition,
            new ExplosionTextures(SmokeTexture, FireTexture, SparkTexture, FlashTexture), ExplosionSize);
        enemy.QueueFree();
    }

    private void ClearAll()
    {
        _shipTween?.Kill();
        _shipArrivedAt = null;
        _wave = null;
        _blastTween?.Kill();
        BlastFlash.Visible = false;
        foreach ((Node2D flame, Vector2 scale) in _flames)
        {
            flame.Scale = scale;
        }
        Ship.Visible = false;
        Ship.Modulate = Colors.White;
        foreach (Node child in Actors.GetChildren())
        {
            child.QueueFree();
        }
        _enemies.Clear();
        _arrived.Clear();
        _cruising.Clear();
        _shots.Clear();
        for (int i = 0; i < _turretTargets.Length; i++)
        {
            _turretTargets[i] = SHIP_TARGET;
            _turrets[i].Rotation = -Mathf.Pi / 2f;
        }
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
