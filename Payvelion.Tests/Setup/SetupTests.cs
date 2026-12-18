using Microsoft.Extensions.DependencyInjection;
using Payvelion.Features.Home.BusinessRules;
using Payvelion.Features.Home.Service;

namespace Payvelion.Tests.Setup;

public sealed class SetupTests
{
    [Theory(DisplayName = "[AddFeatures] Deve registrar a implementação correta para cada interface dos serviços")]
    [InlineData(typeof(IHomeBusinessRules), typeof(HomeBusinessRules))]
    [InlineData(typeof(IHomeService), typeof(HomeService))]
    public void AddFeatures_DeveRegistrarAsDependenciasDosServicos(Type serviceType, Type implementationType)
    {
        var services = new ServiceCollection();

        services.AddFeatures();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        using var scope = provider.CreateScope();
        var instance = scope.ServiceProvider.GetRequiredService(serviceType);

        Assert.IsType(implementationType, instance);
    }
}
