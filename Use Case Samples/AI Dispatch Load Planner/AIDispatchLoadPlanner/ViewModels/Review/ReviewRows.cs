using System.Windows.Input;
using AIDispatchLoadPlanner.Models;
using AIDispatchLoadPlanner.Services.Presentation;

namespace AIDispatchLoadPlanner.ViewModels.Review;

public enum ShipmentAction { None, Assign, Defer, Considerations }

/// <summary>
/// Commands owned by the Review ViewModel, handed to rows and panels so list templates can bind to them
/// without reaching up the visual tree.
/// </summary>
public sealed class ReviewCommands
{
    public ICommand? Open { get; init; }
    public ICommand? Assign { get; init; }
    public ICommand? Defer { get; init; }
    public ICommand? Considerations { get; init; }
    public ICommand? MoveUp { get; init; }
    public ICommand? MoveDown { get; init; }
    public ICommand? UndoDefer { get; init; }
    public ICommand? ReviewAttention { get; init; }
    public ICommand? SelectVehicle { get; init; }
}

/// <summary>One stop on a vehicle's route. Built from C#-calculated values only.</summary>
public sealed class ShipmentRowViewModel
{
    public ShipmentRowViewModel(ShipmentAssignment assignment, Package package, int index, int count, bool hasAlert,
        ReviewCommands? commands = null, bool reorderMode = false, bool readOnly = false)
    {
        Commands = commands;
        ShowReorderButtons = reorderMode && !readOnly;
        ShowActionButtons = !reorderMode && !readOnly;
        Assignment = assignment;
        PackageId = package.Id;
        Destination = package.Destination;
        Type = package.Type;
        StopSequence = assignment.StopSequence;
        WeightText = DisplayText.Weight(package.WeightLb);
        EtaText = assignment.Eta is { } eta ? "ETA " + TimeFormat.Format(eta) : "";
        IsModified = assignment.IsPinned;
        ExpressTiming = assignment.ExpressTiming;
        HasAlert = hasAlert;
        CanMoveUp = index > 0;
        CanMoveDown = index < count - 1;
        VehicleId = assignment.VehicleId;
        ExpressText = assignment.ExpressTiming switch
        {
            ExpressTiming.Late => "Late for deadline",
            ExpressTiming.AtRisk => "Deadline at risk",
            _ => ""
        };
        AutomationName = $"Stop {StopSequence}, {PackageId}, {Destination}, {Type}, {WeightText}" +
                         (EtaText.Length > 0 ? $", {EtaText}" : "") + (IsModified ? ", changed by dispatcher" : "") +
                         (ExpressText.Length > 0 ? $", {ExpressText}" : "");
    }

    public ReviewCommands? Commands { get; }
    public bool ShowReorderButtons { get; }
    public bool ShowActionButtons { get; }
    public ShipmentAssignment Assignment { get; }
    public string PackageId { get; }
    public string Destination { get; }
    public PackageType Type { get; }
    public int StopSequence { get; }
    public string WeightText { get; }
    public string EtaText { get; }
    public bool HasEta => EtaText.Length > 0;
    public bool IsModified { get; }
    public ExpressTiming ExpressTiming { get; }
    public string ExpressText { get; }
    public bool HasExpressIssue => ExpressText.Length > 0;
    public bool HasAlert { get; }
    public bool CanMoveUp { get; }
    public bool CanMoveDown { get; }
    public string? VehicleId { get; }
    public string AutomationName { get; }
}

public sealed class AlertItemViewModel
{
    public AlertItemViewModel(OperationalAlert alert)
    {
        Alert = alert;
        Message = alert.Message;
        Severity = alert.Severity;
    }

    public OperationalAlert Alert { get; }
    public string Message { get; }
    public AlertSeverity Severity { get; }
}

public sealed class FutureDispatchItemViewModel
{
    public FutureDispatchItemViewModel(ShipmentAssignment assignment, Package package, ReviewCommands? commands = null, bool readOnly = false)
    {
        Commands = commands;
        CanUndo = !readOnly;
        PackageId = package.Id;
        Destination = package.Destination;
        Type = package.Type;
        WeightText = DisplayText.Weight(package.WeightLb);
        Reason = assignment.FutureDispatchReason ?? "";
    }

    public ReviewCommands? Commands { get; }
    public bool CanUndo { get; }
    public string PackageId { get; }
    public string Destination { get; }
    public PackageType Type { get; }
    public string WeightText { get; }
    public string Reason { get; }
    public string ReasonText => Reason.Length > 0 ? "Reason: " + Reason : "No reason recorded";
}

/// <summary>An item in "Shipments Needing Attention": a blocking issue and where to fix it.</summary>
public sealed class AttentionItemViewModel
{
    public AttentionItemViewModel(OperationalAlert alert, ReviewCommands? commands = null)
    {
        Commands = commands;
        PackageId = alert.PackageId;
        VehicleId = alert.VehicleId;
        Message = alert.Message;
        Title = alert.PackageId ?? alert.VehicleId ?? "Plan";
        ActionText = alert.PackageId is not null ? "Review shipment" : "Review vehicle";
    }

    public ReviewCommands? Commands { get; }
    public string? PackageId { get; }
    public string? VehicleId { get; }
    public string Title { get; }
    public string Message { get; }
    public string ActionText { get; }
}
