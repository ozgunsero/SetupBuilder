using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>Normal kurulum / taşınabilir (portable) kurulum seçimi.</summary>
/// <remarks>
/// Yalnızca paket taşınabilir modu destekliyorsa gösterilir. Makine geneli bir
/// pakette yönetici izni sihirbaz başında İSTENMEZ (taşınabilir mod buna ihtiyaç
/// duymaz); kullanıcı normal kurulumu seçtiğinde burada istenir ve kurulum
/// yükseltilmiş kopyaya devredilir.
///
/// TAŞINABİLİR AKIŞ: hedef klasör (geçici klasör veya kullanıcının seçtiği klasör)
/// doğrudan bu sayfada seçilir. "Çıkar ve Çalıştır" denince tanıtım, konum ve
/// kısayol adımları atlanır; dosyalar çıkarılır, uygulama başlatılır ve sihirbaz
/// kapanır (bkz. <see cref="ProgressPage"/>).
/// </remarks>
public sealed class InstallModePage : WizardPage
{
    private readonly RadioButton _normal;
    private readonly RadioButton _portable;
    private readonly RadioButton _toTemp;
    private readonly RadioButton _toFolder;
    private readonly TextBox _folder = new();
    private readonly Button _browse;
    private readonly Panel _portableOptions;

    public InstallModePage(WizardContext context) : base(context)
    {
        _normal = Theme.CreateRadioButton(context.S.ModeNormal);
        _normal.Dock = DockStyle.Top;
        _normal.Checked = !context.PortableMode;
        _normal.CheckedChanged += (_, _) => { if (_normal.Checked) SelectNormal(); };

        var normalHint = CreateMutedLabel(context.S.ModeNormalHint);
        normalHint.Dock = DockStyle.Top;
        normalHint.Height = 40;
        normalHint.Padding = new Padding(18, 0, 0, 0);

        _portable = Theme.CreateRadioButton(context.S.ModePortable);
        _portable.Dock = DockStyle.Top;
        _portable.Checked = context.PortableMode;
        _portable.CheckedChanged += (_, _) => { if (_portable.Checked) SelectPortable(); };

        var portableHint = CreateMutedLabel(context.S.ModePortableHint);
        portableHint.Dock = DockStyle.Top;
        portableHint.Height = 36;
        portableHint.Padding = new Padding(18, 0, 0, 0);

        // --- Taşınabilir hedef seçenekleri -----------------------------------
        // Ayrı bir kapta olmaları ŞART: aynı kaptaki RadioButton'lar tek grup
        // sayılır; yoksa "geçici klasör" seçilince "Normal/Taşınabilir" seçimi düşer.
        _toTemp = Theme.CreateRadioButton(context.S.ModePortableTemp);
        _toTemp.Dock = DockStyle.Top;
        _toTemp.Height = 26;
        _toTemp.Checked = true;
        _toTemp.CheckedChanged += (_, _) => UpdatePortableTarget();

        _toFolder = Theme.CreateRadioButton(context.S.ModePortableFolder);
        _toFolder.Dock = DockStyle.Top;
        _toFolder.Height = 26;
        _toFolder.CheckedChanged += (_, _) => UpdatePortableTarget();

        _folder.Dock = DockStyle.Fill;
        _folder.Text = context.PortableInstallPath;
        _folder.Font = Theme.BodyFont;
        _folder.ForeColor = Theme.BodyText;
        _folder.BackColor = Theme.WindowBackground;
        _folder.BorderStyle = BorderStyle.FixedSingle;
        _folder.TextChanged += (_, _) => UpdatePortableTarget();

        _browse = Theme.CreateButton(context.S.Browse, primary: false);
        _browse.Size = new Size(100, 26);
        _browse.Margin = new Padding(8, 0, 0, 0);
        _browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _browse.Click += (_, _) => BrowseForFolder();

        var folderRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 32,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(18, 0, 0, 0),
            BackColor = Color.Transparent
        };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        folderRow.Controls.Add(_folder, 0, 0);
        folderRow.Controls.Add(_browse, 1, 0);

        _portableOptions = new Panel
        {
            Dock = DockStyle.Top,
            Height = 26 + 26 + 32 + 4,
            Padding = new Padding(18, 0, 0, 0),
            BackColor = Color.Transparent
        };
        // Dock.Top ters sırayla yerleşir: en son eklenen en üstte görünür.
        _portableOptions.Controls.Add(folderRow);
        _portableOptions.Controls.Add(_toFolder);
        _portableOptions.Controls.Add(_toTemp);

