using System.Drawing.Drawing2D;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;

namespace SetupBuilder.Engine.Wizard;

/// <summary>
/// Manifest'teki <see cref="ThemeOptions"/> değerlerini çalışma zamanı GDI+
/// nesnelerine (Color, Font, Image) çevirir ve temalı kontrol üretir.
/// </summary>
/// <remarks>
/// Bütün sayfalar renk/font/görsel için YALNIZCA buraya bakar. Hiçbir sayfada
/// sabit renk veya font olmamalı; aksi halde tema yarım uygulanmış görünür.
///
/// Hatalı bir renk kodu veya bozuk bir görsel kurulumu ASLA durdurmaz;
/// sessizce varsayılana düşülür. Kurulum motoru, kozmetik bir ayar yüzünden
/// çalışmamayı göze alamaz.
/// </remarks>
public sealed class WizardTheme : IDisposable
{
    private readonly PayloadPackage _package;
    private readonly Dictionary<string, Image?> _images = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Font> _fonts = [];
    private bool _disposed;

    public WizardTheme(PayloadPackage package, ThemeOptions options)
    {
        _package = package ?? throw new ArgumentNullException(nameof(package));
        Options = options ?? new ThemeOptions();

        // --- Renkler ---
        WindowBackground = Parse(Options.WindowBackground, Color.White);
        HeaderBackground = Parse(Options.HeaderBackground, Color.FromArgb(0, 120, 212));
        HeaderTitle = Parse(Options.HeaderTitleColor, Color.White);
        HeaderSubtitle = Parse(Options.HeaderSubtitleColor, Color.FromArgb(220, 235, 250));
        BodyText = Parse(Options.BodyTextColor, Color.FromArgb(32, 32, 32));
        MutedText = Parse(Options.MutedTextColor, Color.FromArgb(107, 107, 107));
        FooterBackground = Parse(Options.FooterBackground, Color.FromArgb(245, 245, 245));
        Separator = Parse(Options.SeparatorColor, Color.FromArgb(226, 226, 226));
        Accent = Parse(Options.AccentColor, Color.FromArgb(0, 120, 212));
        PrimaryButtonBack = Parse(Options.PrimaryButtonBackground, Accent);
        PrimaryButtonFore = Parse(Options.PrimaryButtonForeground, Color.White);
        SecondaryButtonBack = Parse(Options.SecondaryButtonBackground, Color.White);
        SecondaryButtonFore = Parse(Options.SecondaryButtonForeground, Color.FromArgb(48, 48, 48));

        // --- Yazı tipleri ---
        TitleFont = MakeFont(Options.TitleFontFamily, Options.TitleFontSize,
                             Options.TitleBold ? FontStyle.Bold : FontStyle.Regular);
        BodyFont = MakeFont(Options.BodyFontFamily, Options.BodyFontSize, FontStyle.Regular);
        SmallFont = MakeFont(Options.BodyFontFamily, Math.Max(7f, Options.BodyFontSize - 1f), FontStyle.Regular);
        SubtitleFont = MakeFont(Options.BodyFontFamily, Math.Max(8f, Options.BodyFontSize), FontStyle.Regular);
    }

    public ThemeOptions Options { get; }

    // --- Renkler ---
    public Color WindowBackground { get; }
    public Color HeaderBackground { get; }
    public Color HeaderTitle { get; }
    public Color HeaderSubtitle { get; }
    public Color BodyText { get; }
    public Color MutedText { get; }
    public Color FooterBackground { get; }
    public Color Separator { get; }
    public Color Accent { get; }
    public Color PrimaryButtonBack { get; }
    public Color PrimaryButtonFore { get; }
    public Color SecondaryButtonBack { get; }
    public Color SecondaryButtonFore { get; }

    // --- Yazı tipleri ---
    public Font TitleFont { get; }
    public Font BodyFont { get; }
    public Font SmallFont { get; }
    public Font SubtitleFont { get; }

    // --- Görseller ---
    public Image? HeaderImage => GetImage(Options.HeaderImageAsset);

    /// <summary>Pencerenin tamamını kaplayan arka plan görseli.</summary>
    public Image? FullBackground => GetImage(Options.FullBackgroundImageAsset);

    /// <summary>Tam ekran arka plan tanımlı mı?</summary>
    public bool HasFullBackground => FullBackground is not null;

    /// <summary>Üst/alt şeritler tam ekran arka planı göstermeli mi?</summary>
    public bool ChromeShowsFullBackground => HasFullBackground && Options.TransparentChrome;
    public Image? BackgroundImage => GetImage(Options.BackgroundImageAsset);
    public Image? Watermark => GetImage(Options.WatermarkAsset);

