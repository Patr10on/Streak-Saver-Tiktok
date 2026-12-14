using Android.App;
using Android.Content;
using Android.OS;
using Android.Provider;
using AndroidX.Work;
using TiktokStreakSaver;
using TiktokStreakSaver.Platforms.Android.Receivers;
using TiktokStreakSaver.Platforms.Android.Services;
using TiktokStreakSaver.Services;

namespace TiktokStreakSaver.Platforms.Android;

/// <summary>
/// Manages alarm and work scheduling for the streak service
/// </summary>
[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
public static class StreakScheduler
{
    private const int AlarmRequestCode = 1001;
    private const int GoodNightAlarmRequestCode = 1002;
    private const string StreakWorkTag = "streak_automation_work";

    /// <summary>
    /// Schedule the daily reminder notification for 03:00.
    /// </summary>
    public static void ScheduleGoodNightNotification(Context context)
    {
        var now = DateTime.Now;
        var triggerTime = now.Date.AddHours(3).AddMinutes(0);

        // If it's already past 03:00 today, schedule for tomorrow
        if (triggerTime <= now)
            triggerTime = triggerTime.AddDays(1);

        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var intent = new Intent(context, typeof(AlarmReceiver));
        intent.SetAction(AppConstants.ActionGoodNightNotification);

        var pendingIntent = PendingIntent.GetBroadcast(
            context,
            GoodNightAlarmRequestCode,
            intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
        );

        if (pendingIntent == null) return;

        var triggerAtMillis = new DateTimeOffset(triggerTime).ToUnixTimeMilliseconds();

        // Use the most precise alarm allowed by the system.
        if (Build.VERSION.SdkInt >= BuildVersionCodes.S)
        {
            if (alarmManager.CanScheduleExactAlarms())
                alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
            else
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }
        else if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
        {
            alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }
        else
        {
            alarmManager.SetExact(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }

        System.Diagnostics.Debug.WriteLine($"StreakScheduler: Daily reminder scheduled at {triggerTime}");
    }

    /// <summary>
    /// Schedule the next streak run using WorkManager for reliability
    /// </summary>
    public static void ScheduleNextRun(Context context)
    {
        var settingsService = new SettingsService();

        // Cancel any existing work first
        WorkManager.GetInstance(context).CancelAllWorkByTag(StreakWorkTag);

        if (settingsService.GetUseFixedTime())
        {
            // Fixed time still uses AlarmManager for "Exact" requirement
            ScheduleAlarmForFixedTime(context, settingsService);
        }
        else
        {
            // Interval mode uses WorkManager for better reliability
            var intervalHours = settingsService.GetIntervalHours();

            var workRequest = PeriodicWorkRequest.Builder.From<StreakWorker>(
                TimeSpan.FromHours(intervalHours))
                .AddTag(StreakWorkTag)
                .SetConstraints(new Constraints.Builder()
                    .SetRequiredNetworkType(NetworkType.Connected!)
                    .Build())
                .Build();

            WorkManager.GetInstance(context).EnqueueUniquePeriodicWork(
                StreakWorkTag,
                ExistingPeriodicWorkPolicy.Update!,
                workRequest);

            System.Diagnostics.Debug.WriteLine($"StreakScheduler: WorkManager scheduled every {intervalHours} hours");
        }

        settingsService.SetScheduled(true);
    }

    private static void ScheduleAlarmForFixedTime(Context context, SettingsService settingsService)
    {
        var now = DateTime.Now;
        var hour = settingsService.GetFixedTimeHour();
        var minute = settingsService.GetFixedTimeMinute();
        var nextRunTime = now.Date.AddHours(hour).AddMinutes(minute);
        if (nextRunTime <= now)
            nextRunTime = nextRunTime.AddDays(1);

        ScheduleAt(context, nextRunTime);
    }

    /// <summary>
    /// When the device is offline, retry the streak check in one hour without changing last-run time.
    /// </summary>
    public static void ScheduleRetryInOneHour(Context context)
    {
        ScheduleAt(context, DateTime.Now.AddHours(1));
        new SettingsService().SetScheduled(true);
    }

    /// <summary>
    /// Either schedule a 1-hour retry (if we haven't exhausted the daily retry budget yet)
    /// or fall back to the normal next-run slot. Tags <see cref="SettingsService.SetLastRunFailed"/>
    /// so listeners (network change, battery low) know whether a recovery attempt is wanted.
    /// </summary>
    /// <param name="context">Android context used to schedule the alarm.</param>
    /// <param name="reason">Why the run failed (e.g. <see cref="SettingsService.FailureReasonNoNetwork"/>).</param>
    /// <returns>
    /// The 1-based retry attempt number when a retry was scheduled, or 0 when the daily
    /// budget is exhausted and the next normal-slot run was scheduled instead.
    /// </returns>
    public static int TryScheduleRetryOrGiveUp(Context context, string reason)
    {
        var settings = new SettingsService();
        var attempt = settings.IncrementTodayRetryCount();

        if (attempt <= SettingsService.MaxRetriesPerDay)
        {
            ScheduleRetryInOneHour(context);
            settings.SetLastRunFailed(true, reason);
            System.Diagnostics.Debug.WriteLine(
                $"StreakScheduler: hourly retry {attempt}/{SettingsService.MaxRetriesPerDay} scheduled (reason: {reason})");
            return attempt;
        }

        // Daily retry budget exhausted — clear the recovery flag so listeners
        // don't keep restarting the service, and re-arm the normal cadence.
        settings.SetLastRunFailed(false, null);
        ScheduleNextRun(context);
        System.Diagnostics.Debug.WriteLine(
            $"StreakScheduler: retry budget exhausted ({SettingsService.MaxRetriesPerDay}), falling back to normal next-run slot");
        return 0;
    }

    /// <summary>
    /// Schedule a run at a specific time
    /// </summary>
    public static void ScheduleAt(Context context, DateTime triggerTime)
    {
        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var intent = new Intent(context, typeof(AlarmReceiver));
        intent.SetAction(AlarmReceiver.ActionStreakAlarm);

        var pendingIntent = PendingIntent.GetBroadcast(
            context,
            AlarmRequestCode,
            intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
        );

        if (pendingIntent == null) return;

        // Convert to milliseconds since epoch
        var triggerAtMillis = new DateTimeOffset(triggerTime).ToUnixTimeMilliseconds();

        // Use exact alarm for precise timing
        if (Build.VERSION.SdkInt >= BuildVersionCodes.S)
        {
            // Android 12+ requires checking for exact alarm permission
            if (alarmManager.CanScheduleExactAlarms())
            {
                alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
            }
            else
            {
                // Fall back to inexact alarm, but request permission
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
            }
        }
        else if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
        {
            alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }
        else if (Build.VERSION.SdkInt >= BuildVersionCodes.Kitkat)
        {
            alarmManager.SetExact(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }
        else
        {
            alarmManager.Set(AlarmType.RtcWakeup, triggerAtMillis, pendingIntent);
        }

        System.Diagnostics.Debug.WriteLine($"StreakScheduler: Scheduled next run at {triggerTime}");
    }

    /// <summary>
    /// Cancel any scheduled alarm
    /// </summary>
    public static void CancelSchedule(Context context)
    {
        // Cancel WorkManager tasks
        WorkManager.GetInstance(context).CancelAllWorkByTag(StreakWorkTag);

        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        if (alarmManager == null) return;

        var intent = new Intent(context, typeof(AlarmReceiver));
        intent.SetAction(AlarmReceiver.ActionStreakAlarm);

        var pendingIntent = PendingIntent.GetBroadcast(
            context,
            AlarmRequestCode,
            intent,
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
        );

        if (pendingIntent != null)
        {
            alarmManager.Cancel(pendingIntent);
        }

        var settingsService = new SettingsService();
        settingsService.SetScheduled(false);

        System.Diagnostics.Debug.WriteLine("StreakScheduler: All schedules cancelled");
    }

    /// <summary>
    /// Run the service immediately. Returns false if automation is already running.
    /// </summary>
    public static bool RunNow(Context context)
    {
        if (StreakService.IsRunning)
            return false;

        var settingsService = new SettingsService();
        if (settingsService.IsScheduled())
        {
            CancelSchedule(context);
            settingsService.SetScheduled(true);
        }

        var serviceIntent = new Intent(context, typeof(StreakService));

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            context.StartForegroundService(serviceIntent);
        else
            context.StartService(serviceIntent);

        return true;
    }

    /// <summary>
    /// Request the running StreakService to stop gracefully.
    /// </summary>
    public static void StopService(Context context)
    {
        var serviceIntent = new Intent(context, typeof(StreakService));
        serviceIntent.SetAction("STOP_SERVICE");

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            context.StartForegroundService(serviceIntent);
        else
            context.StartService(serviceIntent);
    }

    /// <summary>
    /// Check if exact alarms can be scheduled (Android 12+)
    /// </summary>
    public static bool CanScheduleExactAlarms(Context context)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.S)
        {
            return true;
        }

        var alarmManager = (AlarmManager?)context.GetSystemService(Context.AlarmService);
        return alarmManager?.CanScheduleExactAlarms() ?? false;
    }

    /// <summary>
    /// Open settings to allow exact alarms (Android 12+)
    /// </summary>
    public static void RequestExactAlarmPermission(Context context)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.S)
        {
            var intent = new Intent(Settings.ActionRequestScheduleExactAlarm);
            var packageName = context.PackageName;
            if (!string.IsNullOrEmpty(packageName))
                intent.SetData(global::Android.Net.Uri.Parse($"package:{packageName}"));
            intent.SetFlags(ActivityFlags.NewTask);
            context.StartActivity(intent);
        }
    }

    /// <summary>
    /// Request to ignore battery optimizations
    /// </summary>
    public static void RequestBatteryOptimizationExemption(Context context)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
        {
            var powerManager = (PowerManager?)context.GetSystemService(Context.PowerService);
            var packageName = context.PackageName;

            if (powerManager != null && packageName != null && !powerManager.IsIgnoringBatteryOptimizations(packageName))
            {
                var intent = new Intent(Settings.ActionRequestIgnoreBatteryOptimizations);
                intent.SetData(global::Android.Net.Uri.Parse($"package:{packageName}"));
                intent.SetFlags(ActivityFlags.NewTask);
                context.StartActivity(intent);
            }
        }
    }

    /// <summary>
    /// Check if app is exempted from battery optimization
    /// </summary>
    public static bool IsIgnoringBatteryOptimizations(Context context)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
        {
            var powerManager = (PowerManager?)context.GetSystemService(Context.PowerService);
            var packageName = context.PackageName;

            return powerManager?.IsIgnoringBatteryOptimizations(packageName) ?? false;
        }
        return true;
    }
}









