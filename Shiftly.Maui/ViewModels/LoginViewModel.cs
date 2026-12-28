using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Maui.Views;

namespace Shiftly.Maui.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private string _username = string.Empty;
        private string _password = string.Empty;

        public LoginViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            LoginCommand = new Command(async () => await LoginAsync(), () => IsNotBusy);
            GoToRegisterCommand = new Command(async () => await Shell.Current.GoToAsync(nameof(RegisterPage)));
            GuestLoginCommand = new Command(async () => await EnterGuestModeAsync());
        }

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string ServerUrlInfo => $"שרת מחובר: {_apiClient.BaseUrl}";

        public ICommand LoginCommand { get; }
        public ICommand GoToRegisterCommand { get; }
        public ICommand GuestLoginCommand { get; }

        private async Task LoginAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "חובה להזין שם משתמש וסיסמה.";
                return;
            }

            IsBusy = true;
            try
            {
                await _apiClient.LoginAsync(Username, Password);
                await Shell.Current.GoToAsync($"//{nameof(DashboardPage)}");
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task EnterGuestModeAsync()
        {
            ErrorMessage = null;
            _apiClient.SetGuestMode();
            await Shell.Current.GoToAsync($"//{nameof(DashboardPage)}");
        }
    }
}
