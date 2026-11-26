namespace DPBack.Application.Exceptions;

public class OrderAlreadyExistsException:Exception
{
    public OrderAlreadyExistsException():base(){}
    public OrderAlreadyExistsException(string message) : base(message){}
    public OrderAlreadyExistsException(string message, Exception innerException) : base(message, innerException){}
}