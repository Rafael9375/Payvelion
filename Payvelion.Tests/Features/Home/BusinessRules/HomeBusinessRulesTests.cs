using Payvelion.Features.Home.BusinessRules;

namespace Payvelion.Tests.Features.Home.BusinessRules;

public sealed class HomeBusinessRulesTests
{
    private readonly HomeBusinessRules _businessRules = new();

    [Fact(DisplayName = "[GetDefaultMessage] Deve retornar \"Hello, World!\"")]
    public void GetDefaultMessage_DeveRetornarHelloWorld()
    {
        var message = _businessRules.GetDefaultMessage();

        Assert.Equal("Hello, World!", message);
    }
}
