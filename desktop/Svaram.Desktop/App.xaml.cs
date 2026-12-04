using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Svaram.Audio;
using Svaram.Core;
using Svaram.Transcription;

namespace Svaram.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<IRecordingService, WaveRecordingService>();
                services.AddSingleton(new RecordingDurationPolicy(TimeSpan.FromMinutes(5)));
                services.AddSingleton(SvaramApiConfiguration.FromEnvironment());
                services.AddSingleton<ISvaramAuthClient, NeonManagedAuthClient>();
                services.AddSingleton<ISvaramTranscriptionClient, SvaramTranscriptionClient>();
                services.AddSingleton<TargetWindowService>();
                services.AddSingleton<ITextInsertionService, TextInsertionService>();
                services.AddSingleton<MainWindowViewModel>();
                services.AddSingleton<MainWindow>();
                services.AddTransient<AuthWindow>();
                services.AddSingleton<FloatingBubbleWindow>();
            })
            .Build();

        await _host.StartAsync();
        _host.Services.GetRequiredService<MainWindow>().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Services.GetService<MainWindow>()?.CloseForExit();
        _host?.StopAsync().GetAwaiter().GetResult();
        _host?.Dispose();
        base.OnExit(e);
    }
}
