using Microsoft.AspNetCore.Mvc;
using Payvelion.Features.Home.Contracts.Responses;
using Payvelion.Features.Home.Service;

namespace Payvelion.Features.Home.Controllers;

[ApiController]
[Route("api/home")]
public sealed class HomeController(IHomeService homeService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HomeResponse>(StatusCodes.Status200OK)]
    public ActionResult<HomeResponse> Get() => Ok(homeService.GetMessage());
}
