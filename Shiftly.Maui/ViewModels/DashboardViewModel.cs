using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Maui.Views;

namespace Shiftly.Maui.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;

        public DashboardViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;

            OpenAvailabilitiesCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(AvailabilitiesPage)));
            OpenShiftSwapsCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(ShiftSwapsPage)));
            OpenSupplyOrdersCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(SupplyOrdersPage)));
            OpenAdminUsersCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(AdminUsersPage)));
            LogoutCommand = new Command(async () =>
            {
                _apiClient.Logout();
                await Shell.Current.GoToAsync($"//{nameof(LoginPage)}");
            });
        }

        public string UserDisplayName => _apiClient.IsAuthenticated
            ? _apiClient.CurrentUser!.FullName
            : "אורח (Guest Demo — ללא אסימון)";

        public string RoleDisplayName => _apiClient.IsAuthenticated
            ? $"תפקיד: {_apiClient.CurrentUser!.RoleName}"
            : "תפקיד: Guest (פעולות מוגנות יחזירו 401 Unauthorized מהשרת)";

        public ICommand OpenAvailabilitiesCommand { get; }
        public ICommand OpenShiftSwapsCommand { get; }
        public ICommand OpenSupplyOrdersCommand { get; }
        public ICommand OpenAdminUsersCommand { get; }
        public ICommand LogoutCommand { get; }

        public void RefreshUserHeader()
        {
            OnPropertyChanged(nameof(UserDisplayName));
            OnPropertyChanged(nameof(RoleDisplayName));
        }
    }
}
