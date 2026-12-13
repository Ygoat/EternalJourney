namespace EternalJourney.BattleEffects.State;

using System;
using System.Collections.Generic;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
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
}

/// <summary>
/// 効果音の種類
/// </summary>
public enum SoundKind
{
    Shot,
    EnemyDestroyed,
    Damaged,
    SpActivated,
    ResearchStarted,
    CardSelected,
    GameOver,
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
    }

    /// <summary>
    /// 効果音ごとの最小の再生間隔（秒）。ない種類は制限しない
    /// </summary>
    public static readonly IReadOnlyDictionary<SoundKind, float> MinInterval = new Dictionary<SoundKind, float>
    {
        [SoundKind.Shot] = 0.1f,
        [SoundKind.EnemyDestroyed] = 0.05f,
        [SoundKind.Damaged] = 0.3f,
    };

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 時間経過（再生間隔の制限に使う）
        /// </summary>
        public readonly record struct Tick(double Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 演出を出す
        /// </summary>
        public readonly record struct PlayEffect(EffectKind Kind, Vector2 Position);

        /// <summary>
        /// 効果音を鳴らす
        /// </summary>
        public readonly record struct PlaySound(SoundKind Kind);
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
    public record Active : BattleEffectsState, IGet<BattleEffectsLogic.Input.Tick>
    {
        // 経過時間と、効果音ごとの最後に鳴らした時刻（OnEnterで初期化する）
        private double _time;
        private readonly Dictionary<SoundKind, double> _lastPlayed = new();
        private float _lastHp = float.MaxValue;

        public Active()
        {
            this.OnEnter(() =>
            {
                _time = 0;
                _lastPlayed.Clear();
                _lastHp = float.MaxValue;
                IBattleRepo repo = Get<IBattleRepo>();
                repo.EnemyDestroyed += OnEnemyDestroyed;
                repo.SPActivated += OnSpActivated;
                repo.ResearchStarted += OnResearchStarted;
                repo.ResearchChanged += OnResearchChanged;
                repo.ShipHpChanged += OnShipHpChanged;
                repo.GameOverOccurred += OnGameOver;
                repo.PlayerWeaponFired += OnPlayerWeaponFired;
            });
            this.OnExit(() =>
            {
                IBattleRepo repo = Get<IBattleRepo>();
                repo.EnemyDestroyed -= OnEnemyDestroyed;
                repo.SPActivated -= OnSpActivated;
                repo.ResearchStarted -= OnResearchStarted;
                repo.ResearchChanged -= OnResearchChanged;
                repo.ShipHpChanged -= OnShipHpChanged;
                repo.GameOverOccurred -= OnGameOver;
                repo.PlayerWeaponFired -= OnPlayerWeaponFired;
            });
        }

        public Type On(in BattleEffectsLogic.Input.Tick input)
        {
            _time += input.Delta;
            return ToSelf();
        }

        private void OnEnemyDestroyed(IBaseEnemy enemy)
        {
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.Explosion, enemy.GlobalPosition));
            Play(SoundKind.EnemyDestroyed);
        }

        private void OnSpActivated()
        {
            // 位置は View が SP の発生位置を使う
            Output(new BattleEffectsLogic.Output.PlayEffect(EffectKind.SpBurst, Vector2.Zero));
            Play(SoundKind.SpActivated);
        }

        private void OnResearchStarted() => Play(SoundKind.ResearchStarted);

        private void OnResearchChanged() => Play(SoundKind.CardSelected);

        private void OnShipHpChanged(float current, float max)
        {
            // HP が減ったときだけ鳴らす（修理・回復では鳴らさない）
            if (current < _lastHp)
            {
                Play(SoundKind.Damaged);
            }
            _lastHp = current;
        }

        private void OnGameOver() => Play(SoundKind.GameOver);

        private void OnPlayerWeaponFired() => Play(SoundKind.Shot);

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
}
