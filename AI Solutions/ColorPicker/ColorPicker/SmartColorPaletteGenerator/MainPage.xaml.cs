
using System;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Syncfusion.Maui.Inputs;

namespace SmartColorPaletteGenerator
{
    public partial class MainPage : ContentPage
    {
        private readonly MainViewModel viewModel;

        private int selectedPaletteIndex = -1;
        private int currentLayoutMode = -1;

        private bool isGenerating;
        private bool isInitialized;

        private const double MaximumContentWidth = 1200;

        private static readonly Color PrimaryColor =
            Color.FromArgb("#2855D9");

        private static readonly Color LightPrimaryColor =
            Color.FromArgb("#DBEAFE");

        private static readonly Color DefaultBorderColor =
            Color.FromArgb("#E5E7EB");

        private static readonly Color DefaultTextColor =
            Color.FromArgb("#374151");

        public IReadOnlyList<Color> SelectedPaletteColors
        {
            get;
            private set;
        } = Array.Empty<Color>();

        public MainPage(MainViewModel viewModel)
        {
            InitializeComponent();

            this.viewModel = viewModel;

            BindingContext = this.viewModel;

            LoadingOverlay.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            BindColorPickers();
            UpdateSelectionState();

            FirstPickerContainer.SizeChanged +=
                PaletteContainer_SizeChanged;

            SecondPickerContainer.SizeChanged +=
                PaletteContainer_SizeChanged;

            ThirdPickerContainer.SizeChanged +=
                PaletteContainer_SizeChanged;

            PromptEntry.TextChanged +=
                PromptEntry_TextChanged;

            UpdatePromptChipSelection();

            isInitialized = true;
        }

        #region AI Palette Generation

        private async void Button_Clicked(
            object sender,
            EventArgs e)
        {
            await GeneratePalettesAsync();
        }

        private async void PromptEntry_Completed(
            object sender,
            EventArgs e)
        {
            await GeneratePalettesAsync();
        }

        private async Task GeneratePalettesAsync()
        {
            if (isGenerating)
                return;

            string prompt =
                PromptEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(prompt))
            {
                return;
            }

            isGenerating = true;

            bool generationFailed = false;

            try
            {
                PromptEntry.Unfocus();

                SetLoadingState(true);

                viewModel.StyleInput = prompt;

                Debug.WriteLine(
                    "Starting AI palette generation.");

                // Call the existing AI generation method.
                await viewModel.GeneratePaletteAsync();

                Debug.WriteLine(
                    "AI palette generation method completed.");

                // Reset the previous selection.
                selectedPaletteIndex = -1;

                SelectedPaletteColors =
                    Array.Empty<Color>();

                // Refresh the generated palettes.
                BindColorPickers();

                UpdateSelectionState();

                // Verify that palette colors are available.
                if (!FirstApplyButton.IsEnabled &&
                    !SecondApplyButton.IsEnabled &&
                    !ThirdApplyButton.IsEnabled)
                {
                    generationFailed = true;

                    Debug.WriteLine(
                        "No valid palette colors were returned.");
                }
            }
            catch (Exception ex)
            {
                generationFailed = true;

                // Detailed error information for debugging.
                Debug.WriteLine(ex.ToString());
            }
            finally
            {
                SetLoadingState(false);

                isGenerating = false;
            }
        }

        private void SetLoadingState(bool isLoading)
        {
            LoadingOverlay.IsVisible = isLoading;

            LoadingIndicator.IsRunning = isLoading;

            MainScrollView.IsEnabled = !isLoading;

            GenerateButton.IsEnabled = !isLoading;
        }

        #endregion

        #region Suggested Prompts

        private void PromptChip_Clicked(
            object sender,
            EventArgs e)
        {
            if (isGenerating)
                return;

            if (sender is not Button button ||
                button.CommandParameter is not string prompt)
            {
                return;
            }

            PromptEntry.Text = prompt;

            viewModel.StyleInput = prompt;

            UpdatePromptChipSelection();
        }

