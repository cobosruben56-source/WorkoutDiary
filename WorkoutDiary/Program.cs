// ============================================================================
// Usings for top-level Program
// ============================================================================
using WorkoutDiary.Data;
using WorkoutDiary.Repositories;
using Avalonia;

// ============================================================================
// Program.cs — top-level entry point
// ============================================================================
BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

static AppBuilder BuildAvaloniaApp() =>
    AppBuilder.Configure<WorkoutDiary.App>()
        .UsePlatformDetect()
        .LogToTrace();


// ============================================================================
// NAMESPACE: WorkoutDiary.Models
// ============================================================================
namespace WorkoutDiary.Models
{
    using System.Text.Json.Serialization;

    public enum MuscleGroup
    {
        Chest, Back, Shoulders, Biceps, Triceps,
        Quads, Hamstrings, Glutes, Calves, Core
    }

    public enum ExerciseType
    {
        Basic,
        Complementary
    }

    public enum TechniqueQuality
    {
        Ok,
        Degraded
    }

    public class Exercise
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public string Name { get; init; } = string.Empty;
        public MuscleGroup PrimaryMuscle { get; init; }
        public ExerciseType Type { get; init; }
    }

    public class PlanExercise
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public Exercise Exercise { get; init; } = null!;
        public int Order { get; set; }
        public int TargetSets { get; set; }
        public int TargetReps { get; set; }
        public int TargetRir { get; set; }
    }

    public class DayPlan
    {
        public int DayNumber { get; init; }
        public string Name { get; init; } = string.Empty;
        public List<PlanExercise> Exercises { get; } = new();
    }

    public class WeeklyPlan
    {
        public string Name { get; set; } = "ECN 5-Day";
        public List<DayPlan> Days { get; } = new();

        public DayPlan GetDay(int dayNumber) =>
            Days.First(d => d.DayNumber == dayNumber);
    }

    public class WorkoutSet
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public Guid PlanExerciseId { get; set; }
        public string ExerciseName { get; set; } = string.Empty;
        public MuscleGroup MuscleGroup { get; set; }
        public double WeightKg { get; set; }
        public int Reps { get; set; }

        /// <summary>Reps in Reserve (0–5). Canonical internal value.</summary>
        public double Rir { get; set; }

        public TechniqueQuality Technique { get; set; }

        [JsonIgnore]
        public double Rpe => Math.Round(10 - Rir, 1);

        [JsonIgnore]
        public bool IsEffective => Rir <= 3 && Technique == TechniqueQuality.Ok;
    }

    public class WorkoutSession
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public int DayNumber { get; set; }
        public string DayName { get; set; } = string.Empty;
        public List<PlanExercise> Exercises { get; set; } = new();
        public List<WorkoutSet> Sets { get; set; } = new();
    }

    public enum SuggestionAction
    {
        IncreaseWeight,
        IncreaseReps,
        KeepLoad,
        ReduceLoad
    }

    public class ProgressionSuggestion
    {
        public string ExerciseName { get; set; } = string.Empty;
        public SuggestionAction Action { get; set; }
        public double? SuggestedWeightKg { get; set; }
        public int? SuggestedReps { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}


// ============================================================================
// NAMESPACE: WorkoutDiary.Services
// ============================================================================
namespace WorkoutDiary.Services
{
    using WorkoutDiary.Models;

    public class ProgressionService
    {
        private readonly double _incrementPercentage;

        public ProgressionService(double incrementPercentage = 0.025)
        {
            _incrementPercentage = incrementPercentage;
        }

        public ProgressionSuggestion Analyze(
            PlanExercise planExercise,
            IReadOnlyList<WorkoutSet> sets)
        {
            var name = planExercise.Exercise.Name;

            if (sets.Count == 0)
                return new ProgressionSuggestion
                {
                    ExerciseName = name,
                    Action = SuggestionAction.KeepLoad,
                    Reason = "No sets recorded."
                };

            int degradedCount = sets.Count(s => s.Technique == TechniqueQuality.Degraded);
            double avgWeight = sets.Average(s => s.WeightKg);

            if (degradedCount >= 2)
                return new ProgressionSuggestion
                {
                    ExerciseName = name,
                    Action = SuggestionAction.ReduceLoad,
                    SuggestedWeightKg = Math.Round(avgWeight * 0.90, 1),
                    Reason = $"{degradedCount} sets with degraded technique → reduce load / RIR."
                };

            bool allRepsMet = sets.All(s => s.Reps >= planExercise.TargetReps);
            bool allRirOk = sets.All(s => s.Rir >= planExercise.TargetRir);
            bool allTechniqueOk = sets.All(s => s.Technique == TechniqueQuality.Ok);

            if (allRepsMet && allRirOk && allTechniqueOk)
                return new ProgressionSuggestion
                {
                    ExerciseName = name,
                    Action = SuggestionAction.IncreaseWeight,
                    SuggestedWeightKg = Math.Round(avgWeight * (1 + _incrementPercentage), 1),
                    Reason = "All targets met with clean technique → +2.5% load."
                };

            return new ProgressionSuggestion
            {
                ExerciseName = name,
                Action = SuggestionAction.KeepLoad,
                Reason = "Targets not fully met → keep load, improve execution."
            };
        }
    }

    public class VolumeService
    {
        public const int WeeklyUpperLimit = 14;

        public Dictionary<MuscleGroup, int> GetWeeklyEffectiveSets(
            IEnumerable<WorkoutSession> sessions) =>
            sessions
                .SelectMany(s => s.Sets)
                .Where(s => s.IsEffective)
                .GroupBy(s => s.MuscleGroup)
                .ToDictionary(g => g.Key, g => g.Count());

        public IEnumerable<string> GetVolumeAlerts(
            Dictionary<MuscleGroup, int> volume) =>
            volume
                .Where(kv => kv.Value > WeeklyUpperLimit)
                .Select(kv =>
                    $"⚠ {kv.Key}: {kv.Value} effective sets this week (limit {WeeklyUpperLimit}).");
    }

    public class AlertService
    {
        public IEnumerable<string> GetTechniqueAlerts(WorkoutSession session) =>
            session.Sets
                .GroupBy(s => s.PlanExerciseId)
                .Select(g => new
                {
                    Name = g.First().ExerciseName,
                    Degraded = g.Count(s => s.Technique == TechniqueQuality.Degraded)
                })
                .Where(x => x.Degraded >= 2)
                .Select(x => $"⚠ {x.Name}: {x.Degraded} sets with degraded technique.");
    }
}


// ============================================================================
// NAMESPACE: WorkoutDiary.Repositories
// ============================================================================
namespace WorkoutDiary.Repositories
{
    using System.Text.Json;
    using WorkoutDiary.Models;

    public interface IWorkoutRepository
    {
        WeeklyPlan Plan { get; }
        void SaveSession(WorkoutSession session);
        IReadOnlyList<WorkoutSession> GetSessions(DateTime? from = null, DateTime? to = null);
    }

    public class JsonWorkoutRepository : IWorkoutRepository
    {
        private readonly string _filePath;
        private readonly List<WorkoutSession> _sessions;

        public WeeklyPlan Plan { get; }

        public JsonWorkoutRepository(WeeklyPlan plan, string filePath)
        {
            Plan = plan;
            _filePath = filePath;
            _sessions = Load();
        }

        private List<WorkoutSession> Load()
        {
            if (!File.Exists(_filePath)) return new();
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<WorkoutSession>>(json) ?? new();
        }

        private void Persist()
        {
            var json = JsonSerializer.Serialize(
                _sessions,
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
        }

        public void SaveSession(WorkoutSession session)
        {
            _sessions.Add(session);
            Persist();
        }

        public IReadOnlyList<WorkoutSession> GetSessions(DateTime? from = null, DateTime? to = null) =>
            _sessions
                .Where(s => (from == null || s.Date >= from) && (to == null || s.Date <= to))
                .ToList();
    }
}


// ============================================================================
// NAMESPACE: WorkoutDiary.Data
// ============================================================================
namespace WorkoutDiary.Data
{
    using WorkoutDiary.Models;

    public static class DefaultPlanFactory
    {
        public static WeeklyPlan Create()
        {
            var plan = new WeeklyPlan { Name = "ECN 5-Day" };

            plan.Days.Add(BuildDay(1, "D1 – Push Force", new[]
            {
                Basic("Barbell Bench Press",    MuscleGroup.Chest,     4, 5, 2),
                Basic("Overhead Press",         MuscleGroup.Shoulders, 4, 6, 2),
                Comp ("Lateral Raise",          MuscleGroup.Shoulders, 3,12, 1),
                Comp ("Cable Triceps Pushdown", MuscleGroup.Triceps,   3,12, 1),
            }));

            plan.Days.Add(BuildDay(2, "D2 – Pull Force", new[]
            {
                Basic("Barbell Row",            MuscleGroup.Back,      4, 6, 2),
                Basic("Weighted Pull-up",       MuscleGroup.Back,      4, 5, 2),
                Comp ("Face Pull",              MuscleGroup.Back,      3,15, 1),
                Comp ("Barbell Curl",           MuscleGroup.Biceps,    3,10, 1),
            }));

            plan.Days.Add(BuildDay(3, "D3 – Leg Force", new[]
            {
                Basic("Back Squat",             MuscleGroup.Quads,      4, 5, 2),
                Basic("Romanian Deadlift",      MuscleGroup.Hamstrings, 4, 6, 2),
                Comp ("Standing Calf Raise",    MuscleGroup.Calves,     3,15, 0),
                Comp ("Hanging Leg Raise",      MuscleGroup.Core,       3,12, 1),
            }));

            plan.Days.Add(BuildDay(4, "D4 – Push/Pull Complementary", new[]
            {
                Comp("Incline Dumbbell Press",  MuscleGroup.Chest,     3,10, 1),
                Comp("Single-Arm Row",          MuscleGroup.Back,      3,10, 1),
                Comp("Lateral Raise",           MuscleGroup.Shoulders, 3,12, 1),
                Comp("Curl + Triceps Superset", MuscleGroup.Biceps,    3,12, 1),
            }));

            plan.Days.Add(BuildDay(5, "D5 – Leg Complementary", new[]
            {
                Comp("Leg Press",               MuscleGroup.Quads,      3,12, 1),
                Comp("Leg Curl",                MuscleGroup.Hamstrings, 3,12, 1),
                Comp("Hip Thrust",              MuscleGroup.Glutes,     3,10, 1),
                Comp("Standing Calf Raise",     MuscleGroup.Calves,     3,15, 0),
                Comp("Plank",                   MuscleGroup.Core,       3, 1, 0),
            }));

            return plan;
        }

        private static DayPlan BuildDay(int number, string name, IEnumerable<PlanExercise> exercises)
        {
            var day = new DayPlan { DayNumber = number, Name = name };
            int order = 1;
            foreach (var ex in exercises)
            {
                ex.Order = order++;
                day.Exercises.Add(ex);
            }
            return day;
        }

        private static PlanExercise Basic(string name, MuscleGroup muscle,
            int sets, int reps, int rir) =>
            new()
            {
                Exercise = new Exercise
                {
                    Name = name,
                    PrimaryMuscle = muscle,
                    Type = ExerciseType.Basic
                },
                TargetSets = sets,
                TargetReps = reps,
                TargetRir = rir
            };

        private static PlanExercise Comp(string name, MuscleGroup muscle,
            int sets, int reps, int rir) =>
            new()
            {
                Exercise = new Exercise
                {
                    Name = name,
                    PrimaryMuscle = muscle,
                    Type = ExerciseType.Complementary
                },
                TargetSets = sets,
                TargetReps = reps,
                TargetRir = rir
            };
    }
}


// ============================================================================
// NAMESPACE: WorkoutDiary.UI
// ============================================================================
namespace WorkoutDiary.UI
{
    using WorkoutDiary.Models;
    using WorkoutDiary.Services;
    using WorkoutDiary.Repositories;

    public class ConsoleUI
    {
        private readonly IWorkoutRepository _repo;
        private readonly ProgressionService _progression = new();
        private readonly VolumeService _volume = new();
        private readonly AlertService _alerts = new();

        public ConsoleUI(IWorkoutRepository repo) => _repo = repo;

        public void Run()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=== ECN 5-Day Training Diary ===");
                Console.WriteLine("1) New session");
                Console.WriteLine("2) Weekly summary");
                Console.WriteLine("0) Exit");
                Console.Write("> ");
                var choice = Console.ReadLine();

                switch (choice)
                {
                    case "1": NewSession(); break;
                    case "2": WeeklySummary(); break;
                    case "0": return;
                    default: Console.WriteLine("Invalid option."); break;
                }
            }
        }

        private void NewSession()
        {
            Console.WriteLine("\nSelect day:");
            foreach (var day in _repo.Plan.Days)
                Console.WriteLine($"{day.DayNumber}) {day.Name}");

            Console.Write("> ");
            if (!int.TryParse(Console.ReadLine(), out var dayNumber))
            { Console.WriteLine("Invalid day."); return; }

            var dayPlan = _repo.Plan.Days.FirstOrDefault(d => d.DayNumber == dayNumber);
            if (dayPlan is null) { Console.WriteLine("Day not found."); return; }

            var session = new WorkoutSession
            {
                DayNumber = dayPlan.DayNumber,
                DayName = dayPlan.Name
            };

            foreach (var planExercise in dayPlan.Exercises)
                RegisterExercise(session, planExercise);

            _repo.SaveSession(session);
            Console.WriteLine("\n✅ Session saved.");
            ShowSessionSummary(session);
        }

        private void RegisterExercise(WorkoutSession session, PlanExercise planExercise)
        {
            Console.WriteLine();
            Console.WriteLine($"--- {planExercise.Exercise.Name} " +
                              $"({planExercise.TargetSets}x{planExercise.TargetReps} @ RIR {planExercise.TargetRir}) ---");

            for (int setNumber = 1; setNumber <= planExercise.TargetSets; setNumber++)
            {
                double weight = ReadDouble($"  Set {setNumber} – weight (kg): ");
                int reps = ReadInt($"  Set {setNumber} – reps: ");
                double input = ReadDouble($"  Set {setNumber} – RIR (0–5) [or RPE 6–10]: ");

                // If the user entered something 6–10, treat it as RPE and convert.
                double rir = input is >= 6 and <= 10 ? 10 - input : input;

                Console.Write($"  Set {setNumber} – technique (O = OK / D = Degraded): ");
                var tech = Console.ReadLine()?.Trim().ToUpperInvariant() == "D"
                    ? TechniqueQuality.Degraded
                    : TechniqueQuality.Ok;

                session.Sets.Add(new WorkoutSet
                {
                    PlanExerciseId = planExercise.Id,
                    ExerciseName = planExercise.Exercise.Name,
                    MuscleGroup = planExercise.Exercise.PrimaryMuscle,
                    WeightKg = weight,
                    Reps = reps,
                    Rir = rir,
                    Technique = tech
                });
            }
        }

        private static double ReadDouble(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (double.TryParse(Console.ReadLine(), out var v)) return v;
                Console.WriteLine("  Invalid number, try again.");
            }
        }

        private static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out var v)) return v;
                Console.WriteLine("  Invalid number, try again.");
            }
        }

        private void ShowSessionSummary(WorkoutSession session)
        {
            Console.WriteLine("\n=== Session Summary ===");
            Console.WriteLine($"Day: {session.DayName}");

            Console.WriteLine("\nProgression suggestions:");
            foreach (var group in session.Sets.GroupBy(s => s.PlanExerciseId))
            {
                var planExercise = _repo.Plan.Days
                    .SelectMany(d => d.Exercises)
                    .FirstOrDefault(pe => pe.Id == group.Key);
                if (planExercise is null) continue;

                var suggestion = _progression.Analyze(planExercise, group.ToList());
                var next = suggestion.SuggestedWeightKg is { } w ? $" (next: {w} kg)" : "";
                Console.WriteLine($"  • {suggestion.ExerciseName} → {suggestion.Action}{next} — {suggestion.Reason}");
            }

            var techAlerts = _alerts.GetTechniqueAlerts(session).ToList();
            if (techAlerts.Count > 0)
            {
                Console.WriteLine("\nTechnique alerts:");
                foreach (var alert in techAlerts) Console.WriteLine($"  {alert}");
            }

            int effective = session.Sets.Count(s => s.IsEffective);
            Console.WriteLine($"\nEffective sets (RIR ≤ 3 + technique OK): {effective}/{session.Sets.Count}");
        }

        private void WeeklySummary()
        {
            var today = DateTime.UtcNow;
            var monday = today.Date.AddDays(-(int)today.DayOfWeek + 1);
            var sessions = _repo.GetSessions(from: monday, to: monday.AddDays(7));

            Console.WriteLine($"\n=== Weekly Summary ({monday:yyyy-MM-dd} → {monday.AddDays(6):yyyy-MM-dd}) ===");
            Console.WriteLine($"Sessions: {sessions.Count}");

            var volume = _volume.GetWeeklyEffectiveSets(sessions);
            Console.WriteLine("\nEffective sets per muscle group:");
            if (volume.Count == 0)
                Console.WriteLine("  (no data yet)");
            else
                foreach (var kv in volume.OrderByDescending(x => x.Value))
                    Console.WriteLine($"  {kv.Key,-12}: {kv.Value}");

            var alerts = _volume.GetVolumeAlerts(volume).ToList();
            if (alerts.Count > 0)
            {
                Console.WriteLine("\nVolume alerts:");
                foreach (var a in alerts) Console.WriteLine($"  {a}");
            }
        }
    }
}
