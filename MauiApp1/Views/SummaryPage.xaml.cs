using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class SummaryPage : ContentPage
{
    private readonly WorkoutSession _session;
    private readonly ProgressionService _progression;
    private readonly AlertService _alerts;

    public SummaryPage(
        WorkoutSession session,
        ProgressionService progression,
        AlertService alerts)
    {
        InitializeComponent();

        _session = session;
        _progression = progression;
        _alerts = alerts;

        Render();
    }

    private void Render()
    {
        DayLabel.Text = _session.DayName;
        DateLabel.Text = _session.Date.ToLocalTime().ToString("dddd d MMMM yyyy · HH:mm");

        MetricsGrid.Clear();
        MetricsGrid.Add(UiKit.MetricCard($"{_session.EffectiveSets}/{_session.Sets.Count}", "effective sets"), 0, 0);
        MetricsGrid.Add(UiKit.MetricCard(_session.Sets.Count.ToString(), "sets logged"), 1, 0);

        SuggestionList.Clear();

        foreach (var planExercise in _session.Exercises)
        {
            var sets = _session.Sets
                .Where(s => s.PlanExerciseId == planExercise.Id)
                .ToList();

            var suggestion = _progression.Analyze(planExercise, sets);
            SuggestionList.Add(BuildSuggestionRow(suggestion));
        }

        var alerts = _alerts.GetTechniqueAlerts(_session).ToList();
        AlertSection.IsVisible = alerts.Count > 0;
        AlertList.Clear();

        foreach (var alert in alerts)
        {
            AlertList.Add(new Label
            {
                Text = alert,
                FontSize = 13,
                TextColor = UiKit.Warn
            });
        }
    }

    private static View BuildSuggestionRow(ProgressionSuggestion suggestion)
    {
        var action = suggestion.Action switch
        {
            SuggestionAction.IncreaseWeight => $"↑ Increase weight → {suggestion.SuggestedWeightKg:0.0} kg",
            SuggestionAction.IncreaseReps => "↑ Increase reps",
            SuggestionAction.ReduceLoad => $"↓ Reduce load → {suggestion.SuggestedWeightKg:0.0} kg",
            _ => "→ Keep load"
        };

        Color actionColor = suggestion.Action switch
        {
            SuggestionAction.IncreaseWeight or SuggestionAction.IncreaseReps => UiKit.Accent,
            SuggestionAction.ReduceLoad => UiKit.Warn,
            _ => UiKit.Muted
        };

        var stack = new VerticalStackLayout { Spacing = 2 };
        stack.Add(new Label
        {
            Text = suggestion.ExerciseName,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = UiKit.Ink
        });
        stack.Add(new Label
        {
            Text = action,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = actionColor
        });
        stack.Add(new Label
        {
            Text = suggestion.Reason,
            FontSize = 12,
            TextColor = UiKit.Muted
        });

        return stack;
    }

    private async void OnDoneClicked(object? sender, EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }
}
