using System.Collections.ObjectModel;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AIDispatchLoadPlanner.ViewModels.Intake;

public enum EditorMode { Add, View, Edit, ConfirmDelete }

/// <summary>
/// Shared behaviour of the Package and Vehicle detail dialogs: read-only view, inline edit and inline
/// delete confirmation (no second dialog). The same ViewModel is shown as a dialog or a bottom sheet.
/// </summary>
public abstract partial class EditorViewModelBase : ObservableObject
{
    protected EditorViewModelBase(DispatchSessionService session, ModalService modal, EditorMode mode)
    {
        Session = session;
        Modal = modal;
        _mode = mode;
    }

    protected DispatchSessionService Session { get; }
    protected ModalService Modal { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsView), nameof(IsEditing), nameof(IsAdd), nameof(IsConfirmingDelete),
        nameof(ShowViewActions), nameof(ShowEditActions), nameof(ShowDetails), nameof(ShowLockedNote), nameof(Title))]
    private EditorMode _mode;

    public ObservableCollection<string> Errors { get; } = new();
    public bool HasErrors => Errors.Count > 0;

    public bool IsView => Mode == EditorMode.View;
    /// <summary>The read-only details stay visible while the inline delete confirmation is shown.</summary>
    public bool ShowDetails => Mode is EditorMode.View or EditorMode.ConfirmDelete;
    public bool IsAdd => Mode == EditorMode.Add;
    public bool IsEditing => Mode is EditorMode.Add or EditorMode.Edit;
    public bool IsConfirmingDelete => Mode == EditorMode.ConfirmDelete;
    public bool IsLocked => Session.InputsLocked;
    public string LockedMessage => DispatchSessionService.InputsLockedMessage;
    public bool ShowViewActions => IsView && !IsLocked;
    public bool ShowLockedNote => IsView && IsLocked;
    public bool ShowEditActions => IsEditing;

    public abstract string Title { get; }
    public abstract string DeleteQuestion { get; }

    protected abstract void LoadFields();
    protected abstract Result TrySave();
    protected abstract Result TryDelete();

    protected void SetErrors(IEnumerable<string> messages)
    {
        Errors.Clear();
        foreach (var m in messages) Errors.Add(m);
        OnPropertyChanged(nameof(HasErrors));
    }

    protected void ClearErrors() => SetErrors(Array.Empty<string>());

    protected void CloseModal(ModalOutcome outcome) => Modal.Close(outcome, this);

    [RelayCommand]
    private void Edit()
    {
        if (IsLocked) { SetErrors(new[] { LockedMessage }); return; }
        ClearErrors();
        LoadFields();
        Mode = EditorMode.Edit;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        ClearErrors();
        if (Mode == EditorMode.Add) { CloseModal(ModalOutcome.Secondary); return; }
        LoadFields();
        Mode = EditorMode.View;
    }

    [RelayCommand]
    private void Save()
    {
        var wasAdd = Mode == EditorMode.Add;
        var result = TrySave();
        if (!result.IsSuccess)
        {
            if (Errors.Count == 0) SetErrors(result.Errors);
            return;
        }
        ClearErrors();
        if (wasAdd) { CloseModal(ModalOutcome.Primary); return; }
        LoadFields();
        Mode = EditorMode.View;
    }

    [RelayCommand]
    private void RequestDelete()
    {
        if (IsLocked) { SetErrors(new[] { LockedMessage }); return; }
        ClearErrors();
        Mode = EditorMode.ConfirmDelete;
    }

    [RelayCommand]
    private void CancelDelete() => Mode = EditorMode.View;

    [RelayCommand]
    private void ConfirmDelete()
    {
        var result = TryDelete();
        if (!result.IsSuccess)
        {
            SetErrors(result.Errors);
            Mode = EditorMode.View;
            return;
        }
        CloseModal(ModalOutcome.Primary);
    }

    [RelayCommand]
    private void Close() => CloseModal(ModalOutcome.Dismissed);
}
