using MauiApp1.Data;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class DashboardPage : ContentPage
{
    private readonly IWorkoutRepository _repo;
    private readonly ProgressionService _progression;
    private readonly VolumeService _volume;
    private readonly AlertService _alerts;

    public DashboardPage(
        IWorkoutRepository repo,
        ProgressionService progression,
        VolumeService volume,
        AlertService alerts)
    {
        InitializeComponent();

        _repo = repo;
        _progression = progression;
        _volume = volume;
        _alerts = alerts;

        BuildDayCards();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    private void BuildDayCards()
    {
        DayList.Clear();

        foreach (var day in _repo.Plan.Days)
        {
            var title = new Label
            {
                Text = day.Name,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = UiKit.Ink
            };

            var meta = new Label
            {
                Text = $"{day.Exercises.Count} exercises · {day.Exercises.Sum(e => e.TargetSets)} sets",
                FontSize = 12,
                TextColor = UiKit.Muted
            };

            var texts = new VerticalStackLayout { Spacing = 2 };
            texts.Add(title);
            texts.Add(meta);

            var chevron = new Label
            {
                Text = "›",
                FontSize = 26,
                TextColor = UiKit.Muted,
                VerticalOptions = LayoutOptions.Center
            };

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                ColumnSpacing = 8
            };
            grid.Add(texts, 0, 0);
            grid.Add(chevron, 1, 0);

            var card = UiKit.Card(grid);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) =>
                await Navigation.PushAsync(new WorkoutPage(day, _repo, _progression, _alerts));
            card.GestureRecognizers.Add(tap);

            DayList.Add(card);
        }
    }

    private void Refresh()
    {
        var today = DateTime.UtcNow;
        var (from, to) = WeekMath.GetWeekRange(today);
        var weekSessions = _repo.GetSessions(from, to);
        var volume = _volume.GetWeeklyEffectiveSets(weekSessions);

        WeekLabel.Text = $"Week {from:ddd d MMM} → {from.AddDays(6):ddd d MMM}";

        MetricsGrid.Clear();
        MetricsGrid.Add(UiKit.MetricCard(weekSessions.Count.ToString(), "sessions"), 0, 0);
        MetricsGrid.Add(UiKit.MetricCard(volume.Values.Sum().ToString(), "effective sets"), 1, 0);
        MetricsGrid.Add(UiKit.MetricCard(volume.Count.ToString(), "muscle groups"), 2, 0);

        RefreshVolume(volume);
        RefreshAlerts(volume);
        RefreshRecent();
    }

    private void RefreshVolume(Dictionary<MuscleGroup, int> volume)
    {
        VolumeList.Clear();
        VolumeCard.IsVisible = volume.Count > 0;
        EmptyVolumeLabel.IsVisible = volume.Count == 0;

        foreach (var (muscle, count) in volume.OrderByDescending(kv => kv.Value))
        {
            var name = new Label
            {
                Text = muscle.ToString(),
                FontSize = 13,
                TextColor = UiKit.Ink,
                WidthRequest = 92,
                VerticalOptions = LayoutOptions.Center
            };

            var bar = new ProgressBar
            {
                Progress = Math.Min(1.0, count / (double)VolumeService.WeeklyUpperLimit),
                ProgressColor = count > VolumeService.WeeklyUpperLimit ? UiKit.Warn : UiKit.Accent,
                HeightRequest = 6,
                VerticalOptions = LayoutOptions.Center
            };

            var value = new Label
            {
                Text = count.ToString(),
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = count > VolumeService.WeeklyUpperLimit ? UiKit.Warn : UiKit.Ink,
                WidthRequest = 26,
                HorizontalTextAlignment = TextAlignment.End,
                VerticalOptions = LayoutOptions.Center
            };

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                ColumnSpacing = 10
            };
            row.Add(name, 0, 0);
            row.Add(bar, 1, 0);
            row.Add(value, 2, 0);

            VolumeList.Add(row);
        }
    }

    private void RefreshAlerts(Dictionary<MuscleGroup, int> volume)
    {
        AlertList.Clear();

        foreach (var alert in _volume.GetVolumeAlerts(volume))
        {
            AlertList.Add(new Label
            {
                Text = alert,
                FontSize = 12,
                TextColor = UiKit.Warn
            });
        }
    }

    private void RefreshRecent()
    {
        RecentList.Clear();

        var recent = _repo.GetSessions().Take(3).ToList();
        RecentCard.IsVisible = recent.Count > 0;
        EmptyRecentLabel.IsVisible = recent.Count == 0;

        foreach (var session in recent)
        {
            var date = new Label
            {
                Text = session.Date.ToLocalTime().ToString("ddd d MMM"),
                FontSize = 12,
                TextColor = UiKit.Muted,
                WidthRequest = 84,
                VerticalOptions = LayoutOptions.Center
            };

            var name = new Label
            {
                Text = session.DayName,
                FontSize = 13,
                TextColor = UiKit.Ink,
                VerticalOptions = LayoutOptions.Center
            };

            var effective = new Label
            {
                Text = $"{session.EffectiveSets}/{session.Sets.Count}",
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = UiKit.Accent,
                HorizontalTextAlignment = TextAlignment.End,
                VerticalOptions = LayoutOptions.Center
            };

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                ColumnSpacing = 8
            };
            row.Add(date, 0, 0);
            row.Add(name, 1, 0);
            row.Add(effective, 2, 0);

            RecentList.Add(row);
        }
    }
}
