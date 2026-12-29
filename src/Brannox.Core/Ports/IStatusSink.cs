namespace Brannox.Core.Ports;

public enum AssistantStatus
{
    Off,
    Listening,
    Thinking,
    Speaking,
    Error,
}

public interface IStatusSink
{
    void Report(AssistantStatus status, string? detail = null);
}
