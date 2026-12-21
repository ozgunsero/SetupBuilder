using CommunityToolkit.Mvvm.ComponentModel;
using SetupBuilder.Core.Manifest;

namespace SetupBuilder.App.Models;

/// <summary>"Gerekli Bileşenler" listesindeki tek bir hazır ön koşul seçeneği.</summary>
public sealed partial class PrerequisiteChoice(PrerequisitePresets.Preset preset, string? groupHeader) : ObservableObject
{
    public PrerequisitePresets.Preset Preset { get; } = preset;

    /// <summary>Grubun ilk öğesinde grup başlığı (".NET", "Diğer"); diğerlerinde null.</summary>
    public string? GroupHeader { get; } = groupHeader;

    public string Title => Preset.Title;
    public string Hint => "— " + Preset.Hint;

    /// <summary>İpucu olarak gösterilen indirme adresi.</summary>
    public string? DownloadUrl => Preset.Create().DownloadUrl;

    [ObservableProperty] private bool _isSelected;
}
