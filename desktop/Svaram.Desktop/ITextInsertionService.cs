namespace Svaram.Desktop;

public interface ITextInsertionService
{
    void CaptureTarget();
    Task InsertAsync(string text, CancellationToken cancellationToken = default);
}
