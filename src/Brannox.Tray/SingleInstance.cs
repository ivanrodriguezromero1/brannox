namespace Brannox.Tray;

public sealed class SingleInstance : IDisposable
{
    private const string InstanceName = @"Local\Brannox.Instance";
    private const string ExitSignalName = @"Local\Brannox.Exit";
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(10);
    private readonly Mutex _instance;
    private readonly EventWaitHandle _exitSignal;
    private RegisteredWaitHandle? _exitWait;

    private SingleInstance(Mutex instance)
    {
        _instance = instance;
        _exitSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ExitSignalName);
    }

    public static SingleInstance? TryAcquire()
    {
        var instance = new Mutex(false, InstanceName);
        if (Acquire(instance, TimeSpan.Zero)) return new SingleInstance(instance);
        instance.Dispose();
        return null;
    }

    public static bool AskRunningInstanceToExit()
    {
        if (!EventWaitHandle.TryOpenExisting(ExitSignalName, out var signal)) return true;
        using (signal) signal.Set();
        using var instance = new Mutex(false, InstanceName);
        if (!Acquire(instance, ExitTimeout)) return false;
        instance.ReleaseMutex();
        return true;
    }

    public void OnExitRequested(Action exit) =>
        _exitWait = ThreadPool.RegisterWaitForSingleObject(_exitSignal, (_, _) => exit(), null, Timeout.Infinite, executeOnlyOnce: true);

    public void Dispose()
    {
        _exitWait?.Unregister(null);
        _exitSignal.Dispose();
        _instance.ReleaseMutex();
        _instance.Dispose();
    }

    private static bool Acquire(Mutex instance, TimeSpan timeout)
    {
        try
        {
            return instance.WaitOne(timeout);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }
}
