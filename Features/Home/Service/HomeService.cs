using Payvelion.Features.Home.BusinessRules;
using Payvelion.Features.Home.Contracts.Responses;

namespace Payvelion.Features.Home.Service;

public sealed class HomeService(IHomeBusinessRules homeBusinessRules) : IHomeService
{
    public HomeResponse GetMessage() => new(homeBusinessRules.GetDefaultMessage());
}
