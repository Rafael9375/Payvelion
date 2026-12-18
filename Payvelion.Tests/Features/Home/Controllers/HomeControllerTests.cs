using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Payvelion.Features.Home.Contracts.Responses;
using Payvelion.Features.Home.Controllers;
using Payvelion.Features.Home.Service;

namespace Payvelion.Tests.Features.Home.Controllers;

public sealed class HomeControllerTests
{
    private readonly IHomeService _service = Substitute.For<IHomeService>();
    private readonly HomeController _controller;

    public HomeControllerTests()
    {
        _controller = new HomeController(_service);
    }

    [Fact(DisplayName = "[Get] Deve chamar GetMessage da Service uma única vez")]
    public void Get_DeveChamarGetMessageDaServiceUmaVez()
    {
        _service.GetMessage().Returns(new HomeResponse("qualquer mensagem"));

        _controller.Get();

        Assert.Single(
            _service.ReceivedCalls(),
            call => call.GetMethodInfo().Name == nameof(IHomeService.GetMessage));
    }

    [Fact(DisplayName = "[Get] Deve retornar 200 OK com o response obtido da Service")]
    public void Get_DeveRetornarOkComOResponseDaService()
    {
        var expectedResponse = new HomeResponse("qualquer mensagem");
        _service.GetMessage().Returns(expectedResponse);

        var result = _controller.Get();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expectedResponse, okResult.Value);
    }
}
