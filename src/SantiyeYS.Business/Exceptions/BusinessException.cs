namespace SantiyeYS.Business.Exceptions;

/// <summary>
/// İş mantığı ve kural ihlallerinde fırlatılan özel istisna sınıfı.
/// </summary>
public class BusinessException : Exception
{
    public string? ErrorCode { get; }

    public BusinessException(string message) : base(message)
    {
    }

    public BusinessException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    public BusinessException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