    /// <summary>Arşivdeki görseli yükler ve önbelleğe alır. Yoksa/bozuksa null.</summary>
    public Image? GetImage(string? assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName)) return null;
        if (_images.TryGetValue(assetName, out var cached)) return cached;

        Image? image = null;
        try
        {
            using var stream = _package.OpenAsset(assetName);
            if (stream is not null)
            {
                // Image.FromStream akışın açık kalmasını ister; kopyadan üretiyoruz.
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                buffer.Position = 0;
                image = Image.FromStream(buffer, false, true);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or OutOfMemoryException)
        {
            image = null;
        }

        _images[assetName] = image;
        return image;
    }

    // ===================================================================
    // Kontrol üretimi
    // ===================================================================

    /// <summary>Temaya uygun bir gezinme düğmesi üretir.</summary>
    public Button CreateButton(string text, bool primary)
    {
        var button = new ThemedButton(this, primary)
        {
            Text = text,
            Size = new Size(Options.ButtonWidth, Options.ButtonHeight),
            Margin = new Padding(8, 0, 0, 0),
            Font = BodyFont,
            AutoSize = false
        };

        return button;
    }

    /// <summary>Gövde metni için standart etiket.</summary>
    public Label CreateBodyLabel(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = BodyFont,
        ForeColor = BodyText,
        BackColor = Color.Transparent,
        UseMnemonic = false
    };

    /// <summary>İpucu/ikincil metin etiketi.</summary>
    public Label CreateMutedLabel(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Font = SmallFont,
        ForeColor = MutedText,
        BackColor = Color.Transparent,
        UseMnemonic = false
    };

    /// <summary>Temaya uygun onay kutusu.</summary>
    public CheckBox CreateCheckBox(string text) => new()
    {
        Text = text,
        Font = BodyFont,
        ForeColor = BodyText,
        BackColor = Color.Transparent,
        AutoSize = false,
        Height = 30
    };

    /// <summary>Temaya uygun seçenek düğmesi.</summary>
    public RadioButton CreateRadioButton(string text) => new()
    {
        Text = text,
        Font = BodyFont,
        ForeColor = BodyText,
        BackColor = Color.Transparent,
        AutoSize = false,
        Height = 30
    };

    // ===================================================================
    // Görsel çizim yardımcıları
    // ===================================================================

    /// <summary>
    /// Tam ekran arka planın, verilen yüzeye düşen DİLİMİNİ çizer.
    /// </summary>
    /// <remarks>
    /// WinForms'ta iç içe kontrollerin gerçek şeffaflığı sorunludur ve titreme
    /// yaratır. Bunun yerine her yüzey (üst şerit, içerik, alt şerit, düğmeler)
    /// görselin kendi bölgesine düşen parçasını çizer: çizim koordinatları
    /// yüzeyin form içindeki konumu kadar kaydırılır, sonra görsel FORMUN
    /// tamamı için hesaplanmış dikdörtgene çizilir. Sonuç, kesintisiz tek bir
    /// arka plan görüntüsüdür.
    /// </remarks>
    /// <returns>Çizim yapıldıysa true; tam ekran arka plan yoksa false.</returns>
    public bool DrawFullBackground(Graphics g, Control surface)
    {
        var image = FullBackground;
        if (image is null || surface is null) return false;

        var form = surface.FindForm();
        if (form is null) return false;

        // Yüzeyin form istemci alanı içindeki konumu.
        var offset = form.PointToClient(surface.PointToScreen(Point.Empty));

        var state = g.Save();
        try
        {
            g.TranslateTransform(-offset.X, -offset.Y);
            var area = form.ClientRectangle;

            DrawImage(g, image, area, Options.FullBackgroundImageFit);

            // Okunurluk perdesi: metinler görselin içinde kaybolmasın.
            var opacity = Math.Clamp(Options.FullBackgroundOverlayOpacity, 0, 100);
            if (opacity > 0)
            {
                using var veil = new SolidBrush(Color.FromArgb((int)(255 * opacity / 100.0), 0, 0, 0));
                g.FillRectangle(veil, area);
            }
        }
        finally
        {
            g.Restore(state);
        }

        return true;
    }

    /// <summary>Bir görseli verilen alana <see cref="ImageFit"/> kuralına göre çizer.</summary>
    public static void DrawImage(Graphics g, Image image, Rectangle area, ImageFit fit)
    {
        if (area.Width <= 0 || area.Height <= 0) return;

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        switch (fit)
        {
            case ImageFit.Stretch:
                g.DrawImage(image, area);
                break;

            case ImageFit.Center:
                g.DrawImage(image,
                    area.X + (area.Width - image.Width) / 2,
                    area.Y + (area.Height - image.Height) / 2,
                    image.Width, image.Height);
                break;

            case ImageFit.Tile:
                using (var brush = new TextureBrush(image, WrapMode.Tile))
                    g.FillRectangle(brush, area);
                break;

            case ImageFit.Contain:
                DrawScaled(g, image, area, Math.Min(
                    (double)area.Width / image.Width,
                    (double)area.Height / image.Height));
                break;

            case ImageFit.Cover:
            default:
                // Oranı koruyarak alanı KAPLA; taşan kısım kırpılır.
                DrawScaled(g, image, area, Math.Max(
                    (double)area.Width / image.Width,
                    (double)area.Height / image.Height));
                break;
        }
    }

    private static void DrawScaled(Graphics g, Image image, Rectangle area, double scale)
    {
        var w = (int)Math.Round(image.Width * scale);
        var h = (int)Math.Round(image.Height * scale);
        var x = area.X + (area.Width - w) / 2;
        var y = area.Y + (area.Height - h) / 2;

        var clip = g.Clip;
        g.SetClip(area);
        g.DrawImage(image, x, y, w, h);
        g.Clip = clip;
    }

    /// <summary>Köşeleri yuvarlatılmış dikdörtgen yolu üretir.</summary>
    public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();

        if (radius <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        var d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // ===================================================================
    private static Color Parse(string? html, Color fallback)
    {
        try
        {
            return string.IsNullOrWhiteSpace(html) ? fallback : ColorTranslator.FromHtml(html.Trim());
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            return fallback;
        }
    }

    private Font MakeFont(string? family, float size, FontStyle style)
    {
        var safeSize = size is > 4f and < 72f ? size : 9.75f;

        Font font;
        try
        {
            font = new Font(string.IsNullOrWhiteSpace(family) ? "Segoe UI" : family, safeSize, style);

            // Sistemde olmayan bir aile istenirse GDI+ sessizce başka fonta düşer;
            // bunu tespit edip açıkça Segoe UI'a çekiyoruz ki sonuç öngörülebilir olsun.
            if (!string.IsNullOrWhiteSpace(family) &&
                !font.FontFamily.Name.Equals(family, StringComparison.OrdinalIgnoreCase) &&
                !font.FontFamily.Name.StartsWith(family.Split(' ')[0], StringComparison.OrdinalIgnoreCase))
            {
                font.Dispose();
                font = new Font("Segoe UI", safeSize, style);
            }
        }
        catch (ArgumentException)
        {
            font = new Font("Segoe UI", safeSize, style);
        }

        _fonts.Add(font);
        return font;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (var image in _images.Values) image?.Dispose();
        _images.Clear();

        foreach (var font in _fonts) font.Dispose();
        _fonts.Clear();
    }
}

