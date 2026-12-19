using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Themes.Fluent;
using WorkoutDiary.Data;
using WorkoutDiary.Repositories;

namespace WorkoutDiary;

public sealed class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var plan = DefaultPlanFactory.Create();
            var dataFile = Path.Combine(AppContext.BaseDirectory, "sessions.json");
            var repository = new JsonWorkoutRepository(plan, dataFile);
            desktop.MainWindow = new MainWindow(repository);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
