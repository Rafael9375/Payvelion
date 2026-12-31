using Microsoft.Extensions.DependencyInjection;
using Payvelion.Features.Home.BusinessRules;
using Payvelion.Features.Home.Service;
using Payvelion.Infrastructure.Correlation;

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

    [Theory(DisplayName = "[AddCorrelation] Deve registrar o contexto do CorrelationId com o ciclo de vida Scoped")]
    [InlineData(typeof(CorrelationContext))]
    [InlineData(typeof(ICorrelationContext))]
    public void AddCorrelation_DeveRegistrarContextoComoScoped(Type serviceType)
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddCorrelation();

        // Assert
        var descriptor = Assert.Single(services, service => service.ServiceType == serviceType);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact(DisplayName = "[AddCorrelation] Deve resolver a mesma instância para a classe concreta e a interface dentro do escopo")]
    public void AddCorrelation_DeveResolverMesmaInstanciaDentroDoEscopo()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddCorrelation();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        // Act
        var concreteContext = scope.ServiceProvider.GetRequiredService<CorrelationContext>();
        var interfaceContext = scope.ServiceProvider.GetRequiredService<ICorrelationContext>();

        // Assert
        Assert.Same(concreteContext, interfaceContext);
    }

    [Fact(DisplayName = "[AddCorrelation] Deve resolver instâncias diferentes em escopos diferentes")]
    public void AddCorrelation_DeveResolverInstanciasDiferentesEmEscoposDiferentes()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddCorrelation();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        // Act
        var firstContext = firstScope.ServiceProvider.GetRequiredService<ICorrelationContext>();
        var secondContext = secondScope.ServiceProvider.GetRequiredService<ICorrelationContext>();

        // Assert
        Assert.NotSame(firstContext, secondContext);
    }
}
