namespace EternalJourney.BuildEditor;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.BuildEditor.State;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Game.Domain;
using EternalJourney.Navigator;
using Godot;

/// <summary>
/// ビルドの編成画面のインターフェース
/// </summary>
public interface IBuildEditor : IControl, IProvide<IGameRepo>
{
}

/// <summary>
/// ビルドの編成画面。出撃のときと同じ選択画面を、開いている間だけ作って順に見せる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BuildEditor : Control, IBuildEditor
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBuildEditorLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 選択画面をまとめたシーン（子の名前は BuildStep と同じ。案内役は NavigatorGuide）
    /// </summary>
    [Export]
    public PackedScene ScreensScene { get; set; } = default!;
    #endregion Exports

    #region Provisions
    /// <summary>
    /// 選択画面が読み書きする、編成中の構成（出撃中のゲームのものとは別）
    /// </summary>
    public IGameRepo GameRepo { get; set; } = default!;

    IGameRepo IProvide<IGameRepo>.Value() => GameRepo;
    #endregion Provisions

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());
    #endregion Dependencies

    /// <summary>
    /// 選択画面を出している間の案内
    /// </summary>
    private static readonly Dictionary<BuildStep, NavigatorGuidance> _guidance = new()
    {
        [BuildStep.Stage] = NavigatorGuidance.Stage,
        [BuildStep.Weapon] = NavigatorGuidance.Weapon,
        [BuildStep.Skill] = NavigatorGuidance.Skill,
        [BuildStep.SpSkill] = NavigatorGuidance.SpSkill,
        [BuildStep.Crew] = NavigatorGuidance.Crew,
    };

    private Node? _screens;

    public void Setup()
    {
        GameRepo = new GameRepo();
        Logic = new BuildEditorLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);
        Logic.Set(GameRepo);
        Binding
            .OnOutput((in BuildEditorLogic.Output.Opened _) =>
            {
                _screens = ScreensScene.Instantiate();
                AddChild(_screens);
                Show();
            })
            .OnOutput((in BuildEditorLogic.Output.StepShown output) => ShowStep(output.Step))
            .OnOutput((in BuildEditorLogic.Output.Closed _) =>
            {
                Hide();
                _screens?.QueueFree();
                _screens = null;
            });
        this.Provide();
        Logic.Start<BuildEditorState.Closed>();
    }

    private void ShowStep(BuildStep step)
    {
        foreach (BuildStep other in Enum.GetValues<BuildStep>())
        {
            _screens!.GetNode<CanvasItem>(other.ToString()).Visible = other == step;
        }
        _screens!.GetNode<NavigatorGuide>(nameof(NavigatorGuide)).Guide(_guidance[step]);
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
        GameRepo.Dispose();
    }
}
