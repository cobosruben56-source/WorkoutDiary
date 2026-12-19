using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using WorkoutDiary.Models;
using WorkoutDiary.Repositories;
using WorkoutDiary.Services;

namespace WorkoutDiary;

public sealed class MainWindow : Window
{
    private static readonly IBrush Ink = Brush.Parse("#20252D");
    private static readonly IBrush Muted = Brush.Parse("#737B87");
    private static readonly IBrush Accent = Brush.Parse("#3D6F5B");
    private static readonly IBrush Canvas = Brush.Parse("#F4F6F5");
    private static readonly IBrush CardBrush = Brushes.White;

    private readonly IWorkoutRepository _repository;
    private readonly ProgressionService _progression = new();
    private readonly VolumeService _volume = new();
    private readonly AlertService _alerts = new();
    private readonly StackPanel _pageContent = new();
    private readonly TextBlock _pageTitle = new();
    private readonly TextBlock _pageSubtitle = new();
    private readonly StackPanel _navButtons = new();
    private readonly StackPanel _workoutForm = new();
    private readonly StackPanel _selectedExercisesPanel = new();
    private readonly TextBlock _formError = new();

    private TextBox _workoutName = new();
    private TextBox _newExerciseName = new();
    private ComboBox? _exercisePicker;
    private ComboBox? _newExerciseMuscle;
    private readonly List<ExerciseInputs> _exerciseInputs = new();

    public MainWindow(IWorkoutRepository repository)
    {
        _repository = repository;

        Title = "Workout Diary";
        Width = 1180;
        Height = 820;
        MinWidth = 900;
        MinHeight = 650;
        Background = Canvas;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Content = BuildShell();
        ShowDashboard();
    }

    private Control BuildShell()
    {
        var shell = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("248,*")
        };

        var sidebar = new StackPanel
        {
            Background = Brush.Parse("#202B28"),
            Spacing = 8,
            Margin = new Thickness(0),
        };
        sidebar.Children.Add(new StackPanel
        {
            Margin = new Thickness(24, 28, 20, 28),
            Spacing = 6,
            Children =
            {
                Label("TRAINING JOURNAL", 11, Brush.Parse("#A9C3B4"), FontWeight.SemiBold),
                Label("Workout Diary", 23, Brushes.White, FontWeight.Bold)
            }
        });

        _navButtons.Margin = new Thickness(12, 0, 12, 0);
        sidebar.Children.Add(_navButtons);
        AddNavigation("Overview", ShowDashboard);
        AddNavigation("New workout", ShowNewWorkout);
        AddNavigation("Weekly summary", ShowWeeklySummary);

