using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>
/// Tanıtım adımı: uygulamanın ekran görüntülerini gezdirilebilir biçimde gösterir.
/// </summary>
/// <remarks>
/// Görseller arşivden İSTENDİĞİNDE yüklenir ve <see cref="WizardTheme"/> içinde
/// önbelleğe alınır — 10 tane 1 MB'lık PNG'yi kurulum başlar başlamaz belleğe
/// almanın anlamı yok.
/// </remarks>
public sealed class ScreenshotsPage : WizardPage
{
    private readonly IReadOnlyList<ScreenshotInfo> _shots;
    private readonly PictureBox _image = new();
    private readonly Label _caption = new();
    private readonly Label _counter = new();
    private readonly Button _prev;
    private readonly Button _next;

    private int _index;

    public ScreenshotsPage(WizardContext context) : base(context)
    {
        _shots = context.Manifest.Ui.Screenshots;

        _image.Dock = DockStyle.Fill;
        _image.SizeMode = PictureBoxSizeMode.Zoom;   // en-boy oranını korur
        _image.BackColor = Color.Transparent;

        _caption.Dock = DockStyle.Bottom;
        _caption.Height = 32;
        _caption.TextAlign = ContentAlignment.MiddleCenter;
        _caption.Font = Theme.BodyFont;
        _caption.ForeColor = Theme.BodyText;
        _caption.BackColor = Color.Transparent;
        _caption.UseMnemonic = false;
        _caption.AutoEllipsis = true;

        var bar = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Color.Transparent };

        _prev = Theme.CreateButton("◄", primary: false);   // sol ok
        _next = Theme.CreateButton("►", primary: false);   // sağ ok
        _prev.Size = new Size(44, 30);
        _next.Size = new Size(44, 30);
        _prev.Dock = DockStyle.Left;
        _next.Dock = DockStyle.Right;
        _prev.TabStop = false;
        _next.TabStop = false;
        _prev.Click += (_, _) => Gezin(-1);
        _next.Click += (_, _) => Gezin(+1);

        _counter.Dock = DockStyle.Fill;
        _counter.TextAlign = ContentAlignment.MiddleCenter;
        _counter.Font = Theme.SmallFont;
        _counter.ForeColor = Theme.MutedText;
        _counter.BackColor = Color.Transparent;
        _counter.UseMnemonic = false;

        bar.Controls.Add(_counter);
        bar.Controls.Add(_prev);
        bar.Controls.Add(_next);

        Controls.Add(_image);
        Controls.Add(_caption);
        Controls.Add(bar);
    }

    /// <summary>Taşınabilir "çıkar ve çalıştır" akışında tanıtım atlanır.</summary>
    public override bool IsApplicable => !Context.PortableMode;

    public override string Title =>
        string.IsNullOrWhiteSpace(Context.Manifest.Ui.ScreenshotsTitle)
            ? Context.S.ScreenshotsTitle
            : Context.Manifest.Ui.ScreenshotsTitle!;

    public override string Subtitle =>
        string.IsNullOrWhiteSpace(Context.Manifest.Ui.ScreenshotsSubtitle)
            ? Context.S.ScreenshotsSubtitle
            : Context.Manifest.Ui.ScreenshotsSubtitle!;

    public override void OnEnter()
    {
        Show(_index);
        _image.Focus();   // ok tuşları çalışsın
    }

    /// <summary>Sol/sağ ok tuşlarıyla da gezinilebilsin.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Left) { Gezin(-1); return true; }
        if (keyData == Keys.Right) { Gezin(+1); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // NOT: Bu metodun adi 'Move' OLAMAZ - Control.Move olayini gizler (CS0108).
    private void Gezin(int delta)
    {
        if (_shots.Count == 0) return;

        // Baştan sona ve sondan başa sarma: liste kısa olduğu için doğal his veriyor.
        _index = (_index + delta + _shots.Count) % _shots.Count;
        Show(_index);
    }

    private void Show(int index)
    {
        if (_shots.Count == 0)
        {
            _counter.Text = string.Empty;
            _caption.Text = Context.S.ScreenshotsMissing;
            return;
        }

        var image = Theme.GetImage(_shots[index].AssetName);
        _image.Image = image;

        _caption.Text = image is null
            ? Context.S.ScreenshotsMissing
            : _shots[index].Caption ?? string.Empty;

        _counter.Text = $"{index + 1} / {_shots.Count}";

        // Tek görsel varsa gezinme düğmeleri anlamsız.
        var many = _shots.Count > 1;
        _prev.Visible = many;
        _next.Visible = many;
    }

    protected override void Dispose(bool disposing)
    {
        // Görseller WizardTheme'e ait; burada SADECE referansı bırakıyoruz.
        if (disposing) _image.Image = null;
        base.Dispose(disposing);
    }
}
