namespace EternalJourney.BattleEffects.State;

using System;
using System.Collections.Generic;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 演出の種類
/// </summary>
public enum EffectKind
{
    /// <summary>
    /// 敵の撃破（爆発）
    /// </summary>
    Explosion,

    /// <summary>
    /// SPスキルの衝撃波
    /// </summary>
    SpBurst,

    /// <summary>
    /// 船の被弾（画面の縁が赤く光る。Size は強さ 0〜1）
    /// </summary>
    ShipDamaged,

    /// <summary>
    /// 船体の爆発（Position は船の中心からのずれ）
    /// </summary>
    HullBurst,
}

/// <summary>
/// 効果音の種類
/// </summary>
public enum SoundKind
{
    /// <summary>
    /// 弾や爆発が敵に当たった
    /// </summary>
    Hit,

    /// <summary>
    /// レーザーや放射が敵を焼いている
    /// </summary>
    Sizzle,

    EnemyDestroyed,
    Damaged,
    SpActivated,
    CardSelected,
    GameOver,

    /// <summary>
    /// 状態異常が最大の段階になった
    /// </summary>
    StatusPeak,
}

/// <summary>
/// バトル演出ロジックインターフェース
/// </summary>
public interface IBattleEffectsLogic : ILogicBlock;

/// <summary>
/// バトル演出ロジック
/// Repo のイベントを受けて、どの演出・効果音をどこで出すかを決める（鳴りすぎないよう間隔も制限する）
/// </summary>
[Meta]
public partial class BattleEffectsLogic : LogicBlock, IBattleEffectsLogic
{
    public BattleEffectsLogic()
    {
        // ステートを事前確保
        Set(new BattleEffectsState.Active());
        Set(new BattleEffectsState.Sinking());
    }

    /// <summary>
    /// 命中時のヒットストップ（秒・時間の速さ・最小間隔）
    /// </summary>
    public const float HIT_STOP_DURATION = 0.03f;
    public const float HIT_STOP_TIME_SCALE = 0.2f;
    public const float HIT_STOP_INTERVAL = 0.2f;

    /// <summary>
    /// 撃破時のヒットストップ（秒・時間の速さ・最小間隔）
    /// </summary>
    public const float KILL_STOP_DURATION = 0.06f;
    public const float KILL_STOP_TIME_SCALE = 0.05f;
    public const float KILL_STOP_INTERVAL = 0.3f;

    /// <summary>
    /// 被弾ダメージ 1 あたりの画面の揺れ幅（px）と、揺れ幅の下限・上限
    /// </summary>
    public const float SHAKE_PER_DAMAGE = 0.8f;
    public const float SHAKE_MIN = 3f;
    public const float SHAKE_MAX = 18f;

    /// <summary>
    /// 被弾ダメージから画面の揺れ幅（px）と時間（秒）を求める
    /// </summary>
    public static (float Strength, float Duration) ShakeFor(float damage)
    {
        float strength = Math.Clamp(damage * SHAKE_PER_DAMAGE, SHAKE_MIN, SHAKE_MAX);
        return (strength, 0.12f + strength * 0.012f);
    }

    /// <summary>
    /// 効果音ごとの最小の再生間隔（秒）。ない種類は制限しない
    /// </summary>
    public static readonly IReadOnlyDictionary<SoundKind, float> MinInterval = new Dictionary<SoundKind, float>
    {
        [SoundKind.Hit] = 0.07f,
        [SoundKind.Sizzle] = 0.14f,
        [SoundKind.EnemyDestroyed] = 0.05f,
        [SoundKind.Damaged] = 0.3f,
        [SoundKind.StatusPeak] = 0.6f,
    };

    /// <summary>
    /// 同じ種類の武器の射撃音を鳴らす間隔（秒。いちばん速い武器の 0.08 秒より短くして、1挺の連射は1発も間引かない）
    /// </summary>
    public const float SHOT_INTERVAL = 0.06f;

    /// <summary>
    /// 同じ種類の武器の、照射の出だしの音を鳴らす間隔（秒。敵が出入りして照射が途切れても、何度も鳴らさない）
    /// </summary>
    public const float BEAM_START_INTERVAL = 0.4f;

