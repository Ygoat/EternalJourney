namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 弾の今の動き（移動の計算に使う）
/// </summary>
/// <param name="Position">現在位置</param>
/// <param name="Direction">進む向き</param>
/// <param name="Speed">速さ（px/フレーム）</param>
/// <param name="ElapsedTime">撃ってからの時間（秒）</param>
/// <param name="Delta">前のフレームからの時間（秒）</param>
/// <param name="Origin">撃った場所</param>
/// <param name="Target">狙う敵の位置（いなければ null）</param>
public readonly record struct BulletMotion(
    Vector2 Position,
    Vector2 Direction,
    float Speed,
    float ElapsedTime = 0f,
    float Delta = 1f / 60f,
    Vector2 Origin = default,
    Vector2? Target = null);

/// <summary>
/// 次の1フレームの動き
/// </summary>
/// <param name="Delta">移動差分</param>
/// <param name="Direction">次の進む向き</param>
/// <param name="Finished">飛び終わったか（ブーメランが手元に戻ったときなど）</param>
public readonly record struct BulletStep(Vector2 Delta, Vector2 Direction, bool Finished = false);

/// <summary>
/// 弾丸移動戦略インターフェース
/// </summary>
public interface IBulletMovementStrategy
{
    /// <summary>
    /// 狙う敵の位置を使うか（使わない弾では敵を探さない）
    /// </summary>
    bool NeedsTarget { get; }

    /// <summary>
    /// 次の1フレームの動きを計算する
    /// </summary>
    BulletStep Move(in BulletMotion motion);
}
