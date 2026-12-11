using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Shiftly.Maui.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.ViewModels
{
    public class SupplyOrdersViewModel : BaseViewModel
    {
        private readonly MobileApiClient _apiClient;
        private string _itemsSummary = string.Empty;
        private string _notes = string.Empty;

        public SupplyOrdersViewModel(MobileApiClient apiClient)
        {
            _apiClient = apiClient;
            RefreshCommand = new Command(async () => await LoadAsync());
            CreateOrderCommand = new Command(async () => await CreateOrderAsync());
            MarkDeliveredCommand = new Command<SupplyOrderItemDto>(async item => await UpdateStatusAsync(item, "Delivered"));
        }

        public ObservableCollection<SupplyOrderItemDto> Orders { get; } = new();

        public string ItemsSummary { get => _itemsSummary; set => SetProperty(ref _itemsSummary, value); }
        public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

        public ICommand RefreshCommand { get; }
        public ICommand CreateOrderCommand { get; }
        public ICommand MarkDeliveredCommand { get; }

        public async Task LoadAsync()
        {
            ErrorMessage = null;
            IsBusy = true;
            try
            {
                var list = await _apiClient.GetSupplyOrdersAsync();
                Orders.Clear();
                foreach (var order in list)
                    Orders.Add(order);
            }
            catch (Exception ex)
            {
                Orders.Clear();
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CreateOrderAsync()
        {
            ErrorMessage = null;
            StatusMessage = null;

            if (string.IsNullOrWhiteSpace(ItemsSummary) || ItemsSummary.Trim().Length < 3)
            {
                ErrorMessage = "חובה להזין פירוט פריטים להזמנה (לפחות 3 תווים).";
                return;
            }

            IsBusy = true;
            try
            {
                await _apiClient.CreateSupplyOrderAsync(ItemsSummary.Trim(), string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim());
                ItemsSummary = string.Empty;
                Notes = string.Empty;
                StatusMessage = "הזמנת המלאי נוצרה ונשמרה במסד!";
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

        private async Task UpdateStatusAsync(SupplyOrderItemDto? order, string status)
        {
            if (order == null) return;
            ErrorMessage = null;
            StatusMessage = null;

            IsBusy = true;
            try
            {
                await _apiClient.UpdateSupplyOrderStatusAsync(order.OrderId, status);
                StatusMessage = $"הזמנה #{order.OrderId} סומנה כ-{status}.";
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
