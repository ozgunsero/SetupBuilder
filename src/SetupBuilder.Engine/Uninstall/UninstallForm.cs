using SetupBuilder.Core.Install;

namespace SetupBuilder.Engine.Uninstall;

/// <summary>Kaldırma sırasında gösterilen sade ilerleme penceresi.</summary>
public sealed class UninstallForm : Form
{
    private readonly InstallationRecord _record;
    private readonly ProgressBar _bar = new();
    private readonly Label _status = new();

    /// <summary>Silinemeyen öğeler (işlem bittikten sonra dolar).</summary>
    public IReadOnlyList<string> Failures { get; private set; } = [];

    /// <summary>İşlem sırasında oluşan beklenmeyen hata.</summary>
    public Exception? Failure { get; private set; }

    public UninstallForm(InstallationRecord record)
    {
        _record = record ?? throw new ArgumentNullException(nameof(record));

        Text = $"{record.ProductName} — Kaldırılıyor";
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 9f);
        ClientSize = new Size(440, 130);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = false;   // işlem yarıda kesilmemeli
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Padding = new Padding(20);

        _status.Dock = DockStyle.Top;
        _status.Height = 28;
        _status.Text = "Hazırlanıyor...";
        _status.UseMnemonic = false;
        _status.AutoEllipsis = true;

        _bar.Dock = DockStyle.Top;
        _bar.Height = 22;
        _bar.Style = ProgressBarStyle.Continuous;
        _bar.Maximum = 100;

        Controls.Add(new Panel { Dock = DockStyle.Fill });
        Controls.Add(_bar);
        Controls.Add(_status);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);

        var progress = new Progress<UninstallProgress>(p =>
        {
            _status.Text = p.Message;
            _bar.Value = (int)Math.Clamp(p.Percent, 0, 100);
        });

        try
        {
            Failures = await Task.Run(() => UninstallService.Execute(_record, progress));
        }
        catch (Exception ex)
        {
            Failure = ex;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
