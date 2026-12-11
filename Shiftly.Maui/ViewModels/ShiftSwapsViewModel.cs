using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.ViewModels
{
    public class ShiftSwapsViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private WorkerShiftAssignmentDto? _selectedAssignment;
        private CoworkerOptionDto? _selectedCoworker;
        private string _reason = string.Empty;

        public ShiftSwapsViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            RefreshCommand = new Command(async () => await LoadAsync());
            CreateSwapCommand = new Command(async () => await CreateSwapAsync());
            ApproveSwapCommand = new Command<ShiftSwapItemDto>(async item => await ReviewSwapAsync(item, true));
            RejectSwapCommand = new Command<ShiftSwapItemDto>(async item => await ReviewSwapAsync(item, false));
        }

        public ObservableCollection<ShiftSwapItemDto> PendingSwaps { get; } = new();
        public ObservableCollection<WorkerShiftAssignmentDto> MyAssignments { get; } = new();
        public ObservableCollection<CoworkerOptionDto> Coworkers { get; } = new();

        public WorkerShiftAssignmentDto? SelectedAssignment
        {
            get => _selectedAssignment;
            set => SetProperty(ref _selectedAssignment, value);
        }

        public CoworkerOptionDto? SelectedCoworker
        {
            get => _selectedCoworker;
            set => SetProperty(ref _selectedCoworker, value);
        }

        public string Reason
        {
            get => _reason;
            set => SetProperty(ref _reason, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand CreateSwapCommand { get; }
        public ICommand ApproveSwapCommand { get; }
        public ICommand RejectSwapCommand { get; }

        public async Task LoadAsync()
        {
            ErrorMessage = null;
            IsBusy = true;
            try
            {
                var assignments = await _apiClient.GetMyAssignmentsAsync();
                MyAssignments.Clear();
                foreach (var a in assignments)
                    MyAssignments.Add(a);
                if (SelectedAssignment == null && MyAssignments.Count > 0)
                    SelectedAssignment = MyAssignments[0];

                var coworkers = await _apiClient.GetCoworkersAsync();
                Coworkers.Clear();
                foreach (var c in coworkers)
                    Coworkers.Add(c);
                if (SelectedCoworker == null && Coworkers.Count > 0)
                    SelectedCoworker = Coworkers[0];

                // Manager-only endpoint: Worker gets 403 Forbidden, Guest gets 401 Unauthorized
                var swaps = await _apiClient.GetShiftSwapsAsync();
                PendingSwaps.Clear();
                foreach (var s in swaps)
                    PendingSwaps.Add(s);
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

        private async Task CreateSwapAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;

            if (SelectedAssignment == null || SelectedCoworker == null || string.IsNullOrWhiteSpace(Reason) || Reason.Trim().Length < 3)
            {
                ErrorMessage = "יש לבחור משמרת משובצת, עובד מחליף ולהזין סיבה בת 3 תווים לפחות.";
                return;
            }

            IsBusy = true;
            try
            {
                await _apiClient.CreateShiftSwapAsync(SelectedAssignment.AssignmentId, SelectedCoworker.UserId, Reason.Trim());
                StatusMessage = "בקשת ההחלפה נשלחה לשרת וממתינה לאישור מנהל!";
                Reason = string.Empty;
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

        private async Task ReviewSwapAsync(ShiftSwapItemDto? swap, bool isApproved)
        {
            if (swap == null) return;
            ErrorMessage = null;
            StatusMessage = null;

            IsBusy = true;
            try
            {
                await _apiClient.ReviewShiftSwapAsync(swap.SwapId, isApproved);
                StatusMessage = isApproved ? "בקשת ההחלפה אושרה!" : "בקשת ההחלפה נדחתה.";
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
