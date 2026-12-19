using MauiApp1.Models;

namespace MauiApp1.Services;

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
            .OrderByDescending(kv => kv.Value)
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