/// <summary>Temaya göre kendini çizen düğme.</summary>
internal sealed class ThemedButton : Button
{
    private readonly WizardTheme _theme;
    private readonly bool _primary;
    private bool _hover;

    public ThemedButton(WizardTheme theme, bool primary)
    {
        _theme = theme;
        _primary = primary;

        // SupportsTransparentBackColor: ButtonBase bunu zaten acar, ama
        // bagimli olmak yerine acikca belirtiyoruz - BackColor'a
        // Color.Transparent atadigimiz her yerde bu bayrak sart.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);

        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // Zemin: tam ekran arka plan varsa onun bu düğmeye düşen dilimi,
        // yoksa ebeveynin düz rengi.
        var parentBack = Parent?.BackColor ?? _theme.FooterBackground;
        if (!_theme.DrawFullBackground(g, this)) g.Clear(parentBack);

        var back = _primary ? _theme.PrimaryButtonBack : _theme.SecondaryButtonBack;
        var fore = _primary ? _theme.PrimaryButtonFore : _theme.SecondaryButtonFore;

        if (!Enabled)
        {
            back = Blend(back, parentBack, 0.55);
            fore = Blend(fore, parentBack, 0.5);
        }
        else if (_hover)
        {
            // Üzerine gelince hafifçe koyulaştır/aç: koyu renklerde aydınlat, açıkta koyulaştır.
            back = IsDark(back) ? Lighten(back, 0.12) : Darken(back, 0.06);
        }

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        var radius = Math.Max(0, _theme.Options.ButtonCornerRadius);

        using var path = WizardTheme.RoundedRect(bounds, radius);
        using (var brush = new SolidBrush(back)) g.FillPath(brush, path);

        var style = _theme.Options.ButtonStyle;
        if (style is WizardButtonStyle.Outlined or WizardButtonStyle.System || !_primary)
        {
            using var pen = new Pen(_primary ? back : _theme.Separator);
            g.DrawPath(pen, path);
        }

        TextRenderer.DrawText(g, Text, Font, bounds, fore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
    }

    private static bool IsDark(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) < 140;

    private static Color Blend(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t),
        (int)(a.B + (b.B - a.B) * t));

    private static Color Lighten(Color c, double t) => Blend(c, Color.White, t);
    private static Color Darken(Color c, double t) => Blend(c, Color.Black, t);
}
