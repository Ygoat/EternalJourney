namespace EternalJourney.Options.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 音量の種類
/// </summary>
public enum VolumeKind
{
    /// <summary>
    /// 全体
    /// </summary>
    Master,

    /// <summary>
    /// 曲
    /// </summary>
    Bgm,

    /// <summary>
    /// 効果音
    /// </summary>
    Se,
}

/// <summary>
/// 設定の中身のロジックインターフェース
/// </summary>
public interface IOptionsPanelLogic : ILogicBlock;

/// <summary>
/// 設定の中身（音量・Auto モードの方針・自動クイック強化・画面の大きさ）のロジック。タイトルのオプションとバトルメニューで同じものを使う
/// </summary>
[Meta]
public partial class OptionsPanelLogic : LogicBlock, IOptionsPanelLogic
{
    public OptionsPanelLogic()
    {
        // ステートを事前確保
        Set(new OptionsPanelState.Active());
    }

    /// <summary>
    /// 音量の表示（例: 80%）
    /// </summary>
    public static string VolumeText(float volume) => $"{MathF.Round(volume * 100f):0}%";

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 表示された（ほかの場所で変わった設定を読み直す）
        /// </summary>
        /// <param name="UsableWidth">モニターの使える幅（px）</param>
        /// <param name="UsableHeight">モニターの使える高さ（px）</param>
        public readonly record struct Shown(int UsableWidth, int UsableHeight);

        /// <summary>
        /// 画面の大きさの選択
        /// </summary>
        public readonly record struct WindowSizeSelected(WindowSize Size);

        /// <summary>
        /// 音量スライダーの変更
        /// </summary>
        public readonly record struct VolumeChanged(VolumeKind Kind, float Volume);

        /// <summary>
        /// Auto モードの方針の選択
        /// </summary>
        public readonly record struct PolicySelected(ResearchPolicy Policy);

        /// <summary>
        /// 自動クイック強化の切り替え
        /// </summary>
        public readonly record struct AutoUpgradeSelected(bool Enabled);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 音量の表示
        /// </summary>
        /// <param name="Kind">種類</param>
        /// <param name="Volume">音量（0〜1）</param>
        /// <param name="Text">音量の表示</param>
        public readonly record struct VolumeShown(VolumeKind Kind, float Volume, string Text);

        /// <summary>
        /// Auto モードの方針の表示
        /// </summary>
        public readonly record struct PolicyShown(ResearchPolicy Policy);

        /// <summary>
        /// 自動クイック強化の表示
        /// </summary>
        public readonly record struct AutoUpgradeShown(bool Enabled);

        /// <summary>
        /// 画面の大きさの表示
        /// </summary>
        /// <param name="Size">選んでいる大きさ</param>
        /// <param name="Text">選んでいる大きさの文字</param>
        /// <param name="Available">大きさごとに、モニターに収まって選べるか（WindowSize の順）</param>
        public readonly record struct WindowSizeShown(WindowSize Size, string Text, IReadOnlyList<bool> Available);
    }
}

/// <summary>
/// 設定の中身の状態定義
/// </summary>
[StateDiagram]
public abstract partial record OptionsPanelState : LogicBlockState
{
    /// <summary>
    /// 操作を受け付ける
    /// </summary>
    public record Active : OptionsPanelState,
        IGet<OptionsPanelLogic.Input.Shown>,
        IGet<OptionsPanelLogic.Input.VolumeChanged>,
        IGet<OptionsPanelLogic.Input.PolicySelected>,
        IGet<OptionsPanelLogic.Input.AutoUpgradeSelected>,
        IGet<OptionsPanelLogic.Input.WindowSizeSelected>
    {
        private readonly List<AutoValue<float>.Binding> _bindings = new();

        private AutoValue<WindowSize>.Binding? _windowSizeBinding;

        /// <summary>
        /// モニターの使える広さ（まだ分からない間は、どの大きさも選べる）
        /// </summary>
        private (int Width, int Height) _usable;

        public Active()
        {
            this.OnEnter(() =>
            {
                IAppRepo repo = Get<IAppRepo>();
                Watch(VolumeKind.Master, repo.MasterVolume);
                Watch(VolumeKind.Bgm, repo.BgmVolume);
                Watch(VolumeKind.Se, repo.SeVolume);
                NotifyPolicy();
                NotifyAutoUpgrade();
                _usable = (int.MaxValue, int.MaxValue);
                _windowSizeBinding = repo.WindowSize.Bind();
                _windowSizeBinding.OnValue(NotifyWindowSize);
            });
            this.OnExit(() =>
            {
                _windowSizeBinding?.Dispose();
                _windowSizeBinding = null;
                _bindings.ForEach(binding => binding.Dispose());
                _bindings.Clear();
            });
        }

        private void Watch(VolumeKind kind, IAutoValue<float> value)
        {
            AutoValue<float>.Binding binding = value.Bind();
            binding.OnValue(volume => Output(
                new OptionsPanelLogic.Output.VolumeShown(kind, volume, OptionsPanelLogic.VolumeText(volume))));
            _bindings.Add(binding);
        }

        private void NotifyPolicy() =>
            Output(new OptionsPanelLogic.Output.PolicyShown(Get<ISaveRepo>().Settings.ResearchPolicy));

        private void NotifyAutoUpgrade() =>
            Output(new OptionsPanelLogic.Output.AutoUpgradeShown(Get<ISaveRepo>().Settings.AutoQuickUpgrade));

        private void NotifyWindowSize(WindowSize size) => Output(new OptionsPanelLogic.Output.WindowSizeShown(
            size, WindowSizes.Get(size).Text, WindowSizes.All.Select(def => def.Fits(_usable.Width, _usable.Height)).ToArray()));

        public Type On(in OptionsPanelLogic.Input.WindowSizeSelected input)
        {
            Get<IAppRepo>().SetWindowSize(input.Size);
            // 同じ大きさを押し直したときも、押された見た目を元に戻す
            NotifyWindowSize(input.Size);
            return ToSelf();
        }

        public Type On(in OptionsPanelLogic.Input.Shown input)
        {
            _usable = (input.UsableWidth, input.UsableHeight);
            NotifyPolicy();
            NotifyAutoUpgrade();
            NotifyWindowSize(Get<IAppRepo>().WindowSize.Value);
            return ToSelf();
        }

        public Type On(in OptionsPanelLogic.Input.VolumeChanged input)
        {
            IAppRepo repo = Get<IAppRepo>();
            switch (input.Kind)
            {
                case VolumeKind.Master:
                    repo.SetMasterVolume(input.Volume);
                    break;
                case VolumeKind.Bgm:
                    repo.SetBgmVolume(input.Volume);
                    break;
                default:
                    repo.SetSeVolume(input.Volume);
                    break;
            }
            return ToSelf();
        }

        public Type On(in OptionsPanelLogic.Input.PolicySelected input)
        {
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetSettings(saveRepo.Settings with { ResearchPolicy = input.Policy });
            NotifyPolicy();
            return ToSelf();
        }

        public Type On(in OptionsPanelLogic.Input.AutoUpgradeSelected input)
        {
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetSettings(saveRepo.Settings with { AutoQuickUpgrade = input.Enabled });
            // 同じ方を押し直したときも、押された見た目を元に戻す
            NotifyAutoUpgrade();
            return ToSelf();
        }
    }
}
