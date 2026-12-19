namespace desktop_pos.Services;

public sealed class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }

    public ApiException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}
