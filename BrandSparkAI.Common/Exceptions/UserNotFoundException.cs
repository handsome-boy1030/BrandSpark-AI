namespace MyAiChatApp.Common.Exceptions;

//用户异常
public class UserNotFoundException : Exception
{
    public UserNotFoundException(string message) : base(message) { }
}


