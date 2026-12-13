namespace EternalJourney.BattleEffects;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEffects.State;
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
    /// SP の衝撃波の中心（Battle 内の座標。SP 効果範囲と同じ位置）
    /// </summary>
    [Export]
    public Vector2 SpBurstOrigin { get; set; } = new(357f, 639f);

    [Export]
    public AudioStream? ShotSound { get; set; }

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
    public int MaxVoices { get; set; } = 8;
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
                        SpawnExplosion(output.Position);
                        break;
                    case EffectKind.SpBurst:
                        SpawnRing(SpBurstOrigin);
                        break;
                    default:
                        break;
                }
            })
            .OnOutput((in BattleEffectsLogic.Output.PlaySound output) => PlaySound(SoundOf(output.Kind)));

        SetProcess(true);
        Logic.Start<BattleEffectsState.Active>();
    }

    public void OnProcess(double delta) => Logic.Input(new BattleEffectsLogic.Input.Tick(delta));

    private AudioStream? SoundOf(SoundKind kind) => kind switch
    {
        SoundKind.Shot => ShotSound,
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
    /// 爆発（火花と閃光）を出す
    /// </summary>
    private void SpawnExplosion(Vector2 globalPosition)
    {
        var sparks = new CpuParticles2D
        {
            Texture = SparkTexture,
            OneShot = true,
            Explosiveness = 1f,
            Amount = 12,
            Lifetime = 0.5f,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 60f,
            InitialVelocityMax = 170f,
            ScaleAmountMin = 0.04f,
            ScaleAmountMax = 0.09f,
            Color = new Color(1f, 0.75f, 0.3f),
            ColorRamp = FadeOut(),
            GlobalPosition = globalPosition,
            Emitting = true,
        };
        AddChild(sparks);

        var flash = new Sprite2D
        {
            Texture = FlashTexture,
            GlobalPosition = globalPosition,
            Scale = Vector2.One * 0.05f,
            Modulate = new Color(1f, 0.8f, 0.4f, 0.9f),
        };
        AddChild(flash);
        Tween tween = flash.CreateTween().SetParallel();
        tween.TweenProperty(flash, "scale", Vector2.One * 0.18f, 0.25);
        tween.TweenProperty(flash, "modulate:a", 0f, 0.25);
        tween.Chain().TweenCallback(Callable.From(flash.QueueFree));

        // 一時停止中は止まり、再開後に消える
        GetTree().CreateTimer(1.0, processAlways: false).Timeout += sparks.QueueFree;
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

    private static Gradient FadeOut()
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1f, 1f, 1f, 0f));
        return gradient;
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