    /// <summary>
    /// 当たったダメージの種類に合う音（じわじわ減る状態異常は鳴らさない）
    /// </summary>
    public static SoundKind? HitSoundFor(DamageKind kind) => kind switch
    {
        DamageKind.Laser or DamageKind.Spray => SoundKind.Sizzle,
        DamageKind.Status => null,
        _ => SoundKind.Hit,
    };

    /// <summary>
    /// 混乱の文字
    /// </summary>
    public const string CONFUSED_TEXT = "混乱";

    /// <summary>
    /// 熱衝撃の爆発の見た目の半径（px。ダメージは1体にだけ入る）
    /// </summary>
    public const float THERMAL_SHOCK_RADIUS = 60f;

    /// <summary>
    /// 会心の表示の間隔（秒）
    /// </summary>
    public const double CRITICAL_INTERVAL = 0.5;

    /// <summary>
    /// 会心の文字
    /// </summary>
    public const string CRITICAL_TEXT = "会心";

    /// <summary>
    /// 同じ掛け合わせの文字を出す間隔（秒。続けて起きるので間引く）
    /// </summary>
    public const float REACTION_INTERVAL = 1f;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 船が撃墜された
        /// </summary>
        public readonly record struct ShipSunk;

        /// <summary>
        /// 時間経過（再生間隔の制限に使う）
        /// </summary>
        public readonly record struct Tick(double Delta);
    }

    /// <summary>
    /// 爆発の見た目の大きさの基準になる爆発半径（px）
    /// </summary>
    public const float EXPLOSION_BASE_RADIUS = 70f;

    /// <summary>
    /// 大技の爆発の、見た目の大きさの倍率
    /// </summary>
    public const float HEAVY_BLAST_SCALE = 1.7f;

    /// <summary>
    /// 大技の爆発の揺れ（大きさ1あたりの px）
    /// </summary>
    public const float HEAVY_BLAST_SHAKE = 1.6f;

    /// <summary>
    /// 爆発半径に応じた見た目の大きさの倍率
    /// </summary>
    public static float ExplosionSize(float radius) => Math.Clamp(radius / EXPLOSION_BASE_RADIUS, 0.5f, 4f);

    /// <summary>
    /// この大きさ以上の爆発は画面を揺らす
    /// </summary>
    public const float BIG_EXPLOSION_SIZE = 1.8f;

    /// <summary>
    /// 大きな爆発の揺れの強さ（大きさ1あたり）
    /// </summary>
    public const float BIG_EXPLOSION_SHAKE = 3f;

    /// <summary>
    /// 沈んでいく船体が爆発を繰り返す間隔（秒）
    /// </summary>
    public const float HULL_BURST_INTERVAL = 0.16f;

    /// <summary>
    /// 船体の爆発が起きる範囲（中心からのずれの最大。px）
    /// </summary>
    public static readonly Vector2 HullBurstRange = new(110f, 140f);

    /// <summary>
    /// 撃墜された瞬間の揺れ（強さと秒）と、時間を遅くする演出（実時間の秒と速さ）
    /// </summary>
    public const float SINK_SHAKE = 26f;
    public const float SINK_SHAKE_DURATION = 0.9f;
    public const float SINK_STOP_DURATION = 0.45f;
    public const float SINK_STOP_TIME_SCALE = 0.15f;

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 演出を出す
        /// </summary>
        public readonly record struct PlayEffect(EffectKind Kind, Vector2 Position, float Size = 1f, float Radius = 0f);

        /// <summary>
        /// 効果音を鳴らす
        /// </summary>
        public readonly record struct PlaySound(SoundKind Kind);

        /// <summary>
        /// 武器の音を1回鳴らす（射撃・照射の出だし）
        /// </summary>
        public readonly record struct PlayWeaponSound(SoundCue Cue);

        /// <summary>
        /// 照射の音を鳴らし始める（止めるまで続く。同じ種類の武器は何本あっても1つにまとめる）
        /// </summary>
        public readonly record struct StartBeamSound(WeaponType Type, SoundCue Cue);

        /// <summary>
        /// 照射の音を止める
        /// </summary>
        public readonly record struct StopBeamSound(WeaponType Type);

        /// <summary>
        /// 照射の音をすべて止める（バトルが終わった）
        /// </summary>
        public readonly record struct StopAllBeamSounds;

        /// <summary>
        /// ヒットストップ（一瞬だけ時間を遅くする）
        /// </summary>
        public readonly record struct HitStop(float Duration, float TimeScale);

        /// <summary>
        /// 画面を揺らす
        /// </summary>
        public readonly record struct ScreenShake(float Strength, float Duration);

        /// <summary>
        /// 揺れを止めて画面の位置を戻す（バトルが終わると揺れの処理も止まるため）
        /// </summary>
        public readonly record struct StopShake;

        /// <summary>
        /// 掛け合わせが起きた（短い文字と光を出す）
        /// </summary>
        /// <param name="Tone">種類（色を決める）</param>
        /// <param name="Text">出す文字</param>
        /// <param name="Position">起きた位置</param>
        public readonly record struct ShowReaction(MarkTone Tone, string Text, Vector2 Position);

        /// <summary>
        /// 漏電の放電が走った
        /// </summary>
        public readonly record struct ShowDischarge(Vector2 From, Vector2 To);

        /// <summary>
        /// 会心が出た（短い文字と光を出す）
        /// </summary>
        /// <param name="Text">出す文字</param>
        /// <param name="Position">当たった位置</param>
        public readonly record struct ShowCritical(string Text, Vector2 Position);
    }
}

