using AIFilterAutoComplete;
using Microsoft.Extensions.DependencyInjection;

namespace AIFilterAutoComplete
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            MainPage = new AIFilterAutocompletePage();
        }

    }
}