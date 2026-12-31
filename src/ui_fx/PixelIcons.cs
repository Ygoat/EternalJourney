namespace EternalJourney.UiFx;

using Godot;

/// <summary>
/// ドット絵のアイコンを、ドットを崩さずに大きくする
/// </summary>
public static class PixelIcons
{
    /// <summary>
    /// ドットの大きさをそろえたまま拡大した絵を作る
    /// </summary>
    /// <param name="path">絵の場所</param>
    /// <param name="scale">倍率（絵の1ドットは 2px なので、0.5 刻み。ほかの倍率はドットの大きさがそろわない）</param>
    /// <param name="height">仕上がりの高さ（px）。余白を切り落としてから中央に置き、並べたときに高さをそろえる。0 なら元の余白のまま</param>
    public static Texture2D Load(string path, float scale, int height = 0)
    {
        Texture2D texture = GD.Load<Texture2D>(path);
        if (scale <= 1f || texture.GetImage() is not Image original || original.IsEmpty())
        {
            return texture;
        }
        // GetImage が返す絵は、元の絵と共有されていることがある。直接大きくすると、呼ぶたびに元の絵まで大きくなるので、必ず写しを使う
        using var image = (Image)original.Duplicate();
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        if (height <= 0)
        {
            return Enlarge(image, scale);
        }
        using Image trimmed = image.GetRegion(image.GetUsedRect());
        if (height <= trimmed.GetHeight() * scale)
        {
            return Enlarge(trimmed, scale);
        }
        Resize(trimmed, scale);
        using var canvas = Image.CreateEmpty(trimmed.GetWidth(), height, false, trimmed.GetFormat());
        canvas.BlitRect(trimmed, new Rect2I(Vector2I.Zero, trimmed.GetSize()), new Vector2I(0, (height - trimmed.GetHeight()) / 2));
        return ImageTexture.CreateFromImage(canvas);
    }

    private static ImageTexture Enlarge(Image image, float scale)
    {
        Resize(image, scale);
        return ImageTexture.CreateFromImage(image);
    }

    private static void Resize(Image image, float scale) => image.Resize(
        Mathf.RoundToInt(image.GetWidth() * scale), Mathf.RoundToInt(image.GetHeight() * scale), Image.Interpolation.Nearest);
}
