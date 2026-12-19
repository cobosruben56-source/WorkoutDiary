using System.Text.Json.Serialization;

namespace MauiApp1.Models;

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

    [JsonIgnore]
    public int EffectiveSets => Sets.Count(s => s.IsEffective);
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
