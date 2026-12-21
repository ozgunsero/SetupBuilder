using System.ComponentModel;

namespace SetupBuilder.Engine.Wizard;

/// <summary>
/// Tüm sihirbaz sayfalarının ortak temeli.
/// Sayfalar birbirini tanımaz; gezinmeyi yalnızca <see cref="Host"/> yönetir.
/// </summary>
/// <remarks>
/// TEMA KURALI: Sayfalarda sabit renk veya font KULLANILMAZ.
/// Her şey <see cref="Theme"/> üzerinden alınır; aksi halde kullanıcının
/// seçtiği tema yarım uygulanmış görünür.
///
/// Arka plan <see cref="Color.Transparent"/> bırakılır ki alttaki
/// <c>ContentSurface</c> arka plan görselini gösterebilsin.
/// </remarks>
public abstract class WizardPage : UserControl
{
    protected WizardPage(WizardContext context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));

        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;
        Padding = new Padding(28, 22, 28, 18);
        AutoScaleMode = AutoScaleMode.Font;
        Font = Theme.BodyFont;
        ForeColor = Theme.BodyText;
    }

    /// <summary>Paylaşılan sihirbaz durumu.</summary>
    protected WizardContext Context { get; }

    /// <summary>Görsel tema (kısayol).</summary>
    protected WizardTheme Theme => Context.Theme;

    /// <summary>
    /// Sayfayı barındıran pencere. Host tarafından atanır.
    /// </summary>
    /// <remarks>
    /// WFO1000: Yazılabilir olduğu için Windows Forms analizörü serileştirme
    /// davranışının açıkça belirtilmesini ister. Bu tamamen ÇALIŞMA ZAMANINA
    /// ait bir bağdır; tasarımcıdan ve serileştirmeden gizlenir.
    /// </remarks>
    [Browsable(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal WizardHost? Host { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public abstract string Title { get; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public abstract string Subtitle { get; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool CanGoNext => true;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool CanGoBack => true;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool CanCancel => true;

    /// <summary>"İleri" düğmesinin bu sayfadaki metnini değiştirir (null = varsayılan).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual string? NextTextOverride => null;

    /// <summary>
    /// Sayfa geçerli seçimlerde gösterilmeli mi? false ise gezinme bu sayfayı atlar
    /// (ör. taşınabilir kurulumda kısayol adımı).
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool IsApplicable => true;

    /// <summary>Bu sayfa sihirbazın son sayfası mı? (İleri -> pencereyi kapatır)</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public virtual bool IsFinalPage => false;

    /// <summary>Sayfa görünür olduğunda çağrılır.</summary>
    public virtual void OnEnter() { }

    /// <summary>
    /// İleri gitmeden önce doğrulama yapar. false dönerse gezinme iptal edilir
    /// (hata mesajını sayfanın kendisi göstermelidir).
    /// </summary>
    public virtual bool TryLeaveForward() => true;

    /// <summary>Düğme durumlarının yeniden hesaplanmasını ister.</summary>
    protected void RefreshNavigation() => Host?.RefreshNavigation();

    /// <summary>Temaya uygun gövde etiketi.</summary>
    protected Label CreateBodyLabel(string text) => Theme.CreateBodyLabel(text);

    /// <summary>Temaya uygun ipucu etiketi.</summary>
    protected Label CreateMutedLabel(string text) => Theme.CreateMutedLabel(text);

    /// <summary>Temaya uygun onay kutusu.</summary>
    protected CheckBox CreateCheckBox(string text) => Theme.CreateCheckBox(text);

    /// <summary>Şeffaf dolgu paneli (arka plan görseli görünsün diye).</summary>
    protected static Panel CreateSpacer() => new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.Transparent
    };
}
