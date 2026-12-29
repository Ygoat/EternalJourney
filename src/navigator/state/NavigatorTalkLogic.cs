namespace EternalJourney.Navigator.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 指揮官用AIの戦闘中の通信ロジックインターフェース
/// </summary>
public interface INavigatorTalkLogic : ILogicBlock;

/// <summary>
/// 指揮官用AIの戦闘中の通信ロジック。戦闘の節目に一言だけ話す
/// </summary>
[Meta]
public partial class NavigatorTalkLogic : LogicBlock, INavigatorTalkLogic
{
    /// <summary>
    /// 出しておく時間（秒）
    /// </summary>
    public const float SHOW_TIME = 4f;

    /// <summary>
    /// 話し始めてから、次に話せるまでの時間（秒）
    /// </summary>
    public const float MIN_INTERVAL = 12f;

    /// <summary>
    /// 同じきっかけで、もう一度話すまでの時間（秒）
    /// </summary>
    public const float SAME_CUE_INTERVAL = 60f;

    /// <summary>
    /// 残り耐久が少ないとみなす割合
    /// </summary>
    public const float HULL_LOW_RATE = 0.3f;

    public NavigatorTalkLogic()
    {
        // ステートを事前確保
        Set(new NavigatorTalkState.Quiet());
        Set(new NavigatorTalkState.Talking());
        Set(new NavigatorTalkState.Resting());
        Set(new Memory());
    }

    /// <summary>
    /// これまでに話したことの覚え書き（ステートをまたいで使う）
    /// </summary>
    public sealed class Memory
    {
        /// <summary>
        /// 戦闘の経過時間（秒）
        /// </summary>
        public float Now { get; set; }

        /// <summary>
        /// きっかけごとの、最後に話した時刻
        /// </summary>
        public Dictionary<NavigatorCue, float> SpokenAt { get; } = new();

        /// <summary>
        /// 最後に話した言葉（続けて同じことを言わないようにする）
        /// </summary>
        public string LastLine { get; set; } = "";

        public bool CanSpeak(NavigatorCue cue) =>
            !SpokenAt.TryGetValue(cue, out float at) || Now - at >= SAME_CUE_INTERVAL;
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 話すきっかけがあった
        /// </summary>
        public readonly record struct Cued(NavigatorCue Cue);

        /// <summary>
        /// 時間経過（戦闘が止まっている間は進まない）
        /// </summary>
        public readonly record struct Tick(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// ひとことを出す
        /// </summary>
        /// <param name="Name">名前</param>
        /// <param name="Line">言葉</param>
        public readonly record struct Spoken(string Name, string Line);

        /// <summary>
        /// ひとことを消す
        /// </summary>
        public readonly record struct Finished;
    }
}

/// <summary>
/// 指揮官用AIの戦闘中の通信の状態定義
/// </summary>
[StateDiagram]
public abstract partial record NavigatorTalkState : LogicBlockState
{
    protected NavigatorTalkLogic.Memory Memory => Get<NavigatorTalkLogic.Memory>();

    /// <summary>
    /// 静かにしている（きっかけを待つ）
    /// </summary>
    public record Quiet : NavigatorTalkState, IGet<NavigatorTalkLogic.Input.Cued>, IGet<NavigatorTalkLogic.Input.Tick>
    {
        public Quiet()
        {
            this.OnEnter(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.ShipArrived += OnShipArrived;
                battleRepo.BossWarning += OnBossWarning;
                battleRepo.BossDefeated += OnBossDefeated;
                battleRepo.SPActivated += OnSpActivated;
                battleRepo.ShipHpChanged += OnShipHpChanged;
                battleRepo.ResearchCardApplied += OnResearchCardApplied;
            });
            this.OnExit(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.ShipArrived -= OnShipArrived;
                battleRepo.BossWarning -= OnBossWarning;
                battleRepo.BossDefeated -= OnBossDefeated;
                battleRepo.SPActivated -= OnSpActivated;
                battleRepo.ShipHpChanged -= OnShipHpChanged;
                battleRepo.ResearchCardApplied -= OnResearchCardApplied;
            });
        }

        private void OnShipArrived() => Cue(NavigatorCue.BattleStarted);

        private void OnBossWarning() => Cue(NavigatorCue.BossWarning);

        private void OnBossDefeated() => Cue(NavigatorCue.BossDefeated);

        private void OnSpActivated() => Cue(NavigatorCue.SpActivated);

        private void OnShipHpChanged(float current, float max)
        {
            // 0 は撃墜。もう話す場面ではない
            if (current > 0f && current < max * NavigatorTalkLogic.HULL_LOW_RATE)
            {
                Cue(NavigatorCue.HullLow);
            }
        }

        private void OnResearchCardApplied(ResearchCard card)
        {
            if (card.Rarity >= ResearchRarity.Legendary)
            {
                Cue(NavigatorCue.RareCard);
            }
        }

        private void Cue(NavigatorCue cue) => Input(new NavigatorTalkLogic.Input.Cued(cue));

        public Type On(in NavigatorTalkLogic.Input.Tick input)
        {
            Memory.Now += input.Delta;
            return ToSelf();
        }

        public Type On(in NavigatorTalkLogic.Input.Cued input)
        {
            if (!Memory.CanSpeak(input.Cue))
            {
                return ToSelf();
            }
            string[] lines = NavigatorCatalog.Lines(input.Cue).Where(line => line != Memory.LastLine).ToArray();
            string line = lines[Get<Random>().Next(lines.Length)];
            Memory.SpokenAt[input.Cue] = Memory.Now;
            Memory.LastLine = line;
            Output(new NavigatorTalkLogic.Output.Spoken(NavigatorCatalog.NAME, line));
            return To<Talking>();
        }
    }

    /// <summary>
    /// 話している
    /// </summary>
    public record Talking : NavigatorTalkState, IGet<NavigatorTalkLogic.Input.Tick>
    {
        /// <summary>
        /// 残り時間（OnEnterで初期化する）
        /// </summary>
        private float _left;

        public Talking()
        {
            this.OnEnter(() => _left = NavigatorTalkLogic.SHOW_TIME);
            this.OnExit(() => Output(new NavigatorTalkLogic.Output.Finished()));
        }

        public Type On(in NavigatorTalkLogic.Input.Tick input)
        {
            Memory.Now += input.Delta;
            _left -= input.Delta;
            return _left > 0f ? ToSelf() : To<Resting>();
        }
    }

    /// <summary>
    /// 話し終えて、しばらく黙っている
    /// </summary>
    public record Resting : NavigatorTalkState, IGet<NavigatorTalkLogic.Input.Tick>
    {
        /// <summary>
        /// 残り時間（OnEnterで初期化する）
        /// </summary>
        private float _left;

        public Resting()
        {
            this.OnEnter(() => _left = NavigatorTalkLogic.MIN_INTERVAL - NavigatorTalkLogic.SHOW_TIME);
        }

        public Type On(in NavigatorTalkLogic.Input.Tick input)
        {
            Memory.Now += input.Delta;
            _left -= input.Delta;
            return _left > 0f ? ToSelf() : To<Quiet>();
        }
    }
}
