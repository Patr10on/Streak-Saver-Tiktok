using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using TiktokStreakSaver;
using TiktokStreakSaver.Platforms.Android.Services;

namespace TiktokStreakSaver.Platforms.Android.Receivers;

[Microsoft.Maui.Controls.Internals.Preserve(AllMembers = true)]
[BroadcastReceiver(Name = AppConstants.PackageName + ".Receivers.AlarmReceiver", Enabled = true, Exported = false)]
public class AlarmReceiver : BroadcastReceiver
{
    public const string ActionStreakAlarm = AppConstants.ActionStreakAlarm;

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null) return;

        if (intent.Action == ActionStreakAlarm)
        {
            var serviceIntent = new Intent(context, typeof(StreakService));

            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                context.StartForegroundService(serviceIntent);
            else
                context.StartService(serviceIntent);
        }
        else if (intent.Action == AppConstants.ActionGoodNightNotification)
        {
            ShowGoodNightNotification(context);
            // Reschedule for tomorrow
            StreakScheduler.ScheduleGoodNightNotification(context);
        }
    }

    private void ShowGoodNightNotification(Context context)
    {
        var channelId = "daily_reminder_channel";
        var channelName = "Daily reminder";
        var notificationManager = (NotificationManager?)context.GetSystemService(Context.NotificationService);

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var channel = new NotificationChannel(channelId, channelName, NotificationImportance.High)
            {
                Description = "Daily reminder notifications"
            };
            notificationManager?.CreateNotificationChannel(channel);
        }

        // Using a built-in heart icon if possible, or IcDialogInfo
        var builder = new NotificationCompat.Builder(context, channelId)
            .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
            .SetContentTitle("Streak hatırlatması")
            .SetContentText("Seri durumunuzu kontrol etmeyi unutmayın.")
            .SetAutoCancel(true)
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetDefaults((int)NotificationDefaults.All);

        notificationManager?.Notify(9999, builder.Build());
    }
}
