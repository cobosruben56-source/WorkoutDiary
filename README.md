# Workout Diary

<p align="center">
  <a href="https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-android.apk">
    <img alt="Download for Android" src="https://img.shields.io/badge/Download-Android%20APK-3DDC84?style=for-the-badge&logo=android&logoColor=white">
  </a>
  <a href="https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-windows-x64.zip">
    <img alt="Download for Windows" src="https://img.shields.io/badge/Download-Windows%20x64-0078D4?style=for-the-badge&logo=windows&logoColor=white">
  </a>
  <a href="https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-linux-x64.tar.gz">
    <img alt="Download for Linux" src="https://img.shields.io/badge/Download-Linux%20x64-FCC624?style=for-the-badge&logo=linux&logoColor=black">
  </a>
</p>

<p align="center"><sub>Latest release: <a href="https://github.com/cobosruben56-source/WorkoutDiary/releases/tag/v1.0.0">v1.0.0</a> · Android 7.0+ · Windows x64 · Linux x64</sub></p>

Workout Diary is a training journal for the **ECN 5-Day** plan. The repository contains two front ends that apply the same training rules and store sessions as JSON:

- **`MauiApp1/`** — .NET MAUI **Android** app (Dashboard → Log session → Session summary).
- **`WorkoutDiary/`** — Avalonia desktop app for **Windows and Linux** (Overview, New workout, Weekly summary).

## Features

- Fixed 5-day ECN split: 5 sessions, 69 working sets per week.
- Per-set logging with four fields: **weight (kg)**, **reps**, **RIR 0–5** (or **RPE 6–10**, converted automatically via `RPE = 10 − RIR`) and **technique** (`OK` / `Degraded`).
- **Effective set** rule: `RIR ≤ 3` and clean technique.
- **Progression suggestions** after every session, per exercise.
- **Technique alerts** when an exercise has 2 or more degraded sets in a session.
- **Weekly volume** per muscle group (effective sets only), with an upper limit of **14 sets**.
- JSON persistence to `sessions.json`.
- Android app:
  - Week range (Monday–Sunday), sessions / effective sets / muscle groups metrics.
  - Day cards for D1–D5, prefilled reps and target RIR, RPE conversion, validation on save.
  - Volume bars per muscle group, technique alerts, recent sessions.
- Desktop app:
  - Overview with weekly metrics and recent workouts.
  - Custom workouts: name the workout, add exercises from the library or create a custom exercise (3 × 10 @ RIR 2), fill sets in a table, save.
  - Workout result with suggestions and technique alerts, plus a weekly summary with volume bars.

## Training rules

### Plan

| Day | Exercises (primary muscle) |
| --- | --- |
| **D1 – Push Force** | Barbell Bench Press (Chest) 4 × 5 @ RIR 2 · Overhead Press (Shoulders) 4 × 6 @ RIR 2 · Lateral Raise (Shoulders) 3 × 12 @ RIR 1 · Cable Triceps Pushdown (Triceps) 3 × 12 @ RIR 1 |
| **D2 – Pull Force** | Barbell Row (Back) 4 × 6 @ RIR 2 · Weighted Pull-up (Back) 4 × 5 @ RIR 2 · Face Pull (Back) 3 × 15 @ RIR 1 · Barbell Curl (Biceps) 3 × 10 @ RIR 1 |
| **D3 – Leg Force** | Back Squat (Quads) 4 × 5 @ RIR 2 · Romanian Deadlift (Hamstrings) 4 × 6 @ RIR 2 · Standing Calf Raise (Calves) 3 × 15 @ RIR 0 · Hanging Leg Raise (Core) 3 × 12 @ RIR 1 |
| **D4 – Push/Pull Complementary** | Incline Dumbbell Press (Chest) 3 × 10 @ RIR 1 · Single-Arm Row (Back) 3 × 10 @ RIR 1 · Lateral Raise (Shoulders) 3 × 12 @ RIR 1 · Curl + Triceps Superset (Biceps) 3 × 12 @ RIR 1 |
| **D5 – Leg Complementary** | Leg Press (Quads) 3 × 12 @ RIR 1 · Leg Curl (Hamstrings) 3 × 12 @ RIR 1 · Hip Thrust (Glutes) 3 × 10 @ RIR 1 · Standing Calf Raise (Calves) 3 × 15 @ RIR 0 · Plank (Core) 3 × 1 @ RIR 0 |

### Effective sets

```csharp
public bool IsEffective => Rir <= 3 && Technique == TechniqueQuality.Ok;
```

Only effective sets count toward weekly volume and the effective-set totals.

### Progression suggestions

Analyzed per exercise from the sets logged in the session:

1. **2 or more degraded sets** → **Reduce load** by 10 % of the average working weight (rounded to 0.1 kg).
2. Else, if **every set** meets the rep target, the RIR is at or above the target RIR, and all technique is `OK` → **Increase weight** by 2.5 % of the average working weight (rounded to 0.1 kg).
3. Otherwise → **Keep load**.

