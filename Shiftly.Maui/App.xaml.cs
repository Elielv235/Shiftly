using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Shiftly.Maui
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new AppShell())
            {
                Width = 412,
                Height = 860
            };
            return window;
        }
    }
}
