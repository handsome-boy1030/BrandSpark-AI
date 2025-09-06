namespace MyAiChatApp.Common.Exceptions;

//密码异常
public class InvalidPasswordException : Exception
{
    public InvalidPasswordException(string message) : base(message) { }
}