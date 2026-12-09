// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.ArchTests/DependencyRulesTests.cs
using System.Reflection;
using ArchitecturePatternsToolkit.Api.Features.Orders;
using Jeninnet.Assertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NetArchTest.Rules;

namespace ArchitecturePatternsToolkit.ArchTests;

/// <summary>
/// Architectural tests verifying the dependency graph matches Clean Architecture rules.
/// These tests run in CI/CD and fail the build if boundaries are violated.
/// </summary>
[TestClass]
public class DependencyRulesTests
{
    private static readonly Assembly DomainAssembly = typeof(ArchitecturePatternsToolkit.Domain.Entities.Order).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder.PlaceOrderUseCase).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(ArchitecturePatternsToolkit.Infrastructure.Persistence.AppDbContext).Assembly;
    private static readonly Assembly ApiAssembly = typeof(OrderEndpoints).Assembly;

    [TestMethod]
    public void Domain_Should_NotReference_Application()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Application")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Domain_Should_NotReference_Infrastructure()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Infrastructure")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Application_Should_NotReference_Infrastructure()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Infrastructure")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Application_Should_Reference_Domain()
    {
        var types = Types.InAssembly(ApplicationAssembly)
            .That()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Domain")
            .GetTypes();

        (types.Any()).Should().BeTrue("Application assembly should contain at least one type that depends on Domain.");
    }

    [TestMethod]
    public void Infrastructure_Should_Reference_Application()
    {
        var types = Types.InAssembly(InfrastructureAssembly)
            .That()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Application")
            .GetTypes();

        (types.Any()).Should().BeTrue("Infrastructure assembly should contain at least one type that depends on Application.");
    }

    [TestMethod]
    public void Infrastructure_Should_Reference_Domain()
    {
        var types = Types.InAssembly(InfrastructureAssembly)
            .That()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Domain")
            .GetTypes();

        (types.Any()).Should().BeTrue("Infrastructure assembly should contain at least one type that depends on Domain.");
    }

    [TestMethod]
    public void Infrastructure_Should_NotReference_Api()
    {
        var result = Types.InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Api")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Domain_Should_NotReference_EntityFrameworkCore()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Application_Should_NotReference_AspNetCore()
    {
        var result = Types.InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOn("Microsoft.AspNetCore")
            .GetResult();

        (result.IsSuccessful).Should().BeTrue();
    }

    [TestMethod]
    public void Api_Should_DependOn_Application()
    {
        var types = Types.InAssembly(ApiAssembly)
            .That()
            .HaveDependencyOn("ArchitecturePatternsToolkit.Application")
            .GetTypes();

        (types.Any()).Should().BeTrue("Api assembly should compose the Application layer.");
    }
}
