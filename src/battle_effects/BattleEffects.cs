namespace EternalJourney.BattleEffects;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEffects.State;
using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// バトル演出インターフェース
/// </summary>
public interface IBattleEffects : INode2D
{
}

/// <summary>
/// バトル演出クラス（パーティクルと効果音を出すだけ。何をいつ出すかは BattleEffectsLogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleEffects : Node2D, IBattleEffects
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBattleEffectsLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 爆発の火花の画像
    /// </summary>
    [Export]
    public Texture2D? SparkTexture { get; set; }

    /// <summary>
    /// 爆発の閃光・衝撃波の輪の画像
    /// </summary>
    [Export]
    public Texture2D? FlashTexture { get; set; }

    /// <summary>
    /// SP の衝撃波の輪の画像
    /// </summary>
    [Export]
    public Texture2D? RingTexture { get; set; }

    /// <summary>
    /// 爆発の火球の画像
    /// </summary>
    [Export]
    public Texture2D? FireTexture { get; set; }

    /// <summary>
    /// 爆発の後に残る煙の画像
    /// </summary>
    [Export]
    public Texture2D? SmokeTexture { get; set; }

    /// <summary>
    /// SP の衝撃波の中心（Battle 内の座標。SP 効果範囲と同じ位置）
    /// </summary>
    [Export]
    public Vector2 SpBurstOrigin { get; set; } = new(357f, 639f);

    [Export]
    public AudioStream? ShotSound { get; set; }

    [Export]
    public AudioStream? HitSound { get; set; }

    [Export]
    public AudioStream? EnemyDestroyedSound { get; set; }

    [Export]
    public AudioStream? DamagedSound { get; set; }

    [Export]
    public AudioStream? SpActivatedSound { get; set; }

    [Export]
    public AudioStream? ResearchStartedSound { get; set; }

    [Export]
    public AudioStream? CardSelectedSound { get; set; }

    [Export]
    public AudioStream? GameOverSound { get; set; }

    /// <summary>
    /// 効果音の音量（dB）
    /// </summary>
    [Export]
    public float SoundVolumeDb { get; set; } = -8f;

    /// <summary>
    /// 同時に鳴らせる効果音の数
    /// </summary>
    [Export]
    public int MaxVoices { get; set; } = 12;
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    private readonly List<AudioStreamPlayer> _voices = new();

    public void Setup()
    {
        Logic = new BattleEffectsLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        for (int i = 0; i < MaxVoices; i++)
        {
            // 研究中の一時停止で効果音が途切れないよう、音だけは止めない
            var voice = new AudioStreamPlayer { VolumeDb = SoundVolumeDb, ProcessMode = ProcessModeEnum.Always };
            AddChild(voice);
            _voices.Add(voice);
        }

        Binding
            .OnOutput((in BattleEffectsLogic.Output.PlayEffect output) =>
            {
                switch (output.Kind)
                {
                    case EffectKind.Explosion:
                        SpawnExplosion(output.Position, output.Size, output.Radius);
                        break;
                    case EffectKind.SpBurst:
                        SpawnRing(SpBurstOrigin);
                        break;
                    default:
                        break;
                }
            })
            .OnOutput((in BattleEffectsLogic.Output.PlaySound output) => PlaySound(SoundOf(output.Kind)))
            .OnOutput((in BattleEffectsLogic.Output.HitStop output) => StartHitStop(output.Duration, output.TimeScale))
            .OnOutput((in BattleEffectsLogic.Output.ScreenShake output) =>
            {
                // 揺れている最中に被弾したら、強い方に合わせる
                _shakeStrength = Mathf.Max(_shakeStrength * (_shakeLeft / Mathf.Max(_shakeDuration, 0.001f)), output.Strength);
                _shakeDuration = output.Duration;
                _shakeLeft = output.Duration;
            });

        SetProcess(true);
        Logic.Start<BattleEffectsState.Active>();
    }

    public void OnProcess(double delta)
    {
        Logic.Input(new BattleEffectsLogic.Input.Tick(delta));
        UpdateShake();
    }

    // ヒットストップ（実時間で終わりを管理する。最後に始めたものだけが元に戻す）
    private ulong _hitStopEndMs;
    private int _hitStopId;

    // 画面の揺れ（残り時間で弱めていく）
    private float _shakeStrength;
    private float _shakeDuration;
    private float _shakeLeft;
    private ulong _lastShakeMs;

    /// <summary>
    /// 一瞬だけ時間を遅くする（重なったら長い方に合わせる）
    /// </summary>
    private void StartHitStop(float duration, float timeScale)
    {
        ulong end = Time.GetTicksMsec() + (ulong)(duration * 1000f);
        if (end <= _hitStopEndMs && Engine.TimeScale < 1.0)
        {
            return;
        }
        _hitStopEndMs = end;
        int id = ++_hitStopId;
        Engine.TimeScale = timeScale;
        SceneTreeTimer timer = GetTree().CreateTimer(duration, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        timer.Timeout += () =>
        {
            // 後から別のヒットストップが始まっていたら、そちらに任せる
            if (id == _hitStopId)
            {
                Engine.TimeScale = 1.0;
            }
        };
    }

    /// <summary>
    /// 画面（このビューポートの描画位置）を揺らす。時間の速さに左右されないよう実時間で減らす
    /// </summary>
    private void UpdateShake()
    {
        ulong now = Time.GetTicksMsec();
        float realDelta = _lastShakeMs == 0 ? 0f : (now - _lastShakeMs) / 1000f;
        _lastShakeMs = now;
        if (_shakeLeft <= 0f)
        {
            return;
        }
        _shakeLeft = Mathf.Max(0f, _shakeLeft - realDelta);
        float power = _shakeStrength * (_shakeLeft / _shakeDuration);
        Vector2 offset = _shakeLeft > 0f
            ? new Vector2((float)GD.RandRange(-power, power), (float)GD.RandRange(-power, power))
            : Vector2.Zero;
        GetViewport().CanvasTransform = new Transform2D(0f, offset);
        if (_shakeLeft <= 0f)
        {
            _shakeStrength = 0f;
        }
    }

    private AudioStream? SoundOf(SoundKind kind) => kind switch
    {
        SoundKind.Shot => ShotSound,
        SoundKind.Hit => HitSound,
        SoundKind.EnemyDestroyed => EnemyDestroyedSound,
        SoundKind.Damaged => DamagedSound,
        SoundKind.SpActivated => SpActivatedSound,
        SoundKind.ResearchStarted => ResearchStartedSound,
        SoundKind.CardSelected => CardSelectedSound,
        SoundKind.GameOver => GameOverSound,
        _ => null,
    };

    /// <summary>
    /// 空いている再生機で効果音を鳴らす（すべて使用中なら鳴らさない）
    /// </summary>
    private void PlaySound(AudioStream? stream)
    {
        if (stream == null)
        {
            return;
        }
        foreach (AudioStreamPlayer voice in _voices)
        {
            if (!voice.Playing)
            {
                voice.Stream = stream;
                voice.Play();
                return;
            }
        }
    }

    /// <summary>
    /// 爆発（煙・火球・火花・閃光）を出す
    /// </summary>
    private void SpawnExplosion(Vector2 globalPosition, float size, float radius)
    {
        ExplosionFx.Spawn(this, globalPosition, new ExplosionTextures(SmokeTexture, FireTexture, SparkTexture, FlashTexture), size);
        // 爆発の届く範囲を衝撃波の輪で見せる
        var ring = new Sprite2D
        {
            Texture = RingTexture,
            Scale = Vector2.One * 0.05f,
            Modulate = new Color(1f, 0.7f, 0.35f, 0.8f),
        };
        AddChild(ring);
        ring.GlobalPosition = globalPosition;
        // 輪のテクスチャは 512px なので、半径 r に広げる倍率は r / 256
        float target = radius / 256f;
        Tween tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * target, 0.3f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(ring, "modulate:a", 0f, 0.35f);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    /// <summary>
    /// SP の衝撃波の輪を広げる
    /// </summary>
    private void SpawnRing(Vector2 position)
    {
        var ring = new Sprite2D
        {
            Texture = RingTexture,
            Position = position,
            Scale = Vector2.One * 0.1f,
            Modulate = new Color(0.6f, 0.9f, 1f, 0.9f),
        };
        AddChild(ring);
        Tween tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * 4f, 0.8).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(ring, "modulate:a", 0f, 0.8);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    public void OnExitTree()
    {
        // ヒットストップや揺れの途中で抜けても元に戻す
        Engine.TimeScale = 1.0;
        GetViewport().CanvasTransform = Transform2D.Identity;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
