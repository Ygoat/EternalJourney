namespace EternalJourney.Bullet.Standard;

using Godot;

/// <summary>
/// 高速な弾のすり抜け対策。
/// 1フレームで進んだ距離ぶん当たり判定を後ろへ伸ばし、前フレームの位置から今の位置までを覆う。
/// 判定の形を伸ばすだけなので、弾側・当たった側の両方に通常どおり重なりの通知が届く
/// </summary>
public sealed class SweptCollision
{
    private readonly CollisionShape2D _node;

    private readonly Vector2 _basePosition;

    private readonly float _radius;

    private readonly Vector2 _baseSize;

    /// <summary>
    /// 弾の当たり判定（円または長方形）を、伸ばせる形に置き換える
    /// </summary>
    /// <param name="node">弾の当たり判定</param>
    public SweptCollision(CollisionShape2D node)
    {
        _node = node;
        _basePosition = node.Position;
        switch (node.Shape)
        {
            case CircleShape2D circle:
                // 円は進行方向（ローカル X）に伸びるカプセルにする（カプセルの軸は Y なので 90 度回す）
                _radius = circle.Radius;
                node.Shape = new CapsuleShape2D { Radius = _radius, Height = _radius * 2f };
                node.Rotation = Mathf.Pi / 2f;
                break;
            case RectangleShape2D rectangle:
                // 弾ごとに伸ばすため、共有のリソースを複製する
                _baseSize = rectangle.Size;
                node.Shape = new RectangleShape2D { Size = _baseSize };
                break;
        }
    }

    /// <summary>
    /// 1フレームで進んだ距離（弾のローカル座標）に合わせて判定を伸ばす
    /// </summary>
    /// <param name="localStep">進んだ距離。0 なら元の大きさ</param>
    public void Update(float localStep)
    {
        float step = Mathf.Max(0f, localStep);
        _node.Position = _basePosition - new Vector2(step / 2f, 0f);
        // 形は CollisionShape2D が持っている（ここで参照を抱えない）
        switch (_node.Shape)
        {
            case CapsuleShape2D capsule:
                capsule.Height = _radius * 2f + step;
                break;
            case RectangleShape2D rectangle:
                rectangle.Size = new Vector2(_baseSize.X + step, _baseSize.Y);
                break;
        }
    }
}
