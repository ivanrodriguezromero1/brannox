namespace Brannox.Core.Ports;

public interface IActivityLog
{
    void Record(string activity, params (string Name, object? Value)[] details);
}
