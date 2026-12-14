using AIDispatchLoadPlanner.Services;
using AIDispatchLoadPlanner.Services.Ai;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

/// <summary>Configure AI dialog. The key is written to secure storage and never shown again.</summary>
public sealed partial class ConfigureAiViewModel : ObservableObject
{
    private readonly AiConfigurationService _config;
    private readonly ModalService _modal;

    public ConfigureAiViewModel(AiConfigurationService config, ModalService modal)
    {
        _config = config;
        _modal = modal;
    }

    [ObservableProperty] private string _endpoint = "";
    [ObservableProperty] private string _apiKey = "";
    [ObservableProperty] private string _deployment = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanSave))] private bool _isSaving;
    [ObservableProperty] private bool _hasStoredKey;

    public bool HasError => ErrorMessage.Length > 0;
    public bool CanSave => !IsSaving;

    /// <summary>Pre-fills endpoint and deployment. The stored key is never read back into the form.</summary>
    public async Task LoadAsync()
    {
        var existing = await _config.GetAsync();
        if (existing is null) return;
        Endpoint = existing.Endpoint;
        Deployment = existing.Deployment;
        HasStoredKey = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        IsSaving = true;
        ErrorMessage = "";
        try
        {
            var key = string.IsNullOrWhiteSpace(ApiKey) && HasStoredKey ? (await _config.GetAsync())?.ApiKey : ApiKey;
            var result = await _config.SaveAsync(Endpoint, key, Deployment);
            if (!result.IsSuccess) { ErrorMessage = result.FirstError ?? "The settings could not be saved."; return; }
            ApiKey = "";
            _modal.Close(ModalOutcome.Primary, this);
        }
        finally { IsSaving = false; }
    }

    [RelayCommand]
    private void Cancel() => _modal.Close(ModalOutcome.Secondary, this);
}
