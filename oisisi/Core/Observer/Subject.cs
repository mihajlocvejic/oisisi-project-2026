using System.Diagnostics;

namespace Core.Observer;

public class Subject
{
    private readonly HashSet<IObserver> _observers = new();

    public void Subscribe(IObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        _observers.Add(observer);
    }

    public void Unsubscribe(IObserver observer) => _observers.Remove(observer);

    public void NotifyObservers()
    {
        foreach (IObserver observer in _observers.ToArray())
        {
            try
            {
                observer.Update();
            }
            catch (Exception error)
            {
                // A failed refresh must not turn a completed write into a failed DAO operation.
                Trace.TraceError("Observer {0} failed: {1}", observer.GetType().Name, error);
            }
        }
    }
}