        private void PromptEntry_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            UpdatePromptChipSelection();
        }

        private void UpdatePromptChipSelection()
        {
            foreach (var chip in GetPromptChips())
            {
                bool isSelected = string.Equals(
                    chip.CommandParameter?.ToString(),
                    PromptEntry.Text,
                    StringComparison.Ordinal);

                chip.BackgroundColor = isSelected
                    ? LightPrimaryColor
                    : DefaultBorderColor;

                chip.TextColor = isSelected
                    ? PrimaryColor
                    : DefaultTextColor;
            }
        }

        #endregion

        #region Color Picker

        private void BindColorPickers()
        {
            SetPaletteColors(
                FirstColorPicker,
                viewModel.FirstPalette?.Colors,
                FirstApplyButton);

            SetPaletteColors(
                SecondColorPicker,
                viewModel.SecondPalette?.Colors,
                SecondApplyButton);

            SetPaletteColors(
                ThirdColorPicker,
                viewModel.ThirdPalette?.Colors,
                ThirdApplyButton);
        }

        private static void SetPaletteColors(
            SfColorPicker picker,
            IEnumerable<string>? colors,
            Button selectButton)
        {
            var paletteColors =
                new ObservableCollection<Color>();

            if (colors != null)
            {
                foreach (var color in colors)
                {
                    if (string.IsNullOrWhiteSpace(color))
                        continue;

                    if (Color.TryParse(
                        color.Trim(),
                        out var parsedColor))
                    {
                        paletteColors.Add(parsedColor);
                    }

                    if (paletteColors.Count == 5)
                        break;
                }
            }

            picker.PaletteColors = paletteColors;

            selectButton.IsEnabled =
                paletteColors.Count > 0;

            if (paletteColors.Count > 0)
            {
                picker.SelectedColor =
                    paletteColors[0];
            }
        }

        private void PaletteContainer_SizeChanged(
            object? sender,
            EventArgs e)
        {
            if (sender == FirstPickerContainer)
            {
                UpdateColorPickerSize(
                    FirstPickerContainer,
                    FirstColorPicker);
            }
            else if (sender == SecondPickerContainer)
            {
                UpdateColorPickerSize(
                    SecondPickerContainer,
                    SecondColorPicker);
            }
            else if (sender == ThirdPickerContainer)
            {
                UpdateColorPickerSize(
                    ThirdPickerContainer,
                    ThirdColorPicker);
            }
        }

        private static void UpdateColorPickerSize(
            Border container,
            SfColorPicker picker)
        {
            if (container.Width <= 0)
                return;

            double availableWidth =
                container.Width
                - container.Padding.Left
                - container.Padding.Right
                - 20;

            if (availableWidth <= 0)
                return;

            int cellSize = (int)Math.Clamp(
                Math.Floor(availableWidth / 5),
                16,
                56);

            if (picker.PaletteCellSize != cellSize)
            {
                picker.PaletteCellSize = cellSize;
            }

            double requiredHeight = cellSize + 16;

            if (Math.Abs(
                picker.HeightRequest - requiredHeight) > 1)
            {
                picker.HeightRequest = requiredHeight;
            }
        }

        #endregion

        #region Palette Selection

        private void ApplyPalette_Clicked(
            object sender,
            EventArgs e)
        {
            if (isGenerating)
                return;

            if (sender is not Button button ||
                !int.TryParse(
                    button.CommandParameter?.ToString(),
                    out int index))
            {
                return;
            }

            SfColorPicker? picker = index switch
            {
                0 => FirstColorPicker,
                1 => SecondColorPicker,
                2 => ThirdColorPicker,
                _ => null
            };

            if (picker?.PaletteColors == null ||
                picker.PaletteColors.Count == 0)
            {
                return;
            }

            selectedPaletteIndex = index;

            SelectedPaletteColors =
                picker.PaletteColors.ToList();

            UpdateSelectionState();
        }

        private void UpdateSelectionState()
        {
            UpdateCard(
                FirstPaletteCard,
                FirstApplyButton,
                selectedPaletteIndex == 0);

            UpdateCard(
                SecondPaletteCard,
                SecondApplyButton,
                selectedPaletteIndex == 1);

            UpdateCard(
                ThirdPaletteCard,
                ThirdApplyButton,
                selectedPaletteIndex == 2);
        }

        private static void UpdateCard(
            Border card,
            Button button,
            bool isSelected)
        {
            card.Stroke = new SolidColorBrush(
                isSelected
                    ? PrimaryColor
                    : DefaultBorderColor);

            card.StrokeThickness = 2;

            button.BackgroundColor = isSelected
                ? PrimaryColor
                : LightPrimaryColor;

            button.TextColor = isSelected
                ? Colors.White
                : PrimaryColor;

            button.Text = isSelected
                ? "Selected"
                : "Select";
        }

        #endregion

        #region Responsive Layout

        protected override void OnSizeAllocated(
            double width,
            double height)
        {
            base.OnSizeAllocated(width, height);

            if (!isInitialized || width <= 0)
                return;

            bool narrowWindow = width < 640;

            double margin = narrowWindow ? 8 : 16;

            double padding = narrowWindow ? 12 : 20;

            double containerWidth = Math.Min(
                width - (margin * 2),
                MaximumContentWidth);

            if (containerWidth <= 0)
                return;

            MainContainer.Margin =
                new Thickness(margin);

            MainContainer.Padding =
                new Thickness(padding);

            if (Math.Abs(
                MainContainer.WidthRequest -
                containerWidth) > 1)
            {
                MainContainer.WidthRequest =
                    containerWidth;
            }

            double contentWidth =
                containerWidth - (padding * 2) - 2;

            int layoutMode = contentWidth >= 900 ? 2
                           : contentWidth >= 600 ? 1
                           : 0;

            if (currentLayoutMode == layoutMode)
                return;

            currentLayoutMode = layoutMode;

            ConfigureResponsiveLayout(layoutMode);
        }

        private void ConfigureResponsiveLayout(int mode)
        {
            bool isMobile = mode == 0;
            bool isDesktop = mode == 2;

            MainLayout.Spacing =
                isMobile ? 12 : 16;

            PageTitle.FontSize =
                isMobile ? 24 : 28;

            PaletteSectionTitle.FontSize =
                isMobile ? 20 : 22;

            PromptEntry.FontSize = 14;

            PromptEntry.MinimumHeightRequest =
                isMobile ? 44 : 40;

            GenerateButton.FontSize = 14;

            GenerateButton.HeightRequest =
                isMobile ? 44 : 40;

            ConfigurePromptLayout(isMobile);

            ConfigureGrid(
                SuggestionGrid,
                GetPromptChips(),
                isMobile ? 2 : 4,
                8);

            ConfigureGrid(
                PaletteGrid,
                GetPaletteCards(),
                isDesktop ? 3 : isMobile ? 1 : 2,
                12);

            foreach (var chip in GetPromptChips())
            {
                chip.FontSize = 13;

                chip.HeightRequest =
                    isMobile ? 44 : 40;
            }

            foreach (var button in GetPaletteButtons())
            {
                button.FontSize = 14;

                button.HeightRequest =
                    isMobile ? 44 : 40;
            }
        }

        private void ConfigurePromptLayout(bool isMobile)
        {
            PromptGrid.ColumnDefinitions.Clear();
            PromptGrid.RowDefinitions.Clear();

            PromptGrid.ColumnDefinitions.Add(
                new ColumnDefinition
                {
                    Width = GridLength.Star
                });

            PromptGrid.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = GridLength.Auto
                });

            Grid.SetRow(PromptEntry, 0);
            Grid.SetColumn(PromptEntry, 0);

            if (isMobile)
            {
                PromptGrid.RowDefinitions.Add(
                    new RowDefinition
                    {
                        Height = GridLength.Auto
                    });

                Grid.SetRow(GenerateButton, 1);
                Grid.SetColumn(GenerateButton, 0);
            }
            else
            {
                PromptGrid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width = new GridLength(160)
                    });

                Grid.SetRow(GenerateButton, 0);
                Grid.SetColumn(GenerateButton, 1);
            }

            PromptGrid.ColumnSpacing = 8;
            PromptGrid.RowSpacing = 8;
        }

        private static void ConfigureGrid(
            Grid grid,
            IReadOnlyList<View> children,
            int columns,
            double spacing)
        {
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();

            for (int i = 0; i < columns; i++)
            {
                grid.ColumnDefinitions.Add(
                    new ColumnDefinition
                    {
                        Width = GridLength.Star
                    });
            }

            int rows = (int)Math.Ceiling(
                (double)children.Count / columns);

            for (int i = 0; i < rows; i++)
            {
                grid.RowDefinitions.Add(
                    new RowDefinition
                    {
                        Height = GridLength.Auto
                    });
            }

            for (int i = 0; i < children.Count; i++)
            {
                Grid.SetRow(
                    children[i],
                    i / columns);

                Grid.SetColumn(
                    children[i],
                    i % columns);
            }

            grid.ColumnSpacing = spacing;
            grid.RowSpacing = spacing;
        }

        #endregion

        #region Borderless Entry

        private void PromptEntry_HandlerChanged(
            object sender,
            EventArgs e)
        {
            if (sender is not Entry entry)
                return;

#if WINDOWS

            if (entry.Handler?.PlatformView is
                Microsoft.UI.Xaml.Controls.TextBox textBox)
            {
                var transparentBrush =
                    new Microsoft.UI.Xaml.Media.SolidColorBrush(
                        Microsoft.UI.Colors.Transparent);

                var zeroThickness =
                    new Microsoft.UI.Xaml.Thickness(0);

                textBox.BorderThickness =
                    zeroThickness;

                textBox.Background =
                    transparentBrush;

                textBox.BorderBrush =
                    transparentBrush;

                textBox.Resources["TextControlBorderBrush"] =
                    transparentBrush;

                textBox.Resources["TextControlBorderBrushPointerOver"] =
                    transparentBrush;

                textBox.Resources["TextControlBorderBrushFocused"] =
                    transparentBrush;

                textBox.Resources["TextControlBackground"] =
                    transparentBrush;

                textBox.Resources["TextControlBackgroundPointerOver"] =
                    transparentBrush;

                textBox.Resources["TextControlBackgroundFocused"] =
                    transparentBrush;

                textBox.Resources["TextControlBorderThemeThickness"] =
                    zeroThickness;

                textBox.Resources["TextControlBorderThemeThicknessFocused"] =
                    zeroThickness;
            }

#elif ANDROID

            if (entry.Handler?.PlatformView is
                Android.Widget.EditText editText)
            {
                editText.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(
                        Android.Graphics.Color.Transparent);
            }

#elif IOS || MACCATALYST

            if (entry.Handler?.PlatformView is
                UIKit.UITextField textField)
            {
                textField.BorderStyle =
                    UIKit.UITextBorderStyle.None;

                textField.Layer.BorderWidth = 0;

                textField.BackgroundColor =
                    UIKit.UIColor.Clear;
            }

#endif
        }

        #endregion

        #region UI Helpers

        private Button[] GetPromptChips()
        {
            return new[]
            {
                HealthcareChip,
                FinanceChip,
                TravelChip,
                EcommerceChip
            };
        }

        private Button[] GetPaletteButtons()
        {
            return new[]
            {
                FirstApplyButton,
                SecondApplyButton,
                ThirdApplyButton
            };
        }

        private Border[] GetPaletteCards()
        {
            return new[]
            {
                FirstPaletteCard,
                SecondPaletteCard,
                ThirdPaletteCard
            };
        }

        #endregion
    }
}
