namespace Payvelion.Features.Home.BusinessRules;

public sealed class HomeBusinessRules : IHomeBusinessRules
{
    public const string DefaultMessage = "Hello, World!";

    public string GetDefaultMessage() => DefaultMessage;
}
