using AIMapVisualization.Models;
using AIMapVisualization.ViewModels;

namespace AIMapVisualization.Views
{
	public partial class MainPage : ContentPage
	{
		private readonly MainViewModel _viewModel;

		public MainPage(MainViewModel viewModel)
		{
			InitializeComponent();
			_viewModel = viewModel;
			BindingContext = viewModel;
			_viewModel.ScrollToResultRequested += OnScrollToResultRequested;
		}

		protected override void OnAppearing()
		{
			base.OnAppearing();
			_viewModel.InitializeCommand.Execute(null);
		}

		// View-only concern: bring the card for a tapped marker into view.
		private void OnScrollToResultRequested(LocationResultModel result) =>
			ResultsList.ScrollTo(result, position: ScrollToPosition.MakeVisible, animate: true);
	}
}
