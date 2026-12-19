using System.Text.Json;
using MauiApp1.Models;

namespace MauiApp1.Data;

public interface IWorkoutRepository
{
    WeeklyPlan Plan { get; }
    void SaveSession(WorkoutSession session);
    IReadOnlyList<WorkoutSession> GetSessions(DateTime? from = null, DateTime? to = null);
}

public class JsonWorkoutRepository : IWorkoutRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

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
        try
        {
            if (!File.Exists(_filePath)) return new();
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<WorkoutSession>>(json) ?? new();
        }
        catch (Exception)
        {
            // A damaged file must not stop the app from starting.
            return new();
        }
    }

    private void Persist()
    {
        var json = JsonSerializer.Serialize(_sessions, JsonOptions);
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
            .OrderByDescending(s => s.Date)
            .ToList();
}
