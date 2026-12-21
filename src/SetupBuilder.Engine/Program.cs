using SetupBuilder.Core.Manifest;
using SetupBuilder.Core.Payload;
using SetupBuilder.Engine.Localization;
using SetupBuilder.Engine.Services;
using SetupBuilder.Engine.Uninstall;
using SetupBuilder.Engine.Wizard;

namespace SetupBuilder.Engine;

/// <summary>
/// Installer Engine giriş noktası.
/// Bu exe iki farklı rolde çalışır:
///   1) Setup.exe   -> sonuna payload eklenmiş hâli; kurulum sihirbazını açar.
///   2) Uninstall.exe -> "--uninstall" anahtarıyla; kaldırma akışını yürütür (Adım 4).
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Beklenmeyen bir hata sessizce cikmasin.
        // Kurulum motoru bir konsol uygulamasi degil; hata yakalanmazsa
        // pencere hic acilmadan surec sonlanir ve kullanici hicbir sey gormez.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => HataGoster(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => HataGoster(e.ExceptionObject as Exception);

        try
        {
            return Calistir(args);
        }
        catch (Exception ex)
        {
            HataGoster(ex);
            return 1603;   // ERROR_INSTALL_FAILURE
        }
    }

    /// <summary>Yakalanan hatayi kullaniciya gosterir.</summary>
    private static void HataGoster(Exception? ex)
    {
        MessageBox.Show(
            "Kurulum baslatilamadi." + Environment.NewLine + Environment.NewLine +
            (ex?.ToString() ?? "(bilinmeyen hata)"),
            "Setup - Beklenmeyen hata",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static int Calistir(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // --- Kaldırma modu ---------------------------------------------------
        // Kaldirma modu iki sekilde tetiklenir:
        //   1) "--uninstall" anahtari - registry UninstallString boyle cagirir
        //   2) Dosya adinin Uninstall.exe olmasi - kullanici cift tikladiginda
        //      arguman gelmez; bu durumda Engine kendini Setup.exe sanip
        //      icinde payload arar ve hata verirdi.
        // --- Güncelleme modu (Uninstall.exe --update) -------------------------
        if (args.Any(a => string.Equals(a, UpdateRunner.UpdateSwitch, StringComparison.OrdinalIgnoreCase)))
            return UpdateRunner.Run(
                Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory,
                silent: args.Any(a => string.Equals(a, SilentOption, StringComparison.OrdinalIgnoreCase)),
                background: args.Any(a => string.Equals(a, UpdateRunner.BackgroundSwitch, StringComparison.OrdinalIgnoreCase)));

        if (KaldirmaModuMu(args))
            return RunUninstall(args);

        return RunSetup(args);
    }

    /// <summary>Kurulum türünü komut satırından belirler: "--mode=normal" veya "--mode=portable".</summary>
    private const string ModeOption = "--mode=";

    /// <summary>Karşılama sayfasını atlar (yükseltilmiş kopyaya devirde kullanılır).</summary>
    private const string SkipWelcomeOption = "--skip-welcome";

    /// <summary>Normal kurulumu yönetici yetkisiyle sürdürecek kopyanın argümanları.</summary>
    internal const string ElevatedHandoffArguments = ModeOption + "normal " + SkipWelcomeOption;

    /// <summary>"--mode=" değeri: true = taşınabilir, false = normal, null = belirtilmedi.</summary>
    private static bool? ParseMode(string[] args)
    {
        foreach (var a in args)
        {
            if (!a.StartsWith(ModeOption, StringComparison.OrdinalIgnoreCase)) continue;
            var value = a[ModeOption.Length..];
            if (value.Equals("portable", StringComparison.OrdinalIgnoreCase)) return true;
            if (value.Equals("normal", StringComparison.OrdinalIgnoreCase)) return false;
        }
        return null;
    }

    // Bu surec kaldirma modunda mi calisiyor?
    private static bool KaldirmaModuMu(string[] args)
    {
        foreach (var a in args)
        {
            if (string.Equals(a, ManifestConstants.UninstallSwitch, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Kurulum dizinine birakilan kopyanin adi Uninstall.exe olur.
        var ad = Path.GetFileName(Environment.ProcessPath ?? string.Empty);
        return string.Equals(ad, ManifestConstants.UninstallerFileName, StringComparison.OrdinalIgnoreCase);
    }

    private static int RunSetup(string[] args)
    {
        PayloadPackage package;

        // --- 1) Payload'ı aç -------------------------------------------------
        try
        {
            package = PayloadPackage.OpenSelf();
        }
        catch (PayloadException ex)
        {
            // Payload yoksa bu dosya muhtemelen ham şablondur (Builder henüz paketlememiş).
            MessageBox.Show(ex.Message, "Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 2;
        }

        using (package)
        {
            var manifest = package.Manifest;
            Strings.Initialize(manifest.Ui.Language);

            // Taşınabilir mod yalnızca paket izin veriyorsa seçilebilir.
            var presetPortable = ParseMode(args);
            if (presetPortable == true && !manifest.Install.AllowPortableMode) presetPortable = null;

            // --- 1b) Sürüm düşürme engeli -----------------------------------
            // Taşınabilir mod seçilebiliyorsa karar kurulum türü sayfasına kalır.
            var silentRequested = args.Any(a => string.Equals(a, SilentOption, StringComparison.OrdinalIgnoreCase));
            if (!manifest.Install.AllowDowngrade && presetPortable != true &&
                (!manifest.Install.AllowPortableMode || presetPortable == false || silentRequested) &&
                ExistingInstallService.Find(manifest) is { Kind: UpgradeKind.Downgrade } newer)
            {
                var msg = string.Format(Strings.Current.DowngradeBlockedFormat,
                    manifest.Product.Name, newer.Version, manifest.Product.Version);
                if (silentRequested) { try { Console.Error.WriteLine(msg); } catch (IOException) { } }
                else MessageBox.Show(msg, "Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1638;   // ERROR_PRODUCT_VERSION
            }

            // --- 2) Gerekliyse kendini yükselt -------------------------------
            // app.manifest 'asInvoker' olduğu için yetki kararını burada veriyoruz.
            // Taşınabilir mod sunuluyorsa karar, kullanıcı türü seçene kadar ertelenir
            // (InstallModePage): taşınabilir kurulum yönetici izni gerektirmez.
            var deferElevation = manifest.Install.AllowPortableMode && presetPortable is null;
            if (manifest.Install.Scope == InstallScope.PerMachine && presetPortable != true &&
                !deferElevation && !Elevation.IsElevated())
            {
                if (Elevation.RelaunchElevated(string.Join(' ', args.Select(QuoteArgument))))
                    return 0;   // yükseltilmiş kopya devraldı; bu süreç sessizce çıkar

                MessageBox.Show(Strings.Current.ElevationRequired, "Setup",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 5;   // ERROR_ACCESS_DENIED
            }

            // --- 3a) Sessiz kurulum ------------------------------------------
            if (args.Any(a => string.Equals(a, SilentOption, StringComparison.OrdinalIgnoreCase)))
                return RunSilentInstall(package, args, presetPortable == true);

            // --- 3) Sihirbazı çalıştır ---------------------------------------
            using var icon = LoadProductIcon(package);
            var context = new WizardContext(package)
            {
                ModeLocked = presetPortable is not null,
                SkipWelcome = args.Any(a => string.Equals(a, SkipWelcomeOption, StringComparison.OrdinalIgnoreCase))
            };
            if (presetPortable == true) context.SetPortableMode(true);
            using var host = new WizardHost(context, icon);

            Application.Run(host);

            return context.Outcome switch
            {
                InstallOutcome.Succeeded => 0,
                InstallOutcome.HandedOff => 0,     // yükseltilmiş kopya devraldı
                InstallOutcome.Cancelled => 1223,  // ERROR_CANCELLED
                InstallOutcome.Failed => 1603,     // ERROR_INSTALL_FAILURE
                _ => 1223
            };
        }
    }

    private const string DirOption = "--dir=";

    /// <summary>
    /// Sihirbazsız kurulum: <c>Setup.exe /silent [--dir=klasör] [--mode=portable]</c>.
    /// Varsayılan seçenekler kullanılır (kısayollar paketteki varsayılanlara göre),
    /// lisans kabul edilmiş sayılır, kurulum klasöründen çalışan uygulamalar sormadan
    /// kapatılır. Hata iletisi standart hata akışına yazılır.
    /// Çıkış kodu: 0 başarılı, 1603 kurulum hatası.
    /// </summary>
    private static int RunSilentInstall(PayloadPackage package, string[] args, bool portable)
    {
        using var context = new WizardContext(package) { LicenseAccepted = true };
        if (portable) context.SetPortableMode(true);

        var dir = args.FirstOrDefault(a => a.StartsWith(DirOption, StringComparison.OrdinalIgnoreCase));
        if (dir is not null)
        {
            var value = dir[DirOption.Length..].Trim().Trim('"');
            if (value.Length > 0) context.InstallPath = Path.GetFullPath(PathTokens.Expand(value, context.Manifest));
        }

        try
        {
            if (!portable && context.Manifest.Install.CloseRunningApplications)
            {
                var running = RunningAppService.Find(context.InstallPath, context.Manifest.Install.AdditionalProcessesToClose);
                if (running.Count > 0) RunningAppService.Close(running);
            }

            context.Record = new InstallService().Install(context, null, CancellationToken.None);
            context.Outcome = InstallOutcome.Succeeded;
            return 0;
        }
        catch (Exception ex)
        {
            context.Outcome = InstallOutcome.Failed;
            try { Console.Error.WriteLine(ex.Message); } catch (IOException) { }
            return 1603;
        }
    }

    /// <summary>Komut satırı anahtarları.</summary>
    private const string SourceOption = "--source";
    private const string SilentOption = "/silent";

    /// <summary>
    /// Kaldırma akışı.
    /// </summary>
    /// <remarks>
    /// ÇALIŞAN BİR EXE KENDİNİ SİLEMEZ. Bu yüzden akış iki aşamalıdır:
    ///
    ///   1. aşama — Uninstall.exe kurulum dizininde çalışır:
    ///      onay alır, kendini %TEMP%'e kopyalar, kopyayı
    ///      "--source &lt;kurulum dizini&gt;" ile başlatır ve ÇIKAR.
    ///
    ///   2. aşama — %TEMP%'teki kopya çalışır:
    ///      kurulum dizini artık kilitli değildir; Uninstall.exe dahil her şeyi siler,
    ///      en sonunda kendi kendini de silmesi için ayrı bir cmd süreci bırakır.
    /// </remarks>
    private static int RunUninstall(string[] args)
    {
        var silent = args.Any(a => string.Equals(a, SilentOption, StringComparison.OrdinalIgnoreCase));
        var sourceDirectory = GetOption(args, SourceOption);
        var isSecondStage = sourceDirectory is not null;

        var installDirectory = sourceDirectory
            ?? Path.GetDirectoryName(Environment.ProcessPath)
            ?? AppContext.BaseDirectory;

        // --- Envanteri oku ---------------------------------------------------
        Core.Install.InstallationRecord record;
        try
        {
            record = UninstallService.LoadRecord(installDirectory);
        }
        catch (Exception ex)
        {
            if (!silent)
                MessageBox.Show(ex.Message, "Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }

        // ================= 1. AŞAMA =================
        if (!isSecondStage)
        {
            if (!silent)
            {
                var confirm = MessageBox.Show(
                    $"{record.ProductName} {record.ProductVersion} bilgisayarınızdan kaldırılacak.\r\n\r\nDevam etmek istiyor musunuz?",
                    "Uninstall", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

                if (confirm != DialogResult.Yes) return 1223;   // ERROR_CANCELLED
            }

            try
            {
                var tempCopy = CopySelfToTemp();
                var arguments = $"{ManifestConstants.UninstallSwitch} {SourceOption} \"{installDirectory}\"" +
                                (silent ? " " + SilentOption : string.Empty);

                var startInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempCopy,
                    Arguments = arguments,
                    UseShellExecute = true,
                    // Yönetici gerekiyorsa yükseltmeyi burada iste; 2. aşama
                    // kurulum dizinine yazma yetkisiyle başlasın.
                    Verb = record.PerMachine && !Elevation.IsElevated() ? "runas" : string.Empty
                };

                System.Diagnostics.Process.Start(startInfo);
                return 0;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Kullanıcı UAC istemini reddetti.
                if (!silent)
                    MessageBox.Show(Strings.Current.ElevationRequired, "Uninstall",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 5;
            }
            catch (Exception ex)
            {
                if (!silent)
                    MessageBox.Show(ex.Message, "Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1603;
            }
        }

        // ================= 2. AŞAMA =================
        // Yükseltme 1. aşamada istendi; yine de olmadıysa burada bir kez daha dene.
        if (record.PerMachine && !Elevation.IsElevated())
        {
            var arguments = $"{ManifestConstants.UninstallSwitch} {SourceOption} \"{installDirectory}\"" +
                            (silent ? " " + SilentOption : string.Empty);

            if (Elevation.RelaunchElevated(arguments)) return 0;

            if (!silent)
                MessageBox.Show(Strings.Current.ElevationRequired, "Uninstall",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 5;
        }

        // --- Kurulum dizininden çalışan uygulamaları kapat --------------------
        // Açık bir exe/dll silinemez; kaldırma yarım kalır.
        // Önce (varsa) eski kapatma kancası: uygulamaya kendini düzgünce kapatması
        // için argüman gönderir (ör. sanal diski ayırma). Ardından kalanlar sorulur.
        UninstallService.RunPreUninstallHook(record);
        if (!CloseRunningForUninstall(record, silent))
            return 1223;   // ERROR_CANCELLED

        IReadOnlyList<string> failures;
        Exception? failure;

        if (silent)
        {
            try
            {
                failures = UninstallService.Execute(record);
                failure = null;
            }
            catch (Exception ex) { failures = []; failure = ex; }
        }
        else
        {
            using var form = new UninstallForm(record);
            Application.Run(form);
            failures = form.Failures;
            failure = form.Failure;
        }

        // Geçici kopyanın kendisini silmesi için ayrı bir süreç bırak.
        ScheduleSelfDelete();

        if (failure is not null)
        {
            if (!silent)
                MessageBox.Show(failure.Message, "Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1603;
        }

        if (failures.Count > 0 && !silent)
        {
            MessageBox.Show(
                "Kaldırma tamamlandı, ancak bazı dosyalar silinemedi (uygulama hâlâ çalışıyor olabilir):\r\n\r\n" +
                string.Join(Environment.NewLine, failures.Take(10)),
                "Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        return 0;
    }

    /// <summary>
    /// Kaldırmadan önce kurulum dizininden çalışan süreçleri kapatır.
    /// Sessiz modda sormadan kapatır. false = kullanıcı vazgeçti.
    /// </summary>
    private static bool CloseRunningForUninstall(Core.Install.InstallationRecord record, bool silent)
    {
        // 1. aşamadaki Uninstall.exe bu sırada henüz çıkıyor olabilir; onu sayma.
        var running = RunningAppService.Find(record.InstallPath)
            .Where(a => !string.Equals(Path.GetFileName(a.Path), ManifestConstants.UninstallerFileName,
                                       StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (running.Count == 0) return true;

        if (!silent)
        {
            var answer = MessageBox.Show(
                string.Format(Strings.Current.UninstallAppsRunningFormat, WizardHost.FormatApps(running)),
                "Uninstall", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (answer != DialogResult.OK) return false;
        }

        // Kapatılamayanlar olursa devam edilir; silinemeyen dosyalar sonda raporlanır.
        RunningAppService.Close(running);
        return true;
    }

    /// <summary>Çalışan exe'yi %TEMP% altına kopyalar ve kopyanın yolunu döner.</summary>
    private static string CopySelfToTemp()
    {
        var selfPath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Çalışan sürecin yolu belirlenemedi.");

        var tempPath = Path.Combine(Path.GetTempPath(), $"sbuninst_{Guid.NewGuid():N}.exe");
        File.Copy(selfPath, tempPath, overwrite: true);
        return tempPath;
    }

    /// <summary>
    /// Süreç sonlandıktan sonra kendi exe dosyasını silecek bir cmd süreci başlatır.
    /// </summary>
    private static void ScheduleSelfDelete()
    {
        var selfPath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(selfPath)) return;

        // Yalnızca geçici kopyayı sil; kullanıcının dosyalarına dokunma.
        if (!selfPath.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            // choice: timeout'un aksine yönlendirilmiş girdide de çalışır.
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/C choice /C Y /N /D Y /T 3 > nul & del /F /Q \"{selfPath}\"",
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Silinemezse %TEMP% temizliğine kalır; kritik değil.
        }
    }

    private static string QuoteArgument(string arg)
        => arg.Contains(' ') ? $"\"{arg}\"" : arg;

    /// <summary>"--source &lt;değer&gt;" biçimindeki bir seçeneğin değerini okur.</summary>
    private static string? GetOption(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];

        return null;
    }

    /// <summary>Paketteki .ico dosyasını yükler; yoksa null döner.</summary>
    private static Icon? LoadProductIcon(PayloadPackage package)
    {
        try
        {
            using var stream = package.OpenAsset(package.Manifest.Product.IconAssetName);
            if (stream is null) return null;

            // Icon kurucusu konumlanabilir akış ister.
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            buffer.Position = 0;
            return new Icon(buffer);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException)
        {
            return null;
        }
    }
}
