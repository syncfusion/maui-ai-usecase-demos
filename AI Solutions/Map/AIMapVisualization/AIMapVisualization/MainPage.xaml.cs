using Syncfusion.Maui.Maps;

namespace AIMapVisualization
{
	public partial class MainPage : ContentPage
	{
		public MainPage()
		{
			InitializeComponent();
			this.layer.ShapesSource = MapSource.FromResource("GettingStarted_MAUI_Maps.australia.json");
		}
	}
}
