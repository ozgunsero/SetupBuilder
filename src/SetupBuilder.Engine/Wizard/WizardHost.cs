using SetupBuilder.Engine.Localization;

namespace SetupBuilder.Engine.Wizard;

/// <summary>
/// Sihirbazın kabuğu (MODERN DÜZEN):
/// tam genişlik üst görsel + içerik yüzeyi + gezinme şeridi.
/// </summary>
/// <remarks>
/// Sayfa geçişlerini ve düğme durumlarını yönetir; kurulum mantığı içermez.
/// Tüm renk/font/görsel kararları <see cref="WizardTheme"/>'e aittir.
/// </remarks>
public sealed class WizardHost : Form
{
    private readonly WizardContext _context;
    private readonly WizardTheme _theme;
    private readonly List<WizardPage> _pages = [];
    private int _index = -1;
    private bool _closeApproved;

    private readonly HeaderBanner _header;
    private readonly ContentSurface _content;
    private readonly FooterSurface _footer;
    private readonly Button _backButton;
    private readonly Button _nextButton;
    private readonly Button _cancelButton;

    /// <summary>Kurulum sırasında iptal isteğini taşıyan kaynak.</summary>
    public CancellationTokenSource Cancellation { get; } = new();

    public WizardHost(WizardContext context, Icon? productIcon)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _theme = context.Theme;

        _header = new HeaderBanner(_theme);
        _footer = new FooterSurface(_theme);
        _content = new ContentSurface(_theme);
        _backButton = _theme.CreateButton(S.Back, primary: false);
        _nextButton = _theme.CreateButton(S.Next, primary: true);
        _cancelButton = _theme.CreateButton(S.Cancel, primary: false);

