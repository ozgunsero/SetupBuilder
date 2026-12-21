using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>1. adım: karşılama ve ürün özeti (yükseltmede kurulu sürüm bilgisi).</summary>
public sealed class WelcomePage : WizardPage
{
    public WelcomePage(WizardContext context) : base(context)
    {
        var product = context.Manifest.Product;

        var body = CreateBodyLabel(string.Format(context.S.WelcomeBodyFormat, product.Name));

        var publisher = CreateMutedLabel(string.Format(context.S.PublisherFormat, product.Publisher));
        publisher.Dock = DockStyle.Bottom;
        publisher.Height = 24;

        var description = CreateBodyLabel(product.Description ?? string.Empty);
        description.Dock = DockStyle.Bottom;
        description.Height = 44;
        description.ForeColor = Theme.MutedText;

        // Dock sırası: Fill en önce eklenmeli.
        Controls.Add(body);

        if (UpgradeText(context) is { } upgrade)
        {
            var info = CreateBodyLabel(upgrade);
            info.Dock = DockStyle.Top;
            info.Height = 52;
            info.ForeColor = Theme.Accent;
            Controls.Add(info);
        }

        if (context.Manifest.Payload.IsWebInstaller && context.Manifest.Payload.RemotePackageBytes > 0)
        {
            var note = CreateMutedLabel(string.Format(context.S.WebInstallerNoteFormat,
                DiskSpace.Format(context.Manifest.Payload.RemotePackageBytes)));
            note.Dock = DockStyle.Bottom;
            note.Height = 24;
            Controls.Add(note);
        }

        Controls.Add(description);
        Controls.Add(publisher);
    }

    private static string? UpgradeText(WizardContext c)
    {
        if (c.Existing is not { } e) return null;
        var p = c.Manifest.Product;
        return e.Kind switch
        {
            UpgradeKind.Upgrade => string.Format(c.S.UpgradeInfoFormat, p.Name, e.Version, p.Version),
            UpgradeKind.Reinstall => string.Format(c.S.ReinstallInfoFormat, p.Name, p.Version),
            UpgradeKind.Downgrade => string.Format(c.S.DowngradeInfoFormat, p.Name, e.Version, p.Version),
            _ => null
        };
    }

    public override string Title => Context.Existing?.Kind == UpgradeKind.Upgrade
        ? Context.S.UpgradeWelcomeTitle
        : Context.S.WelcomeTitle;

    public override string Subtitle =>
        string.Format(Context.S.WelcomeSubtitleFormat, Context.Manifest.Product.Name, Context.Manifest.Product.Version);

    public override bool CanGoBack => false;
}