        sidebar.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(24, 0, 18, 24),
            Spacing = 5,
            Children =
            {
                Label("YOUR TRAINING", 10, Brush.Parse("#A9C3B4"), FontWeight.SemiBold),
                Label("Build workouts your way.", 12, Brush.Parse("#D0D8D4"))
            }
        });

        Grid.SetColumn(sidebar, 0);
        shell.Children.Add(sidebar);

        var main = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Margin = new Thickness(34, 26, 34, 30)
        };
        var heading = new StackPanel
        {
            Margin = new Thickness(0, 0, 0, 24),
            Spacing = 5,
            Children = { _pageTitle, _pageSubtitle }
        };
        Grid.SetRow(heading, 0);
        main.Children.Add(heading);

        var scroll = new ScrollViewer
        {
            Content = _pageContent,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };
        Grid.SetRow(scroll, 1);
        main.Children.Add(scroll);

        Grid.SetColumn(main, 1);
        shell.Children.Add(main);
        return shell;
    }

    private void AddNavigation(string text, Action action)
    {
        var button = new Button
        {
            Content = text,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(14, 12),
            Margin = new Thickness(0, 2),
            Background = Brushes.Transparent,
            Foreground = Brush.Parse("#E5ECE8"),
            FontSize = 14,
            BorderThickness = new Thickness(0)
        };
        button.Click += (_, _) => action();
        _navButtons.Children.Add(button);
    }

    private void SetHeading(string title, string subtitle)
    {
        _pageTitle.Text = title;
        _pageTitle.FontSize = 28;
        _pageTitle.FontWeight = FontWeight.Bold;
        _pageTitle.Foreground = Ink;
        _pageSubtitle.Text = subtitle;
        _pageSubtitle.FontSize = 14;
        _pageSubtitle.Foreground = Muted;
    }

    private void ResetPage(string title, string subtitle)
    {
        SetHeading(title, subtitle);
        _pageContent.Children.Clear();
        _formError.Text = string.Empty;
    }

    private void ShowDashboard()
    {
        ResetPage("Good to see you.", "A clear view of your training progress.");

        var allSessions = _repository.GetSessions()
            .OrderByDescending(session => session.Date)
            .ToList();
        var weekStart = GetWeekStart(DateTime.Now);
        var thisWeek = allSessions.Where(session =>
            session.Date.ToLocalTime().Date >= weekStart &&
            session.Date.ToLocalTime().Date < weekStart.AddDays(7)).ToList();
        var effectiveSets = thisWeek.Sum(session => session.Sets.Count(set => set.IsEffective));

        var metrics = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Children =
            {
                MetricCard("SESSIONS THIS WEEK", thisWeek.Count.ToString(CultureInfo.InvariantCulture), "Keep building consistency"),
                MetricCard("EFFECTIVE SETS", effectiveSets.ToString(CultureInfo.InvariantCulture), "RIR ≤ 3, clean technique"),
                MetricCard("TOTAL SESSIONS", allSessions.Count.ToString(CultureInfo.InvariantCulture), "All-time training log")
            }
        };
        _pageContent.Children.Add(metrics);

        var actionRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(0, 18, 0, 22)
        };
        var startButton = PrimaryButton("＋  Log a workout");
        startButton.Click += (_, _) => ShowNewWorkout();
        actionRow.Children.Add(startButton);
        var summaryButton = SecondaryButton("View weekly summary");
        summaryButton.Click += (_, _) => ShowWeeklySummary();
        actionRow.Children.Add(summaryButton);
        _pageContent.Children.Add(actionRow);

        _pageContent.Children.Add(SectionTitle("Recent workouts"));
        if (allSessions.Count == 0)
        {
            _pageContent.Children.Add(Card(new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    Label("Your training log starts here", 16, Ink, FontWeight.SemiBold),
                    Label("Log a workout to see your sessions, set volume, and progression suggestions.", 13, Muted)
                }
            }));
        }
        else
        {
            foreach (var session in allSessions.Take(5))
            {
                _pageContent.Children.Add(Card(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Children =
                    {
                        Label(session.DayName, 14, Ink, FontWeight.SemiBold),
                        Label($"   {session.Date.ToLocalTime():MMM d, yyyy}  ·  {session.Sets.Count} sets", 13, Muted)
                    }
                }));
            }
        }
    }

    private void ShowNewWorkout()
    {
        ResetPage("Build your workout", "Choose exercises, then record each working set.");
        _exerciseInputs.Clear();
        _workoutForm.Children.Clear();
        _selectedExercisesPanel.Children.Clear();

        _workoutName = InputBox("Workout name", 360);
        _workoutForm.Children.Add(Card(new StackPanel
        {
            Spacing = 9,
            Children =
            {
                Label("Workout name", 13, Muted, FontWeight.SemiBold),
                _workoutName
            }
        }));

        var catalog = GetExerciseCatalog();
        _exercisePicker = new ComboBox
        {
            ItemsSource = catalog,
            SelectedIndex = catalog.Count > 0 ? 0 : -1,
            MinWidth = 340,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        var addExisting = PrimaryButton("Add exercise");
        addExisting.Click += (_, _) => AddCatalogExercise();
        _workoutForm.Children.Add(Card(new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Label("Choose from your exercise library", 13, Muted, FontWeight.SemiBold),
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children = { _exercisePicker, addExisting }
                }
            }
        }));

        _newExerciseName = InputBox("Exercise name", 250);
        _newExerciseMuscle = new ComboBox
        {
            ItemsSource = Enum.GetNames<MuscleGroup>(),
            SelectedIndex = 0,
            Width = 170,
            Height = 36
        };
        var addCustom = SecondaryButton("Add custom exercise");
        addCustom.Click += (_, _) => AddCustomExercise();
        _workoutForm.Children.Add(Card(new StackPanel
        {
            Spacing = 10,
            Children =
            {
                Label("Or add a new exercise", 13, Muted, FontWeight.SemiBold),
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 10,
                    Children = { _newExerciseName, _newExerciseMuscle, addCustom }
                }
            }
        }));

        _formError.Foreground = Brush.Parse("#B42318");
        _workoutForm.Children.Add(_formError);
        _workoutForm.Children.Add(SectionTitle("Exercises in this workout"));
        _workoutForm.Children.Add(_selectedExercisesPanel);

        var save = PrimaryButton("Save workout");
        save.Margin = new Thickness(0, 6, 0, 24);
        save.Click += (_, _) => SaveWorkout();
        _workoutForm.Children.Add(save);
        _pageContent.Children.Add(_workoutForm);
    }

    private List<ExerciseOption> GetExerciseCatalog()
    {
        var exercises = _repository.Plan.Days
            .SelectMany(day => day.Exercises)
            .Concat(_repository.GetSessions().SelectMany(session => session.Exercises));

        return exercises
            .GroupBy(exercise => (exercise.Exercise.Name, exercise.Exercise.PrimaryMuscle))
            .Select(group => new ExerciseOption(group.First()))
            .OrderBy(option => option.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static PlanExercise CreatePlanExercise(PlanExercise source) =>
        new()
        {
            Exercise = new Exercise
            {
                Name = source.Exercise.Name,
                PrimaryMuscle = source.Exercise.PrimaryMuscle,
                Type = source.Exercise.Type
            },
            TargetSets = source.TargetSets,
            TargetReps = source.TargetReps,
            TargetRir = source.TargetRir
        };

    private void AddCatalogExercise()
    {
        if (_exercisePicker?.SelectedItem is not ExerciseOption option)
            return;

        AddExercise(CreatePlanExercise(option.Template));
    }

    private void AddCustomExercise()
    {
        var name = _newExerciseName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name) ||
            _newExerciseMuscle?.SelectedItem is not string muscleName ||
            !Enum.TryParse<MuscleGroup>(muscleName, out var muscle))
        {
            _formError.Text = "Enter an exercise name and choose its primary muscle group.";
            return;
        }

        AddExercise(new PlanExercise
        {
            Exercise = new Exercise
            {
                Name = name,
                PrimaryMuscle = muscle,
                Type = ExerciseType.Complementary
            },
            TargetSets = 3,
            TargetReps = 10,
            TargetRir = 2
        });

        _newExerciseName.Text = string.Empty;
    }

    private void AddExercise(PlanExercise planExercise)
    {
        if (_exerciseInputs.Any(input =>
                string.Equals(input.PlanExercise.Exercise.Name, planExercise.Exercise.Name, StringComparison.OrdinalIgnoreCase) &&
                input.PlanExercise.Exercise.PrimaryMuscle == planExercise.Exercise.PrimaryMuscle))
        {
            _formError.Text = $"{planExercise.Exercise.Name} is already in this workout.";
            return;
        }

        _formError.Text = string.Empty;
        var inputs = new ExerciseInputs(planExercise);
        _exerciseInputs.Add(inputs);
        inputs.Card = BuildExerciseCard(inputs);
        _selectedExercisesPanel.Children.Add(inputs.Card);
    }

    private Border BuildExerciseCard(ExerciseInputs inputs)
    {
        var titleRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Children =
            {
                Label(inputs.PlanExercise.Exercise.Name, 16, Ink, FontWeight.SemiBold),
                Label(inputs.PlanExercise.Exercise.PrimaryMuscle.ToString(), 12, Muted)
            }
        };
        var remove = SecondaryButton("Remove");
        remove.Click += (_, _) =>
        {
            _exerciseInputs.Remove(inputs);
            if (inputs.Card is not null)
                _selectedExercisesPanel.Children.Remove(inputs.Card);
        };
        titleRow.Children.Add(remove);

        var exercisePanel = new StackPanel { Spacing = 10 };
        exercisePanel.Children.Add(titleRow);
        exercisePanel.Children.Add(Label(
            $"{inputs.PlanExercise.TargetSets} sets  ·  target {inputs.PlanExercise.TargetReps} reps  ·  RIR {inputs.PlanExercise.TargetRir}",
            12,
            Muted));
        exercisePanel.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children =
            {
                Label("SET", 10, Muted, FontWeight.SemiBold),
                Label("WEIGHT (KG)", 10, Muted, FontWeight.SemiBold),
                Label("REPS", 10, Muted, FontWeight.SemiBold),
                Label("RIR (0–5)", 10, Muted, FontWeight.SemiBold),
                Label("TECHNIQUE", 10, Muted, FontWeight.SemiBold)
            }
        });

        for (var index = 0; index < inputs.PlanExercise.TargetSets; index++)
            inputs.Sets.Add(CreateSetInputs());

        for (var index = 0; index < inputs.Sets.Count; index++)
        {
            var set = inputs.Sets[index];
            exercisePanel.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    Label((index + 1).ToString(CultureInfo.InvariantCulture), 13, Muted),
                    set.Weight,
                    set.Reps,
                    set.Rir,
                    set.Technique
                }
            });
        }

        return Card(exercisePanel);
    }

    private static SetInputs CreateSetInputs()
    {
        var technique = new ComboBox
        {
            ItemsSource = new[] { "OK", "Degraded" },
            SelectedIndex = 0,
            Width = 112,
            Height = 36
        };
        return new SetInputs(InputBox("kg", 106), InputBox("reps", 82), InputBox("RIR", 82), technique);
    }

    private void SaveWorkout()
    {
        var workoutName = _workoutName.Text?.Trim();
        if (string.IsNullOrWhiteSpace(workoutName))
        {
            _formError.Text = "Enter a name for your workout.";
            return;
        }
        if (_exerciseInputs.Count == 0)
        {
            _formError.Text = "Add at least one exercise to your workout.";
            return;
        }

        var session = new WorkoutSession
        {
            DayNumber = 0,
            DayName = workoutName
        };

        foreach (var exercise in _exerciseInputs)
        {
            for (var index = 0; index < exercise.Sets.Count; index++)
            {
                var input = exercise.Sets[index];
                if (!double.TryParse(input.Weight.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var weight) ||
                    weight < 0 ||
                    !int.TryParse(input.Reps.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var reps) ||
                    reps < 0 ||
                    !double.TryParse(input.Rir.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var rir) ||
                    rir is < 0 or > 5)
                {
                    _formError.Text = $"Enter a non-negative weight and reps, and RIR from 0 to 5 for {exercise.PlanExercise.Exercise.Name}, set {index + 1}.";
                    _formError.Foreground = Brush.Parse("#B42318");
                    return;
                }

                session.Sets.Add(new WorkoutSet
                {
                    PlanExerciseId = exercise.PlanExercise.Id,
                    ExerciseName = exercise.PlanExercise.Exercise.Name,
                    MuscleGroup = exercise.PlanExercise.Exercise.PrimaryMuscle,
                    WeightKg = weight,
                    Reps = reps,
                    Rir = rir,
                    Technique = input.Technique.SelectedIndex == 1
                        ? TechniqueQuality.Degraded
                        : TechniqueQuality.Ok
                });
            }
        }

        session.Exercises = _exerciseInputs.Select(input => input.PlanExercise).ToList();
        _repository.SaveSession(session);
        ShowWorkoutResult(session);
    }

    private void ShowWorkoutResult(WorkoutSession session)
    {
        ResetPage("Workout saved", $"{session.DayName}  ·  {session.Date.ToLocalTime():MMMM d, yyyy}");
        var summary = new StackPanel { Spacing = 12 };
        summary.Children.Add(Label($"{session.Sets.Count} sets recorded", 17, Ink, FontWeight.SemiBold));
        summary.Children.Add(Label($"{session.Sets.Count(set => set.IsEffective)} effective sets · {session.Sets.Count(set => set.Technique == TechniqueQuality.Degraded)} sets marked with degraded technique", 13, Muted));

        summary.Children.Add(SectionTitle("Progression suggestions"));
        foreach (var group in session.Sets.GroupBy(set => set.PlanExerciseId))
        {
            var planExercise = session.Exercises.FirstOrDefault(exercise => exercise.Id == group.Key)
                ?? _repository.Plan.Days
                    .SelectMany(day => day.Exercises)
                    .FirstOrDefault(exercise => exercise.Id == group.Key);
            if (planExercise is null)
                continue;

            var suggestion = _progression.Analyze(planExercise, group.ToList());
            var next = suggestion.SuggestedWeightKg is { } weight
                ? $" · Next weight: {weight:0.#} kg"
                : string.Empty;
            summary.Children.Add(Card(new StackPanel
            {
                Spacing = 5,
                Children =
                {
                    Label($"{suggestion.ExerciseName}  ·  {FormatAction(suggestion.Action)}{next}", 14, Ink, FontWeight.SemiBold),
                    Label(suggestion.Reason, 12, Muted)
                }
            }));
        }

        var alerts = _alerts.GetTechniqueAlerts(session).ToList();
        if (alerts.Count > 0)
        {
            summary.Children.Add(SectionTitle("Technique alerts"));
            foreach (var alert in alerts)
                summary.Children.Add(Label(alert, 13, Brush.Parse("#9A5A00")));
        }

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(0, 12, 0, 20)
        };
        var dashboard = PrimaryButton("Back to overview");
        dashboard.Click += (_, _) => ShowDashboard();
        var weekly = SecondaryButton("Weekly summary");
        weekly.Click += (_, _) => ShowWeeklySummary();
        buttons.Children.Add(dashboard);
        buttons.Children.Add(weekly);
        summary.Children.Add(buttons);
        _pageContent.Children.Add(Card(summary));
    }

    private void ShowWeeklySummary()
    {
        var start = GetWeekStart(DateTime.Now);
        var end = start.AddDays(7).AddTicks(-1);
        var sessions = _repository.GetSessions(start.ToUniversalTime(), end.ToUniversalTime())
            .OrderByDescending(session => session.Date)
            .ToList();
        var volume = _volume.GetWeeklyEffectiveSets(sessions);

        ResetPage("Weekly summary", $"{start:MMMM d} – {start.AddDays(6):MMMM d, yyyy}");
        _pageContent.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Children =
            {
                MetricCard("SESSIONS", sessions.Count.ToString(CultureInfo.InvariantCulture), "This week"),
                MetricCard("EFFECTIVE SETS", sessions.Sum(session => session.Sets.Count(set => set.IsEffective)).ToString(CultureInfo.InvariantCulture), "RIR ≤ 3, clean technique")
            }
        });

        _pageContent.Children.Add(SectionTitle("Effective sets by muscle group"));
        if (volume.Count == 0)
        {
            _pageContent.Children.Add(Card(Label("No effective sets recorded this week yet.", 13, Muted)));
        }
        else
        {
            foreach (var entry in volume.OrderByDescending(item => item.Value))
            {
                var isOverLimit = entry.Value > VolumeService.WeeklyUpperLimit;
                var barWidth = Math.Min(400, entry.Value * 22);
                var row = new StackPanel { Spacing = 7 };
                row.Children.Add(new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        Label(entry.Key.ToString(), 14, Ink, FontWeight.SemiBold),
                        Label($"     {entry.Value} sets", 13, isOverLimit ? Brush.Parse("#B42318") : Muted)
                    }
                });
                row.Children.Add(new Border
                {
                    Width = barWidth,
                    Height = 7,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Background = isOverLimit ? Brush.Parse("#C85B50") : Accent,
                    CornerRadius = new CornerRadius(4)
                });
                _pageContent.Children.Add(Card(row));
            }
        }

        var alerts = _volume.GetVolumeAlerts(volume).ToList();
        if (alerts.Count > 0)
        {
            _pageContent.Children.Add(SectionTitle("Volume alerts"));
            foreach (var alert in alerts)
                _pageContent.Children.Add(Card(Label(alert, 13, Brush.Parse("#9A5A00"))));
        }

        _pageContent.Children.Add(SectionTitle("Sessions this week"));
        if (sessions.Count == 0)
            _pageContent.Children.Add(Card(Label("No workouts logged yet this week.", 13, Muted)));
        else
            foreach (var session in sessions)
                _pageContent.Children.Add(Card(Label(
                    $"{session.DayName}  ·  {session.Date.ToLocalTime():ddd, MMM d}  ·  {session.Sets.Count} sets",
                    13,
                    Ink)));
    }

    private static DateTime GetWeekStart(DateTime date)
    {
        var localDate = date.Date;
        var daysSinceMonday = ((int)localDate.DayOfWeek + 6) % 7;
        return localDate.AddDays(-daysSinceMonday);
    }

    private static string FormatAction(SuggestionAction action) => action switch
    {
        SuggestionAction.IncreaseWeight => "Increase weight",
        SuggestionAction.IncreaseReps => "Increase reps",
        SuggestionAction.ReduceLoad => "Reduce load",
        _ => "Keep load"
    };

    private static Border MetricCard(string title, string value, string detail)
    {
        var card = Card(new StackPanel
        {
            Spacing = 8,
            Children =
            {
                Label(title, 10, Muted, FontWeight.SemiBold),
                Label(value, 30, Ink, FontWeight.Bold),
                Label(detail, 12, Muted)
            }
        }, new Thickness(18));
        card.Width = 240;
        return card;
    }

    private static TextBlock SectionTitle(string text) => Label(text, 17, Ink, FontWeight.SemiBold);

    private static TextBlock Label(string text, double size, IBrush foreground, FontWeight weight = FontWeight.Normal) =>
        new()
        {
            Text = text,
            FontSize = size,
            FontWeight = weight,
            Foreground = foreground,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };

    private static Border Card(Control content, Thickness? padding = null) =>
        new()
        {
            Child = content,
            Background = CardBrush,
            CornerRadius = new CornerRadius(12),
            Padding = padding ?? new Thickness(18),
            Margin = new Thickness(0, 0, 0, 12),
            BorderBrush = Brush.Parse("#E7EBE8"),
            BorderThickness = new Thickness(1)
        };

    private static TextBox InputBox(string watermark, double width) =>
        new()
        {
            Watermark = watermark,
            Width = width,
            Height = 36,
            VerticalContentAlignment = VerticalAlignment.Center
        };

    private static Button PrimaryButton(string text) =>
        new()
        {
            Content = text,
            Background = Accent,
            Foreground = Brushes.White,
            Padding = new Thickness(18, 12),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Left
        };

    private static Button SecondaryButton(string text) =>
        new()
        {
            Content = text,
            Background = Brushes.White,
            Foreground = Ink,
            Padding = new Thickness(18, 12),
            CornerRadius = new CornerRadius(8),
            BorderBrush = Brush.Parse("#DCE2DE"),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Left
        };

    private sealed class ExerciseInputs(PlanExercise planExercise)
    {
        public PlanExercise PlanExercise { get; } = planExercise;
        public List<SetInputs> Sets { get; } = new();
        public Border? Card { get; set; }
    }

    private sealed class ExerciseOption(PlanExercise template)
    {
        public PlanExercise Template { get; } = template;
        public string Name => Template.Exercise.Name;

        public override string ToString() => $"{Name} · {Template.Exercise.PrimaryMuscle}";
    }

    private sealed record SetInputs(TextBox Weight, TextBox Reps, TextBox Rir, ComboBox Technique);
}
