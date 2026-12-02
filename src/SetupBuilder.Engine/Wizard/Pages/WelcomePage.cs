namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>1. adım: karşılama ve ürün özeti.</summary>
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
        Controls.Add(description);
        Controls.Add(publisher);
    }

    public override string Title => Context.S.WelcomeTitle;

    public override string Subtitle =>
        string.Format(Context.S.WelcomeSubtitleFormat, Context.Manifest.Product.Name, Context.Manifest.Product.Version);

    public override bool CanGoBack => false;
}
