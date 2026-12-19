using System.Globalization;
using MauiApp1.Data;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class WorkoutPage : ContentPage
{
    private static readonly Color OkBackground = UiKit.Accent;
    private static readonly Color DegradedBackground = Color.FromArgb("#FBEAE4");
    private static readonly Color EntryBackground = Color.FromArgb("#F7F8F8");

    private readonly DayPlan _day;
    private readonly IWorkoutRepository _repo;
    private readonly ProgressionService _progression;
    private readonly AlertService _alerts;
    private readonly List<ExerciseCard> _cards = new();

    public WorkoutPage(
        DayPlan day,
        IWorkoutRepository repo,
        ProgressionService progression,
        AlertService alerts)
    {
        InitializeComponent();

        _day = day;
        _repo = repo;
        _progression = progression;
        _alerts = alerts;

        DayLabel.Text = day.Name;
        BuildExerciseCards();
    }

    private void BuildExerciseCards()
    {
        foreach (var planExercise in _day.Exercises.OrderBy(e => e.Order))
            _cards.Add(BuildExerciseCard(planExercise));
    }

    private ExerciseCard BuildExerciseCard(PlanExercise planExercise)
    {
        var card = new ExerciseCard(planExercise);

        var name = new Label
        {
            Text = planExercise.Exercise.Name,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = UiKit.Ink
        };

        var target = new Label
        {
            Text = $"{planExercise.Exercise.PrimaryMuscle} · " +
                   $"{planExercise.TargetSets} × {planExercise.TargetReps} @ RIR {planExercise.TargetRir}",
            FontSize = 12,
            TextColor = UiKit.Muted
        };

        var stack = new VerticalStackLayout { Spacing = 4 };
        stack.Add(name);
        stack.Add(target);
        stack.Add(BuildColumnHeader());

        for (int setNumber = 1; setNumber <= planExercise.TargetSets; setNumber++)
        {
            var row = BuildSetRow(planExercise, setNumber);
            card.Rows.Add(row);
            stack.Add(row.Grid);
        }

        var border = UiKit.Card(stack);
        card.Grid = border;
        ExerciseList.Add(border);
        return card;
    }

    private static Grid BuildColumnHeader()
    {
        var grid = new Grid
        {
            ColumnDefinitions = CreateColumns(),
            ColumnSpacing = 6,
            Margin = new Thickness(0, 6, 0, 0)
        };

        string[] headers = { "SET", "KG", "REPS", "RIR", "TECH" };
        int[] columns = { 0, 1, 2, 3, 4 };

        for (int i = 0; i < headers.Length; i++)
        {
            var label = new Label
            {
                Text = headers[i],
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = UiKit.Muted,
                HorizontalTextAlignment = i == 0 ? TextAlignment.Start : TextAlignment.Center
            };
            grid.Add(label, columns[i], 0);
        }

        return grid;
    }

    private static ColumnDefinitionCollection CreateColumns() => new()
    {
        new ColumnDefinition { Width = new GridLength(36) },
        new ColumnDefinition { Width = GridLength.Star },
        new ColumnDefinition { Width = GridLength.Star },
        new ColumnDefinition { Width = GridLength.Star },
        new ColumnDefinition { Width = new GridLength(86) }
    };

    private static SetRow BuildSetRow(PlanExercise planExercise, int setNumber)
    {
        var row = new SetRow();

        var number = new Label
        {
            Text = setNumber.ToString(),
            FontSize = 13,
            TextColor = UiKit.Muted,
            VerticalOptions = LayoutOptions.Center
        };

        row.Weight = CreateEntry("kg", null);
        row.Reps = CreateEntry("reps", planExercise.TargetReps.ToString());
        row.Rir = CreateEntry("RIR", planExercise.TargetRir.ToString());

        row.Technique = new Button
        {
            Text = "OK",
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            Padding = 0,
            HeightRequest = 40,
            CornerRadius = 9,
            BackgroundColor = OkBackground,
            TextColor = Colors.White
        };
        row.Technique.Clicked += (_, _) => row.Toggle();

        var grid = new Grid
        {
            ColumnDefinitions = CreateColumns(),
            ColumnSpacing = 6,
            Margin = new Thickness(0, 2, 0, 0)
        };
        grid.Add(number, 0, 0);
        grid.Add(row.Weight, 1, 0);
        grid.Add(row.Reps, 2, 0);
        grid.Add(row.Rir, 3, 0);
        grid.Add(row.Technique, 4, 0);
        row.Grid = grid;

        return row;
    }

    private static Entry CreateEntry(string placeholder, string? initial)
    {
        return new Entry
        {
            Placeholder = placeholder,
            Text = initial ?? string.Empty,
            FontSize = 13,
            Keyboard = Keyboard.Numeric,
            TextColor = UiKit.Ink,
            PlaceholderColor = UiKit.Muted,
            HorizontalTextAlignment = TextAlignment.Center,
            BackgroundColor = EntryBackground,
            HeightRequest = 40,
            Margin = 0
        };
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        SaveButton.IsEnabled = false;

        try
        {
            var sets = new List<WorkoutSet>();

            foreach (var card in _cards)
            {
                var exercise = card.PlanExercise;

                for (int i = 0; i < card.Rows.Count; i++)
                {
                    var row = card.Rows[i];
                    int setNumber = i + 1;

                    if (!TryParseDouble(row.Weight.Text, out var weight) || weight < 0)
                    {
                        ShowError($"{exercise.Exercise.Name} · set {setNumber}: enter a valid weight.");
                        row.Weight.Focus();
                        return;
                    }

                    if (!int.TryParse(row.Reps.Text?.Trim(), out var reps) || reps < 0)
                    {
                        ShowError($"{exercise.Exercise.Name} · set {setNumber}: enter valid reps.");
                        row.Reps.Focus();
                        return;
                    }

                    if (!TryParseDouble(row.Rir.Text, out var input) ||
                        !TryConvertRir(input, out var rir))
                    {
                        ShowError($"{exercise.Exercise.Name} · set {setNumber}: RIR must be 0–5 (or RPE 6–10).");
                        row.Rir.Focus();
                        return;
                    }

                    sets.Add(new WorkoutSet
                    {
                        PlanExerciseId = exercise.Id,
                        ExerciseName = exercise.Exercise.Name,
                        MuscleGroup = exercise.Exercise.PrimaryMuscle,
                        WeightKg = weight,
                        Reps = reps,
                        Rir = rir,
                        Technique = row.Degraded ? TechniqueQuality.Degraded : TechniqueQuality.Ok
                    });
                }
            }

            var session = new WorkoutSession
            {
                DayNumber = _day.DayNumber,
                DayName = _day.Name,
                Date = DateTime.UtcNow,
                Exercises = _day.Exercises.OrderBy(e => e.Order).ToList(),
                Sets = sets
            };

            _repo.SaveSession(session);

            await Navigation.PushAsync(new SummaryPage(session, _progression, _alerts));
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private static bool TryConvertRir(double input, out double rir)
    {
        rir = input;

        // 6–10 is RPE and converts via RPE = 10 − RIR.
        if (input is >= 6 and <= 10)
        {
            rir = 10 - input;
            return true;
        }

        return input is >= 0 and <= 5;
    }

    private static bool TryParseDouble(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var normalized = text.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private sealed class ExerciseCard
    {
        public ExerciseCard(PlanExercise planExercise) => PlanExercise = planExercise;
        public PlanExercise PlanExercise { get; }
        public List<SetRow> Rows { get; } = new();
        public Border? Grid { get; set; }
    }

    private sealed class SetRow
    {
        public Grid Grid { get; set; } = null!;
        public Entry Weight { get; set; } = null!;
        public Entry Reps { get; set; } = null!;
        public Entry Rir { get; set; } = null!;
        public Button Technique { get; set; } = null!;
        public bool Degraded { get; private set; }

        public void Toggle()
        {
            Degraded = !Degraded;
            Technique.Text = Degraded ? "Degraded" : "OK";
            Technique.BackgroundColor = Degraded ? DegradedBackground : OkBackground;
            Technique.TextColor = Degraded ? UiKit.Warn : Colors.White;
        }
    }
}
