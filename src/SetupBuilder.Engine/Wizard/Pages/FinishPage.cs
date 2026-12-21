using System.Diagnostics;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>Sonuç özeti ve isteğe bağlı uygulama başlatma.</summary>
public sealed class FinishPage : WizardPage
{
    private readonly Label _body;
    private readonly CheckBox _run;
    private readonly TextBox _errorDetail = new();

    public FinishPage(WizardContext context) : base(context)
    {
        _body = CreateBodyLabel(string.Empty);
        _body.Dock = DockStyle.Top;
        _body.Height = 96;

        _run = CreateCheckBox(string.Empty);
        _run.Dock = DockStyle.Top;
        _run.Visible = false;
        _run.CheckedChanged += (_, _) => Context.RunAfterInstall = _run.Checked;

        _errorDetail.Dock = DockStyle.Fill;
        _errorDetail.Multiline = true;
        _errorDetail.ReadOnly = true;
        _errorDetail.ScrollBars = ScrollBars.Vertical;
        _errorDetail.BorderStyle = BorderStyle.FixedSingle;
        _errorDetail.Visible = false;
        _errorDetail.Font = new Font("Consolas", 8.5f);
        _errorDetail.BackColor = Theme.WindowBackground;
        _errorDetail.ForeColor = Theme.BodyText;

        Controls.Add(_errorDetail);
        Controls.Add(_run);
        Controls.Add(_body);
    }

    public override string Title => Context.Outcome switch
    {
        InstallOutcome.Succeeded => Context.S.FinishTitle,
        InstallOutcome.Cancelled => Context.S.CancelledTitle,
        _ => Context.S.FailedTitle
    };

    public override string Subtitle => Context.Manifest.Product.Name;

    public override bool CanGoBack => false;
    public override bool IsFinalPage => true;

    public override void OnEnter()
    {
        switch (Context.Outcome)
        {
            case InstallOutcome.Succeeded:
                _body.Text = Context.PortableMode
                    ? string.Format(Context.S.PortableFinishBodyFormat, Context.Manifest.Product.Name, Context.InstallPath)
                    : string.Format(Context.S.FinishBodyFormat, Context.Manifest.Product.Name);
                _run.Text = string.Format(Context.S.RunAfterInstallFormat, Context.Manifest.Product.Name);
                _run.Checked = Context.RunAfterInstall;
                _run.Visible = Context.Manifest.Install.OfferRunAfterInstall
                               && File.Exists(Context.MainExecutablePath);
                break;

            case InstallOutcome.Cancelled:
                _body.Text = Context.S.CancelledBody;
                break;

            default:
                _body.Text = Context.S.FailedBody;
                _errorDetail.Text = Context.Failure?.Message ?? string.Empty;
                _errorDetail.Visible = true;
                break;
        }

        RefreshNavigation();
    }

    /// <summary>Sihirbaz kapanmadan hemen önce uygulamayı başlatır.</summary>
    public override bool TryLeaveForward()
    {
        if (Context.Outcome == InstallOutcome.Succeeded && _run.Visible && _run.Checked)
            LaunchApplication();

        return true;
    }

    private void LaunchApplication()
    {
        try
        {
            // Kurulum yönetici olarak çalışıyorsa uygulamayı explorer.exe üzerinden
            // standart kullanıcı oturumunda başlat: aksi hâlde uygulama da yönetici
            // olarak açılır (ör. sanal sürücüler "Bu Bilgisayar"da görünmez,
            // sürükle-bırak çalışmaz).
            if (Services.Elevation.IsElevated())
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{Context.MainExecutablePath}\"",
                    UseShellExecute = true
                });
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = Context.MainExecutablePath,
                WorkingDirectory = Context.InstallPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Context.S.Error, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
