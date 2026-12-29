using NAudio.Wave;

namespace Brannox.Infrastructure.Audio;

public sealed class Mp3Player
{
    public async Task PlayAsync(byte[] mp3, float volume, CancellationToken cancellation)
    {
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var source = new MemoryStream(mp3);
        using var reader = new Mp3FileReader(source);
        using var output = new WaveOutEvent();
        output.PlaybackStopped += (_, _) => finished.TrySetResult();
        output.Init(reader);
        output.Volume = Math.Clamp(volume, 0f, 1f);
        await using var registration = cancellation.Register(() => output.Stop());
        output.Play();
        await finished.Task;
        cancellation.ThrowIfCancellationRequested();
    }
}
