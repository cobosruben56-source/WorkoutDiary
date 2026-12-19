using MauiApp1.Models;

namespace MauiApp1.Data;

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
