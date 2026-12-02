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
    public string OverwriteNotAllowed => T("Bu pakette mevcut kurulumun üzerine yazmaya izin verilmiyor.", "This package does not allow overwriting an existing installation.");

    // --- Kısayollar ---
    public string ShortcutsTitle => T("Ek Görevler", "Additional Tasks");
    public string ShortcutsSubtitle => T("Kurulum sırasında yapılacak ek işlemleri seçin.", "Select the additional tasks to perform during installation.");
    public string DesktopShortcut => T("&Masaüstü kısayolu oluştur", "Create a &desktop shortcut");
    public string StartMenuShortcut => T("&Başlat Menüsü kısayolu oluştur", "Create a &Start Menu shortcut");

    // --- Kaldırma kısayolu ---
    public string UninstallShortcutNameFormat => T("{0} Kaldır", "Uninstall {0}");
    public string UninstallShortcutDescriptionFormat =>
        T("{0} uygulamasını bilgisayarınızdan kaldırır",
          "Removes {0} from your computer");

    // --- İlerleme ---
    public string ProgressTitle => T("Kuruluyor", "Installing");
    public string ProgressSubtitle => T("Lütfen bekleyin; dosyalar kopyalanıyor.", "Please wait while the files are being copied.");
    public string PreparingLabel => T("Hazırlanıyor...", "Preparing...");
    public string FinalizingLabel => T("Tamamlanıyor...", "Finalizing...");
    public string CancelConfirm => T("Kurulumu iptal etmek istediğinize emin misiniz?", "Are you sure you want to cancel the installation?");
    public string RollingBack => T("Değişiklikler geri alınıyor...", "Rolling back changes...");

    // --- Bitiş ---
    public string FinishTitle => T("Kurulum Tamamlandı", "Installation Complete");
    public string FinishBodyFormat => T(
        "{0} bilgisayarınıza başarıyla kuruldu.\r\n\r\nSihirbazdan çıkmak için Son'a tıklayın.",
        "{0} has been successfully installed on your computer.\r\n\r\nClick Finish to exit the wizard.");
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
