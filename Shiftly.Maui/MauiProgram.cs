using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using Shiftly.Maui.Services;
using Shiftly.Maui.ViewModels;
using Shiftly.Maui.Views;

namespace Shiftly.Maui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>();

            // Central REST API client (Singleton)
            builder.Services.AddSingleton<MobileApiClient>();

            // ViewModels
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<RegisterViewModel>();
            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<AvailabilitiesViewModel>();
            builder.Services.AddTransient<ShiftSwapsViewModel>();
            builder.Services.AddTransient<SupplyOrdersViewModel>();
            builder.Services.AddTransient<AdminUsersViewModel>();

            // Views
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<AvailabilitiesPage>();
            builder.Services.AddTransient<ShiftSwapsPage>();
            builder.Services.AddTransient<SupplyOrdersPage>();
            builder.Services.AddTransient<AdminUsersPage>();

            return builder.Build();
        }
    }
}
