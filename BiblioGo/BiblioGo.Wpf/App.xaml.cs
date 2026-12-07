using System.IO;
using System.Windows;
using System.Windows.Input;
using BiblioGo.Application;
using BiblioGo.Infrastructure;
using BiblioGo.Wpf.Navigation;
using BiblioGo.Wpf.ViewModels;
using BiblioGo.Wpf.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace BiblioGo.Wpf
{
    public partial class App : System.Windows.Application
    {
        private ServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            Log.Logger = new LoggerConfiguration()
                .Enrich.WithProperty("Application", "BiblioGo")
                .WriteTo.Seq("http://localhost:5341")
                .WriteTo.Console()
                .WriteTo.File(Path.Combine(AppContext.BaseDirectory, "logs", "bibliogo-.log"), rollingInterval: RollingInterval.Day)
                .CreateLogger();

            Log.Information("BiblioGo started on {MachineName}", Environment.MachineName);
            base.OnStartup(e);
            RegisterWindowCommands();

            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _serviceProvider = ConfigureServices();

            ShowLoginThenMain();
        }
        // Кнопки в шаблонах вікон (Themes/Controls.xaml) працюють через стандартні SystemCommands.
        // Обробники реєструються один раз для всіх вікон, тому у вікнах не потрібен код для закриття чи перетягування
        private static void RegisterWindowCommands()
        {
            CommandManager.RegisterClassCommandBinding(typeof(Window),
                new CommandBinding(SystemCommands.CloseWindowCommand, (sender, _) => SystemCommands.CloseWindow((Window)sender)));
            CommandManager.RegisterClassCommandBinding(typeof(Window),
                new CommandBinding(SystemCommands.MinimizeWindowCommand, (sender, _) => SystemCommands.MinimizeWindow((Window)sender)));
            CommandManager.RegisterClassCommandBinding(typeof(Window),
                new CommandBinding(SystemCommands.MaximizeWindowCommand, (sender, _) => SystemCommands.MaximizeWindow((Window)sender)));
            CommandManager.RegisterClassCommandBinding(typeof(Window),
                new CommandBinding(SystemCommands.RestoreWindowCommand, (sender, _) => SystemCommands.RestoreWindow((Window)sender)));

            // Esc закриває будь-яке діалогове вікно, але не головне і не вікно входу (там це закрило б програму)
            var closeDialogCommand = new RoutedCommand();
            CommandManager.RegisterClassInputBinding(typeof(Window),
                new KeyBinding(closeDialogCommand, Key.Escape, ModifierKeys.None));
            CommandManager.RegisterClassCommandBinding(typeof(Window),
                new CommandBinding(closeDialogCommand,
                    (sender, _) => ((Window)sender).Close(),
                    (sender, args) => args.CanExecute = sender is not (BiblioGo.Wpf.MainWindow or LoginWindow)));
        }

        public void Logout(Window currentMainWindow)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            currentMainWindow.Close();
            ShowLoginThenMain();
        }

        private void ShowLoginThenMain()
        {
            var serviceProvider = _serviceProvider!;

            var loginWindow = serviceProvider.GetRequiredService<LoginWindow>();
            if (loginWindow.ShowDialog() == true)
            {
                var mainWindow = serviceProvider.GetRequiredService<MainWindow>();
                System.Windows.Application.Current.MainWindow = mainWindow;
                ShutdownMode = ShutdownMode.OnMainWindowClose;

                mainWindow.Show();
            }
            else
            {
                Shutdown();
            }
        }
        protected override void OnExit(ExitEventArgs e)
        {
            Log.Information("BiblioGo stopped");
            _serviceProvider?.Dispose();
            Log.CloseAndFlush();
            base.OnExit(e);
        }

        private static ServiceProvider ConfigureServices()
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddJsonFile("appsettings.Local.json", optional: true)
                .Build();

            var services = new ServiceCollection();

            services.AddLogging(builder => builder.AddSerilog(dispose: false));
            services.AddApplication();
            services.AddInfrastructure(configuration);
            services.AddTransient<MainWindow>();
            services.AddSingleton<IBookDetailsNavigator, BookDetailsNavigator>();
            services.AddTransient<BookCatalogView>();
            services.AddTransient<PopularBooksWindow>();
            services.AddTransient<BookSearchWindow>();
            services.AddTransient<BookSearchByAuthorWindow>();
            services.AddTransient<BookDetailsWindow>();
            services.AddTransient<SimilarBooksWindow>();
            services.AddTransient<LibraryBooksViewModel>();
            services.AddTransient<LibraryBooksWindow>();
            services.AddTransient<BookSearchByDescriptionViewModel>();
            services.AddTransient<BookSearchByDescriptionWindow>();
            services.AddTransient<RegistrationWindow>();
            services.AddTransient<LoginWindow>();
            services.AddTransient<BookCopyWriteOffWindow>();
            services.AddTransient<AddBookCopiesWindow>();
            services.AddTransient<AddBookWindow>();
            services.AddTransient<UpdateBookWindow>();
            services.AddTransient<DeleteBookWindow>();
            services.AddTransient<BookStockWindow>();
            services.AddTransient<BookCopiesWindow>();
            services.AddTransient<LoanRequestWindow>();
            services.AddTransient<UserLoansWindow>();
            services.AddTransient<CheckCopyAvailabilityWindow>();
            services.AddTransient<ConfirmLoanIssueWindow>();
            services.AddTransient<ReturnBookWindow>();
            services.AddTransient<ChangeBookCopyStatusWindow>();
            services.AddTransient<LoanJournalWindow>();
            services.AddTransient<UpdateUserProfileWindow>();
            services.AddTransient<ChangePasswordWindow>();
            services.AddTransient<ChangeUserRoleWindow>();
            services.AddTransient<AddLibraryWindow>();
            services.AddTransient<EditLibraryViewModel>();
            services.AddTransient<EditLibraryWindow>();
            services.AddTransient<DeactivateLibraryViewModel>();
            services.AddTransient<DeactivateLibraryWindow>();
            services.AddTransient<AssignLibrarianViewModel>();
            services.AddTransient<AssignLibrarianWindow>();

            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        }
    }
}