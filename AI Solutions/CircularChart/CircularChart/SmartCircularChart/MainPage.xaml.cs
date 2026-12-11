using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Syncfusion.Maui.Toolkit.Charts;

namespace SmartCircularChart
{
    public partial class MainPage : ContentPage
    {
        private readonly CircularChartViewModel viewModel;

        private bool isUpdating;
        private bool? isCompactLayout;
        private double previousWidth = -1;

        // Identify mobile platforms.
        private static bool IsMobilePlatform =>
            DeviceInfo.Platform == DevicePlatform.Android ||
            DeviceInfo.Platform == DevicePlatform.iOS;

        public MainPage(CircularChartViewModel viewModel)
        {
            InitializeComponent();

            this.viewModel = viewModel;
            BindingContext = viewModel;

            BusyOverlay.IsVisible = false;
        }

        // Handle screen size and orientation changes.
        protected override void OnSizeAllocated(
            double width,
            double height)
        {
            base.OnSizeAllocated(width, height);

            if (width <= 0 ||
                height <= 0 ||
                MainLayout is null)
            {
                return;
            }

            // Avoid unnecessary layout updates.
            if (Math.Abs(previousWidth - width) < 1)
                return;

            previousWidth = width;

            bool compact = width < 650;

            // Maintain a centered layout on desktop.
            double contentWidth = Math.Min(width, 840);

            MainLayout.WidthRequest = contentWidth;

            MainLayout.HorizontalOptions =
                LayoutOptions.Center;

            // Update responsive UI only when required.
            if (isCompactLayout != compact)
            {
                isCompactLayout = compact;

                if (compact)
                {
                    ApplyCompactLayout();
                }
                else
                {
                    ApplyWideLayout();
                }
            }

            // Configure chart dimensions independently
            // of the responsive prompt layout.
            ApplyPlatformChartLayout(contentWidth);
        }

        // Mobile-sized screens and narrow windows.
        private void ApplyCompactLayout()
        {
            MainLayout.Padding = new Thickness(12);
            MainLayout.RowSpacing = 12;

            PromptCard.Padding = new Thickness(14);
            ChartCard.Padding = new Thickness(14);

            PageTitle.FontSize = 21;
            ChartTitle.FontSize = 16;

            // Stack the prompt and button vertically.
            PromptLayout.ColumnDefinitions.Clear();
            PromptLayout.RowDefinitions.Clear();

            PromptLayout.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Star
                });

            PromptLayout.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = GridLength.Auto
                });

            PromptLayout.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = GridLength.Auto
                });

            Grid.SetRow(PromptEntry, 0);
            Grid.SetColumn(PromptEntry, 0);

            Grid.SetRow(UpdateChartButton, 1);
            Grid.SetColumn(UpdateChartButton, 0);

            UpdateChartButton.HorizontalOptions =
                LayoutOptions.Fill;
        }

        // Desktop and wider tablet screens.
        private void ApplyWideLayout()
        {
            MainLayout.Padding = new Thickness(20);
            MainLayout.RowSpacing = 16;

            PromptCard.Padding = new Thickness(18);
            ChartCard.Padding = new Thickness(22);

            PageTitle.FontSize = 26;
            ChartTitle.FontSize = 18;

            // Place the prompt and button side by side.
            PromptLayout.ColumnDefinitions.Clear();
            PromptLayout.RowDefinitions.Clear();

            PromptLayout.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Star
                });

            PromptLayout.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Auto
                });

            PromptLayout.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = GridLength.Auto
                });

            Grid.SetRow(PromptEntry, 0);
            Grid.SetColumn(PromptEntry, 0);

            Grid.SetRow(UpdateChartButton, 0);
            Grid.SetColumn(UpdateChartButton, 1);

            UpdateChartButton.HorizontalOptions =
                LayoutOptions.End;
        }

        // Configure chart dimensions based on platform.
        private void ApplyPlatformChartLayout(
            double contentWidth)
        {
            double availableWidth = Math.Max(
                1,
                contentWidth -
                MainLayout.Padding.HorizontalThickness -
                ChartCard.Padding.HorizontalThickness);

            if (IsMobilePlatform)
            {
                // Android and iOS:
                // Reserve space for the bottom legend.
                CircularChart.HeightRequest = 560;
                CircularChart.MinimumHeightRequest = 400;

                LegendItemsLayout.WidthRequest =
                    Math.Min(260, availableWidth);

                LegendItemsLayout.HeightRequest = 240;

                LegendItemsLayout.HorizontalOptions =
                    LayoutOptions.Center;

                LegendItemsLayout.VerticalOptions =
                    LayoutOptions.Start;
            }
            else
            {
                // Windows and Mac Catalyst:
                // Preserve the right-side legend.
                CircularChart.HeightRequest = 440;
                CircularChart.MinimumHeightRequest = 360;

                LegendItemsLayout.WidthRequest =
                    Math.Min(220, availableWidth * 0.4);

                LegendItemsLayout.HeightRequest = 240;

                LegendItemsLayout.HorizontalOptions =
                    LayoutOptions.Start;

                LegendItemsLayout.VerticalOptions =
                    LayoutOptions.Start;
            }
        }

        // Populate the selected suggestion.
        private void OnSuggestionClicked(
            object? sender,
            EventArgs e)
        {
            if (isUpdating)
                return;

            if (sender is Button button)
            {
                PromptEntry.Text = button.Text;
            }
        }

        // Update the chart using AI-generated grouping.
        private async void OnGroupChartClicked(
            object? sender,
            EventArgs e)
        {
            if (isUpdating)
                return;

            string prompt =
                PromptEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(prompt))
            { 
                return;
            }

            try
            {
                isUpdating = true;

                PromptEntry.Unfocus();

                BusyOverlay.IsVisible = true;

                UpdateChartButton.IsEnabled = false;
                PromptEntry.IsEnabled = false;
                SuggestionLayout.IsEnabled = false;

                viewModel.UserPrompt = prompt;

                await viewModel.GroupDataAsync();
            }
            finally
            {
                BusyOverlay.IsVisible = false;

                UpdateChartButton.IsEnabled = true;
                PromptEntry.IsEnabled = true;
                SuggestionLayout.IsEnabled = true;

                isUpdating = false;
            }
        }
    }

    // Platform-specific legend size restriction.
    public class LegendExt : ChartLegend
    {
        protected override double GetMaximumSizeCoefficient()
        {
            bool isMobile =
                DeviceInfo.Platform == DevicePlatform.Android ||
                DeviceInfo.Platform == DevicePlatform.iOS;

            // Restrict the legend only on mobile
            // to preserve sufficient chart space.
            return isMobile ? 0.5 : 1.0;
        }
    }
}