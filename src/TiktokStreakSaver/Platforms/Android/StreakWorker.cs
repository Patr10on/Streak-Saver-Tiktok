using Android.Content;
using AndroidX.Work;
using TiktokStreakSaver.Platforms.Android.Services;

namespace TiktokStreakSaver.Platforms.Android;

public class StreakWorker : Worker
{
    public StreakWorker(Context context, WorkerParameters workerParams) : base(context, workerParams)
    {
    }

    public override Result DoWork()
    {
        var intent = new Intent(ApplicationContext, typeof(StreakService));

        if (global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.O)
            ApplicationContext.StartForegroundService(intent);
        else
            ApplicationContext.StartService(intent);

        return Result.InvokeSuccess();
    }
}
