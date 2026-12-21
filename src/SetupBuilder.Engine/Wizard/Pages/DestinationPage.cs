using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>Kurulum dizini seçimi ve disk alanı kontrolü.</summary>
public sealed class DestinationPage : WizardPage
{
    private readonly TextBox _path = new();
    private readonly Button _browse;
    private readonly Label _required;
    private readonly Label _available;

    public DestinationPage(WizardContext context) : base(context)
    {
        var allowChange = context.Manifest.Install.AllowUserPathChange;

        var label = CreateBodyLabel(context.S.DestinationLabel);
        label.Dock = DockStyle.Top;
        label.Height = 26;

        _path.Dock = DockStyle.Fill;
        _path.Text = context.InstallPath;
        _path.ReadOnly = !allowChange;
        _path.Font = Theme.BodyFont;
        _path.ForeColor = Theme.BodyText;
        // Zemin de temadan gelmeli: koyu temada açık metin, varsayılan beyaz kutuda okunmaz.
        _path.BackColor = Theme.WindowBackground;
        _path.BorderStyle = BorderStyle.FixedSingle;
        _path.TextChanged += (_, _) =>
        {
            Context.InstallPath = _path.Text;
            UpdateSpaceLabels();
        };

        _browse = Theme.CreateButton(context.S.Browse, primary: false);
        _browse.Size = new Size(100, 26);
        _browse.Margin = new Padding(8, 0, 0, 0);
        _browse.Enabled = allowChange;
        _browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _browse.Click += (_, _) => BrowseForFolder();

        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 34,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.Controls.Add(_path, 0, 0);
        row.Controls.Add(_browse, 1, 0);

        _required = CreateMutedLabel(string.Empty);
        _required.Dock = DockStyle.Bottom;
        _required.Height = 24;

        _available = CreateMutedLabel(string.Empty);
        _available.Dock = DockStyle.Bottom;
        _available.Height = 24;

        Controls.Add(CreateSpacer());
        Controls.Add(row);
        Controls.Add(label);
        Controls.Add(_available);
        Controls.Add(_required);
    }

    /// <summary>
    /// Taşınabilir modda klasör, kurulum türü sayfasında seçilir. Tür komut
    /// satırıyla kilitlendiyse (o sayfa yoksa) klasör burada seçilir.
    /// </summary>
    public override bool IsApplicable => !Context.PortableMode || Context.ModeLocked;

    public override string Title => Context.S.DestinationTitle;
    public override string Subtitle => Context.S.DestinationSubtitle;

    public override void OnEnter()
    {
        // Taşınabilir kurulumda klasör her zaman seçilebilir (USB bellek vb.).
        var allowChange = Context.PortableMode || Context.Manifest.Install.AllowUserPathChange;
        _path.ReadOnly = !allowChange;
        _browse.Enabled = allowChange;

        _path.Text = Context.InstallPath;
        UpdateSpaceLabels();
    }

    /// <summary>Gerekli/kullanılabilir alan etiketlerini günceller; yetersizse kırmızıya boyar.</summary>
    private void UpdateSpaceLabels()
    {
        var needed = Context.Manifest.Install.RequiredDiskBytes;
        _required.Text = string.Format(Context.S.SpaceRequiredFormat, DiskSpace.Format(needed));

        var free = DiskSpace.GetAvailableFreeSpace(_path.Text);
        if (free is null)
        {
            _available.Text = string.Format(Context.S.SpaceAvailableFormat, "—");
            _available.ForeColor = Theme.MutedText;
            return;
        }

        _available.Text = string.Format(Context.S.SpaceAvailableFormat, DiskSpace.Format(free.Value));
        _available.ForeColor = free.Value < needed ? Color.Firebrick : Theme.MutedText;
    }

