using NSubstitute;
using Payvelion.Features.Home.BusinessRules;
using Payvelion.Features.Home.Service;

namespace Payvelion.Tests.Features.Home.Service;

public sealed class HomeServiceTests
{
    private readonly IHomeBusinessRules _businessRules = Substitute.For<IHomeBusinessRules>();
    private readonly HomeService _service;

    public HomeServiceTests()
    {
        _service = new HomeService(_businessRules);
    }

    [Fact(DisplayName = "[GetMessage] Deve chamar GetDefaultMessage da BusinessRules uma única vez")]
    public void GetMessage_DeveChamarGetDefaultMessageDaBusinessRulesUmaVez()
    {
        _businessRules.GetDefaultMessage().Returns("qualquer mensagem");

        _service.GetMessage();

        Assert.Single(
            _businessRules.ReceivedCalls(),
            call => call.GetMethodInfo().Name == nameof(IHomeBusinessRules.GetDefaultMessage));
    }

    [Fact(DisplayName = "[GetMessage] Deve retornar no response a mensagem obtida da BusinessRules")]
    public void GetMessage_DeveRetornarAMensagemDaBusinessRulesNoResponse()
    {
        _businessRules.GetDefaultMessage().Returns("mensagem da regra de negócio");

        var response = _service.GetMessage();

        Assert.Equal("mensagem da regra de negócio", response.Message);
    }
}
