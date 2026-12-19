using MauiApp1.Data;
using MauiApp1.Models;
using MauiApp1.Services;
using MauiApp1.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;

namespace MauiApp1;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton(DefaultPlanFactory.Create());

		builder.Services.AddSingleton<IWorkoutRepository>(sp =>
		{
			var plan = sp.GetRequiredService<WeeklyPlan>();
			var path = Path.Combine(FileSystem.AppDataDirectory, "sessions.json");
			return new JsonWorkoutRepository(plan, path);
		});

		builder.Services.AddSingleton<ProgressionService>();
		builder.Services.AddSingleton<VolumeService>();
		builder.Services.AddSingleton<AlertService>();
		builder.Services.AddSingleton<DashboardPage>();

		return builder.Build();
	}
}
