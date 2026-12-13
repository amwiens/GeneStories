namespace GeneStories.Services;

public enum ToastKind
{
    Info,
    Success,
    Warning,
    Error,
}

public sealed record ToastMessage(string Message, string? Detail, ToastKind Kind, DateTime CreatedUtc);

public sealed class ToastService
{
    public event Action<ToastMessage>? Shown;

    public void Show(string message, string? detail = null, ToastKind kind = ToastKind.Info)
    {
        Shown?.Invoke(new ToastMessage(message, detail, kind, DateTime.UtcNow));
    }

    public void Success(string message, string? detail = null) => Show(message, detail, ToastKind.Success);

    public void Error(string message, string? detail = null) => Show(message, detail, ToastKind.Error);
}