The desktop app shows the suggested load as "Next weight: X kg". Exercises with 2 or more degraded sets also appear under **Technique alerts**.

### Weekly volume

Effective sets are grouped by primary muscle group. Going above **14 effective sets per muscle group in a week** raises a volume alert (Android shows the bar and count in the warning colour; the desktop weekly summary lists volume alerts).

## Repository layout

```
WorkoutDiary/                 Avalonia desktop app (Windows / Linux)
  App.cs                      app setup, JSON repository
  MainWindow.cs               UI: overview, new workout, result, weekly summary
  Program.cs                  models, services, default plan (domain layer)
  WorkoutDiary.csproj         net11.0

MauiApp1/                     .NET MAUI Android app
  Models/Models.cs            plan, session, set, suggestion models
  Services/WorkoutServices.cs progression, volume and alert services
  Services/WeekMath.cs        Monday-based week range
  Data/DefaultPlanFactory.cs  ECN 5-day plan
  Data/WorkoutRepository.cs   JSON repository
  Views/DashboardPage.xaml(.cs)
  Views/WorkoutPage.xaml(.cs)
  Views/SummaryPage.xaml(.cs)
  Views/UiKit.cs              cards, metric tiles, palette
  App.xaml(.cs)               NavigationPage root, light theme
  MauiProgram.cs              dependency injection
  MauiApp1.csproj             net11.0-android (android-arm64; android-x64)
```

## Getting started

Requires the **.NET 11 SDK**.

### Prebuilt downloads

Grab a ready-to-run build from the [latest release](https://github.com/cobosruben56-source/WorkoutDiary/releases/latest):

| Platform | File | Notes |
| --- | --- | --- |
| Android | [`WorkoutDiary-1.0.0-android.apk`](https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-android.apk) | 27.4 MB · arm64 + x64 · Android 7.0+ |
| Windows x64 | [`WorkoutDiary-1.0.0-windows-x64.zip`](https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-windows-x64.zip) | 46 MB · self-contained, no .NET install needed |
| Linux x64 | [`WorkoutDiary-1.0.0-linux-x64.tar.gz`](https://github.com/cobosruben56-source/WorkoutDiary/releases/download/v1.0.0/WorkoutDiary-1.0.0-linux-x64.tar.gz) | 42.5 MB · self-contained, X11 or Wayland |

### Desktop (Windows / Linux)

```bash
dotnet run --project WorkoutDiary/WorkoutDiary.csproj
```

On Linux a graphical session is needed (X11 or Wayland, for example WSLg on Windows). The desktop app saves sessions to `sessions.json` next to the executable (`AppContext.BaseDirectory`).

### Android

```bash
# once, if the workloads are not installed yet
dotnet workload install android maui-android

# build an APK with the .NET assemblies embedded
dotnet build MauiApp1/MauiApp1.csproj -p:EmbedAssembliesIntoApk=true

# install on a connected device or emulator
adb install -r MauiApp1/bin/Debug/net11.0-android/com.companyname.mauiapp1-Signed.apk
```

- On Windows Subsystem for Android, install the same APK with WSA-Next:
  `WSA-Next.exe install-apk MauiApp1/bin/Debug/net11.0-android/com.companyname.mauiapp1-Signed.apk`
  and launch **WorkoutDiary** from the Start Menu.
- Build with `-p:EmbedAssembliesIntoApk=true` for WSA: the fast-deployment APK fails there with `Failed to initialize CoreCLR (80070002)`.
- The APK contains both `android-arm64` and `android-x64`, minimum Android API 24. App ID: `com.companyname.mauiapp1`, display name: `WorkoutDiary`.
- Sessions are stored in `FileSystem.AppDataDirectory/sessions.json`.

## Data format

Sessions are serialized as a JSON array. Computed members (`Rpe`, `IsEffective`, `EffectiveSets`) are not written.

```json
[
  {
    "Id": "…",
    "Date": "2026-12-18T23:25:00Z",
    "DayNumber": 1,
    "DayName": "D1 – Push Force",
    "Exercises": [
      {
        "Id": "…",
        "Exercise": { "Id": "…", "Name": "Barbell Bench Press", "PrimaryMuscle": 0, "Type": 0 },
        "Order": 1,
        "TargetSets": 4,
        "TargetReps": 5,
        "TargetRir": 2
      }
    ],
    "Sets": [
      {
        "Id": "…",
        "PlanExerciseId": "…",
        "ExerciseName": "Barbell Bench Press",
        "MuscleGroup": 0,
        "WeightKg": 60,
        "Reps": 5,
        "Rir": 2,
        "Technique": 0
      }
    ]
  }
]
```

`Technique`: `0 = Ok`, `1 = Degraded`. `Rir` is the canonical stored value; RPE is always derived as `10 − Rir`.

## Testing

There is no automated test project; all three targets were verified end to end manually:

- **Android** — Android 15 on Windows Subsystem for Android (WSA-Next).
- **Windows** — Avalonia desktop app on Windows 11.
- **Linux** — the same Avalonia project built and run in WSL2 (Ubuntu 26.04) under WSLg.
