using SkiaSharp;

/// <summary>
/// Photos and logos on cards: PNG or JPEG only (no SVG, which can carry script). Every upload is decoded and
/// re-encoded, which resizes it and strips anything hidden in the file; the original bytes are never stored.
/// </summary>
public static class CardImages
{
    public const int MaxBytes = QrService.MaxLogoBytes;
    public const int MaxPhotoSide = 600;
    public const int MaxLogoSide = 400;

    private static SKEncodedOrigin EncodedOrigin(byte[] bytes)
    {
        using var codec = SKCodec.Create(new SKMemoryStream(bytes));
        return codec?.EncodedOrigin ?? SKEncodedOrigin.TopLeft;
    }

    private static SKBitmap Upright(SKBitmap src, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default) return src.Copy();
        float w = src.Width, h = src.Height;
        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var m = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        var result = new SKBitmap(swap ? src.Height : src.Width, swap ? src.Width : src.Height, src.ColorType, src.AlphaType);
        using var canvas = new SKCanvas(result);
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(m);
        canvas.DrawBitmap(src, 0, 0);
        return result;
    }

    public record Processed(byte[] Bytes, string ContentType);

    /// <summary>Returns the cleaned image, or a plain-language error that names the field.</summary>
    public static (Processed? Image, string? Error) Process(string field, byte[] bytes, int maxSide)
    {
        if (bytes.Length > MaxBytes) return (null, $"The {field} must be 1 MB or smaller.");

        var isPng = bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
        var isJpeg = bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        if (!isPng && !isJpeg) return (null, $"The {field} must be a PNG or JPG image.");

        using var decoded = QrService.DecodeLimited(bytes);
        if (decoded is null) return (null, $"The {field} could not be read, or is too large (over 16 megapixels).");
        // Phones store "rotate me" in EXIF; re-encoding drops it, so turn the pixels upright first.
        using var bitmap = Upright(decoded, EncodedOrigin(bytes));

        var scale = Math.Min(1.0, maxSide / (double)Math.Max(bitmap.Width, bitmap.Height));
        SKBitmap target = bitmap;
        SKBitmap? resized = null;
        try
        {
            if (scale < 1.0)
            {
                var info = new SKImageInfo(Math.Max(1, (int)Math.Round(bitmap.Width * scale)),
                                           Math.Max(1, (int)Math.Round(bitmap.Height * scale)));
                resized = bitmap.Resize(info, SKFilterQuality.High);
                if (resized is null) return (null, $"The {field} could not be processed.");
                target = resized;
            }
            using var image = SKImage.FromBitmap(target);
            using var data = isPng ? image.Encode(SKEncodedImageFormat.Png, 100) : image.Encode(SKEncodedImageFormat.Jpeg, 85);
            if (data is null) return (null, $"The {field} could not be processed.");
            return (new Processed(data.ToArray(), isPng ? "image/png" : "image/jpeg"), null);
        }
        finally { resized?.Dispose(); }
    }
}
