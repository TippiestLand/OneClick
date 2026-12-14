using System.ComponentModel;
using OneClick.Models;

namespace OneClick.ViewModels;

/// <summary>A theme card in the gallery, with its own selected state.</summary>
public sealed class ThemeItem : INotifyPropertyChanged
{
    private bool _isSelected;

    public ThemeItem(ThemeDefinition definition, bool isSelected)
    {
        Definition = definition;
        _isSelected = isSelected;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ThemeDefinition Definition { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }
}
