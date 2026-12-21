using System.Diagnostics;
using SetupBuilder.Core.Install;
using SetupBuilder.Core.Manifest;
using SetupBuilder.Engine.Localization;
using SetupBuilder.Engine.Services;

namespace SetupBuilder.Engine.Uninstall;

/// <summary>
/// <c>Uninstall.exe --update [/silent] [--background]</c>: kurulu ürünün yeni
/// sürümünü denetler, indirir, doğrular ve kurulum dosyasını başlatır.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>(anahtarsız)</c> — "Güncelleştirmeleri denetle" kısayolu: sonucu her durumda bildirir.</item>
/// <item><c>--background</c> — oturum açılışı: yalnızca yeni sürüm varsa sorar; hata ve "güncel" sessizdir.</item>
/// <item><c>/silent</c> — betikler: sormaz, yeni sürümü sessiz kurulumla (<c>/silent --dir=...</c>) başlatır.</item>
/// </list>
/// Çıkış kodu: 0 güncel ya da güncelleme başlatıldı, 1 hata, 1223 kullanıcı vazgeçti.
/// Kurulum dosyası başlatıldıktan sonra bu süreç hemen çıkar: yeni sürüm
/// Uninstall.exe'nin üzerine yazacağı için beklemek dosyayı kilitlerdi.
/// </remarks>
internal static class UpdateRunner
{
    public const string UpdateSwitch = "--update";
    public const string BackgroundSwitch = "--background";

    public static int Run(string installDirectory, bool silent, bool background)
    {
        InstallationRecord record;
        try
        {
            record = UninstallService.LoadRecord(installDirectory);
        }
        catch (Exception ex)
        {
            if (!silent && !background) Show(ex.Message, MessageBoxIcon.Error);
            return 1;
        }

        Strings.Initialize(record.Language);
        var s = Strings.Current;
        var interactive = !silent && !background;

        if (record.Update is not { IsConfigured: true } options)
        {
            if (interactive) Show(s.UpdateNotConfigured, MessageBoxIcon.Information);
            return 1;
        }

        // --- Denetle ----------------------------------------------------------
        UpdateInfo latest;
        try
        {
            latest = UpdateService.GetLatest(options);
        }
        catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException
                                       or TaskCanceledException or System.Text.Json.JsonException or IOException)
        {
            if (interactive) Show(string.Format(s.UpdateCheckFailedFormat, ex.Message), MessageBoxIcon.Warning);
            else if (silent) WriteError(ex.Message);
            return 1;
        }

        if (ProductVersion.Compare(latest.Version, record.ProductVersion) <= 0)
        {
            if (interactive)
                Show(string.Format(s.UpdateUpToDateFormat, record.ProductName, record.ProductVersion), MessageBoxIcon.Information);
            return 0;
        }

        // --- Sor ---------------------------------------------------------------
        if (!silent)
        {
            var notes = string.IsNullOrWhiteSpace(latest.Notes)
                ? string.Empty
                : Environment.NewLine + Truncate(latest.Notes.Trim(), 900) + Environment.NewLine;
            var answer = MessageBox.Show(
                string.Format(s.UpdateAvailableFormat, record.ProductName, record.ProductVersion, latest.Version, notes),
                $"{record.ProductName} - {s.UpdateTitle}", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return 1223;
        }

        // --- İndir -------------------------------------------------------------
        var folder = Path.Combine(Path.GetTempPath(), "SetupBuilder-update", Guid.NewGuid().ToString("N"));
        string setupPath;
        try
        {
            setupPath = silent
                ? FileDownloader.Download(latest.DownloadUrl, folder, latest.FileName, latest.FileName,
                    latest.Sha256, null, CancellationToken.None)
                : DownloadWithProgress(record, latest, folder);
        }
        catch (OperationCanceledException)
        {
            return 1223;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or HttpRequestException)
        {
            if (silent) WriteError(ex.Message);
            else Show(string.Format(s.UpdateFailedFormat, ex.Message), MessageBoxIcon.Error);
            return 1;
        }

        // --- Başlat ------------------------------------------------------------
        try
        {
            var psi = new ProcessStartInfo(setupPath)
            {
                UseShellExecute = true,
                WorkingDirectory = folder,
                Arguments = silent ? $"/silent --dir=\"{record.InstallPath}\"" : string.Empty
            };
            Process.Start(psi)?.Dispose();
            return 0;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            if (silent) WriteError(ex.Message);
            else if (ex.NativeErrorCode != 1223) Show(string.Format(s.UpdateFailedFormat, ex.Message), MessageBoxIcon.Error);
            return ex.NativeErrorCode == 1223 ? 1223 : 1;
        }
    }

    /// <summary>İlerleme penceresiyle indirir; kullanıcı pencereyi kapatırsa iptal eder.</summary>
    private static string DownloadWithProgress(InstallationRecord record, UpdateInfo latest, string folder)
    {
        using var cts = new CancellationTokenSource();
        using var form = new Form
        {
            Text = $"{record.ProductName} - {Strings.Current.UpdateTitle}",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterScreen,
            ClientSize = new Size(440, 110),
            Font = SystemFonts.MessageBoxFont
        };
        var label = new Label
        {
            Text = string.Format(Strings.Current.UpdateDownloadingFormat, record.ProductName, latest.Version),
            Location = new Point(16, 16), Size = new Size(408, 40), AutoEllipsis = true
        };
        var bar = new ProgressBar { Location = new Point(16, 64), Size = new Size(408, 20), Maximum = 1000 };
        form.Controls.Add(label);
        form.Controls.Add(bar);

        string? result = null;
        Exception? failure = null;
        var finished = false;

        form.Shown += async (_, _) =>
        {
            try
            {
                result = await Task.Run(() => FileDownloader.Download(
                    latest.DownloadUrl, folder, latest.FileName, latest.FileName, latest.Sha256,
                    (done, total, text) => form.BeginInvoke(() =>
                    {
                        label.Text = text;
                        if (total > 0) bar.Value = (int)Math.Clamp(done * 1000 / total, 0, 1000);
                    }),
                    cts.Token));
            }
            catch (Exception ex) { failure = ex; }
            finished = true;
            form.Close();
        };
        form.FormClosing += (_, e) => { if (!finished) cts.Cancel(); };

        Application.Run(form);

        if (failure is not null)
        {
            if (cts.IsCancellationRequested) throw new OperationCanceledException();
            if (failure is InvalidOperationException or IOException or HttpRequestException) throw failure;
            throw new InvalidOperationException(failure.Message, failure);
        }
        return result ?? throw new OperationCanceledException();
    }

    private static void Show(string text, MessageBoxIcon icon) =>
        MessageBox.Show(text, Strings.Current.UpdateTitle, MessageBoxButtons.OK, icon);

    private static void WriteError(string text)
    {
        try { Console.Error.WriteLine(text); } catch (IOException) { }
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}