/// <summary>
/// バトル演出状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleEffectsState : LogicBlockState
{
    /// <summary>
    /// 演出中（バトルの間ずっと）
    /// </summary>
    public record Active : BattleEffectsState, IGet<BattleEffectsLogic.Input.Tick>, IGet<BattleEffectsLogic.Input.ShipSunk>
    {
        private AutoValue<bool>.Binding? _sunkBinding;

        // 経過時間と、効果音ごとの最後に鳴らした時刻（OnEnterで初期化する）
        private double _time;
        private readonly Dictionary<SoundKind, double> _lastPlayed = new();
        private readonly Dictionary<WeaponType, double> _lastWeaponSound = new();

        // 照射している武器（銃座番号と種類）
        private readonly Dictionary<int, WeaponType> _beams = new();
        private float _lastHp = float.MaxValue;
        private double _lastHitStop = double.MinValue;
        private double _lastKillStop = double.MinValue;
        private readonly Dictionary<string, double> _lastReaction = new();
        private double _lastCritical = double.MinValue;

        public Active()
        {
            this.OnEnter(() =>
            {
                _time = 0;
                _lastPlayed.Clear();
                _lastWeaponSound.Clear();
                _beams.Clear();
                _lastHp = float.MaxValue;
                _lastHitStop = double.MinValue;
                _lastKillStop = double.MinValue;
                _lastReaction.Clear();
                _lastCritical = double.MinValue;
                IBattleRepo repo = Get<IBattleRepo>();
                repo.EnemyDamaged += OnEnemyDamaged;
                repo.EnemyDestroyed += OnEnemyDestroyed;
                repo.EnemyCrashed += OnEnemyDestroyed;
                repo.SPActivated += OnSpActivated;
                repo.ResearchCardApplied += OnResearchCardApplied;
                repo.ShipHpChanged += OnShipHpChanged;
                repo.GameOverOccurred += OnGameOver;
                repo.BossWarning += OnBossWarning;
                repo.BossDefeated += OnBossDefeated;
                repo.PlayerWeaponFired += OnPlayerWeaponFired;
                repo.PlayerBeamChanged += OnPlayerBeamChanged;
                repo.Status.ReactionTriggered += OnReactionTriggered;
                repo.Status.ControlStarted += OnControlStarted;
                repo.Status.StatusLevelChanged += OnStatusLevelChanged;
                repo.Status.Discharged += OnDischarged;
                repo.CriticalHit += OnCriticalHit;
                repo.BlastRequested += OnBlastRequested;
                _sunkBinding = repo.ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
            });
            this.OnExit(() =>
            {
                IBattleRepo repo = Get<IBattleRepo>();
                repo.EnemyDamaged -= OnEnemyDamaged;
                repo.EnemyCrashed -= OnEnemyDestroyed;
                repo.EnemyDestroyed -= OnEnemyDestroyed;
                repo.SPActivated -= OnSpActivated;
                repo.ResearchCardApplied -= OnResearchCardApplied;
                repo.ShipHpChanged -= OnShipHpChanged;
                repo.BossDefeated -= OnBossDefeated;
                repo.BossWarning -= OnBossWarning;
                repo.GameOverOccurred -= OnGameOver;
                repo.PlayerWeaponFired -= OnPlayerWeaponFired;
                repo.PlayerBeamChanged -= OnPlayerBeamChanged;
                repo.Status.Discharged -= OnDischarged;
                repo.Status.StatusLevelChanged -= OnStatusLevelChanged;
                repo.Status.ControlStarted -= OnControlStarted;
                repo.Status.ReactionTriggered -= OnReactionTriggered;
                repo.CriticalHit -= OnCriticalHit;
                repo.BlastRequested -= OnBlastRequested;
                _sunkBinding?.Dispose();
                _sunkBinding = null;
            });
        }

        public Type On(in BattleEffectsLogic.Input.Tick input)
        {
            _time += input.Delta;
            return ToSelf();
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Input(new BattleEffectsLogic.Input.ShipSunk());
            }
        }

        public Type On(in BattleEffectsLogic.Input.ShipSunk input) => To<Sinking>();

        private void OnEnemyDestroyed(IBaseEnemy enemy)
        {
            // 爆発の大きさは敵船ごとの爆発半径に合わせる。大きな爆発は画面も揺らす
            float radius = enemy.ExplosionRadius;
            float size = BattleEffectsLogic.ExplosionSize(radius);
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.Explosion, enemy.GlobalPosition, size, radius));
            if (size >= BattleEffectsLogic.BIG_EXPLOSION_SIZE)
            {
                Output(new BattleEffectsLogic.Output.ScreenShake(BattleEffectsLogic.BIG_EXPLOSION_SHAKE * size, 0.25f));
            }
            Play(SoundKind.EnemyDestroyed);
            // 撃破は命中より強めに止める（連続撃破で止まりすぎないよう間隔を空ける）
            if (_time - _lastKillStop >= BattleEffectsLogic.KILL_STOP_INTERVAL)
            {
                _lastKillStop = _time;
                _lastHitStop = _time;
                Output(new BattleEffectsLogic.Output.HitStop(BattleEffectsLogic.KILL_STOP_DURATION, BattleEffectsLogic.KILL_STOP_TIME_SCALE));
            }
        }

        private void OnEnemyDamaged(float damage, DamageKind kind)
        {
            if (BattleEffectsLogic.HitSoundFor(kind) is SoundKind sound)
            {
                Play(sound);
            }
            // 命中のたびにごく短く止めて手ごたえを出す（頻発しないよう間隔を空ける。状態異常のダメージでは止めない）
            if (kind != DamageKind.Status && _time - _lastHitStop >= BattleEffectsLogic.HIT_STOP_INTERVAL)
            {
                _lastHitStop = _time;
                Output(new BattleEffectsLogic.Output.HitStop(BattleEffectsLogic.HIT_STOP_DURATION, BattleEffectsLogic.HIT_STOP_TIME_SCALE));
            }
        }

        private void OnSpActivated()
        {
            // 位置は View が SP の発生位置を使う
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.SpBurst, Vector2.Zero));
            Play(SoundKind.SpActivated);
        }

        private void OnResearchCardApplied(ResearchCard card) => Play(SoundKind.CardSelected);

        private void OnShipHpChanged(float current, float max)
        {
            // HP が減ったときだけ鳴らす（修理・回復では鳴らさない）
            // 初回は満タンから減ったものとして扱う
            float previous = _lastHp == float.MaxValue ? max : _lastHp;
            if (current < previous)
            {
                Play(SoundKind.Damaged);
                // 被弾したダメージが大きいほど強く揺らす
                (float strength, float duration) = BattleEffectsLogic.ShakeFor(previous - current);
                Output(new BattleEffectsLogic.Output.ScreenShake(strength, duration));
                Output(new BattleEffectsLogic.Output.PlayEffect(
                    EffectKind.ShipDamaged, Vector2.Zero, strength / BattleEffectsLogic.SHAKE_MAX));
            }
            _lastHp = current;
        }

        private void OnGameOver()
        {
            Play(SoundKind.GameOver);
            _beams.Clear();
            Output(new BattleEffectsLogic.Output.StopAllBeamSounds());
            Output(new BattleEffectsLogic.Output.StopShake());
        }

        private void OnBossWarning() => Get<IAppRepo>().PlayBgm(BgmTrack.Boss);

        private void OnBossDefeated() => Get<IAppRepo>().PlayBgm(Get<IBattleRepo>().Stage.Track);

        private void OnPlayerWeaponFired(WeaponType type) =>
            PlayWeapon(type, WeaponSoundCatalog.Shot(type), BattleEffectsLogic.SHOT_INTERVAL);

        private void OnPlayerBeamChanged(int station, WeaponType type, bool active)
        {
            bool sounding = _beams.ContainsValue(type);
            if (active)
            {
                _beams[station] = type;
                PlayWeapon(type, WeaponSoundCatalog.BeamStart(type), BattleEffectsLogic.BEAM_START_INTERVAL);
            }
            else
            {
                _beams.Remove(station);
            }

            // 同じ種類の武器のどれかが照射している間は、鳴らし続ける
            bool sound = _beams.ContainsValue(type);
            if (sound == sounding)
            {
                return;
            }
            if (sound)
            {
                Output(new BattleEffectsLogic.Output.StartBeamSound(type, WeaponSoundCatalog.BeamLoop(type)));
            }
            else
            {
                Output(new BattleEffectsLogic.Output.StopBeamSound(type));
            }
        }

        /// <summary>
        /// 武器の種類ごとに間隔を空けて、武器の音を鳴らす
        /// </summary>
        private void PlayWeapon(WeaponType type, SoundCue cue, float interval)
        {
            if (_lastWeaponSound.TryGetValue(type, out double last) && _time - last < interval)
            {
                return;
            }
            _lastWeaponSound[type] = _time;
            Output(new BattleEffectsLogic.Output.PlayWeaponSound(cue));
        }

        private void OnCriticalHit(IBaseEnemy enemy)
        {
            // 連射する武器では毎秒何度も起きるので、間隔を空けて出す
            if (_time - _lastCritical < BattleEffectsLogic.CRITICAL_INTERVAL)
            {
                return;
            }
            _lastCritical = _time;
            Output(new BattleEffectsLogic.Output.ShowCritical(BattleEffectsLogic.CRITICAL_TEXT, enemy.GlobalPosition));
        }

        /// <summary>
        /// 掛け合わせが起きた：名前を出し、起爆するものは爆発も見せる
        /// </summary>
        private void OnReactionTriggered(IStatusTarget target, StatusReaction reaction, bool enhanced)
        {
            ShowReaction(TileMark.ToneOf(reaction), StatusReactions.Get(reaction).Name, target.GlobalPosition);
            float radius = reaction switch
            {
                StatusReaction.Deflagration => Get<IBattleRepo>().Status.Config.Reactions.Deflagration.Radius,
                StatusReaction.ThermalShock => BattleEffectsLogic.THERMAL_SHOCK_RADIUS,
                _ => 0f,
            };
            if (radius > 0f)
            {
                Output(new BattleEffectsLogic.Output.PlayEffect(
                    EffectKind.Explosion, target.GlobalPosition, BattleEffectsLogic.ExplosionSize(radius), radius));
                Play(SoundKind.EnemyDestroyed);
            }
        }

        private void OnControlStarted(IStatusTarget target) =>
            ShowReaction(MarkTone.Infection, BattleEffectsLogic.CONFUSED_TEXT, target.GlobalPosition);

        private void OnStatusLevelChanged(IStatusTarget target, StatusElement element, int from, int to, int count)
        {
            if (from < 3 && to == 3)
            {
                Play(SoundKind.StatusPeak);
            }
        }

        private void OnDischarged(Vector2 from, IStatusTarget target) =>
            Output(new BattleEffectsLogic.Output.ShowDischarge(from, target.GlobalPosition));

        /// <summary>
        /// 短い文字を出す（同じものは間隔を空ける）
        /// </summary>
        private void ShowReaction(MarkTone tone, string text, Vector2 position)
        {
            if (_lastReaction.TryGetValue(text, out double last) && _time - last < BattleEffectsLogic.REACTION_INTERVAL)
            {
                return;
            }
            _lastReaction[text] = _time;
            Output(new BattleEffectsLogic.Output.ShowReaction(tone, text, position));
        }

        private void OnBlastRequested(BlastRequest request)
        {
            float size = BattleEffectsLogic.ExplosionSize(request.Radius) * (request.Heavy ? BattleEffectsLogic.HEAVY_BLAST_SCALE : 1f);
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.Explosion, request.Position, size, request.Radius));
            if (request.Heavy)
            {
                Output(new BattleEffectsLogic.Output.ScreenShake(BattleEffectsLogic.HEAVY_BLAST_SHAKE * size, 0.15f));
                Play(SoundKind.EnemyDestroyed);
            }
        }

        /// <summary>
        /// 最小の再生間隔を守って効果音を鳴らす
        /// </summary>
        private void Play(SoundKind kind)
        {
            if (BattleEffectsLogic.MinInterval.TryGetValue(kind, out float interval)
                && _lastPlayed.TryGetValue(kind, out double last)
                && _time - last < interval)
            {
                return;
            }
            _lastPlayed[kind] = _time;
            Output(new BattleEffectsLogic.Output.PlaySound(kind));
        }
    }
    /// <summary>
    /// 船が沈んでいる（船体が爆発を繰り返す。敵や武器の演出はもう出さない）
    /// </summary>
    public record Sinking : BattleEffectsState, IGet<BattleEffectsLogic.Input.Tick>
    {
        private double _untilBurst;

        public Sinking()
        {
            this.OnEnter(() =>
            {
                _untilBurst = 0;
                Get<IBattleRepo>().GameOverOccurred += OnGameOver;
                Get<IAppRepo>().PlayBgm(BgmTrack.None);
                Output(new BattleEffectsLogic.Output.StopAllBeamSounds());
                Output(new BattleEffectsLogic.Output.PlaySound(SoundKind.GameOver));
                Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.ShipDamaged, Vector2.Zero));
                Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.HullBurst, Vector2.Zero, 6f));
                Output(new BattleEffectsLogic.Output.ScreenShake(BattleEffectsLogic.SINK_SHAKE, BattleEffectsLogic.SINK_SHAKE_DURATION));
                Output(new BattleEffectsLogic.Output.HitStop(BattleEffectsLogic.SINK_STOP_DURATION, BattleEffectsLogic.SINK_STOP_TIME_SCALE));
            });
            this.OnExit(() => Get<IBattleRepo>().GameOverOccurred -= OnGameOver);
        }

        public Type On(in BattleEffectsLogic.Input.Tick input)
        {
            _untilBurst -= input.Delta;
            if (_untilBurst > 0)
            {
                return ToSelf();
            }
            _untilBurst += BattleEffectsLogic.HULL_BURST_INTERVAL;
            Vector2 range = BattleEffectsLogic.HullBurstRange;
            var random = Random.Shared;
            var offset = new Vector2(
                ((float)random.NextDouble() * 2f - 1f) * range.X, ((float)random.NextDouble() * 2f - 1f) * range.Y);
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.HullBurst, offset, 1.8f + (float)random.NextDouble() * 2f));
            Output(new BattleEffectsLogic.Output.PlaySound(SoundKind.EnemyDestroyed));
            return ToSelf();
        }

        private void OnGameOver() => Output(new BattleEffectsLogic.Output.StopShake());
    }
}
