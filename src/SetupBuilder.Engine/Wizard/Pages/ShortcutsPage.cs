namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>Masaüstü / Başlat Menüsü kısayol seçenekleri.</summary>
public sealed class ShortcutsPage : WizardPage
{
    private readonly CheckBox _desktop;
    private readonly CheckBox _startMenu;
    private readonly CheckBox _autoStart;

    public ShortcutsPage(WizardContext context) : base(context)
    {
        var shortcuts = context.Manifest.Shortcuts;

        _desktop = CreateCheckBox(context.S.DesktopShortcut);
        _desktop.Dock = DockStyle.Top;
        _desktop.Checked = context.CreateDesktopShortcut;
        _desktop.Visible = shortcuts.OfferDesktopShortcut;
        _desktop.CheckedChanged += (_, _) => Context.CreateDesktopShortcut = _desktop.Checked;

        _startMenu = CreateCheckBox(context.S.StartMenuShortcut);
        _startMenu.Dock = DockStyle.Top;
        _startMenu.Checked = context.CreateStartMenuShortcut;
        _startMenu.Visible = shortcuts.OfferStartMenuShortcut;
        _startMenu.CheckedChanged += (_, _) => Context.CreateStartMenuShortcut = _startMenu.Checked;

        _autoStart = CreateCheckBox(context.S.AutoStart);
        _autoStart.Dock = DockStyle.Top;
        _autoStart.Checked = context.CreateAutoStart;
        _autoStart.Visible = context.Manifest.Install.OfferAutoStart;
        _autoStart.CheckedChanged += (_, _) => Context.CreateAutoStart = _autoStart.Checked;

        // Dock.Top ters sırayla yerleşir: en son eklenen en üstte görünür.
        Controls.Add(CreateSpacer());
        Controls.Add(_autoStart);
        Controls.Add(_startMenu);
        Controls.Add(_desktop);
    }

    /// <summary>Taşınabilir kurulumda kısayol oluşturulmaz.</summary>
    public override bool IsApplicable => !Context.PortableMode;

    public override string Title => Context.S.ShortcutsTitle;
    public override string Subtitle => Context.S.ShortcutsSubtitle;
}
