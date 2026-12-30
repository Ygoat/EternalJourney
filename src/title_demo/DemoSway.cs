namespace EternalJourney.TitleDemo;

using Godot;

/// <summary>
/// 定位置に着いた機体の、ゆったりした揺れ。止まった位置から少しずつ揺れ始める（着いた瞬間に位置が飛ばない）
/// </summary>
public static class DemoSway
{
    /// <summary>
    /// 揺れが本来の大きさになるまでの時間（秒）
    /// </summary>
    public const float EASE_IN = 2f;

    /// <summary>
    /// 着いてから elapsed 秒後の揺れの大きさの割合（0〜1）
    /// </summary>
    public static float Weight(float elapsed) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp(elapsed / EASE_IN, 0f, 1f));

    /// <summary>
    /// 自機の、定位置からのずれ
    /// </summary>
    public static Vector2 Ship(float elapsed) => Weight(elapsed) *
        new Vector2(Mathf.Sin(elapsed * 0.9f) * 10f, Mathf.Sin(elapsed * 1.7f) * 6f);

    /// <summary>
    /// 敵の、定位置からのずれ（phase は機体ごとのずらし）
    /// </summary>
    public static Vector2 Enemy(float elapsed, float phase) => Weight(elapsed) *
        new Vector2(Mathf.Sin((elapsed * 1.6f) + phase) * 26f, Mathf.Cos((elapsed * 1.2f) + phase) * 16f);
}
