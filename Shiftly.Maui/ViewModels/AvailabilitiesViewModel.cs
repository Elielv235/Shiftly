using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.ViewModels
{
    public class AvailabilitiesViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private DateTime _targetDate = DateTime.Today.AddDays(1);
        private bool _canWorkMorning = true;
        private bool _canWorkEvening;
        private string _notes = string.Empty;

        public AvailabilitiesViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            RefreshCommand = new Command(async () => await LoadAsync());
            SubmitCommand = new Command(async () => await SubmitAsync());
        }

        public ObservableCollection<AvailabilityViewDTO> Availabilities { get; } = new();

        public DateTime TargetDate { get => _targetDate; set => SetProperty(ref _targetDate, value); }
        public bool CanWorkMorning { get => _canWorkMorning; set => SetProperty(ref _canWorkMorning, value); }
        public bool CanWorkEvening { get => _canWorkEvening; set => SetProperty(ref _canWorkEvening, value); }
        public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

        public ICommand RefreshCommand { get; }
        public ICommand SubmitCommand { get; }

        public async Task LoadAsync()
        {
            ErrorMessage = null;
            IsBusy = true;
            try
            {
                var list = await _apiClient.GetAvailabilitiesAsync();
                Availabilities.Clear();
                foreach (var item in list)
                    Availabilities.Add(item);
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

        private async Task SubmitAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;

            if (!CanWorkMorning && !CanWorkEvening)
            {
                ErrorMessage = "חובה לסמן לפחות משמרת אחת (בוקר או ערב).";
                return;
            }

            IsBusy = true;
            try
            {
                await _apiClient.SubmitAvailabilityAsync(TargetDate, CanWorkMorning, CanWorkEvening, Notes);
                StatusMessage = "אילוץ הזמינות נשלח ונשמר במסד הנתונים!";
                Notes = string.Empty;
                await LoadAsync();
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
