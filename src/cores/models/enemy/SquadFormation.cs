namespace EternalJourney.Cores.Models.Enemy;

using Godot;

/// <summary>
/// 編隊機の隊形。船の前方を大きく往復しながら、くさび形 → 横一列 → 逆くさび形と形を変える。
/// 全員が同じ時間割で動くので、隊の番号と経過時間だけで位置が決まる
/// </summary>
public static class SquadFormation
{
    /// <summary>
    /// 隊の人数
    /// </summary>
    public const int COUNT = 5;

    /// <summary>
    /// 1つの隊形を保つ時間（秒）
    /// </summary>
    public const float HOLD_DURATION = 3.5f;

    /// <summary>
    /// 隊形を変えるのにかける時間（秒）
    /// </summary>
    public const float CHANGE_DURATION = 1f;

    /// <summary>
    /// 隣との横の間隔（px）
    /// </summary>
    private const float SPACING = 46f;

    /// <summary>
    /// くさび形で、1機ごとに下がる距離（px）
    /// </summary>
    private const float STEP_BACK = 30f;

    /// <summary>
    /// 往復の横幅・縦幅（px）と、船の中心からの距離（px）
    /// </summary>
    private const float SWING_X = 200f;

    private const float SWING_Y = 34f;

    private const float FRONT_DISTANCE = 365f;

    /// <summary>
    /// 往復の速さ（ラジアン/秒）
    /// </summary>
    private const float SWING_SPEED = 0.7f;

    /// <summary>
    /// 隊形ごとの、1機ごとに下がる距離の倍率（くさび形・横一列・逆くさび形）
    /// </summary>
    private static readonly float[] Shapes = { 1f, 0f, -1f };

    /// <summary>
    /// 先頭の位置（船の前方を、8の字を描くように往復する）
    /// </summary>
    public static Vector2 LeaderAt(Vector2 shipCenter, float elapsed) => shipCenter + new Vector2(
        SWING_X * Mathf.Sin(elapsed * SWING_SPEED),
        -FRONT_DISTANCE + (SWING_Y * Mathf.Sin(elapsed * SWING_SPEED * 2f)));

    /// <summary>
    /// 隊の中の位置（先頭からのずれ。画面の上が後ろ）。番号順に、左右へ交互に広がる
    /// </summary>
    public static Vector2 SlotAt(int index, float elapsed)
    {
        int rank = (index + 1) / 2;
        float side = index % 2 == 0 ? 1f : -1f;
        return new Vector2(side * rank * SPACING, -rank * STEP_BACK * Depth(elapsed));
    }

    /// <summary>
    /// その時刻の、下がる距離の倍率（隊形の間はなめらかにつなぐ）
    /// </summary>
    private static float Depth(float elapsed)
    {
        float period = HOLD_DURATION + CHANGE_DURATION;
        int shape = (int)(elapsed / period) % Shapes.Length;
        float t = Mathf.Clamp(((elapsed % period) - HOLD_DURATION) / CHANGE_DURATION, 0f, 1f);
        return Mathf.Lerp(Shapes[shape], Shapes[(shape + 1) % Shapes.Length], Mathf.SmoothStep(0f, 1f, t));
    }
}
