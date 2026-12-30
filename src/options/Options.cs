namespace EternalJourney.Options;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Options.State;
using Godot;

/// <summary>
/// オプション画面のインターフェース
/// </summary>
public interface IOptions : IControl
{
}

/// <summary>
/// タイトルに重ねて出すオプション画面
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Options : Control, IOptions
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IOptionsLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 設定の面
    /// </summary>
    [Node]
    public IPanelContainer Panel { get; set; } = default!;

    [Node]
    public IButton CloseButton { get; set; } = default!;

    /// <summary>
    /// データ消去ボタン
    /// </summary>
    [Node]
    public IButton EraseButton { get; set; } = default!;

    /// <summary>
    /// 知らせの文
    /// </summary>
    [Node]
    public ILabel NoticeLabel { get; set; } = default!;

    /// <summary>
    /// 消去の確認の面
    /// </summary>
    [Node]
    public IPanelContainer ConfirmPanel { get; set; } = default!;

    [Node]
    public ILabel QuestionLabel { get; set; } = default!;

    [Node]
    public ILabel DetailLabel { get; set; } = default!;

    /// <summary>
    /// 確認の2つのボタンを並べる所
    /// </summary>
    [Node]
    public HBoxContainer Answers { get; set; } = default!;

    [Node]
    public Button YesButton { get; set; } = default!;

    [Node]
    public Button NoButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        Logic = new OptionsLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in OptionsLogic.Output.VisibilityChanged output) => Visible = output.Visible)
            .OnOutput((in OptionsLogic.Output.PromptChanged output) => ShowPrompt(output.Prompt))
            .OnOutput((in OptionsLogic.Output.NoticeChanged output) =>
            {
                NoticeLabel.Text = output.Text;
                NoticeLabel.Visible = output.Text.Length > 0;
            });
        CloseButton.Pressed += OnClosePressed;
        EraseButton.Pressed += OnErasePressed;
        YesButton.Pressed += OnYesPressed;
        NoButton.Pressed += OnNoPressed;
        Logic.Start<OptionsState.Closed>();
    }

    private void ShowPrompt(OptionsLogic.ErasePrompt? prompt)
    {
        Panel.Visible = prompt is null;
        ConfirmPanel.Visible = prompt is not null;
        if (prompt is null)
        {
            return;
        }
        QuestionLabel.Text = prompt.Question;
        DetailLabel.Text = prompt.Detail;
        YesButton.Text = prompt.YesText;
        NoButton.Text = prompt.NoText;
        Answers.MoveChild(prompt.YesFirst ? YesButton : NoButton, 0);
    }

    private void OnErasePressed() => Logic.Input(new OptionsLogic.Input.ErasePressed());

    private void OnYesPressed() => Logic.Input(new OptionsLogic.Input.Confirmed());

    private void OnNoPressed() => Logic.Input(new OptionsLogic.Input.Cancelled());

    private void OnClosePressed() => Logic.Input(new OptionsLogic.Input.ClosePressed());

    public void OnExitTree()
    {
        CloseButton.Pressed -= OnClosePressed;
        EraseButton.Pressed -= OnErasePressed;
        YesButton.Pressed -= OnYesPressed;
        NoButton.Pressed -= OnNoPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
