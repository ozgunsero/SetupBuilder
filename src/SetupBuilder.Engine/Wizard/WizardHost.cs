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

        // Yükseltilmiş kopyaya devredildiyse kullanıcı karşılamayı zaten gördü.
        Navigate(context.SkipWelcome ? NextApplicable(0, +1) : 0);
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

        // Taşınabilir mod destekleniyorsa kullanıcı kurulum türünü seçer.
        if (manifest.Install.AllowPortableMode && !_context.ModeLocked)
            _pages.Add(new Pages.InstallModePage(_context));

        // Ekran görüntüsü yoksa bu adım hiç oluşturulmaz -
        // boş bir tanıtım sayfası kullanıcıyı yormasın.
        if (manifest.Ui.Screenshots.Count > 0)
            _pages.Add(new Pages.ScreenshotsPage(_context));

        // Lisans yoksa adım hiç gösterilmez.
        if (manifest.License is not null)
            _pages.Add(new Pages.LicensePage(_context));

        _pages.Add(new Pages.DestinationPage(_context));

        if (OperatingSystem.IsWindows() && manifest.Prerequisites.Count > 0)
            _pages.Add(new Pages.PrerequisitesPage(_context));

        if (manifest.CustomConfig is not null)
            _pages.Add(new Pages.CustomConfigPage(_context));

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

        var target = NextApplicable(_index, +1);

        // Kurulum başlamadan, hedef klasörden çalışan uygulamaları kapat:
        // kilitli dosyaların üzerine yazılamaz ve kurulum geri alınır.
        if (target >= 0 && _pages[target] is Pages.ProgressPage && !EnsureApplicationsClosed())
            return;

        Navigate(target);
    }

    /// <summary>
    /// Kurulum dizininden çalışan süreçleri bulur; kullanıcıya sorup kapatır.
    /// false dönerse kurulum başlatılmamalıdır.
    /// </summary>
    private bool EnsureApplicationsClosed()
    {
        var install = _context.Manifest.Install;
        if (!install.CloseRunningApplications) return true;

        while (true)
        {
            var running = Services.RunningAppService.Find(_context.InstallPath, install.AdditionalProcessesToClose);
            if (running.Count == 0) return true;

            var answer = MessageBox.Show(this,
                string.Format(S.AppsRunningFormat, FormatApps(running)),
                S.AppsRunningTitle, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1);

            if (answer == DialogResult.Cancel) return false;
            if (answer == DialogResult.No) continue;   // kullanıcı elle kapattı; yeniden denetle

            IReadOnlyList<Services.RunningApp> failed;
            var oldCursor = Cursor.Current;
            UseWaitCursor = true;
            Enabled = false;
            try
            {
                failed = Services.RunningAppService.Close(running);
            }
            finally
            {
                Enabled = true;
                UseWaitCursor = false;
                Cursor.Current = oldCursor;
                Activate();
            }

            if (failed.Count == 0) continue;   // döngü bir kez daha denetler (yeni süreç açıldıysa)

            MessageBox.Show(this,
                string.Format(S.AppsCloseFailedFormat, FormatApps(failed)),
                S.AppsRunningTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    internal static string FormatApps(IReadOnlyList<Services.RunningApp> apps)
        => string.Join(Environment.NewLine, apps.Take(10).Select(a => "• " + a.Name)) +
           (apps.Count > 10 ? Environment.NewLine + $"… (+{apps.Count - 10})" : string.Empty);

    /// <summary>Bir önceki sayfaya döner.</summary>
    public void GoBack()
    {
        if (_index > 0 && CurrentPage.CanGoBack) Navigate(NextApplicable(_index, -1));
    }

    /// <summary>
    /// Verilen yönde, geçerli seçimlerde gösterilmesi gereken ilk sayfanın indeksi.
    /// Hiçbiri yoksa -1 (Navigate bunu yok sayar).
    /// </summary>
    private int NextApplicable(int from, int step)
    {
        for (var i = from + step; i >= 0 && i < _pages.Count; i += step)
            if (_pages[i].IsApplicable) return i;
        return -1;
    }

    /// <summary>
    /// İşlem başarıyla bitti ve bitiş sayfasına gerek yok (taşınabilir "çıkar ve
    /// çalıştır"): onay sormadan kapan.
    /// </summary>
    public void CloseAfterSuccess()
    {
        _closeApproved = true;
        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>
    /// Kurulum yönetici yetkisiyle başlatılan kopyaya devredildi: onay sormadan kapan.
    /// </summary>
    public void CloseForHandoff()
    {
        _context.Outcome = InstallOutcome.HandedOff;
        _closeApproved = true;
        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>Düğme metinlerini ve etkinlik durumlarını geçerli sayfaya göre günceller.</summary>
    public void RefreshNavigation()
    {
        if (_index < 0) return;
        var page = CurrentPage;

        _backButton.Enabled = NextApplicable(_index, -1) >= 0 && page.CanGoBack;
        _backButton.Visible = !page.IsFinalPage;

        _nextButton.Enabled = page.CanGoNext;
        // Kurulumu başlatacak adımda düğme "Kur" olur; hangi sayfa olduğu
        // seçimlere bağlıdır (ör. taşınabilir modda kısayol adımı atlanır).
        var next = NextApplicable(_index, +1);
        var startsInstall = next >= 0 && _pages[next] is Pages.ProgressPage;
        _nextButton.Text = page.NextTextOverride
                           ?? (page.IsFinalPage ? S.Finish : startsInstall ? S.Install : S.Next);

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
