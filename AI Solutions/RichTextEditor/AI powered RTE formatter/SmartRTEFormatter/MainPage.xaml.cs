namespace SmartRTEFormatter;

/// <summary>
/// Displays the rich text editor and its AI formatting controls.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>
    /// Initializes the page and assigns its view model.
    /// </summary>
    /// <param name="viewModel">The view model that provides page state and commands.</param>
    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnFormatTextClicked(object? sender, EventArgs e)
    {
        try
        {
            var text = await RichTextEditor.GetText();
            if (BindingContext is MainPageViewModel viewModel &&
                viewModel.FormatCommand.CanExecute(text))
            {
                viewModel.FormatCommand.Execute(text);
            }
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Formatting unavailable", "Unable to read the editor text. Please try again.", "OK");
        }
    }
}
