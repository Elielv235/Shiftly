using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.ViewModels
{
    public class AdminUsersViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private DashboardStatsDTO _stats = new();

        public AdminUsersViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            RefreshCommand = new Command(async () => await LoadAsync());
        }

        public ObservableCollection<UserListDTO> Users { get; } = new();

        public DashboardStatsDTO Stats
        {
            get => _stats;
            set => SetProperty(ref _stats, value);
        }

        public ICommand RefreshCommand { get; }

        public async Task LoadAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;
            IsBusy = true;
            try
            {
                Stats = await _apiClient.GetAdminDashboardStatsAsync();
                var users = await _apiClient.GetAllUsersAsync();
                Users.Clear();
                foreach (var u in users)
                    Users.Add(u);

                StatusMessage = $"נטענו {Users.Count} עובדים ומדדי סניף בהצלחה.";
            }
            catch (Exception ex)
            {
                Users.Clear();
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
