using System.Diagnostics;
using System.Text.RegularExpressions;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.Engine.Wizard.Pages;

/// <summary>
/// Kullanıcıdan yapılandırma alanları (ör. API_ID / API_HASH) alan ve tıklanabilir yardım linki sunan sayfa.
/// </summary>
public sealed class CustomConfigPage : WizardPage
{
    private readonly CustomConfigPageOptions _options;
    private readonly Dictionary<string, TextBox> _inputs = new(StringComparer.Ordinal);
    private readonly CheckBox? _skipCheckBox;

    public CustomConfigPage(WizardContext context) : base(context)
    {
        _options = context.Manifest.CustomConfig
            ?? throw new InvalidOperationException("CustomConfig options cannot be null.");

        var container = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            AutoScroll = true
        };

        var controlsToAdd = new List<Control>();

        if (!string.IsNullOrWhiteSpace(_options.Description))
        {
            var desc = CreateBodyLabel(_options.Description);
            desc.Dock = DockStyle.Top;
            desc.AutoSize = true;
            desc.MaximumSize = new Size(480, 0);
            desc.Padding = new Padding(0, 0, 0, 8);
            controlsToAdd.Add(desc);
        }

        if (!string.IsNullOrWhiteSpace(_options.HelpLinkUrl))
        {
            var link = new LinkLabel
            {
                Text = string.IsNullOrWhiteSpace(_options.HelpLinkText) ? _options.HelpLinkUrl : _options.HelpLinkText,
                Dock = DockStyle.Top,
                Height = 26,
                BackColor = Color.Transparent,
                LinkColor = Theme.Accent,
                ActiveLinkColor = Theme.Accent,
                VisitedLinkColor = Theme.Accent
            };
            link.LinkClicked += (_, _) =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(_options.HelpLinkUrl!) { UseShellExecute = true });
                }
                catch { }
            };
            controlsToAdd.Add(link);
        }

        foreach (var field in _options.Fields)
        {
            var label = CreateBodyLabel(field.Label);
            label.Dock = DockStyle.Top;
            label.Height = 24;
            label.Padding = new Padding(0, 6, 0, 0);
            controlsToAdd.Add(label);

            var tb = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 28,
                PlaceholderText = field.Placeholder ?? string.Empty
            };
            _inputs[field.JsonKey] = tb;
            controlsToAdd.Add(tb);
        }

        if (_options.AllowSkip)
        {
            _skipCheckBox = CreateCheckBox(_options.SkipCheckboxText);
            _skipCheckBox.Dock = DockStyle.Top;
            _skipCheckBox.Padding = new Padding(0, 12, 0, 0);
            _skipCheckBox.CheckedChanged += (_, _) => UpdateInputEnabledState();
            controlsToAdd.Add(_skipCheckBox);
        }

        // Dock.Top ters sırada eklendiği için sondan başa ekliyoruz.
        for (var i = controlsToAdd.Count - 1; i >= 0; i--)
        {
            container.Controls.Add(controlsToAdd[i]);
        }

        Controls.Add(container);
    }

    /// <summary>Taşınabilir modda yapılandırma dosyası yazılmaz.</summary>
    public override bool IsApplicable => !Context.PortableMode;

    public override string Title => _options.PageTitle;
    public override string Subtitle => _options.PageSubtitle;

    public override bool TryLeaveForward()
    {
        if (_skipCheckBox is { Checked: true })
        {
            Context.CustomConfigSkipped = true;
            Context.CustomConfigValues.Clear();
            return true;
        }

        Context.CustomConfigSkipped = false;
        Context.CustomConfigValues.Clear();

        foreach (var field in _options.Fields)
        {
            var text = _inputs[field.JsonKey].Text.Trim();
            if (field.Required && string.IsNullOrEmpty(text))
            {
                MessageBox.Show(this, $"{field.Label} alanı boş bırakılamaz.", Context.S.Warning,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _inputs[field.JsonKey].Focus();
                return false;
            }

            if (!string.IsNullOrEmpty(text) && !string.IsNullOrWhiteSpace(field.ValidationRegex))
            {
                if (!Regex.IsMatch(text, field.ValidationRegex, RegexOptions.CultureInvariant))
                {
                    MessageBox.Show(
                        this,
                        field.ValidationErrorMessage ?? $"{field.Label} biçimi geçersiz.",
                        Context.S.Warning,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    _inputs[field.JsonKey].Focus();
                    return false;
                }
            }

            Context.CustomConfigValues[field.JsonKey] = text;
        }

        return true;
    }

    private void UpdateInputEnabledState()
    {
        var enabled = _skipCheckBox is not { Checked: true };
        foreach (var tb in _inputs.Values)
            tb.Enabled = enabled;
    }
}
