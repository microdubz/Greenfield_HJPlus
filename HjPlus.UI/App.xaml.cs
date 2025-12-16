using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore; // Fontos a UseSqlite-hoz
using HjPlus.Core.DomainServices;
using HjPlus.Core.Interfaces;
using HjPlus.Infrastructure.Data;
using HjPlus.Infrastructure.Repositories;
using HjPlus.Infrastructure.Services;
using HjPlus.UI.ViewModels;
using HjPlus.UI.Views;
using HjPlus.UI.Converters;

namespace HjPlus.UI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        // 1. STATIKUS ELÉRÉS (A Konvertereknek)
        public new static App Current => (App)System.Windows.Application.Current;

        // 2. DI KONTÉNER (Itt tároljuk a szolgáltatásokat)
        public IServiceProvider Services { get; private set; }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 3. KONTÉNER FELÉPÍTÉSE
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection); // Most már létezik ez a metódus!
            Services = serviceCollection.BuildServiceProvider();

            // 4. ADATBÁZIS & CACHE INICIALIZÁLÁS
            try
            {
                var dbContext = Services.GetRequiredService<AppDbContext>();
                await dbContext.Database.EnsureCreatedAsync();

                await InitializeDecoderAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Inicializálási hiba: {ex.Message}");
            }

            // 5. INDÍTÁS
            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        // EZ A METÓDUS HIÁNYZOTT AZ ELŐZŐ KÓDBÓL:
        private void ConfigureServices(IServiceCollection services)
        {
            // --- 1. ADATBÁZIS ---
            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite("Data Source=hjplus.db");
            });

            // --- 2. REPOSITORIES ---
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            services.AddScoped<IWorkLogRepository, WorkLogRepository>();
            services.AddScoped<IProjectRepository, ProjectRepository>();
            services.AddScoped<IWeekAllocationRepository, WeekAllocationRepository>();
            services.AddScoped<ISpecialDateRepository, SpecialDateRepository>();
            services.AddTransient<KnowledgeBaseRepository>();
            services.AddScoped<IInvoiceRepository, InvoiceRepository>();

            // --- 3. DOMAIN & INFRA SERVICES ---
            services.AddTransient<WorkTimeCalculatorService>();
            services.AddTransient<ComplianceCalculatorService>();
            services.AddTransient<IExcelImportService, ExcelImportService>();
            services.AddTransient<LegacyDataSeeder>();
            services.AddTransient<ReportExportService>();
            services.AddSingleton<CodeDecoderService>(); // Singleton a cache miatt!
            services.AddTransient<FileStorageService>();      // A fájlok mozgatásához
            services.AddTransient<DocumentGeneratorService>();

            // --- 4. VIEWMODELS ---
            services.AddTransient<MainViewModel>();
            services.AddTransient<DashboardViewModel>();
            services.AddTransient<BeallitasokViewModel>();
            services.AddTransient<EmployeeManagerViewModel>();
            services.AddTransient<JelentesekViewModel>();
            services.AddTransient<ReportViewModel>();
            services.AddTransient<ProjectDefinitionsViewModel>();
            services.AddTransient<WorkLogEditorViewModel>();
            services.AddTransient<WeeksInMonthsManagerViewModel>();
            services.AddTransient<HolidayManagerViewModel>();
            services.AddTransient<ComplianceViewModel>();
            services.AddTransient<KnowledgeBaseManagerViewModel>();
            services.AddTransient<InvoiceManagerViewModel>();
            services.AddTransient<PendingInvoicesViewModel>();
            services.AddTransient<InvoiceArchiveViewModel>();

            // --- 5. VIEWS ---
            services.AddSingleton<MainWindow>();
        }

        private async System.Threading.Tasks.Task InitializeDecoderAsync()
        {
            try
            {
                var repo = Services.GetRequiredService<KnowledgeBaseRepository>();
                var decoder = Services.GetRequiredService<CodeDecoderService>();

                var acts = await repo.GetActivitiesAsync();
                var comps = await repo.GetComponentsAsync();

                decoder.Initialize(acts, comps);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Decoder init hiba: {ex.Message}");
            }
        }
    }
}