namespace EternalJourney.UiFx;

using Godot;

/// <summary>
/// ドット絵のアイコンを、ドットを崩さずに大きくする
/// </summary>
public static class PixelIcons
{
    /// <summary>
    /// 整数倍に拡大した絵を作る
    /// </summary>
    /// <param name="path">絵の場所</param>
    /// <param name="scale">倍率（整数だけ。半端な倍率はドットの大きさがそろわない）</param>
    /// <param name="height">仕上がりの高さ（px）。余白を切り落としてから中央に置き、並べたときに高さをそろえる。0 なら元の余白のまま</param>
    public static Texture2D Load(string path, int scale, int height = 0)
    {
        Texture2D texture = GD.Load<Texture2D>(path);
        if (scale <= 1 || texture.GetImage() is not Image image || image.IsEmpty())
        {
            return texture;
        }
        if (image.IsCompressed())
        {
            image.Decompress();
        }
        if (height > 0)
        {
            image = image.GetRegion(image.GetUsedRect());
        }
        image.Resize(image.GetWidth() * scale, image.GetHeight() * scale, Image.Interpolation.Nearest);
        if (height > image.GetHeight())
        {
            var canvas = Image.CreateEmpty(image.GetWidth(), height, false, image.GetFormat());
            canvas.BlitRect(image, new Rect2I(Vector2I.Zero, image.GetSize()), new Vector2I(0, (height - image.GetHeight()) / 2));
            image = canvas;
        }
        return ImageTexture.CreateFromImage(image);
    }
}
