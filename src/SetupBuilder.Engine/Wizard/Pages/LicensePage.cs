using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>EULA gösterimi ve onayı.</summary>
public sealed class LicensePage : WizardPage
{
    private readonly RichTextBox _text = new();
    private readonly CheckBox _accept;
    private readonly bool _requireAcceptance;

    public LicensePage(WizardContext context) : base(context)
    {
        var license = context.Manifest.License!;
        _requireAcceptance = license.RequireAcceptance;

        _text.Dock = DockStyle.Fill;
        _text.ReadOnly = true;
        _text.BorderStyle = BorderStyle.FixedSingle;
        _text.BackColor = Theme.WindowBackground;
        _text.ForeColor = Theme.BodyText;
        _text.Font = Theme.BodyFont;
        _text.DetectUrls = true;
        LoadLicenseText(license);

        _accept = CreateCheckBox(context.S.LicenseAccept);
        _accept.Dock = DockStyle.Bottom;
        _accept.Checked = context.LicenseAccepted;
        _accept.Visible = _requireAcceptance;
        _accept.CheckedChanged += (_, _) =>
        {
            Context.LicenseAccepted = _accept.Checked;
            RefreshNavigation();
        };

        Controls.Add(_text);
        Controls.Add(_accept);
    }

    /// <summary>
    /// Taşınabilir "çıkar ve çalıştır" akışında yalnızca kabul zorunluysa gösterilir.
    /// </summary>
    public override bool IsApplicable => !Context.PortableMode || _requireAcceptance;

    public override string Title => Context.S.LicenseTitle;
    public override string Subtitle => Context.S.LicenseSubtitle;

    /// <summary>Onay zorunluysa kutu işaretlenmeden ileri gidilemez.</summary>
    public override bool CanGoNext => !_requireAcceptance || _accept.Checked;

    private void LoadLicenseText(LicenseInfo license)
    {
        try
        {
            using var stream = Context.Package.OpenAsset(license.AssetName);
            if (stream is null)
            {
                _text.Text = "(Lisans metni pakette bulunamadı.)";
                return;
            }

            // RichTextBox.LoadFile konumlanabilir akış ister; ZIP girdisi konumlanamaz.
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            buffer.Position = 0;

            if (license.Format == LicenseFormat.Rtf)
            {
                _text.LoadFile(buffer, RichTextBoxStreamType.RichText);
            }
            else
            {
                using var reader = new StreamReader(buffer, System.Text.Encoding.UTF8);
                _text.Text = reader.ReadToEnd();
            }
        }
        catch (Exception ex)
        {
            _text.Text = "(Lisans metni okunamadı: " + ex.Message + ")";
        }
    }
}
