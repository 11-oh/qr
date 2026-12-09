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

    public record Processed(byte[] Bytes, string ContentType);

    /// <summary>Returns the cleaned image, or a plain-language error that names the field.</summary>
    public static (Processed? Image, string? Error) Process(string field, byte[] bytes, int maxSide)
    {
        if (bytes.Length > MaxBytes) return (null, $"The {field} must be 1 MB or smaller.");

        var isPng = bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
        var isJpeg = bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
        if (!isPng && !isJpeg) return (null, $"The {field} must be a PNG or JPG image.");

        using var bitmap = QrService.DecodeLimited(bytes);
        if (bitmap is null) return (null, $"The {field} could not be read, or is too large (over 16 megapixels).");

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
