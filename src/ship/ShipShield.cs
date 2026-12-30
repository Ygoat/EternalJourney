namespace EternalJourney.Ship;

using Godot;

/// <summary>
/// 船のシールドの表示。敵の弾が当たると、当たった場所から船の輪郭に沿って青い光が走る。
/// 絵は船体と同じもの（形は shield_rim.gdshader が輪郭を取り出して作る）
/// </summary>
public partial class ShipShield : Sprite2D
{
    /// <summary>
    /// 同時に光らせる場所の数（シェーダーの MAX_HITS と同じ）
    /// </summary>
    private const int MAX_HITS = 6;

    /// <summary>
    /// 光が消えるまでの時間（秒）
    /// </summary>
    private const float FADE_DURATION = 0.55f;

    /// <summary>
    /// この距離より近い場所に続けて当たったら、同じ光を強め直す（ドット）
    /// </summary>
    private const float MERGE_DISTANCE = 14f;

    private const string SHADER = "res://assets/pixel/fx/shield_rim.gdshader";

    /// <summary>
    /// 当たった場所（xy は絵の左上からのドット、z は光の強さ）
    /// </summary>
    private readonly Vector3[] _hits = new Vector3[MAX_HITS];

    private ShaderMaterial _material = default!;

    public override void _Ready()
    {
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(SHADER) };
        Material = _material;
        Visible = false;
        SetProcess(false);
    }

    /// <summary>
    /// 当たった場所を光らせる
    /// </summary>
    public void Strike(Vector2 globalPosition)
    {
        if (Texture == null)
        {
            return;
        }
        Vector2 dot = ToLocal(globalPosition) + (Texture.GetSize() / 2f);
        int slot = 0;
        for (int i = 0; i < MAX_HITS; i++)
        {
            bool near = _hits[i].Z > 0f && dot.DistanceTo(new Vector2(_hits[i].X, _hits[i].Y)) < MERGE_DISTANCE;
            if (near)
            {
                slot = i;
                break;
            }
            // 近い光がなければ、いちばん弱まった光を使う
            if (_hits[i].Z < _hits[slot].Z)
            {
                slot = i;
            }
        }
        _hits[slot] = new Vector3(dot.X, dot.Y, 1f);
        Visible = true;
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        bool lit = false;
        for (int i = 0; i < MAX_HITS; i++)
        {
            _hits[i].Z = Mathf.Max(0f, _hits[i].Z - ((float)delta / FADE_DURATION));
            lit |= _hits[i].Z > 0f;
        }
        _material.SetShaderParameter("hits", _hits);
        if (!lit)
        {
            Visible = false;
            SetProcess(false);
        }
    }
}
