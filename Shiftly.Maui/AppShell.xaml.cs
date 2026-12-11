using Microsoft.Maui.Controls;
using Shiftly.Maui.Views;

namespace Shiftly.Maui
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
            Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
            Routing.RegisterRoute(nameof(DashboardPage), typeof(DashboardPage));
            Routing.RegisterRoute(nameof(AvailabilitiesPage), typeof(AvailabilitiesPage));
            Routing.RegisterRoute(nameof(ShiftSwapsPage), typeof(ShiftSwapsPage));
            Routing.RegisterRoute(nameof(SupplyOrdersPage), typeof(SupplyOrdersPage));
            Routing.RegisterRoute(nameof(AdminUsersPage), typeof(AdminUsersPage));
        }
    }
}