        BuildShell(productIcon);
        BuildPages();
        Navigate(0);
    }

    private Strings S => Strings.Current;

    // ===================================================================
    // Kabuk
    // ===================================================================
    private void BuildShell(Icon? productIcon)
    {
        var manifest = _context.Manifest;
        var options = _theme.Options;

        Text = string.IsNullOrWhiteSpace(manifest.Ui.WindowTitle)
            ? string.Format(S.SetupTitleFormat, manifest.Product.Name)
            : manifest.Ui.WindowTitle;

        if (productIcon is not null)
        {
            Icon = productIcon;
            _header.ProductIcon = productIcon.ToBitmap();
        }

        AutoScaleMode = AutoScaleMode.Font;
        Font = _theme.BodyFont;
        BackColor = _theme.WindowBackground;

        // Tema pencere boyutunu belirler; saçma değerlere karşı sınırlandır.
        ClientSize = new Size(
            Math.Clamp(options.WindowWidth, 560, 1400),
            Math.Clamp(options.WindowHeight, 420, 1000));

        MinimumSize = new Size(560, 420);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        // --- Alt şerit ---
        _footer.Height = Math.Max(52, options.ButtonHeight + 24);
        _footer.Padding = new Padding(20, 10, 20, 10);

        _backButton.Click += (_, _) => GoBack();
        _nextButton.Click += (_, _) => GoNext();
        _cancelButton.Click += (_, _) => RequestCancel();

        // Sağdan sola yerleşim: İptal | İleri | Geri
        var buttonBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        buttonBar.Controls.Add(_cancelButton);
        buttonBar.Controls.Add(_nextButton);
        buttonBar.Controls.Add(_backButton);
        _footer.Controls.Add(buttonBar);

        AcceptButton = _nextButton;
        CancelButton = _cancelButton;

        // Dock yerleşimi ters z-sırasıyla işler: en son eklenen en dışta konumlanır.
        // Bu yüzden Fill olan içerik EN ÖNCE eklenir.
        Controls.Add(_content);

        // Pencere tek parça bir görsele dönüştüğünde ayırıcı çizgiler
        // görüntüyü böler; bu durumda hiç eklemiyoruz.
        var ayiriciGoster = !_theme.ChromeShowsFullBackground;

        if (ayiriciGoster) Controls.Add(new ThemeSeparator(_theme, DockStyle.Top));
        Controls.Add(_header);
        if (ayiriciGoster) Controls.Add(new ThemeSeparator(_theme, DockStyle.Bottom));
        Controls.Add(_footer);
    }

    // ===================================================================
    // Sayfalar
    // ===================================================================
    private void BuildPages()
    {
        var manifest = _context.Manifest;

        _pages.Add(new Pages.WelcomePage(_context));

        // Ekran görüntüsü yoksa bu adım hiç oluşturulmaz -
        // boş bir tanıtım sayfası kullanıcıyı yormasın.
        if (manifest.Ui.Screenshots.Count > 0)
            _pages.Add(new Pages.ScreenshotsPage(_context));

        // Lisans yoksa adım hiç gösterilmez.
        if (manifest.License is not null)
            _pages.Add(new Pages.LicensePage(_context));

        if (OperatingSystem.IsWindows() && manifest.Prerequisites.Count > 0)
            _pages.Add(new Pages.PrerequisitesPage(_context));

        if (manifest.CustomConfig is not null)
            _pages.Add(new Pages.CustomConfigPage(_context));

        _pages.Add(new Pages.DestinationPage(_context));

        // Hiçbir kısayol/otomatik başlatma seçeneği sunulmuyorsa bu adımı atla.
        if (manifest.Shortcuts.OfferDesktopShortcut || manifest.Shortcuts.OfferStartMenuShortcut || manifest.Install.OfferAutoStart)
            _pages.Add(new Pages.ShortcutsPage(_context));

        _pages.Add(new Pages.ProgressPage(_context));
        _pages.Add(new Pages.FinishPage(_context));

        foreach (var page in _pages) page.Host = this;
    }

    /// <summary>Geçerli sayfa.</summary>
    public WizardPage CurrentPage => _pages[_index];

    private void Navigate(int index)
    {
        if (index < 0 || index >= _pages.Count) return;

        _content.SuspendLayout();
        _content.Controls.Clear();

        _index = index;
        var page = _pages[_index];

        _header.TitleText = page.Title;
        _header.SubtitleText = page.Subtitle;
        _header.Invalidate();

        _content.Controls.Add(page);
        _content.ResumeLayout();

        page.OnEnter();
        RefreshNavigation();
    }

    /// <summary>Bir sonraki sayfaya geçer (doğrulama başarılıysa).</summary>
    public void GoNext()
    {
        var page = CurrentPage;

        if (page.IsFinalPage)
        {
            // Son sayfada "İleri" = "Son": önce sayfanın kapanış işini yapmasına
            // izin ver (ör. uygulamayı başlatma), sonra pencereyi kapat.
            page.TryLeaveForward();
            _closeApproved = true;
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        if (!page.CanGoNext || !page.TryLeaveForward()) return;
        Navigate(_index + 1);
    }

    /// <summary>Bir önceki sayfaya döner.</summary>
    public void GoBack()
    {
        if (_index > 0 && CurrentPage.CanGoBack) Navigate(_index - 1);
    }

    /// <summary>Düğme metinlerini ve etkinlik durumlarını geçerli sayfaya göre günceller.</summary>
    public void RefreshNavigation()
    {
        if (_index < 0) return;
        var page = CurrentPage;

        _backButton.Enabled = _index > 0 && page.CanGoBack;
        _backButton.Visible = !page.IsFinalPage;

        _nextButton.Enabled = page.CanGoNext;
        _nextButton.Text = page.NextTextOverride ?? (page.IsFinalPage ? S.Finish : S.Next);

        _cancelButton.Enabled = page.CanCancel;
        _cancelButton.Visible = !page.IsFinalPage;

        _backButton.Invalidate();
        _nextButton.Invalidate();
        _cancelButton.Invalidate();
    }

    /// <summary>İptal düğmesi veya pencere kapatma isteği.</summary>
    private void RequestCancel()
    {
        if (!CurrentPage.CanCancel) return;

        var confirm = MessageBox.Show(this, S.CancelConfirm, Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes) return;

        // Kurulum SÜRÜYORSA: pencereyi kapatma. Sadece iptal sinyali gönder;
        // ProgressPage geri almayı tamamlayıp özet sayfasına kendi geçer.
        if (CurrentPage is Pages.ProgressPage)
        {
            if (!Cancellation.IsCancellationRequested) Cancellation.Cancel();
            return;
        }

        _context.Outcome = InstallOutcome.Cancelled;
        _closeApproved = true;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Pencerenin X'i, İptal düğmesiyle aynı onay akışından geçmelidir.
        if (e.CloseReason == CloseReason.UserClosing && !_closeApproved && !CurrentPage.IsFinalPage)
        {
            e.Cancel = true;
            RequestCancel();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Cancellation.Dispose();
            _header.ProductIcon?.Dispose();
        }

        base.Dispose(disposing);
    }
}
