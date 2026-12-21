using System.Runtime.Versioning;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>
/// Kurulum öncesi gerekli bileşenlerin durumunu ("Yüklü" / "Yüklenecek" /
/// "İndirilecek") listeler. Kurulumun kendisi ilerleme sayfasında, arka planda yapılır.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class PrerequisitesPage : WizardPage
{
    private readonly Panel _listPanel;
    private readonly Label _summaryLabel;

    public PrerequisitesPage(WizardContext context) : base(context)
    {
        var intro = CreateBodyLabel(context.S.PrerequisitesIntro);
        intro.Dock = DockStyle.Top;
        intro.Height = 42;

        _listPanel = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            BackColor = Color.Transparent
        };

        _summaryLabel = CreateMutedLabel(string.Empty);
        _summaryLabel.Dock = DockStyle.Top;
        _summaryLabel.Height = 52;
        _summaryLabel.Padding = new Padding(0, 10, 0, 0);

        Controls.Add(CreateSpacer());
        Controls.Add(_summaryLabel);
        Controls.Add(_listPanel);
        Controls.Add(intro);
    }

    /// <summary>Taşınabilir modda sisteme bileşen kurulmaz.</summary>
    public override bool IsApplicable => !Context.PortableMode;

    public override string Title => Context.S.PrerequisitesTitle;
    public override string Subtitle => Context.S.PrerequisitesSubtitle;

    public override void OnEnter()
    {
        _listPanel.Controls.Clear();
        Context.MissingPrerequisites.Clear();

        var items = Context.Manifest.Prerequisites;
        var missingCount = 0;
        var downloadCount = 0;

        // Dock.Top ters sırayla yerleşir: sondan başa ekle ki liste manifest sırasında görünsün.
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i];
            var installed = PrerequisiteService.IsInstalled(item);
            var download = !installed && PrerequisiteService.WillDownload(item);
            if (!installed)
            {
                Context.MissingPrerequisites.Add(item);
                missingCount++;
                if (download) downloadCount++;
            }

            var row = new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 4)
            };

            var nameLabel = CreateBodyLabel("• " + (string.IsNullOrWhiteSpace(item.DisplayName) ? item.Id : item.DisplayName));
            nameLabel.Dock = DockStyle.Fill;
            nameLabel.TextAlign = ContentAlignment.MiddleLeft;

            var statusLabel = new Label
            {
                Dock = DockStyle.Right,
                Width = 140,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(Theme.BodyFont, FontStyle.Bold),
                ForeColor = installed ? Color.FromArgb(34, 197, 94) : Theme.Accent,
                BackColor = Color.Transparent,
                Text = installed ? Context.S.PrerequisiteInstalled
                     : download ? Context.S.PrerequisiteWillDownload
                     : Context.S.PrerequisiteWillInstall
            };

            row.Controls.Add(nameLabel);
            row.Controls.Add(statusLabel);
            _listPanel.Controls.Add(row);
        }

        Context.MissingPrerequisites.Reverse();

        _summaryLabel.Text = missingCount == 0
            ? Context.S.PrerequisitesAllPresent
            : string.Format(Context.S.PrerequisitesMissingFormat, missingCount)
              + (downloadCount > 0 ? " " + Context.S.PrerequisitesDownloadNote : string.Empty);
    }
}
