

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Queries.GetAllLicense;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Application.Test.License.Queries.GetAllLicense;

public class GetAAllLicenseQueryHandlerTest
{
    private readonly Mock<ILicenseRepository> repositoryMock;
    private readonly Mock<IMapper> mapperMock;
    private readonly GetAllLicenseQueryHandler handler;

    private readonly Price PriceMonthly = Price.Create(BillingType.Monthly, Money.FromDecimal(100, "USD", 2), BillingModel.FlatRate, 0, TaxTreatment.Taxed, 1900, null);
    private readonly Price PriceAnnualy = Price.Create(BillingType.Annually, Money.FromDecimal(100, "USD", 2), BillingModel.FlatRate, 0, TaxTreatment.Taxed, 1900, null);


    private readonly PriceDto PriceMonthlyDto = new()
    {
        BasePrice = 10000,
        BillingModel = BillingModel.FlatRate,
        BillingType = BillingType.Monthly,
        Currency = "USD",
        DiscountBasisPoints = 0,
        TaxBasisPoints = 1900,
        Discount = 0,
        SubTotal = 10000,
        Tax = 1900,
        Total = 11900
    };


    private readonly PriceDto PriceAnnualyDto = new()
    {
        BasePrice = 10000,
        BillingModel = BillingModel.FlatRate,
        BillingType = BillingType.Annually,
        Currency = "USD",
        DiscountBasisPoints = 0,
        TaxBasisPoints = 1900,
        Discount = 0,
        SubTotal = 10000,
        Tax = 1900,
        Total = 11900
    };

    public GetAAllLicenseQueryHandlerTest()
    {
        repositoryMock = new Mock<ILicenseRepository>();
        mapperMock = new Mock<IMapper>();
        handler = new GetAllLicenseQueryHandler(repositoryMock.Object, Mock.Of<IOrderRepository>(), mapperMock.Object);
    }

    [Fact]
    public async Task Handle_RequestIsNull_ThrowsCodeDesignPlusException()
    {
        // Arrange
        GetAllLicenseQuery request = null!;
        var cancellationToken = CancellationToken.None;

        // Act & Assert
        var exception = await Assert.ThrowsAsync<CodeDesignPlusException>(async () => await handler.Handle(request, cancellationToken));

        Assert.Equal(Errors.InvalidRequest.GetCode(), exception.Code);
        Assert.Equal(Errors.InvalidRequest.GetMessage(), exception.Message);
        Assert.Equal(Layer.Application, exception.Layer);
    }

    [Fact]
    public async Task Handle_ValidRequest_ReturnsLicenseDtoList()
    {
        // Arrange
        var request = new GetAllLicenseQuery(null!, false);
        var cancellationToken = CancellationToken.None;
        var license = LicenseAggregate.Create(Guid.NewGuid(), "Test License", "Short Description", "Test Description", [], [PriceMonthly, PriceAnnualy], Icon.Create("icon", "#FFFFFF"), "Test Terms of Service", [], true, false, false, "Invoice concept", [], Guid.NewGuid());
        var licenseDto = new LicenseDto()
        {
            Id = license.Id,
            Name = license.Name,
            Description = license.Description,
            Modules = [.. license.Modules.Select(module => new ModuleDto() { Id = module.Id, Name = module.Name, Description = module.Description })],
            Prices = [PriceMonthlyDto, PriceAnnualyDto],
            TermsOfService = license.TermsOfService,
            IsActive = license.IsActive,
        };
        var licenses = new List<LicenseAggregate> { license };
        var licenseDtos = new List<LicenseDto> { licenseDto };
        var pagination = Pagination<LicenseAggregate>.Create(licenses, 1, 10, 0);

        repositoryMock
            .Setup(repo => repo.MatchingAsync<LicenseAggregate>(request.Criteria, cancellationToken))
            .ReturnsAsync(pagination);
        mapperMock
            .Setup(mapper => mapper.Map<LicenseDto>(It.IsAny<LicenseAggregate>()))
            .Returns(licenseDto);

        // Act
        var result = await handler.Handle(request, cancellationToken);

        // Assert
        Assert.Single(result.Data);
        Assert.Equal(1, result.TotalCount);
    }
}