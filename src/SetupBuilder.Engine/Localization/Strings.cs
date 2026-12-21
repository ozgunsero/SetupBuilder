namespace SetupBuilder.Engine.Localization;

/// <summary>
/// Sihirbaz metinleri. Kaynak (.resx) dosyaları yerine düz sınıf kullanılıyor;
/// böylece uydu derlemeleri (satellite assemblies) tek dosya yayınını şişirmez
/// ve trim sırasında hiçbir şey kaybolmaz.
/// </summary>
public sealed class Strings
{
    private readonly bool _tr;

    private Strings(bool turkish) => _tr = turkish;

    /// <summary>Geçerli dil paketi. <see cref="Initialize"/> ile ayarlanır.</summary>
    public static Strings Current { get; private set; } = new(true);

    /// <summary>Manifest'teki dil koduna göre dil paketini seçer.</summary>
    public static void Initialize(string? languageCode)
        => Current = new Strings(!string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase));

    private string T(string tr, string en) => _tr ? tr : en;

    // --- Genel ---
    public string Back => T("< &Geri", "< &Back");
    public string Next => T("&İleri >", "&Next >");
    public string Install => T("&Kur", "&Install");
    public string Finish => T("&Son", "&Finish");
    public string Cancel => T("İptal", "Cancel");
    public string Browse => T("Gözat...", "Browse...");
    public string Error => T("Hata", "Error");
    public string Warning => T("Uyarı", "Warning");
    public string SetupTitleFormat => T("{0} Kurulumu", "{0} Setup");

    // --- Hoş geldiniz ---
    public string WelcomeTitle => T("Kurulum Sihirbazına Hoş Geldiniz", "Welcome to the Setup Wizard");
    public string WelcomeSubtitleFormat => T("{0} sürüm {1}", "{0} version {1}");
    public string WelcomeBodyFormat => T(
        "Bu sihirbaz {0} uygulamasını bilgisayarınıza kuracaktır.\r\n\r\n" +
        "Devam etmeden önce çalışan diğer uygulamaları kapatmanız önerilir.\r\n\r\n" +
        "Devam etmek için İleri'ye tıklayın.",
        "This wizard will install {0} on your computer.\r\n\r\n" +
        "It is recommended that you close all other applications before continuing.\r\n\r\n" +
        "Click Next to continue.");
    public string PublisherFormat => T("Yayıncı: {0}", "Publisher: {0}");

    // --- Sürüm yükseltme ---
    public string UpgradeWelcomeTitle => T("Güncelleme Sihirbazı", "Upgrade Wizard");
    public string UpgradeInfoFormat => T(
        "Bilgisayarınızda {0} {1} sürümü kurulu. Bu sihirbaz onu {2} sürümüne yükseltecek; ayarlarınız ve verileriniz korunur.",
        "{0} {1} is installed on this computer. This wizard will upgrade it to version {2}; your settings and data are kept.");
    public string ReinstallInfoFormat => T(
        "{0} {1} zaten kurulu. Devam ederseniz aynı sürüm yeniden kurulur (onarım).",
        "{0} {1} is already installed. If you continue, the same version will be reinstalled (repair).");
    public string DowngradeInfoFormat => T(
        "Bilgisayarınızda daha yeni bir sürüm ({1}) kurulu. Devam ederseniz {0} {2} sürümüne geri dönülecek.",
        "A newer version ({1}) is installed on this computer. If you continue, {0} will be downgraded to version {2}.");
    public string DowngradeBlockedFormat => T(
        "{0} uygulamasının daha yeni bir sürümü ({1}) zaten kurulu.\r\n\r\nBu kurulum paketi daha eski {2} sürümünü içeriyor. Eski sürümü kurmak için önce mevcut sürümü kaldırın.",
        "A newer version of {0} ({1}) is already installed.\r\n\r\nThis package contains the older version {2}. Uninstall the current version first if you want to install the older one.");
    public string UpgradeButton => T("&Güncelle", "&Upgrade");

    // --- Web kurulum paketi ---
    public string DownloadingPackageLabel => T("Kurulum dosyaları indiriliyor...", "Downloading setup files...");
    public string DownloadingPackageName => T("Kurulum paketi", "Setup package");
    public string WebPackageMismatch => T(
        "İndirilen kurulum paketi bu ürünün beklenen sürümüne ait değil.",
        "The downloaded setup package does not match the expected product version.");
    public string WebInstallerNoteFormat => T(
        "Kurulum sırasında yaklaşık {0} indirilecek; internet bağlantısı gerekir.",
        "About {0} will be downloaded during setup; an internet connection is required.");

    // --- Güncelleme ---
    public string UpdateTitle => T("Güncelleme", "Update");
    public string UpdateCheckShortcutFormat => T("{0} Güncelleştirmeleri Denetle", "Check for {0} Updates");
    public string UpdateNotConfigured => T("Bu uygulama için güncelleme kaynağı tanımlanmamış.", "No update source is configured for this application.");
    public string UpdateUpToDateFormat => T("{0} güncel. (Kurulu sürüm: {1})", "{0} is up to date. (Installed version: {1})");
    public string UpdateAvailableFormat => T(
        "{0} için yeni bir sürüm var.\r\n\r\nKurulu sürüm: {1}\r\nYeni sürüm: {2}\r\n{3}\r\nŞimdi indirip kurmak ister misiniz?",
        "A new version of {0} is available.\r\n\r\nInstalled version: {1}\r\nNew version: {2}\r\n{3}\r\nDo you want to download and install it now?");
    public string UpdateCheckFailedFormat => T("Güncelleme denetlenemedi:\r\n\r\n{0}", "Could not check for updates:\r\n\r\n{0}");
    public string UpdateDownloadingFormat => T("{0} {1} indiriliyor...", "Downloading {0} {1}...");
    public string UpdateFailedFormat => T("Güncelleme indirilemedi:\r\n\r\n{0}", "The update could not be downloaded:\r\n\r\n{0}");

    // --- Ekran görüntüleri ---
    public string ScreenshotsTitle => T("Uygulamaya Göz Atın", "Take a Look");
    public string ScreenshotsSubtitle => T(
        "Kurulumdan sonra sizi neler bekliyor? Gezinmek için okları veya klavyeyi kullanın.",
        "Here is what you get after installation. Use the arrows or your keyboard to browse.");
    public string ScreenshotsMissing => T("(Görsel yüklenemedi.)", "(Image could not be loaded.)");

    // --- Lisans ---
    public string LicenseTitle => T("Lisans Anlaşması", "License Agreement");
    public string LicenseSubtitle => T("Devam etmeden önce aşağıdaki şartları okuyun.", "Please read the following terms before continuing.");
    public string LicenseAccept => T("Lisans anlaşmasının şartlarını &kabul ediyorum", "I &accept the terms of the license agreement");
    public string LicenseMustAccept => T("Devam etmek için lisans anlaşmasını kabul etmelisiniz.", "You must accept the license agreement to continue.");

    // --- Kurulum türü ---
    public string ModeTitle => T("Kurulum Türü", "Installation Type");
    public string ModeSubtitle => T("Uygulamanın nasıl kurulacağını seçin.", "Choose how the application will be installed.");
    public string ModeNormal => T("&Normal kurulum (önerilen)", "&Standard installation (recommended)");
    public string ModeNormalHint => T(
        "Uygulama bilgisayara kurulur. Kısayollar, Ayarlar > Uygulamalar kaydı ve kaldırıcı oluşturulur. Yönetici izni gerekebilir.",
        "The application is installed on this computer with shortcuts, an entry in Settings > Apps and an uninstaller. Administrator rights may be required.");
    public string ModePortable => T("&Taşınabilir (portable)", "&Portable");
    public string ModePortableHint => T(
        "Kurulum yapılmaz: dosyalar çıkarılır ve uygulama hemen başlatılır. Yönetici izni, kısayol, kayıt defteri girdisi ve kaldırıcı yoktur.",
        "Nothing is installed: the files are extracted and the application starts right away. No administrator rights, shortcuts, registry entries or uninstaller.");
    public string ModePortableTemp => T(
        "Geçici klasöre çıkar ve çalıştır (kurmadan &dene)",
        "Extract to a &temporary folder and run (try without installing)");
    public string ModePortableFolder => T("Şu &klasöre çıkar ve çalıştır (ör. USB bellek):", "Extract to this &folder and run (e.g. a USB drive):");
    public string ExtractAndRun => T("&Çıkar ve Çalıştır", "E&xtract and Run");
    public string PortableExtractingTitle => T("Çıkarılıyor", "Extracting");
    public string PortableExtractingSubtitle => T(
        "Dosyalar çıkarılıyor; uygulama birazdan başlatılacak.",
        "Extracting files; the application will start shortly.");
    public string PortableLaunchFailedFormat => T(
        "Dosyalar şu klasöre çıkarıldı:\r\n{0}\r\n\r\nAncak uygulama başlatılamadı: {1}",
        "The files were extracted to:\r\n{0}\r\n\r\nHowever, the application could not be started: {1}");

    // --- Dizin ---
    public string DestinationTitle => T("Kurulum Konumu", "Destination Folder");
    public string DestinationSubtitle => T("Uygulamanın kurulacağı klasörü seçin.", "Choose the folder where the application will be installed.");
    public string DestinationLabel => T("Kurulum klasörü:", "Install to:");
    public string DestinationPickerTitle => T("Kurulum klasörünü seçin", "Select the installation folder");
    public string SpaceRequiredFormat => T("Gerekli alan: {0}", "Space required: {0}");
    public string SpaceAvailableFormat => T("Kullanılabilir alan: {0}", "Space available: {0}");
    public string NotEnoughSpace => T("Seçilen sürücüde yeterli boş alan yok.", "There is not enough free space on the selected drive.");
    public string InvalidPath => T("Geçersiz klasör yolu.", "Invalid folder path.");
    public string PathNotRooted => T("Tam bir yol girin (örn. C:\\Program Files\\Uygulama).", "Enter a full path (e.g. C:\\Program Files\\App).");
    public string DriveNotFound => T("Belirtilen sürücü bulunamadı.", "The specified drive was not found.");
    public string FolderNotEmptyFormat => T(
        "\"{0}\" klasörü boş değil.\r\n\r\nMevcut dosyaların üzerine yazılabilir. Devam etmek istiyor musunuz?",
        "The folder \"{0}\" is not empty.\r\n\r\nExisting files may be overwritten. Do you want to continue?");
    public string PortableNoWriteAccess => T(
        "Seçilen klasöre yazma izniniz yok. Taşınabilir kurulum için yazılabilir bir klasör seçin (ör. Belgeler veya bir USB bellek).",
        "You do not have permission to write to the selected folder. Choose a writable folder for the portable installation (e.g. Documents or a USB drive).");
    public string OverwriteNotAllowed => T("Bu pakette mevcut kurulumun üzerine yazmaya izin verilmiyor.", "This package does not allow overwriting an existing installation.");

    // --- Kısayollar ---
    public string ShortcutsTitle => T("Ek Görevler", "Additional Tasks");
    public string ShortcutsSubtitle => T("Kurulum sırasında yapılacak ek işlemleri seçin.", "Select the additional tasks to perform during installation.");
    public string DesktopShortcut => T("&Masaüstü kısayolu oluştur", "Create a &desktop shortcut");
    public string StartMenuShortcut => T("&Başlat Menüsü kısayolu oluştur", "Create a &Start Menu shortcut");
    public string AutoStart => T("&Windows ile başlat", "Start with &Windows");

    // Ön koşullar
    public string PrerequisitesTitle => T("Sistem Gereksinimleri", "System Requirements");
    public string PrerequisitesSubtitle => T("Gerekli bileşenlerin kurulum durumu", "Status of the required components");
    public string PrerequisitesIntro => T("Uygulamanın sorunsuz çalışması için gerekli sistem bileşenleri denetlendi:", "The system components the application needs were checked:");
    public string PrerequisiteInstalled => T("✓ Yüklü", "✓ Installed");
    public string PrerequisiteWillInstall => T("⬇ Yüklenecek", "⬇ Will be installed");
    public string PrerequisiteWillDownload => T("⬇ İndirilecek", "⬇ Will be downloaded");
    public string PrerequisitesAllPresent => T("Tüm sistem bileşenleri zaten kurulu. Kuruluma devam edebilirsiniz.", "All system components are already installed. You can continue.");
    public string PrerequisitesMissingFormat => T("{0} eksik bileşen kurulum sırasında arka planda sessizce kurulacak.", "{0} missing component(s) will be installed silently in the background.");
    public string PrerequisitesDownloadNote => T("İnternetten indirilecek bileşenler için bağlantı gerekir.", "Components to be downloaded require an internet connection.");
    public string PrerequisitesInstallingLabel => T("Gerekli bileşenler hazırlanıyor...", "Preparing required components...");
    public string UninstallShortcutFormat => T("{0} Kaldır", "Uninstall {0}");
    public string UninstallShortcutDescriptionFormat => T("{0} uygulamasını bilgisayardan kaldırır", "Removes {0} from this computer");

    // --- İlerleme ---
    public string ProgressTitle => T("Kuruluyor", "Installing");
    public string ProgressSubtitle => T("Lütfen bekleyin; dosyalar kopyalanıyor.", "Please wait while the files are being copied.");
    public string PreparingLabel => T("Hazırlanıyor...", "Preparing...");
    public string FinalizingLabel => T("Tamamlanıyor...", "Finalizing...");
    public string CancelConfirm => T("Kurulumu iptal etmek istediğinize emin misiniz?", "Are you sure you want to cancel the installation?");
    public string RollingBack => T("Değişiklikler geri alınıyor...", "Rolling back changes...");

    // --- Çalışan uygulamalar ---
    public string AppsRunningTitle => T("Çalışan Uygulamalar", "Applications Running");
    public string AppsRunningFormat => T(
        "Aşağıdaki uygulamalar kurulum klasöründen çalışıyor ve kurulumun tamamlanabilmesi için kapatılmaları gerekiyor:\r\n\r\n{0}\r\n\r\n" +
        "Evet: Uygulamaları şimdi otomatik kapat (kaydedilmemiş veriler kaybolabilir).\r\n" +
        "Hayır: Kendim kapattım, yeniden denetle.\r\n" +
        "İptal: Kurulumu başlatma.",
        "The following applications are running from the installation folder and must be closed before setup can continue:\r\n\r\n{0}\r\n\r\n" +
        "Yes: Close the applications automatically now (unsaved data may be lost).\r\n" +
        "No: I have closed them myself, check again.\r\n" +
        "Cancel: Do not start the installation.");
    public string AppsCloseFailedFormat => T(
        "Şu uygulamalar kapatılamadı:\r\n\r\n{0}\r\n\r\nLütfen elle kapatıp yeniden deneyin.",
        "The following applications could not be closed:\r\n\r\n{0}\r\n\r\nPlease close them manually and try again.");
    public string UninstallAppsRunningFormat => T(
        "Aşağıdaki uygulamalar çalışıyor ve kaldırmadan önce kapatılacak:\r\n\r\n{0}\r\n\r\nKaydedilmemiş veriler kaybolabilir. Devam edilsin mi?",
        "The following applications are running and will be closed before uninstalling:\r\n\r\n{0}\r\n\r\nUnsaved data may be lost. Continue?");

    // --- Bitiş ---
    public string FinishTitle => T("Kurulum Tamamlandı", "Installation Complete");
    public string FinishBodyFormat => T(
        "{0} bilgisayarınıza başarıyla kuruldu.\r\n\r\nSihirbazdan çıkmak için Son'a tıklayın.",
        "{0} has been successfully installed on your computer.\r\n\r\nClick Finish to exit the wizard.");
    public string PortableFinishBodyFormat => T(
        "{0} taşınabilir olarak şu klasöre çıkarıldı:\r\n{1}\r\n\r\nKlasörü istediğiniz yere taşıyabilirsiniz. Kaldırmak için klasörü silmeniz yeterlidir.",
        "{0} has been extracted as a portable application to:\r\n{1}\r\n\r\nYou can move the folder anywhere. To remove it, simply delete the folder.");
    public string RunAfterInstallFormat => T("{0} uygulamasını &şimdi çalıştır", "&Launch {0} now");
    public string FailedTitle => T("Kurulum Başarısız", "Installation Failed");
    public string FailedBody => T(
        "Kurulum tamamlanamadı. Ayrıntılar aşağıdadır.",
        "The installation could not be completed. Details are shown below.");
    public string CancelledTitle => T("Kurulum İptal Edildi", "Installation Cancelled");
    public string CancelledBody => T(
        "Kurulum kullanıcı tarafından iptal edildi. Yapılan değişiklikler geri alındı.",
        "Setup was cancelled by the user. Any changes made have been rolled back.");

    // --- Yetki / paket hataları ---
    public string ElevationRequired => T(
        "Bu kurulum yönetici yetkisi gerektiriyor. İstem onaylanmadığı için kurulum devam edemiyor.",
        "This installation requires administrator privileges. Setup cannot continue because the prompt was not accepted.");
}
