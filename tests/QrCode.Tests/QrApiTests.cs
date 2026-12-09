using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QrCode.Tests;

public class QrApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private readonly HttpClient _c;

    public QrApiTests(WebApplicationFactory<Program> factory) => _c = factory.CreateClient();

    [Fact]
    public async Task Health_is_ok()
    {
        var r = await _c.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task Default_output_is_a_png()
    {
        var r = await _c.GetAsync("/api/qr?text=https%3A%2F%2Fexample.com");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("image/png", r.Content.Headers.ContentType?.MediaType);
        var bytes = await r.Content.ReadAsByteArrayAsync();
        Assert.Equal(PngSignature, bytes[..8]);
    }

    [Fact]
    public async Task Svg_output_uses_the_requested_colors()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&format=svg&dark=1a2b3c&light=ffeedd");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("image/svg+xml", r.Content.Headers.ContentType?.MediaType);
        var svg = await r.Content.ReadAsStringAsync();
        Assert.Contains("<svg", svg);
        Assert.Contains("#1A2B3C", svg, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("#FFEEDD", svg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Hex_colors_may_start_with_a_hash()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&format=svg&dark=%231a2b3c");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task Larger_size_makes_a_larger_image()
    {
        var small = await (await _c.GetAsync("/api/qr?text=hello&size=4")).Content.ReadAsByteArrayAsync();
        var big = await (await _c.GetAsync("/api/qr?text=hello&size=20")).Content.ReadAsByteArrayAsync();
        Assert.True(big.Length > small.Length);
    }

    [Fact]
    public async Task Download_flag_sets_a_filename()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&format=svg&download=true");
        Assert.Equal("qr-code.svg", r.Content.Headers.ContentDisposition?.FileName);
    }

    [Fact]
    public async Task Viewing_without_download_has_no_attachment_filename()
    {
        var r = await _c.GetAsync("/api/qr?text=hello");
        Assert.Null(r.Content.Headers.ContentDisposition?.FileName);
    }

    [Theory]
    [InlineData("/api/qr")]                                  // missing text
    [InlineData("/api/qr?text=")]                            // empty text
    [InlineData("/api/qr?text=%20%20")]                      // blank text
    [InlineData("/api/qr?text=a&format=gif")]                // unsupported format
    [InlineData("/api/qr?text=a&size=1")]                    // too small
    [InlineData("/api/qr?text=a&size=41")]                   // too big
    [InlineData("/api/qr?text=a&dark=red")]                  // not hex
    [InlineData("/api/qr?text=a&light=12345")]               // wrong length
    [InlineData("/api/qr?text=a&ecc=Z")]                     // bad error correction
    public async Task Bad_input_is_a_400_with_a_message(string url)
    {
        var r = await _c.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("error", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Text_over_1500_characters_is_rejected()
    {
        var r = await _c.GetAsync("/api/qr?text=" + new string('a', 1501));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Text_too_long_for_the_error_correction_level_is_a_400_not_a_crash()
    {
        // 1500 characters is allowed by the length cap but cannot fit at the highest correction level.
        var r = await _c.GetAsync("/api/qr?ecc=H&text=" + new string('a', 1500));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("too long", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Error_correction_levels_are_case_insensitive()
    {
        var r = await _c.GetAsync("/api/qr?text=hello&ecc=q");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }
}
