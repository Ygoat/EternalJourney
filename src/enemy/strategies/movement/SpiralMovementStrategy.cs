namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 渦巻機の移動戦略。画面の形に合わせた縦長の輪の上を回りながら、少しずつ船へ近づく。
/// 一番内側まで来ても回り続け、時間が来たら輪を広げて去っていく
/// </summary>
public class SpiralMovementStrategy : IMovementStrategy
{
    /// <summary>
    /// 輪の半径（px。輪の大きさが 1 のとき、画面の端に沿う）
    /// </summary>
    private static readonly Vector2 Radii = new(320f, 580f);

    private readonly float _innerSize;

    private readonly float _shrink;

    private readonly float _stay;

    private Vector2 _center;

    /// <param name="innerSize">一番内側の輪の大きさ（1 が画面の端）</param>
    /// <param name="shrink">進んだ距離のうち、近づく向きに使う割合</param>
    /// <param name="stay">去り始めるまでの時間（秒）</param>
    public SpiralMovementStrategy(float innerSize = 0.68f, float shrink = 0.16f, float stay = 24f)
    {
        _innerSize = innerSize;
        _shrink = shrink;
        _stay = stay;
    }

    public void SetFormation(int index, int count, Vector2 shipCenter) => _center = shipCenter;

    public void Initialize(Vector2 targetPosition) { }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        // 輪が円になるように縮めた座標で考える（長さが今の輪の大きさになる）
        Vector2 local = (currentPosition - _center) / Radii;
        Vector2 inward = -(local.Normalized() * Radii).Normalized();
        Vector2 along = (local.Orthogonal() * Radii).Normalized();
        float approach = elapsedTime >= _stay ? -1f : Mathf.Clamp((local.Length() - _innerSize) * 8f, -1f, 1f);
        // 画面の外にいる間はまっすぐ入り、入るほど回る向きを強くする
        float turn = Mathf.Clamp((1.15f - local.Length()) * 8f, 0f, 1f);
        float shrink = Mathf.Lerp(1f, _shrink, turn);
        return ((along * turn) + (inward * approach * shrink)).Normalized() * speed;
    }

    public void Reset() { }
}
