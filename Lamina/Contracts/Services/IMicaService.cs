using Microsoft.UI.Composition.SystemBackdrops;

namespace Lamina.Contracts.Services;

public interface IMicaService
{
    int CurrentBackdropIndex { get; }

    // The main method for our ComboBox logic
    void SetBackdrop(int index);

    // Persistence
    Task SaveMicaSettingAsync(int index);
    Task LoadMicaSettingAsync();
}