        Controls.Add(CreateSpacer());
        Controls.Add(_portableOptions);
        Controls.Add(portableHint);
        Controls.Add(_portable);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
        Controls.Add(normalHint);
        Controls.Add(_normal);

        UpdateOptionsEnabled();
    }

    public override string Title => Context.S.ModeTitle;
    public override string Subtitle => Context.S.ModeSubtitle;

    /// <summary>Taşınabilir seçiliyken düğme "Çıkar ve Çalıştır" olur.</summary>
    public override string? NextTextOverride => Context.PortableMode ? Context.S.ExtractAndRun : null;

    public override void OnEnter()
    {
        // Geri gelindiyse görünüm bağlamla uyumlu olsun.
        if (Context.PortableMode) UpdatePortableTarget();
        UpdateOptionsEnabled();
    }

    private void SelectNormal()
    {
        var wasPortablePath = string.Equals(Context.InstallPath, PortableTarget(), StringComparison.OrdinalIgnoreCase);
        Context.SetPortableMode(false);
        if (wasPortablePath) Context.InstallPath = Context.NormalInstallPath;

        UpdateOptionsEnabled();
        RefreshNavigation();
    }

    private void SelectPortable()
    {
        Context.SetPortableMode(true);
        UpdatePortableTarget();
        UpdateOptionsEnabled();
        RefreshNavigation();
    }

    /// <summary>Seçili taşınabilir hedefi bağlama yazar.</summary>
    private void UpdatePortableTarget()
    {
        _folder.Enabled = _browse.Enabled = _portable.Checked && _toFolder.Checked;
        if (Context.PortableMode) Context.InstallPath = PortableTarget();
    }

    private string PortableTarget() => _toTemp.Checked ? Context.PortableTempPath : _folder.Text.Trim();

    private void UpdateOptionsEnabled()
    {
        _portableOptions.Enabled = _portable.Checked;
        _folder.Enabled = _browse.Enabled = _portable.Checked && _toFolder.Checked;
    }

    private void BrowseForFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = Context.S.DestinationPickerTitle,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };

        var start = _folder.Text;
        while (!string.IsNullOrEmpty(start) && !Directory.Exists(start))
            start = Path.GetDirectoryName(start);
        if (!string.IsNullOrEmpty(start)) dialog.SelectedPath = start;

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        // Kullanıcı üst klasörü seçerse (ör. USB kökü) ürün adını otomatik ekle.
        var chosen = dialog.SelectedPath;
        var productFolder = PathTokens.SanitizeFolderName(Context.Manifest.Product.Name);
        if (!string.Equals(new DirectoryInfo(chosen).Name, productFolder, StringComparison.OrdinalIgnoreCase))
            chosen = Path.Combine(chosen, productFolder);

        _folder.Text = chosen;
    }

    /// <summary>
    /// Taşınabilirde hedef klasörü doğrular; normal kurulum yönetici izni
    /// gerektiriyorsa yükseltilmiş kopyaya devreder.
    /// </summary>
    public override bool TryLeaveForward()
    {
        if (Context.PortableMode)
        {
            // Geçici klasör bizim önceki çıkarmamız olabilir: sormadan üzerine yaz.
            var askIfNotEmpty = !_toTemp.Checked;
            if (!DestinationPage.ValidateTarget(this, Context, PortableTarget(), askIfNotEmpty, out var full))
            {
                if (_toFolder.Checked) _folder.Focus();
                return false;
            }

            Context.InstallPath = full;
            return true;
        }

        // Daha yeni sürüm kuruluyken normal kurulum engellenir (taşınabilir serbest).
        if (Context.IsDowngradeBlocked)
        {
            MessageBox.Show(this, Context.DowngradeBlockedMessage, Context.S.Warning,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        var needsElevation = Context.Manifest.Install.Scope == InstallScope.PerMachine
                             && !Elevation.IsElevated();
        if (!needsElevation) return true;

        if (Elevation.RelaunchElevated(Program.ElevatedHandoffArguments))
        {
            Host!.CloseForHandoff();
            return false;
        }

        MessageBox.Show(this, Context.S.ElevationRequired, Context.S.Warning,
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }
}