    private void BrowseForFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = Context.S.DestinationPickerTitle,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true
        };

        // Var olan en yakın üst klasörü başlangıç noktası yap.
        var start = _path.Text;
        while (!string.IsNullOrEmpty(start) && !Directory.Exists(start))
            start = Path.GetDirectoryName(start);
        if (!string.IsNullOrEmpty(start)) dialog.SelectedPath = start;

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        // Kullanıcı üst klasörü seçerse ürün adını otomatik ekle.
        var chosen = dialog.SelectedPath;
        var productFolder = PathTokens.SanitizeFolderName(Context.Manifest.Product.Name);
        if (!string.Equals(new DirectoryInfo(chosen).Name, productFolder, StringComparison.OrdinalIgnoreCase))
            chosen = Path.Combine(chosen, productFolder);

        _path.Text = chosen;
    }

    /// <summary>İleri gitmeden önce yol geçerliliği ve disk alanı kontrolü.</summary>
    public override bool TryLeaveForward()
    {
        if (!ValidateTarget(this, Context, _path.Text, askIfNotEmpty: true, out var full))
        {
            _path.Focus();
            return false;
        }

        Context.InstallPath = full;
        return true;
    }

    /// <summary>
    /// Hedef klasörü doğrular: tam yol, sürücü, disk alanı, dolu klasör onayı ve
    /// (taşınabilir modda) yazma izni. Hata mesajını kendisi gösterir.
    /// </summary>
    /// <param name="askIfNotEmpty">
    /// false ise dolu klasör için onay sorulmaz (ör. geçici klasöre yeniden çıkarma).
    /// </param>
    internal static bool ValidateTarget(IWin32Window owner, WizardContext context, string? rawPath,
                                        bool askIfNotEmpty, out string full)
    {
        full = string.Empty;
        var s = context.S;
        var raw = rawPath?.Trim() ?? string.Empty;

        bool Fail(string message)
        {
            MessageBox.Show(owner, message, s.Error, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (string.IsNullOrEmpty(raw)) return Fail(s.InvalidPath);
        if (!Path.IsPathFullyQualified(raw)) return Fail(s.PathNotRooted);

        try { full = Path.GetFullPath(raw); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Fail(s.InvalidPath);
        }

        var free = DiskSpace.GetAvailableFreeSpace(full);
        if (free is null) return Fail(s.DriveNotFound);
        if (free.Value < context.Manifest.Install.RequiredDiskBytes) return Fail(s.NotEnoughSpace);

        // Yükseltme/onarım: mevcut kurulumun klasörü elbette doludur; sorma.
        var isExistingInstall = !context.PortableMode && context.Existing?.InstallLocation is { } loc &&
            string.Equals(Path.TrimEndingDirectorySeparator(full), Path.TrimEndingDirectorySeparator(loc),
                          StringComparison.OrdinalIgnoreCase);

        if (askIfNotEmpty && !isExistingInstall && Directory.Exists(full) && Directory.EnumerateFileSystemEntries(full).Any())
        {
            if (!context.Manifest.Install.AllowOverwriteExisting)
                return Fail(s.OverwriteNotAllowed);

            var answer = MessageBox.Show(owner,
                string.Format(s.FolderNotEmptyFormat, full),
                s.Warning, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes) return false;
        }

        // Taşınabilir kurulum yönetici izni istemez; klasöre yazılamıyorsa bunu
        // dosya kopyalanırken değil, şimdi söyle.
        if (context.PortableMode && !CanWrite(full)) return Fail(s.PortableNoWriteAccess);

        return true;
    }

    /// <summary>Klasöre (ya da var olan en yakın üst klasörüne) yazılabiliyor mu?</summary>
    private static bool CanWrite(string path)
    {
        var probeDir = path;
        while (!string.IsNullOrEmpty(probeDir) && !Directory.Exists(probeDir))
            probeDir = Path.GetDirectoryName(probeDir);
        if (string.IsNullOrEmpty(probeDir)) return false;

        var probe = Path.Combine(probeDir, $".sbwrite_{Guid.NewGuid():N}.tmp");
        try
        {
            using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
