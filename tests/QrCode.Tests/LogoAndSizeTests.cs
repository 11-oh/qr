using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using SkiaSharp;

namespace QrCode.Tests;

public class LogoAndSizeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _c;

    public LogoAndSizeTests(WebApplicationFactory<Program> factory) => _c = factory.CreateClient();

    // ---- helpers ----------------------------------------------------------------

    private static byte[] SolidPng(SKColor color, int w = 120, int h = 120)
    {
        using var bmp = new SKBitmap(w, h);
        bmp.Erase(color);
        using var img = SKImage.FromBitmap(bmp);
        return img.Encode(SKEncodedImageFormat.Png, 100).ToArray();
    }

    private static byte[] SolidJpeg(SKColor color)
    {
        using var bmp = new SKBitmap(100, 100);
        bmp.Erase(color);
        using var img = SKImage.FromBitmap(bmp);
        return img.Encode(SKEncodedImageFormat.Jpeg, 90).ToArray();
    }

    private const string SimpleSvg =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><rect width=\"10\" height=\"10\" fill=\"#d00\"/></svg>";

    private static MultipartFormDataContent Form(
        string text = "https://example.com", string format = "png", byte[]? logo = null,
        string logoName = "logo.png", params (string Key, string Value)[] extra)
    {
        var f = new MultipartFormDataContent
        {
            { new StringContent(text), "text" },
            { new StringContent(format), "format" }
        };
        foreach (var (k, v) in extra) f.Add(new StringContent(v), k);
        if (logo is not null) f.Add(new ByteArrayContent(logo), "logo", logoName);
        return f;
    }

    private static int PngWidth(byte[] png) =>
        (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];

    private static SKColor CenterPixel(byte[] png)
    {
        using var bmp = SKBitmap.Decode(png);
        return bmp.GetPixel(bmp.Width / 2, bmp.Height / 2);
    }

    private static async Task<string> Error(HttpResponseMessage r) => await r.Content.ReadAsStringAsync();

    // ---- logo in a PNG code -----------------------------------------------------

    [Fact]
    public async Task Png_logo_is_drawn_in_the_middle_of_a_png_code()
    {
        var red = new SKColor(220, 0, 0);
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidPng(red)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("image/png", r.Content.Headers.ContentType?.MediaType);
        var center = CenterPixel(await r.Content.ReadAsByteArrayAsync());
        Assert.Equal(red, center);
    }

    [Fact]
    public async Task Without_a_logo_the_middle_is_not_the_logo_color()
    {
        var plain = await (await _c.PostAsync("/api/qr", Form())).Content.ReadAsByteArrayAsync();
        Assert.NotEqual(new SKColor(220, 0, 0), CenterPixel(plain));
    }

    [Fact]
    public async Task Jpeg_logo_is_accepted_for_png_output()
    {
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidJpeg(new SKColor(0, 0, 220)), logoName: "logo.jpg"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task Logo_background_can_be_turned_off()
    {
        var logo = SolidPng(new SKColor(220, 0, 0), 40, 20); // wide logo leaves room around it
        var withBacking = await (await _c.PostAsync("/api/qr", Form(logo: logo, extra: ("logoBackground", "true"))))
            .Content.ReadAsByteArrayAsync();
        var without = await (await _c.PostAsync("/api/qr", Form(logo: logo, extra: ("logoBackground", "false"))))
            .Content.ReadAsByteArrayAsync();
        Assert.NotEqual(withBacking, without);
    }

    // ---- logo in an SVG code ----------------------------------------------------

    [Fact]
    public async Task Png_logo_is_embedded_in_svg_output_as_an_image()
    {
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: SolidPng(new SKColor(220, 0, 0))));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var svg = await r.Content.ReadAsStringAsync();
        Assert.Contains("<image", svg);
        Assert.Contains("data:image/png;base64", svg);
    }

    [Fact]
    public async Task Jpeg_logo_is_converted_to_png_inside_svg_output()
    {
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: SolidJpeg(new SKColor(0, 0, 220)), logoName: "a.jpg"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("data:image/png;base64", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Svg_logo_is_embedded_as_an_image_not_as_inline_markup()
    {
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: Encoding.UTF8.GetBytes(SimpleSvg), logoName: "logo.svg"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var svg = await r.Content.ReadAsStringAsync();
        Assert.Contains("data:image/svg+xml;base64", svg);
        Assert.DoesNotContain("fill=\"#d00\"", svg); // the logo's own markup is not copied in
    }

    [Fact]
    public async Task Svg_logo_with_png_output_is_refused_with_a_helpful_message()
    {
        var r = await _c.PostAsync("/api/qr", Form(format: "png", logo: Encoding.UTF8.GetBytes(SimpleSvg), logoName: "logo.svg"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("SVG output", await Error(r));
    }

    // ---- logo safety ------------------------------------------------------------

    [Fact]
    public async Task A_file_that_is_not_an_image_is_refused_even_if_named_png()
    {
        var r = await _c.PostAsync("/api/qr", Form(logo: Encoding.UTF8.GetBytes("MZ not an image at all"), logoName: "logo.png"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_truncated_png_is_refused()
    {
        var png = SolidPng(new SKColor(1, 2, 3));
        var r = await _c.PostAsync("/api/qr", Form(logo: png[..20]));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_logo_over_one_megabyte_is_refused()
    {
        var big = new byte[1024 * 1024 + 10];
        big[0] = 0x89; big[1] = 0x50; big[2] = 0x4E; big[3] = 0x47;
        var r = await _c.PostAsync("/api/qr", Form(logo: big));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("1 MB", await Error(r));
    }

    [Fact]
    public async Task Svg_with_a_doctype_is_refused()
    {
        var evil = "<?xml version=\"1.0\"?><!DOCTYPE svg [<!ENTITY x \"boom\">]><svg xmlns=\"http://www.w3.org/2000/svg\"><text>&x;</text></svg>";
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: Encoding.UTF8.GetBytes(evil), logoName: "logo.svg"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Svg_with_an_external_reference_is_refused()
    {
        var ext = "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"><image href=\"https://evil.example/x.png\"/></svg>";
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: Encoding.UTF8.GetBytes(ext), logoName: "logo.svg"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Malformed_svg_is_refused()
    {
        var r = await _c.PostAsync("/api/qr", Form(format: "svg", logo: Encoding.UTF8.GetBytes("<svg><rect></svg>"), logoName: "logo.svg"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_huge_image_by_pixel_count_is_refused()
    {
        // 5000 x 5000 solid PNG compresses to a few KB but would decode to 25 million pixels.
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidPng(new SKColor(9, 9, 9), 5000, 5000)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    // ---- logo size and error correction ----------------------------------------

    [Theory]
    [InlineData("9")]
    [InlineData("23")]
    [InlineData("abc")]
    public async Task Logo_size_outside_the_allowed_range_is_refused(string value)
    {
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidPng(new SKColor(1, 2, 3)), extra: ("logoSize", value)));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_logo_raises_error_correction_to_at_least_Q()
    {
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidPng(new SKColor(1, 2, 3)), extra: [("ecc", "L"), ("logoSize", "12")]));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("Q", r.Headers.GetValues("X-Qr-Ecc").Single());
    }

    [Fact]
    public async Task A_large_logo_raises_error_correction_to_H()
    {
        var r = await _c.PostAsync("/api/qr", Form(logo: SolidPng(new SKColor(1, 2, 3)), extra: [("ecc", "M"), ("logoSize", "20")]));
        Assert.Equal("H", r.Headers.GetValues("X-Qr-Ecc").Single());
    }

    [Fact]
    public async Task Without_a_logo_the_requested_error_correction_is_kept()
    {
        var r = await _c.PostAsync("/api/qr", Form(extra: ("ecc", "L")));
        Assert.Equal("L", r.Headers.GetValues("X-Qr-Ecc").Single());
    }

    // ---- sizes ------------------------------------------------------------------

    [Theory]
    [InlineData(256)]
    [InlineData(512)]
    [InlineData(1024)]
    [InlineData(2048)]
    public async Task Width_presets_produce_a_png_close_to_the_requested_width(int target)
    {
        var r = await _c.GetAsync($"/api/qr?text=https%3A%2F%2Fexample.com&width={target}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var actual = int.Parse(r.Headers.GetValues("X-Qr-Width").Single());
        var png = await r.Content.ReadAsByteArrayAsync();
        Assert.Equal(actual, PngWidth(png));            // the header tells the truth
        Assert.InRange(actual, target * 0.9, target * 1.1); // and it is near what was asked for
    }

    [Fact]
    public async Task Svg_width_matches_the_reported_width()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&format=svg&width=512");
        var actual = r.Headers.GetValues("X-Qr-Width").Single();
        Assert.Contains($"width=\"{actual}\"", await r.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("63")]
    [InlineData("4097")]
    [InlineData("0")]
    public async Task Width_outside_the_range_is_refused(string value)
    {
        var r = await _c.GetAsync($"/api/qr?text=hello&width={value}");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Width_wins_over_size_when_both_are_given()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&size=40&width=256");
        var actual = int.Parse(r.Headers.GetValues("X-Qr-Width").Single());
        Assert.InRange(actual, 230, 282);
    }

    // ---- the POST endpoint's own checks -----------------------------------------

    [Fact]
    public async Task Post_without_text_is_refused()
    {
        var f = new MultipartFormDataContent { { new StringContent("png"), "format" } };
        var r = await _c.PostAsync("/api/qr", f);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Post_that_is_not_a_form_is_refused()
    {
        var r = await _c.PostAsync("/api/qr", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Post_download_flag_sets_a_filename()
    {
        var r = await _c.PostAsync("/api/qr", Form(extra: ("download", "true")));
        Assert.Equal("qr-code.png", r.Content.Headers.ContentDisposition?.FileName);
    }

    [Fact]
    public async Task Get_and_post_without_a_logo_give_the_same_code()
    {
        var get = await (await _c.GetAsync("/api/qr?text=https%3A%2F%2Fexample.com")).Content.ReadAsByteArrayAsync();
        var post = await (await _c.PostAsync("/api/qr", Form())).Content.ReadAsByteArrayAsync();
        Assert.Equal(get, post);
    }
}
