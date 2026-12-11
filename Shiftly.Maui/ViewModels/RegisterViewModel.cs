using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private string _username = string.Empty;
        private string _password = string.Empty;
        private string _fullName = string.Empty;
        private string _email = string.Empty;
        private string _phoneNumber = string.Empty;

        public RegisterViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            RegisterCommand = new Command(async () => await RegisterAsync(), () => IsNotBusy);
            BackToLoginCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        }

        public string Username { get => _username; set => SetProperty(ref _username, value); }
        public string Password { get => _password; set => SetProperty(ref _password, value); }
        public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }
        public string Email { get => _email; set => SetProperty(ref _email, value); }
        public string PhoneNumber { get => _phoneNumber; set => SetProperty(ref _phoneNumber, value); }

        public ICommand RegisterCommand { get; }
        public ICommand BackToLoginCommand { get; }

        private async Task RegisterAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password) || Password.Length < 6 || string.IsNullOrWhiteSpace(FullName))
            {
                ErrorMessage = "יש למלא שם משתמש, שם מלא וסיסמה בת 6 תווים לפחות.";
                return;
            }

            IsBusy = true;
            try
            {
                var dto = new UserRegisterDTO
                {
                    Username = Username.Trim(),
                    Password = Password,
                    FullName = FullName.Trim(),
                    Email = Email.Trim(),
                    PhoneNumber = PhoneNumber.Trim()
                };

                string msg = await _apiClient.RegisterAsync(dto);
                StatusMessage = string.IsNullOrWhiteSpace(msg) ? "נרשמת בהצלחה כעובד (Worker)!" : msg;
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
    }
}
