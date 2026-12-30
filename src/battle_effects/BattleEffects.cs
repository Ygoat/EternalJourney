namespace EternalJourney.BattleEffects;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEffects.State;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.UiFx;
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
    public AudioStream? HitSound { get; set; }

    [Export]
    public AudioStream? SizzleSound { get; set; }

    [Export]
    public AudioStream? EnemyDestroyedSound { get; set; }

    [Export]
    public AudioStream? DamagedSound { get; set; }

    [Export]
    public AudioStream? SpActivatedSound { get; set; }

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
    /// 命中音に足す音量（dB）
    /// </summary>
    [Export]
    public float HitGainDb { get; set; } = -2f;

    [Export]
    public AudioStream? StatusPeakSound { get; set; }

    /// <summary>
    /// 状態異常が最大の段階になった音に足す音量（dB）
    /// </summary>
    [Export]
    public float StatusPeakGainDb { get; set; } = -10f;

    /// <summary>
    /// 焼ける音に足す音量（dB）
    /// </summary>
    [Export]
    public float SizzleGainDb { get; set; } = -3f;

    /// <summary>
    /// 照射の音が立ち上がる時間・消える時間（秒。いきなり切ると雑音が入る）
    /// </summary>
    [Export]
    public float BeamFadeIn { get; set; } = 0.08f;

    [Export]
    public float BeamFadeOut { get; set; } = 0.15f;

    /// <summary>
    /// 同時に鳴らせる効果音の数
    /// </summary>
    [Export]
    public int MaxVoices { get; set; } = 48;
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    /// <summary>
    /// エンティティテーブル（0 が船）
    /// </summary>
    [Dependency]
    public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();
    #endregion Dependencies

    private readonly List<AudioStreamPlayer> _voices = new();

    /// <summary>
    /// 読み込んだ武器の音（撃つたびに読み込まない）
    /// </summary>
    private readonly Dictionary<string, AudioStream> _weaponSounds = new();

    /// <summary>
    /// 照射の音の再生機（武器の種類ごとに1つ。一時停止中は一緒に止まる）
    /// </summary>
    private readonly Dictionary<WeaponType, AudioStreamPlayer> _beamVoices = new();

    private readonly Dictionary<WeaponType, Tween> _beamTweens = new();

    /// <summary>
    /// 聞こえない大きさ（dB）
    /// </summary>
    private const float SILENT_DB = -50f;

    public void Setup()
    {
        Logic = new BattleEffectsLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(AppRepo);
        for (int i = 0; i < MaxVoices; i++)
        {
            // 研究中の一時停止で効果音が途切れないよう、音だけは止めない
            var voice = new AudioStreamPlayer { VolumeDb = SoundVolumeDb, Bus = AudioBus.SE, ProcessMode = ProcessModeEnum.Always };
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
                        SpawnSpFlash(SpBurstOrigin);
                        break;
                    case EffectKind.ShipDamaged:
                        SpawnDamageFlash(output.Size);
                        break;
                    case EffectKind.HullBurst:
                        SpawnHullBurst(output.Position, output.Size);
                        break;
                    default:
                        break;
                }
            })
            .OnOutput((in BattleEffectsLogic.Output.PlaySound output) => PlaySound(SoundOf(output.Kind), GainOf(output.Kind)))
            .OnOutput((in BattleEffectsLogic.Output.PlayWeaponSound output) => PlaySound(WeaponSound(output.Cue.Path), output.Cue.GainDb, output.Cue.Pitch))
            .OnOutput((in BattleEffectsLogic.Output.StartBeamSound output) => StartBeam(output.Type, output.Cue))
            .OnOutput((in BattleEffectsLogic.Output.StopBeamSound output) => StopBeam(output.Type))
            .OnOutput((in BattleEffectsLogic.Output.StopAllBeamSounds _) => StopAllBeams())
            .OnOutput((in BattleEffectsLogic.Output.ShowReaction output) => SpawnPopup(EffectColors.Of(output.Tone), output.Text, output.Position))
            .OnOutput((in BattleEffectsLogic.Output.ShowDischarge output) =>
                LightningArc.Draw(this, output.From, output.To, EffectColors.Of(StatusElement.Shock), DISCHARGE_THICKNESS, DISCHARGE_DURATION))
            .OnOutput((in BattleEffectsLogic.Output.ShowCritical output) => SpawnPopup(_criticalColor, output.Text, output.Position))
            .OnOutput((in BattleEffectsLogic.Output.HitStop output) => StartHitStop(output.Duration, output.TimeScale))
            .OnOutput((in BattleEffectsLogic.Output.ScreenShake output) =>
            {
                // 揺れている最中に被弾したら、強い方に合わせる
                _shakeStrength = Mathf.Max(_shakeStrength * (_shakeLeft / Mathf.Max(_shakeDuration, 0.001f)), output.Strength);
                _shakeDuration = output.Duration;
                _shakeLeft = output.Duration;
            })
            .OnOutput((in BattleEffectsLogic.Output.StopShake _) =>
            {
                _shakeLeft = 0f;
                _shakeStrength = 0f;
                GetViewport().CanvasTransform = Transform2D.Identity;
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
        SoundKind.Hit => HitSound,
        SoundKind.Sizzle => SizzleSound,
        SoundKind.EnemyDestroyed => EnemyDestroyedSound,
        SoundKind.Damaged => DamagedSound,
        SoundKind.SpActivated => SpActivatedSound,
        SoundKind.CardSelected => CardSelectedSound,
        SoundKind.GameOver => GameOverSound,
        SoundKind.StatusPeak => StatusPeakSound,
        _ => null,
    };

    private float GainOf(SoundKind kind) => kind switch
    {
        SoundKind.Hit => HitGainDb,
        SoundKind.Sizzle => SizzleGainDb,
        SoundKind.StatusPeak => StatusPeakGainDb,
        _ => 0f,
    };

    private AudioStream WeaponSound(string path)
    {
        if (!_weaponSounds.TryGetValue(path, out AudioStream? stream))
        {
            stream = GD.Load<AudioStream>(path);
            _weaponSounds[path] = stream;
        }
        return stream;
    }

    /// <summary>
    /// 照射の音を立ち上げる（消えかけていたら、そのまま持ち上げる）
    /// </summary>
    private void StartBeam(WeaponType type, SoundCue cue)
    {
        if (!_beamVoices.TryGetValue(type, out AudioStreamPlayer? voice))
        {
            voice = new AudioStreamPlayer { Stream = WeaponSound(cue.Path), VolumeDb = SILENT_DB, PitchScale = cue.Pitch, Bus = AudioBus.SE };
            AddChild(voice);
            _beamVoices[type] = voice;
        }
        if (!voice.Playing)
        {
            voice.VolumeDb = SILENT_DB;
            voice.Play();
        }
        FadeBeam(type, voice, SoundVolumeDb + cue.GainDb, BeamFadeIn);
    }

    private void StopBeam(WeaponType type)
    {
        if (_beamVoices.TryGetValue(type, out AudioStreamPlayer? voice))
        {
            FadeBeam(type, voice, SILENT_DB, BeamFadeOut).TweenCallback(Callable.From(voice.Stop));
        }
    }

    /// <summary>
    /// バトルが終わると処理も止まるため、消えるのを待たずに止める
    /// </summary>
    private void StopAllBeams()
    {
        foreach ((WeaponType type, AudioStreamPlayer voice) in _beamVoices)
        {
            if (_beamTweens.TryGetValue(type, out Tween? tween))
            {
                tween.Kill();
            }
            voice.Stop();
        }
    }

    /// <summary>
    /// 照射の音の大きさを滑らかに変える（ヒットストップで間延びしないよう、時間の速さは無視する）
    /// </summary>
    private Tween FadeBeam(WeaponType type, AudioStreamPlayer voice, float volumeDb, float duration)
    {
        if (_beamTweens.TryGetValue(type, out Tween? previous))
        {
            previous.Kill();
        }
        Tween tween = CreateTween().SetIgnoreTimeScale();
        tween.TweenProperty(voice, "volume_linear", Mathf.DbToLinear(volumeDb), duration);
        _beamTweens[type] = tween;
        return tween;
    }

    /// <summary>
    /// 空いている再生機で効果音を鳴らす（すべて使用中なら鳴らさない）
    /// </summary>
    private void PlaySound(AudioStream? stream, float gainDb, float pitch = 1f)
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
                voice.VolumeDb = SoundVolumeDb + gainDb;
                voice.PitchScale = pitch;
                voice.Play();
                return;
            }
        }
    }

    /// <summary>
    /// 沈んでいく船体の爆発（船と一緒に動く位置に出す）
    /// </summary>
    private void SpawnHullBurst(Vector2 offset, float size)
    {
        Vector2 position = EntityTable.Get<INode2D>(0)!.GlobalPosition + offset;
        ExplosionFx.Spawn(this, position, new ExplosionTextures(SmokeTexture, FireTexture, SparkTexture, FlashTexture), size);
        FlashLights.Flash(this, position, new Color(1f, 0.6f, 0.25f), 90f + 70f * size, 1.6f, 0.4f);
    }

    /// <summary>
    /// 爆発（煙・火球・火花・閃光）を出す
    /// </summary>
    private void SpawnExplosion(Vector2 globalPosition, float size, float radius)
    {
        ExplosionFx.Spawn(this, globalPosition, new ExplosionTextures(SmokeTexture, FireTexture, SparkTexture, FlashTexture), size);
        FlashLights.Flash(this, globalPosition, new Color(1f, 0.6f, 0.25f), 90f + 70f * size, 1.6f, 0.4f);
        // 爆発の届く範囲を衝撃波の輪で見せる
        var ring = new Sprite2D
        {
            Texture = RingTexture,
            Material = PixelFx.Add,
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
    /// 掛け合わせと会心の文字の大きさ
    /// </summary>
    private const int POPUP_FONT_SIZE = 24;

    /// <summary>
    /// 放電の稲妻の太さ（px）と、消えるまでの時間（秒）
    /// </summary>
    private const float DISCHARGE_THICKNESS = 4f;

    private const float DISCHARGE_DURATION = 0.16f;

    /// <summary>
    /// 会心の色（金）
    /// </summary>
    private static readonly Color _criticalColor = new(1f, 0.82f, 0.25f);

    /// <summary>
    /// 掛け合わせと会心: 起きた位置に短い文字を浮かべ、専用の色の光と火花を出す
    /// </summary>
    private void SpawnPopup(Color color, string text, Vector2 globalPosition)
    {
        SparkBurst.Spawn(this, globalPosition, color, count: 12, speed: 300f, lifetime: 0.35f, width: 2.5f, flashRadius: 26f);
        FlashLights.Flash(this, globalPosition, color, 110f, 1.8f, 0.35f);
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            Size = new Vector2(120f, 32f),
            PivotOffset = new Vector2(60f, 16f),
            ZIndex = 40,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", POPUP_FONT_SIZE);
        label.AddThemeColorOverride("font_color", color.Lerp(Colors.White, 0.25f));
        label.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.03f, 0.08f));
        label.AddThemeConstantOverride("outline_size", 8);
        AddChild(label);
        // 画面の端で起きても、文字が切れないようにする
        Vector2 viewSize = GetViewportRect().Size;
        label.GlobalPosition = new Vector2(
            Mathf.Clamp(globalPosition.X, 40f, viewSize.X - 40f), Mathf.Clamp(globalPosition.Y, 80f, viewSize.Y - 40f)) + new Vector2(-60f, -44f);
        // 拡大は位置を決めたあとに掛ける（先に掛けると、中心を軸にした拡大のぶんだけ位置がずれる）
        label.Scale = Vector2.One * 1.5f;
        Tween tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "scale", Vector2.One, 0.12f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(label, "position:y", label.Position.Y - 34f, 0.7f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        tween.TweenProperty(label, "modulate:a", 0f, 0.25f).SetDelay(0.45f);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
    }

    /// <summary>
    /// 被弾で画面の縁を赤く光らせる枠（最初の被弾時に作る）
    /// </summary>
    private Sprite2D? _vignette;

    private Tween? _vignetteTween;

    /// <summary>
    /// 被弾: 画面の縁が赤く光り、船体から火花が散る
    /// </summary>
    /// <param name="strength">強さ（0〜1）</param>
    private void SpawnDamageFlash(float strength)
    {
        if (_vignette == null)
        {
            var gradient = new Gradient();
            gradient.SetOffset(0, 0f);
            gradient.SetColor(0, new Color(1f, 0.1f, 0.05f, 0f));
            gradient.SetOffset(1, 1f);
            gradient.SetColor(1, new Color(1f, 0.1f, 0.05f, 0.9f));
            gradient.AddPoint(0.65f, new Color(1f, 0.1f, 0.05f, 0f));
            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 256,
                Height = 256,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1f, 0.5f),
            };
            // 揺れで縁が見えないよう、画面より少し大きく覆う
            Vector2 viewSize = GetViewportRect().Size + new Vector2(60f, 60f);
            _vignette = new Sprite2D
            {
                Texture = texture,
                TextureFilter = TextureFilterEnum.Linear,
                Position = GetViewportRect().Size / 2f,
                Scale = viewSize / 256f,
                ZIndex = 50,
                Modulate = new Color(1f, 1f, 1f, 0f),
            };
            AddChild(_vignette);
        }
        float alpha = Mathf.Clamp(0.1f + 0.6f * strength, 0f, 0.8f);
        _vignetteTween?.Kill();
        _vignette.Modulate = new Color(1f, 1f, 1f, alpha);
        _vignetteTween = _vignette.CreateTween();
        _vignetteTween.TweenProperty(_vignette, "modulate:a", 0f, 0.45f).SetEase(Tween.EaseType.Out);

        // 船体のどこかから火花が散る
        var offset = new Vector2((float)GD.RandRange(-90f, 90f), (float)GD.RandRange(-140f, 140f));
        SparkBurst.Spawn(this, SpBurstOrigin + offset, new Color(1f, 0.55f, 0.2f),
            count: 10, speed: 260f, lifetime: 0.35f, width: 2.5f, flashRadius: 16f);
    }

    /// <summary>
    /// SP発動: 画面が一瞬白く光り、光の粒が全方向へ飛ぶ（衝撃波の輪は SpSkillEffectArea が出す）
    /// </summary>
    private void SpawnSpFlash(Vector2 position)
    {
        Vector2 viewSize = GetViewportRect().Size;
        var flash = new Polygon2D
        {
            Polygon = new[]
            {
                new Vector2(-40f, -40f), new Vector2(viewSize.X + 40f, -40f),
                new Vector2(viewSize.X + 40f, viewSize.Y + 40f), new Vector2(-40f, viewSize.Y + 40f),
            },
            Color = new Color(0.75f, 0.95f, 1f, 0.55f),
            ZIndex = 50,
        };
        AddChild(flash);
        Tween tween = flash.CreateTween();
        tween.TweenProperty(flash, "color:a", 0f, 0.35f).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(flash.QueueFree));

        SparkBurst.Spawn(this, position, new Color(0.55f, 0.9f, 1f),
            count: 28, speed: 900f, lifetime: 0.6f, width: 3f, flashRadius: 60f);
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
