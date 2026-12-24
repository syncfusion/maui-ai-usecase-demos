using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using TravelPlanner.Models;
using TravelPlanner.Services;
using Syncfusion.Maui.AIAssistView;
using Syncfusion.Maui.Core;

namespace TravelPlanner.ViewModels;

public class TravelPlannerViewModel : INotifyPropertyChanged
{
    private readonly OpenAIServices _aiService;
    private AssistItem? _interestsPromptItem;
    private const string ViewItineraryText = "View itinerary";

    // Controls visibility of the interests popup (bound from XAML).
    // The setter only raises PropertyChanged when the value actually changes so that
    // duplicate assignments (e.g. suggestion tap + AssistView SuggestionItemSelected)
    // do not retrigger the popup's open animation.
    public bool IsInterestsPopupVisible
    {
        get => _isInterestsPopupVisible;
        set
        {
            if (_isInterestsPopupVisible == value)
                return;
            _isInterestsPopupVisible = value;
            OnPropertyChanged();
        }
    }
    private bool _isInterestsPopupVisible;

    // Remove the latest matching user request item to avoid clutter during multi-select flows
    void RemoveLatestUserRequest(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        // Find the most recent AssistItem that matches (ignore case/whitespace)
        var target = AssistItems
            .OfType<AssistItem>()
            .Reverse()
            .FirstOrDefault(ai => ai.IsRequested && string.Equals(ai.Text?.Trim(), text.Trim(), StringComparison.OrdinalIgnoreCase));

        if (target == null) return;

        // Remove on main thread immediately to avoid visible flicker
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (AssistItems.Contains(target))
                AssistItems.Remove(target);
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    void OnPropertyChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    // Conversation
    public ObservableCollection<IAssistItem> AssistItems { get; } = new();
    public ConversationStep Step { get => _step; set { _step = value; OnPropertyChanged(); } }
    private ConversationStep _step = ConversationStep.None;

    // Inputs
    public string Destination { get => _destination; set { _destination = value; OnPropertyChanged(); } }
    private string _destination = string.Empty;

    public DateTime? StartDate { get => _startDate; set { _startDate = value; OnPropertyChanged(); } }
    private DateTime? _startDate;

    public DateTime? EndDate { get => _endDate; set { _endDate = value; OnPropertyChanged(); } }
    private DateTime? _endDate;

    public string TripType { get => _tripType; set { _tripType = value; OnPropertyChanged(); } }
    private string _tripType = string.Empty;

    public string Budget { get => _budget; set { _budget = value; OnPropertyChanged(); } }
    private string _budget = string.Empty;

    public string ActivityLevel { get => _activityLevel; set { _activityLevel = value; OnPropertyChanged(); } }
    private string _activityLevel = string.Empty;

    public ObservableCollection<string> Interests { get; } = new();

    // Interest options for SfChipGroup
    public ObservableCollection<string> InterestOptions { get; } = new()
    {
        "🍴 Food", " 🗺️ Hidden Places", " 🧗 Adventure", " 🛍️ Shopping", " 🏛️ Culture", " 🏖️ Beaches",
        " 🏔️ Mountains", " 🍸 Nightlife", " 🏰 History", " 🛋️ Relaxation", " 🎨 Art", " 🌿 Nature", " 📷 Photography",
        " 💎 Luxury", " 🕉️ Spiritual", " 🎭 Entertainment"
    };

    // Selected interests for SfChipGroup
    public ObservableCollection<string> SelectedInterests { get; } = new();

    // Error message shown on the interests popup when validation fails
    public string InterestsErrorMessage { get => _interestsErrorMessage; set { _interestsErrorMessage = value; OnPropertyChanged(); } }
    private string _interestsErrorMessage = string.Empty;

    // Suggestions shown in SfAIAssistView
    public ObservableCollection<ISuggestion> Suggestions { get; } = new();

    // Profile for SfAIAssistView (bind from XAML)
    public Profile AssistantProfile { get; }

    // Itinerary output shown in the Right Drawer
    public ItineraryPlan? Itinerary
    {
        get => _itinerary;
        private set
        {
            _itinerary = value;
            ApplyDaySelection();
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasItinerary));
            OnPropertyChanged(nameof(SelectedDay));
        }
    }
    private ItineraryPlan? _itinerary;

    public bool HasItinerary => _itinerary != null;

    public int SelectedDayIndex
    {
        get => _selectedDayIndex;
        set
        {
            if (_selectedDayIndex == value)
                return;
            _selectedDayIndex = value;
            ApplyDaySelection();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedDay));
        }
    }
    private int _selectedDayIndex;

    // Marks the active day tab; the drawer styles tabs from ItineraryDay.IsSelected.
    void ApplyDaySelection()
    {
        if (_itinerary == null)
            return;
        for (var i = 0; i < _itinerary.Days.Count; i++)
            _itinerary.Days[i].IsSelected = i == _selectedDayIndex;
    }

    public ItineraryDay? SelectedDay => _itinerary is { Days.Count: > 0 } && SelectedDayIndex < _itinerary.Days.Count
        ? _itinerary.Days[SelectedDayIndex]
        : null;

    // Shown at the top of the drawer when the itinerary is sample data or the AI result was not usable.
    public string? ItineraryBanner { get => _itineraryBanner; private set { _itineraryBanner = value; OnPropertyChanged(); } }
    private string? _itineraryBanner;

    public bool IsItineraryDrawerOpen { get => _isItineraryDrawerOpen; set { if (_isItineraryDrawerOpen == value) return; _isItineraryDrawerOpen = value; OnPropertyChanged(); } }
    private bool _isItineraryDrawerOpen;

    public bool IsBusy { get => _isBusy; set { _isBusy = value; OnPropertyChanged(); } }
    private bool _isBusy;

    // Date range staged by the SfCalendar popup; committed to StartDate/EndDate only on OK.
    public DateTime? PendingStartDate { get => _pendingStartDate; set { _pendingStartDate = value; OnPropertyChanged(); } }
    private DateTime? _pendingStartDate;

    public DateTime? PendingEndDate { get => _pendingEndDate; set { _pendingEndDate = value; OnPropertyChanged(); } }
    private DateTime? _pendingEndDate;

    public ICommand StartConversationCommand { get; }
    public ICommand HandleUserInputCommand { get; }
    public ICommand FallbackAiQueryCommand { get; }
    public ICommand RestartTripCommand { get; }
    public ICommand CommitDateRangeCommand { get; }
    public ICommand CancelDateRangeCommand { get; }
    public ICommand ConfirmInterestsCommand { get; }
    public ICommand CancelInterestsCommand { get; }
    public ICommand CloseItineraryCommand { get; }
    public ICommand ToggleItineraryDrawerCommand { get; }
    public ICommand SelectPlaceCommand { get; }

    // Raised when a place in the day plan is tapped; the map zooms to it.
    public event EventHandler<Attraction>? PlaceSelected;

    // Raised after the trip is reset so views can clear view-only state (calendar selection).
    public event EventHandler? TripRestarted;

    // Raised when a new date range should be reflected in the conversation.
    public event EventHandler<DateTimeRangeCommitted>? DateRangeCommitted;

    public TravelPlannerViewModel(OpenAIServices aiService)
    {
        _aiService = aiService;

        // Set only the response avatar via profile (image from Resources/Images)
        AssistantProfile = new Profile();

        StartConversationCommand = new Command(() =>
        {
            AssistItems.Clear();
            Step = ConversationStep.Destination;
            AddBotText("Which place do you want to plan a trip to?");
        });

        HandleUserInputCommand = new Command<string>(async text => await HandleUserInputAsync(text));

        FallbackAiQueryCommand = new Command<string>(async text => await ExecuteFallbackAiQueryAsync(text));

        RestartTripCommand = new Command(RestartTrip);

        CommitDateRangeCommand = new Command(() =>
        {
            if (!PendingStartDate.HasValue || !PendingEndDate.HasValue)
                return;

            var sameYear = PendingStartDate.Value.Year == PendingEndDate.Value.Year;
            var sText = PendingStartDate.Value.ToString(sameYear ? "MMM dd" : "MMM dd, yyyy");
            var eText = PendingEndDate.Value.ToString("MMM dd, yyyy");

            StartDate = PendingStartDate.Value;
            EndDate = PendingEndDate.Value;

            // Advance the state machine to TripType so the guided flow continues.
            AddUserText($"Plan a trip from {sText} to {eText}.");
            Step = ConversationStep.TripType;
            AddBotTextWithSuggestions(
                "What kind of trip is this? Pick a suggestion below.",
                TravellerTypes
            );

            ClearPendingDateRange();
            DateRangeCommitted?.Invoke(this, new DateTimeRangeCommitted(StartDate, EndDate));
        });

        CancelDateRangeCommand = new Command(() => ClearPendingDateRange());

        ConfirmInterestsCommand = new Command(async () => await ConfirmInterestsAsync());

        CancelInterestsCommand = new Command(() =>
        {
            SelectedInterests.Clear();
            InterestsErrorMessage = string.Empty;
            IsInterestsPopupVisible = false;
        });

        CloseItineraryCommand = new Command(() => IsItineraryDrawerOpen = false);
        ToggleItineraryDrawerCommand = new Command(() => IsItineraryDrawerOpen = !IsItineraryDrawerOpen);
        SelectPlaceCommand = new Command<Attraction>(place =>
        {
            if (place != null)
                PlaceSelected?.Invoke(this, place);
        });
    }

    static readonly string[] TravellerTypes = { "Couple", "Solo", "Friends" };
    static readonly string[] BudgetOptions = { "Budget", "Standard", "Premium" };
    static readonly string[] ActivityLevelOptions = { "Relaxed", "Moderate", "Packed" };

    /// <summary>
    /// Stages the range coming out of the SfCalendar popup. Invalid or incomplete
    /// ranges clear the pending state so the OK button stays inert.
    /// </summary>
    public void StageDateRange(DateTime? start, DateTime? end)
    {
        if (!start.HasValue || !end.HasValue)
        {
            ClearPendingDateRange();
            return;
        }

        var min = DateTime.Today.AddDays(1);
        if (start.Value.Date < min || end.Value.Date < min || end.Value.Date <= start.Value.Date)
        {
            ClearPendingDateRange();
            return;
        }

        PendingStartDate = start.Value.Date;
        PendingEndDate = end.Value.Date;
    }

    void ClearPendingDateRange()
    {
        PendingStartDate = null;
        PendingEndDate = null;
    }

    /// <summary>
    /// Resets every piece of conversation and trip state so a new plan can be started.
    /// </summary>
    public void RestartTrip()
    {
        AssistItems.Clear();
        Suggestions.Clear();
        Destination = string.Empty;
        StartDate = null;
        EndDate = null;
        TripType = string.Empty;
        Budget = string.Empty;
        ActivityLevel = string.Empty;
        Interests.Clear();
        SelectedInterests.Clear();
        InterestsErrorMessage = string.Empty;
        IsInterestsPopupVisible = false;
        Itinerary = null;
        ItineraryBanner = null;
        SelectedDayIndex = 0;
        IsItineraryDrawerOpen = false;
        ClearPendingDateRange();

        Step = ConversationStep.Destination;
        AddBotText("Which place do you want to plan a trip to?");

        TripRestarted?.Invoke(this, EventArgs.Empty);
    }

    async Task ConfirmInterestsAsync()
    {
        var texts = SelectedInterests.ToList();

        if (texts.Count == 0)
        {
            InterestsErrorMessage = "Please select at least one interest.";
            IsInterestsPopupVisible = true;
            return;
        }

        IsInterestsPopupVisible = false;

        var input = string.Join(", ", texts);

        AddUserText(input);
        await HandleUserInputAsync(input);

        // The selection is complete; advance to budget.
        AddUserText("Done");
        await HandleUserInputAsync("Done");

        InterestsErrorMessage = string.Empty;
        SelectedInterests.Clear();
    }

    public async Task ExecuteFallbackAiQueryAsync(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        try
        {
            var systemPrompt = "You are a helpful travel assistant. Reply concisely.";
            var reply = await _aiService.GetRawResponseAsync(systemPrompt, text);
            AddBotText(reply);
        }
        catch (Exception ex)
        {
            AddBotText($"Error: {ex.Message}");
        }
    }

    public async Task HandleUserInputAsync(string? userText)
    {
        if (string.IsNullOrWhiteSpace(userText)) return;
        // NOTE: The AIAssistView already renders the user's message in AssistItems.
        // Avoid adding a duplicate user entry here.

        switch (Step)
        {
            case ConversationStep.Destination:
                Destination = userText.Trim();
                Step = ConversationStep.Dates;
                Suggestions.Clear();
                AddBotText("Please pick your dates using the calendar popup. Start date must be after today.");
                break;
            case ConversationStep.Dates:
                if (!StartDate.HasValue)
                {
                    if (TryParseFutureDate(userText, out var s)) { StartDate = s; }
                }
                else if (!EndDate.HasValue)
                {
                    if (TryParseFutureDate(userText, out var e) && e > StartDate)
                    {
                        EndDate = e;
                        Step = ConversationStep.TripType;

                        // Show trip-type choices as suggestions attached to this bot response
                        AddBotTextWithSuggestions(
                            "What kind of trip is this? Pick a suggestion below.",
                            TravellerTypes
                        );
                    }
                    else { AddBotText("Invalid end date. It must be after the start date."); }
                }
                break;
            case ConversationStep.TripType:
                TripType = userText.Trim();
                Step = ConversationStep.Interests;
                Suggestions.Clear();
                // Use a bot prompt rendered as an assist message with an in-item suggestion
                // so the user can open the interests picker from the conversation.
                IsInterestsPopupVisible = false;
                _interestsPromptItem = AddBotTextWithSuggestions(
                    "Select your interests.",
                    new[] { "Select Interests" }
                );
                IsInterestsPopupVisible = true;
                break;
            case ConversationStep.Interests:
                {
                    var text = userText.Trim();

                    // If the user tapped the in-conversation suggestion to open the picker,
                    // show the interests popup instead of treating it as a selection.
                    if (string.Equals(text, "Select Interests", StringComparison.OrdinalIgnoreCase))
                    {
                        RemoveLatestUserRequest(text);
                        IsInterestsPopupVisible = true;
                        break;
                    }

                    // Remove the just-added user request bubble for interim selections
                    if (!string.Equals(text, "Done", StringComparison.OrdinalIgnoreCase))
                        RemoveLatestUserRequest(text);

                    // If user taps Done and at least one interest selected, ask for the budget next
                    if (string.Equals(text, "Done", StringComparison.OrdinalIgnoreCase))
                    {
                        if (Interests.Count == 0)
                        {
                            AddBotText("Please select at least one interest, then tap Done.");
                            break;
                        }

                        // Replace the auto-added "Done" user bubble with a user entry showing the selected interests
                        var joined = string.Join(", ", Interests);
                        RemoveLatestUserRequest("Done");
                        AddUserText(joined);

                        Step = ConversationStep.Budget;
                        Suggestions.Clear();
                        _interestsPromptItem = null;
                        AddBotTextWithSuggestions("What is your budget for this trip?", BudgetOptions);
                        break;
                    }

                    // Otherwise, accumulate selected interests (support comma-separated input too)
                    foreach (var i in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (!string.IsNullOrWhiteSpace(i) && !Interests.Contains(i))
                            Interests.Add(i);
                    }
                }
                break;
            case ConversationStep.Budget:
                Budget = userText.Trim();
                Step = ConversationStep.ActivityLevel;
                AddBotTextWithSuggestions("How packed should each day be?", ActivityLevelOptions);
                break;
            case ConversationStep.ActivityLevel:
                ActivityLevel = userText.Trim();
                Step = ConversationStep.Building;
                Suggestions.Clear();
                await BuildItineraryAsync();
                Step = ConversationStep.Done;
                AddBotTextWithSuggestions(
                    ItineraryBanner is null
                        ? "Trip plan generated. Open the itinerary to review each day."
                        : "Sample itinerary ready. Open the itinerary to review it.",
                    new[] { ViewItineraryText });
                IsItineraryDrawerOpen = true;
                break;
            case ConversationStep.Done:
                if (string.Equals(userText.Trim(), ViewItineraryText, StringComparison.OrdinalIgnoreCase))
                    IsItineraryDrawerOpen = true;
                break;
        }
    }

    static bool TryParseFutureDate(string text, out DateTime? date)
    {
        if (DateTime.TryParse(text, out var d) && d > DateTime.Today) { date = d; return true; }
        date = null; return false;
    }

    void AddBotText(string text) => AssistItems.Add(new AssistItem
    {
        Text = text,
        IsRequested = false,
    });
    void AddUserText(string text) => AssistItems.Add(new AssistItem { Text = text, IsRequested = true });

    // Adds a bot message with in-item suggestions and returns the created item so callers can update it later
    AssistItem AddBotTextWithSuggestions(string text, IEnumerable<string> suggestions)
    {
        var item = new AssistItem
        {
            Text = text,
            IsRequested = false,
            Suggestion = new AssistItemSuggestion
            {
                Items = new List<ISuggestion>(
                    suggestions.Select(s => new AssistSuggestion() { Text = s })
                )
            }
        };
        AssistItems.Add(item);
        // Populate the control-level Suggestions collection as well so
        // the SfAIAssistView.SuggestionTemplate is used for visualizing
        // the available choices (the view binds to `Suggestions`).
        Suggestions.Clear();
        foreach (var s in suggestions)
        {
            Suggestions.Add(new AssistSuggestion { Text = s });
        }
        return item;
    }

    /// <summary>
    /// Asks the AI for the itinerary. One retry when the answer is not usable; a service failure
    /// goes straight to the sample. The sample covers every travel date and says why it is shown.
    /// </summary>
    async Task BuildItineraryAsync()
    {
        IsBusy = true;
        try
        {
            var input = new TripInput
            {
                Destination = Destination,
                StartDate = StartDate,
                EndDate = EndDate,
                TripType = TripType,
                Interests = Interests.ToList(),
                Budget = Budget,
                ActivityLevel = ActivityLevel,
            };

            ItineraryPlan? plan = null;
            string? banner = null;

            if (!OpenAIServices.HasAzureCredentials)
            {
                banner = UnreachableBanner;
            }
            else
            {
                for (var attempt = 1; attempt <= 2 && plan == null; attempt++)
                {
                    try
                    {
                        var candidate = await _aiService.GetItineraryAsync(input);
                        if (ItineraryValidator.IsValid(candidate))
                            plan = candidate;
                        else
                            banner = IncompleteBanner;
                    }
                    catch (JsonException)
                    {
                        banner = IncompleteBanner;
                    }
                    catch (Exception)
                    {
                        banner = UnreachableBanner;
                        break;
                    }
                }
            }

            if (plan == null)
            {
                plan = SampleItineraryFactory.Create(input);
                banner ??= UnreachableBanner;
            }
            else
            {
                banner = null;
            }

            plan.Focus = input.Interests.Count > 0
                ? string.Join(" & ", input.Interests.Take(2).Select(PlainInterestName))
                : "City highlights";
            FinalizeSummary(plan);
            ItineraryBanner = plan.IsSample ? banner : null;
            SelectedDayIndex = 0;
            Itinerary = plan;
        }
        finally
        {
            IsBusy = false;
        }
    }

    const string UnreachableBanner = "Sample itinerary: TravelPlanner could not reach Azure OpenAI";
    const string IncompleteBanner = "Sample itinerary: TravelPlanner received an incomplete AI result";

    // Chip labels start with an emoji ("🍴 Food"); the focus line shows the name only.
    static string PlainInterestName(string interest) =>
        new string(interest.SkipWhile(c => !char.IsLetter(c)).ToArray()).Trim();

    // Totals come from the days themselves, so the summary always matches the plan shown.
    static void FinalizeSummary(ItineraryPlan plan)
    {
        var stops = plan.Days.SelectMany(d => new[] { d.Morning, d.Afternoon, d.Evening }).SelectMany(b => b.Attractions).ToList();
        plan.Summary.TotalDays = plan.Days.Count;
        plan.Summary.TotalNights = Math.Max(plan.Days.Count - 1, 0);
        plan.Summary.TotalAttractions = stops.Count;
        plan.Summary.TotalSightseeingMinutes = stops.Sum(a => a.DurationMinutes);
    }
}

public enum ConversationStep { None, Destination, Dates, TripType, Interests, Budget, ActivityLevel, Building, Done }

public sealed class DateTimeRangeCommitted : EventArgs
{
    public DateTimeRangeCommitted(DateTime? start, DateTime? end)
    {
        Start = start;
        End = end;
    }

    public DateTime? Start { get; }
    public DateTime? End { get; }
}
