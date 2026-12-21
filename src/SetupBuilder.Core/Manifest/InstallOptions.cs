namespace SetupBuilder.Core.Manifest;

/// <summary>Kurulumun nereye ve nasıl yapılacağını tanımlar.</summary>
public sealed class InstallOptions
{
    /// <summary>
    /// Varsayılan kurulum dizini. <see cref="PathTokens"/> jetonları içerebilir.
    /// Örn: "{ProgramFiles}\Acme\Acme Notes".
    /// </summary>
    public string DefaultInstallPath { get; set; } = @"{ProgramFiles}\{ProductName}";

    /// <summary>Kullanıcı kurulum dizinini değiştirebilsin mi?</summary>
    public bool AllowUserPathChange { get; set; } = true;

    /// <summary>
    /// Ana çalıştırılabilir dosyanın kurulum dizinine göreli yolu.
    /// Örn: "AcmeNotes.exe" veya "bin\AcmeNotes.exe".
    /// </summary>
    public string MainExecutable { get; set; } = string.Empty;

    /// <summary>Kurulum kapsamı (makine geneli / kullanıcıya özel).</summary>
    public InstallScope Scope { get; set; } = InstallScope.PerMachine;

    /// <summary>Hedef mimari.</summary>
    public TargetArchitecture Architecture { get; set; } = TargetArchitecture.X64;

    /// <summary>"Program Ekle/Kaldır" listesine kayıt eklensin mi?</summary>
    public bool RegisterInAddRemovePrograms { get; set; } = true;

    /// <summary>Kurulum dizinine Uninstall.exe bırakılsın mı?</summary>
    public bool CreateUninstaller { get; set; } = true;

    /// <summary>
    /// Başlat Menüsüne "<i>Ürün</i> Kaldır" kısayolu konsun mu?
    /// <see cref="CreateUninstaller"/> kapalıysa dikkate alınmaz.
    /// </summary>
    public bool CreateUninstallShortcut { get; set; } = true;

    /// <summary>Sihirbaz sonunda "Uygulamayı şimdi çalıştır" onay kutusu gösterilsin mi?</summary>
    public bool OfferRunAfterInstall { get; set; } = true;

    /// <summary>
    /// Kurulum için gereken minimum boş disk alanı (bayt).
    /// Builder tarafından kaynak klasörün açılmış boyutundan hesaplanır;
    /// Engine, dizin seçimi ekranında bu değeri kontrol eder.
    /// </summary>
    public long RequiredDiskBytes { get; set; }

    /// <summary>Var olan bir kurulumun üzerine yazmaya izin verilsin mi?</summary>
    public bool AllowOverwriteExisting { get; set; } = true;

    /// <summary>
    /// Sihirbazda "Taşınabilir (portable)" kurulum seçeneği sunulsun mu?
    /// </summary>
    /// <remarks>
    /// Taşınabilir modda dosyalar yalnızca seçilen klasöre çıkarılır: yönetici izni
    /// istenmez; kısayol, kayıt defteri girdisi, Uninstall.exe ve envanter oluşturulmaz.
    /// Kaldırmak için klasörü silmek yeterlidir.
    /// </remarks>
    public bool AllowPortableMode { get; set; }

    /// <summary>
    /// Kurulum (ve kaldırma) başlamadan önce, kurulum dizininden çalışan
    /// uygulama süreçleri algılanıp kapatılsın mı?
    /// </summary>
    /// <remarks>
    /// Çalışan bir exe/dll kilitli olduğu için üzerine yazılamaz; yükseltmeler bu
    /// yüzden yarıda kalır. Açıksa sihirbaz, "Kur" düğmesine basıldığında kullanıcıya
    /// çalışan süreçleri listeler ve onayıyla önce düzgünce kapatmayı
    /// (WM_CLOSE), olmazsa sonlandırmayı dener.
    /// </remarks>
    public bool CloseRunningApplications { get; set; } = true;

    /// <summary>
    /// Kurulum dizini dışında çalışabilecek ek süreç adları (ör. "AcmeTray.exe").
    /// Ad ile eşleştirilir; uzantı yazılmasa da olur. Boş bırakılabilir.
    /// </summary>
    public List<string> AdditionalProcessesToClose { get; set; } = [];

    /// <summary>
    /// Dosyalar, kısayollar ve kayıt yazıldıktan sonra sırayla çalıştırılan komutlar.
    /// Taşınabilir modda çalıştırılmaz.
    /// </summary>
    public List<InstallCommand> PostInstallCommands { get; set; } = [];

    /// <summary>
    /// Kaldırma başlamadan (dosyalar silinmeden) önce sırayla çalıştırılan komutlar.
    /// Kurulum sırasında envantere kopyalanır; kaldırıcı oradan okur.
    /// Kurulum sonrası komutlardan biri başarısız olup kurulum geri alınırken de çalıştırılır.
    /// </summary>
    public List<InstallCommand> PreUninstallCommands { get; set; } = [];

    /// <summary>
    /// Daha yeni bir sürüm kuruluyken bu (daha eski) sürümün kurulmasına izin verilsin mi?
    /// Kapalıysa kurulum "daha yeni sürüm zaten kurulu" diyerek durur (çıkış kodu 1638).
    /// </summary>
    public bool AllowDowngrade { get; set; }

    /// <summary>Ek görevler sayfasında "Windows ile başlat" seçeneği sunulsun mu?</summary>
    public bool OfferAutoStart { get; set; }

    /// <summary>"Windows ile başlat" kutusu varsayılan olarak işaretli mi?</summary>
    public bool AutoStartDefaultChecked { get; set; }

    /// <summary>Windows ile başlatılırken çalıştırılacak ek argümanlar (ör. "--minimized").</summary>
    public string? AutoStartArguments { get; set; }

    /// <summary>HKCU Run altındaki kayıt adı (boşsa Product.Name kullanılır).</summary>
    public string? AutoStartRegistryValueName { get; set; }

    /// <summary>
    /// Kaldırma öncesi çalışan uygulamaya gönderilecek kapatma argümanları (ör. "--unmount-and-exit").
    /// </summary>
    /// <remarks>
    /// Eski kapatma kancası; yeni projelerde <see cref="PreUninstallCommands"/> ve
    /// <see cref="CloseRunningApplications"/> tercih edilir. Uyumluluk için korunur.
    /// </remarks>
    public string? PreUninstallArguments { get; set; }

    /// <summary>Kaldırma öncesi kapanması beklenecek süreç adı (.exe olmadan, ör. "TelegramDrive.Desktop").</summary>
    public string? PreUninstallProcessName { get; set; }

    /// <summary>Kaldırma öncesi sürecin kapanması için maksimum bekleme süresi (saniye).</summary>
    public int PreUninstallTimeoutSeconds { get; set; } = 10;
}
