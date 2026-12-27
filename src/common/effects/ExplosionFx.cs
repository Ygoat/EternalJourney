namespace EternalJourney.Common.Effects;

using Godot;

/// <summary>
/// 爆発の見た目に使うテクスチャ一式
/// </summary>
/// <param name="Smoke">煙</param>
/// <param name="Fire">火球</param>
/// <param name="Spark">火花</param>
/// <param name="Flash">閃光</param>
public readonly record struct ExplosionTextures(Texture2D? Smoke, Texture2D? Fire, Texture2D? Spark, Texture2D? Flash);

/// <summary>
/// 爆発（煙・火球・火花・閃光）を出す表示部品。バトルとタイトルのデモで共通に使う（ゲームの状態は持たない）
/// </summary>
public static class ExplosionFx
{
    /// <summary>
    /// 爆発を出す
    /// </summary>
    /// <param name="parent">演出を置く親</param>
    /// <param name="globalPosition">位置</param>
    /// <param name="textures">テクスチャ一式</param>
    /// <param name="size">大きさの倍率</param>
    public static void Spawn(Node parent, Vector2 globalPosition, ExplosionTextures textures, float size = 1f)
    {
        // 煙: ゆっくり広がりながら薄れる
        Sprite2D smoke = SpawnSprite(parent, textures.Smoke, globalPosition, 0.06f * size, new Color(0.35f, 0.33f, 0.32f, 0.7f));
        Tween smokeTween = smoke.CreateTween().SetParallel();
        smokeTween.TweenProperty(smoke, "scale", Vector2.One * 0.16f * size, 0.9).SetEase(Tween.EaseType.Out);
        smokeTween.TweenProperty(smoke, "modulate:a", 0f, 0.9);
        smokeTween.Chain().TweenCallback(Callable.From(smoke.QueueFree));

        // 火球: 揺らぎながら回転し、橙から暗い赤に変わって消える
        Sprite2D fire = SpawnSprite(parent, textures.Fire, globalPosition, 0.04f * size, new Color(1f, 0.75f, 0.3f, 1f));
        fire.Rotation = (float)GD.RandRange(0, Mathf.Tau);
        fire.AddChild(new SpriteFlicker { Speed = 24f, BrightnessMin = 0.8f, BrightnessMax = 1.4f, ScaleJitter = 0f, RotationSpeed = 3f });
        Tween fireTween = fire.CreateTween().SetParallel();
        fireTween.TweenProperty(fire, "scale", Vector2.One * 0.11f * size, 0.35).SetEase(Tween.EaseType.Out);
        fireTween.TweenProperty(fire, "modulate", new Color(0.8f, 0.2f, 0.05f, 0f), 0.45);
        fireTween.Chain().TweenCallback(Callable.From(fire.QueueFree));

        var sparks = new CpuParticles2D
        {
            Material = PixelFx.Add,
            Texture = textures.Spark,
            OneShot = true,
            Explosiveness = 1f,
            Amount = 12,
            Lifetime = 0.5f,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 60f * size,
            InitialVelocityMax = 170f * size,
            ScaleAmountMin = 0.04f * size,
            ScaleAmountMax = 0.09f * size,
            Color = new Color(1f, 0.75f, 0.3f),
            ColorRamp = FadeOut(),
            Emitting = true,
        };
        parent.AddChild(sparks);
        sparks.GlobalPosition = globalPosition;

        // 閃光: 激しく明滅しながら広がって消える
        Sprite2D flash = SpawnSprite(parent, textures.Flash, globalPosition, 0.05f * size, new Color(1f, 0.85f, 0.5f, 0.9f));
        flash.AddChild(new SpriteFlicker { Speed = 40f, BrightnessMin = 0.5f, BrightnessMax = 1.5f, ScaleJitter = 0f });
        Tween tween = flash.CreateTween().SetParallel();
        tween.TweenProperty(flash, "scale", Vector2.One * 0.18f * size, 0.25);
        tween.TweenProperty(flash, "modulate:a", 0f, 0.25);
        tween.Chain().TweenCallback(Callable.From(flash.QueueFree));

        // 破片: 細い光の筋が勢いよく飛び散る
        SparkBurst.Spawn(parent, globalPosition, new Color(1f, 0.7f, 0.3f),
            count: 8 + (int)(6 * size), speed: 320f * size, lifetime: 0.45f, width: 2.5f, flashRadius: 18f * size);

        // 一時停止中は止まり、再開後に消える
        parent.GetTree().CreateTimer(1.0, processAlways: false).Timeout += sparks.QueueFree;
    }

    private static Sprite2D SpawnSprite(Node parent, Texture2D? texture, Vector2 globalPosition, float scale, Color color)
    {
        var sprite = new Sprite2D
        {
            Texture = texture,
            Material = PixelFx.Mix,
            Scale = Vector2.One * scale,
            Modulate = color,
        };
        parent.AddChild(sprite);
        sprite.GlobalPosition = globalPosition;
        return sprite;
    }

    private static Gradient FadeOut()
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1f, 1f, 1f, 0f));
        return gradient;
    }
}
