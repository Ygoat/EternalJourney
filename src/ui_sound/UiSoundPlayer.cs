namespace EternalJourney.UiSound;

using System.Collections.Generic;
using EternalJourney.Cores.Consts;
using Godot;

/// <summary>
/// UI の操作音（クリック・決定・トグル）
/// シーンに追加されたボタンを見つけて、押したときに音を鳴らす表示部品（ゲームの状態は持たない）
/// </summary>
public partial class UiSoundPlayer : Node
{
    /// <summary>
    /// 通常のボタンのクリック音
    /// </summary>
    [Export]
    public AudioStream? ClickSound { get; set; }

    /// <summary>
    /// 決定ボタンの音
    /// </summary>
    [Export]
    public AudioStream? ConfirmSound { get; set; }

    /// <summary>
    /// トグルを ON にしたときの音
    /// </summary>
    [Export]
    public AudioStream? ToggleOnSound { get; set; }

    /// <summary>
    /// トグルを OFF にしたときの音
    /// </summary>
    [Export]
    public AudioStream? ToggleOffSound { get; set; }

    /// <summary>
    /// 音量（dB）
    /// </summary>
    [Export]
    public float VolumeDb { get; set; } = -6f;

    /// <summary>
    /// 決定音を鳴らすボタンの名前
    /// </summary>
    [Export]
    public string[] ConfirmButtonNames { get; set; } = { "SelectButton", "ConfirmButton", "StartGameButton", "StartButton", "EndButton" };

    private readonly List<AudioStreamPlayer> _voices = new();

    public override void _Ready()
    {
        // 研究中の一時停止でも操作音は鳴らす
        ProcessMode = ProcessModeEnum.Always;
        for (int i = 0; i < 4; i++)
        {
            var voice = new AudioStreamPlayer { VolumeDb = VolumeDb, Bus = AudioBus.SE };
            AddChild(voice);
            _voices.Add(voice);
        }
        GetTree().NodeAdded += OnNodeAdded;
        // 先に読み込まれていたボタンにもつなぐ
        ConnectRecursive(GetTree().Root);
    }

    private void ConnectRecursive(Node node)
    {
        OnNodeAdded(node);
        foreach (Node child in node.GetChildren())
        {
            ConnectRecursive(child);
        }
    }

    /// <summary>
    /// 接続済みの印（プールなどで同じボタンが再追加されても二重に鳴らさない）
    /// </summary>
    private static readonly StringName CONNECTED_META = "ui_sound_connected";

    public override void _ExitTree() => GetTree().NodeAdded -= OnNodeAdded;

    /// <summary>
    /// 追加されたボタンとスライダーに操作音をつなぐ
    /// </summary>
    private void OnNodeAdded(Node node)
    {
        if (node is not (BaseButton or Slider) || node.HasMeta(CONNECTED_META))
        {
            return;
        }
        node.SetMeta(CONNECTED_META, true);
        if (node is Slider slider)
        {
            // 指を離したときに鳴らし、合わせた音量を耳で確かめられるようにする
            slider.DragEnded += _ => Play(ClickSound);
            return;
        }
        var button = (BaseButton)node;
        if (button is OptionButton option)
        {
            option.ItemSelected += _ => Play(ClickSound);
            return;
        }
        // トグルかどうかは押した時点で判定する（ToggleMode は追加後にコードで設定されることがあるため）
        bool confirm = System.Array.IndexOf(ConfirmButtonNames, (string)button.Name) >= 0;
        button.Pressed += () =>
        {
            if (button.ToggleMode)
            {
                Play(button.ButtonPressed ? ToggleOnSound : ToggleOffSound);
            }
            else
            {
                Play(confirm ? ConfirmSound : ClickSound);
            }
        };
    }

    /// <summary>
    /// 空いている再生機で鳴らす
    /// </summary>
    private void Play(AudioStream? stream)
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
}
