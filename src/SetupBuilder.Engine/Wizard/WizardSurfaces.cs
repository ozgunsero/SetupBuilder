using System.ComponentModel;
using System.Drawing.Drawing2D;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Wizard;

/// <summary>
/// Modern düzenin üst şeridi: tam genişlik görsel + üzerinde başlık ve açıklama.
/// </summary>
/// <remarks>
/// Metinler ayrı Label kontrolleri değil, doğrudan buraya çiziliyor.
/// WinForms'ta bir görselin üzerine "şeffaf" etiket koymak titreme ve
/// yeniden çizim sorunları çıkarır; tek OnPaint içinde çizmek hem daha
/// hızlı hem de görsel olarak kusursuz.
/// </remarks>
internal sealed class HeaderBanner : Panel
{
    // WFO1000: Asagidaki ozellikler yazilabilir oldugu icin Windows Forms
    // analizoru, tasarimcinin bunlari .Designer.cs dosyasina serilestirip
    // serilestirmeyecegini acikca bilmek ister. Hepsi calisma zamaninda
    // atanir; tasarim zamaninda anlamlari yoktur.

    private readonly WizardTheme _theme;

    public HeaderBanner(WizardTheme theme)
    {
        _theme = theme;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        Dock = DockStyle.Top;
        Height = Math.Max(60, theme.Options.HeaderHeight);
        BackColor = theme.HeaderBackground;
    }

    /// <summary>Büyük başlık.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string TitleText { get; set; } = string.Empty;

    /// <summary>Başlığın altındaki açıklama.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SubtitleText { get; set; } = string.Empty;

    /// <summary>Sağ üstte gösterilecek ürün ikonu.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? ProductIcon { get; set; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var area = ClientRectangle;

        // --- 1) Zemin ---
        // Tam ekran arka plan varsa ve "şeffaf şerit" açıksa, görselin bu
        // şeride düşen dilimini çiz; aksi halde düz renk.
        var cizildi = _theme.ChromeShowsFullBackground && _theme.DrawFullBackground(g, this);

        if (!cizildi)
        {
            using var brush = new SolidBrush(_theme.HeaderBackground);
            g.FillRectangle(brush, area);
        }

        var image = _theme.HeaderImage;
        if (image is not null)
        {
            WizardTheme.DrawImage(g, image, area, _theme.Options.HeaderImageFit);

            // --- 2) Okunurluk perdesi ---
            // Fotoğraf üzerine beyaz başlık yazınca metin kaybolabiliyor.
            // Alttan yukarı koyulaşan bir perde, görseli boğmadan metni kurtarır.
            if (_theme.Options.HeaderImageOverlay)
            {
                var opacity = Math.Clamp(_theme.Options.HeaderOverlayOpacity, 0, 100);
                if (opacity > 0)
                {
                    var alpha = (int)(255 * opacity / 100.0);
                    using var overlay = new LinearGradientBrush(
                        area,
                        Color.FromArgb(alpha / 3, 0, 0, 0),
                        Color.FromArgb(alpha, 0, 0, 0),
                        LinearGradientMode.Vertical);
                    g.FillRectangle(overlay, area);
                }
            }
        }

        // --- 3) Ürün ikonu ---
        var textRight = area.Width - 24;
        if (_theme.Options.ShowHeaderIcon && ProductIcon is not null)
        {
            const int iconSize = 48;
            var iconRect = new Rectangle(area.Width - 24 - iconSize, 20, iconSize, iconSize);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(ProductIcon, iconRect);
            textRight = iconRect.Left - 16;
        }

        // --- 4) Metinler ---
        // Alt hizalı: görselin üst kısmı serbest kalır, metin tabana oturur.
        var left = 28;
        var width = Math.Max(60, textRight - left);

        var subtitleHeight = string.IsNullOrEmpty(SubtitleText) ? 0 : 40;
        var titleRect = new Rectangle(left, area.Height - subtitleHeight - 52, width, 44);
        var subtitleRect = new Rectangle(left, area.Height - subtitleHeight - 4, width, subtitleHeight);

        TextRenderer.DrawText(g, TitleText, _theme.TitleFont, titleRect, _theme.HeaderTitle,
            TextFormatFlags.Bottom | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

        if (subtitleHeight > 0)
            TextRenderer.DrawText(g, SubtitleText, _theme.SubtitleFont, subtitleRect, _theme.HeaderSubtitle,
                TextFormatFlags.Top | TextFormatFlags.Left | TextFormatFlags.WordBreak |
                TextFormatFlags.EndEllipsis);
    }
}

/// <summary>
/// Sayfaların yerleştiği içerik yüzeyi: arka plan görseli ve filigran çizer.
/// </summary>
internal sealed class ContentSurface : Panel
{
    private readonly WizardTheme _theme;

    public ContentSurface(WizardTheme theme)
    {
        _theme = theme;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        Dock = DockStyle.Fill;
        BackColor = theme.WindowBackground;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        var area = ClientRectangle;

        // Tam ekran arka plan her zaman içerik alanında görünür;
        // "şeffaf şerit" ayarı yalnızca üst/alt şeritleri etkiler.
        if (!_theme.DrawFullBackground(g, this))
        {
            using var brush = new SolidBrush(_theme.WindowBackground);
            g.FillRectangle(brush, area);
        }

        var background = _theme.BackgroundImage;
        if (background is not null)
            WizardTheme.DrawImage(g, background, area, _theme.Options.BackgroundImageFit);

        // Filigran: sağ alt köşe, kenardan 16 px içeride.
        var watermark = _theme.Watermark;
        if (watermark is not null)
        {
            var w = Math.Min(watermark.Width, area.Width / 3);
            var h = (int)(watermark.Height * (w / (double)watermark.Width));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(watermark, area.Right - w - 16, area.Bottom - h - 16, w, h);
        }
    }
}

/// <summary>
/// Alt düğme şeridi. Tam ekran arka plan açıksa görselin kendi dilimini çizer.
/// </summary>
internal sealed class FooterSurface : Panel
{
    private readonly WizardTheme _theme;

    public FooterSurface(WizardTheme theme)
    {
        _theme = theme;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);

        Dock = DockStyle.Bottom;
        BackColor = theme.FooterBackground;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var cizildi = _theme.ChromeShowsFullBackground && _theme.DrawFullBackground(e.Graphics, this);

        if (!cizildi)
        {
            using var brush = new SolidBrush(_theme.FooterBackground);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }
    }
}

/// <summary>Tek piksellik ayırıcı çizgi.</summary>
internal sealed class ThemeSeparator : Panel
{
    public ThemeSeparator(WizardTheme theme, DockStyle dock)
    {
        Dock = dock;
        Height = 1;
        BackColor = theme.Separator;
    }
}
