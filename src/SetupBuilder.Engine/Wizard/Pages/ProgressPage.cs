using System.ComponentModel;
using System.Drawing.Drawing2D;
using SetupBuilder.Core.Payload;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>Dosyaların çıkarılması ve ilerleme gösterimi.</summary>
public sealed class ProgressPage : WizardPage
{
    private readonly ThemedProgressBar _bar;
    private readonly Label _status;
    private readonly Label _detail;
    private bool _running;
    private bool _finished;

    public ProgressPage(WizardContext context) : base(context)
    {
        _status = CreateBodyLabel(context.S.PreparingLabel);
        _status.Dock = DockStyle.Top;
        _status.Height = 26;

        _bar = new ThemedProgressBar(Theme) { Dock = DockStyle.Top, Height = 10 };

        _detail = CreateMutedLabel(string.Empty);
        _detail.Dock = DockStyle.Top;
        _detail.Height = 42;
        _detail.AutoEllipsis = true;

        Controls.Add(CreateSpacer());
        Controls.Add(_detail);
        Controls.Add(_bar);
        Controls.Add(_status);
    }

    public override string Title => Context.PortableMode ? Context.S.PortableExtractingTitle : Context.S.ProgressTitle;
    public override string Subtitle => Context.PortableMode ? Context.S.PortableExtractingSubtitle : Context.S.ProgressSubtitle;

    // Kurulum sürerken hiçbir yere gidilemez; yalnızca İptal etkindir.
    public override bool CanGoBack => false;
    public override bool CanGoNext => _finished;
    public override bool CanCancel => _running;

    public override void OnEnter()
    {
        if (_running || _finished) return;
        _ = RunInstallAsync();
    }

    private async Task RunInstallAsync()
    {
        _running = true;
        RefreshNavigation();

        // Progress<T> UI iş parçacığında oluşturulduğu için geri çağrılar
        // otomatik olarak UI iş parçacığına marshal edilir.
        var progress = new Progress<PayloadProgress>(OnProgress);
        var token = Host!.Cancellation.Token;
        var service = new InstallService();

        try
        {
            // Ağır G/Ç işini havuz iş parçacığında yap; UI donmasın.
            Context.Record = await Task.Run(() => service.Install(Context, progress, token), token);
            Context.Outcome = InstallOutcome.Succeeded;
        }
        catch (OperationCanceledException)
        {
            Context.Outcome = InstallOutcome.Cancelled;
        }
        catch (Exception ex)
        {
            Context.Outcome = InstallOutcome.Failed;
            Context.Failure = ex;
        }
        finally
        {
            _running = false;
            _finished = true;
            _bar.Value = 100;
            _status.Text = Context.S.FinalizingLabel;
            RefreshNavigation();
        }

        // Taşınabilir "çıkar ve çalıştır": başarılıysa uygulamayı başlat ve
        // sihirbazı kapat. Başlatılamazsa nedeni bitiş sayfasında gösterilir.
        if (Context.PortableMode && Context.Outcome == InstallOutcome.Succeeded)
        {
            if (TryLaunchApplication(out var error))
            {
                Host!.CloseAfterSuccess();
                return;
            }

            Context.Outcome = InstallOutcome.Failed;
            Context.Failure = new InvalidOperationException(
                string.Format(Context.S.PortableLaunchFailedFormat, Context.InstallPath, error));
        }

        Host!.GoNext();
    }

    /// <summary>Çıkarılan ana uygulamayı başlatır.</summary>
    private bool TryLaunchApplication(out string? error)
    {
        error = null;
        var exe = Context.MainExecutablePath;

        if (!File.Exists(exe))
        {
            error = exe;
            return false;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = exe,
                WorkingDirectory = Path.GetDirectoryName(exe) ?? Context.InstallPath,
                UseShellExecute = true
            })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            error = ex.Message;
            return false;
        }
    }

    private void OnProgress(PayloadProgress p)
    {
        _bar.Value = p.Percent;

        _status.Text = p.Phase switch
        {
            PayloadPhase.Extracting => Context.S.ProgressTitle,
            PayloadPhase.InstallingPrerequisites => Context.S.PrerequisitesInstallingLabel,
            PayloadPhase.DownloadingPackage => Context.S.DownloadingPackageLabel,
            PayloadPhase.Completed => Context.S.FinalizingLabel,
            _ => Context.S.PreparingLabel
        };

        _detail.Text = p.CurrentItem ?? string.Empty;
    }
}

/// <summary>
/// Temaya uygun ilerleme çubuğu.
/// </summary>
/// <remarks>
/// Windows'un standart ProgressBar'ı görsel stiller yüzünden renklendirilemez;
/// vurgu rengini uygulayabilmek için kendimiz çiziyoruz.
/// </remarks>
internal sealed class ThemedProgressBar : Control
{
    private readonly WizardTheme _theme;
    private double _value;

    public ThemedProgressBar(WizardTheme theme)
    {
        _theme = theme;

        // SupportsTransparentBackColor ZORUNLU.
        // Button, Label ve Panel bu bayragi kendi kurucularinda acar; ama biz
        // dogrudan Control'den turedigimiz icin acmazsak BackColor'a
        // Color.Transparent atamak ArgumentException firlatir:
        //   "Control does not support transparent background colors."
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);

        BackColor = Color.Transparent;
    }

    /// <summary>0..100 arası doluluk.</summary>
    /// <remarks>
    /// WFO1000: Yazılabilir bir özellik olduğu için serileştirme davranışı
    /// açıkça belirtilmeli. Tamamen çalışma zamanına ait bir değer.
    /// </remarks>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(value, 0, 100);
            if (Math.Abs(clamped - _value) < 0.5) return;   // gereksiz yeniden çizim yapma
            _value = clamped;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var radius = Math.Max(0, Height / 2);
        var track = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));

        using (var path = WizardTheme.RoundedRect(track, radius))
        using (var brush = new SolidBrush(Blend(_theme.Accent, _theme.WindowBackground, 0.82)))
            g.FillPath(brush, path);

        var filled = (int)(track.Width * (_value / 100.0));
        if (filled <= 0) return;

        var fill = new Rectangle(0, 0, Math.Max(radius * 2, filled), track.Height);
        using (var path = WizardTheme.RoundedRect(fill, radius))
        using (var brush = new SolidBrush(_theme.Accent))
            g.FillPath(brush, path);
    }

    private static Color Blend(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t),
        (int)(a.G + (b.G - a.G) * t),
        (int)(a.B + (b.B - a.B) * t));
}
