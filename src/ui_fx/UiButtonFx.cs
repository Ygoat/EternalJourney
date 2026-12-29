namespace EternalJourney.UiFx;

using Godot;

/// <summary>
/// すべてのボタンに押したときの光の演出をつなぐ（操作音と同じく、ツリーに追加されたボタンを自動で拾う）
/// </summary>
public partial class UiButtonFx : Node
{
    /// <summary>
    /// 通常のボタンの光の色
    /// </summary>
    [Export]
    public Color NormalColor { get; set; } = new(0.45f, 0.85f, 1f);

    /// <summary>
    /// 決定ボタンの光の色
    /// </summary>
    [Export]
    public Color ConfirmColor { get; set; } = new(1f, 0.85f, 0.4f);

    /// <summary>
    /// 決定ボタンとして強めに光らせるボタンの名前
    /// </summary>
    [Export]
    public string[] ConfirmButtonNames { get; set; } = { "SelectButton", "ConfirmButton", "StartGameButton", "StartButton", "EndButton" };

    /// <summary>
    /// 接続済みの印（プールなどで同じボタンが再追加されても二重に光らせない）
    /// </summary>
    private static readonly StringName CONNECTED_META = "ui_button_fx_connected";

    public override void _Ready()
    {
        // 研究中の一時停止でも光らせる
        ProcessMode = ProcessModeEnum.Always;
        GetTree().NodeAdded += OnNodeAdded;
        // 先に読み込まれていたボタンにもつなぐ
        ConnectRecursive(GetTree().Root);
    }

    public override void _ExitTree() => GetTree().NodeAdded -= OnNodeAdded;

    private void ConnectRecursive(Node node)
    {
        OnNodeAdded(node);
        foreach (Node child in node.GetChildren())
        {
            ConnectRecursive(child);
        }
    }

    private void OnNodeAdded(Node node)
    {
        if (node is not BaseButton button || node.HasMeta(CONNECTED_META))
        {
            return;
        }
        node.SetMeta(CONNECTED_META, true);
        bool confirm = System.Array.IndexOf(ConfirmButtonNames, (string)button.Name) >= 0;
        Vector2? pressPoint = null;
        // 押し始めた位置を覚えておき、そこから波紋を広げる
        button.ButtonDown += () => pressPoint = button.GetLocalMousePosition();
        button.Pressed += () =>
        {
            if (!button.IsVisibleInTree())
            {
                return;
            }
            Vector2 size = button.Size;
            Vector2 point = pressPoint ?? size / 2f;
            pressPoint = null;
            // コードから押された場合などで外れていたら中央から広げる
            if (!new Rect2(Vector2.Zero, size).HasPoint(point))
            {
                point = size / 2f;
            }
            ButtonPressFx.Play(button, point, confirm ? ConfirmColor : NormalColor, confirm);
        };
    }
}
