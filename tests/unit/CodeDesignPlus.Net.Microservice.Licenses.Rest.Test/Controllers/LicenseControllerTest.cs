using CodeDesignPlus.Microservice.Api.Dtos;
using System;
using System.Threading;
using System.Threading.Tasks;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.AddModule;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.CreateLicense;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Commands.UpdateLicense;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Queries.GetAllLicense;
using CodeDesignPlus.Net.Microservice.Licenses.Application.License.Queries.GetLicenseById;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.Licenses.Rest.Controllers;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Test.Controllers
{
    public class LicenseControllerTest
    {
        private readonly Mock<IMediator> mediatorMock;
        private readonly Mock<IMapper> mapperMock;
        private readonly LicenseController controller;

        private readonly PriceInput PriceMonthlyDto = new(BillingType.Monthly, BillingModel.FlatRate, new MoneyInput(100m, "USD"), 0m, 19m);


        private readonly PriceInput PriceAnnualyDto = new(BillingType.Annually, BillingModel.FlatRate, new MoneyInput(100m, "USD"), 0m, 19m);

        // Contraparte de lectura: unidad menor y basis points.
        private readonly PriceDto PriceMonthlyRead = new() { BillingType = BillingType.Monthly, BillingModel = BillingModel.FlatRate, BasePrice = 10000, Currency = "USD", DiscountBasisPoints = 0, TaxBasisPoints = 1900, Discount = 0, SubTotal = 10000, Tax = 1900, Total = 11900 };

        private readonly PriceDto PriceAnnualyRead = new() { BillingType = BillingType.Annually, BillingModel = BillingModel.FlatRate, BasePrice = 10000, Currency = "USD", DiscountBasisPoints = 0, TaxBasisPoints = 1900, Discount = 0, SubTotal = 10000, Tax = 1900, Total = 11900 };


        public LicenseControllerTest()
        {
            mediatorMock = new Mock<IMediator>();
            mapperMock = new Mock<IMapper>();
            controller = new LicenseController(mediatorMock.Object, mapperMock.Object);
        }

        [Fact]
        public async Task GetLicenses_ReturnsOkResult()
        {
            // Arrange
            var criteria = new C.Criteria();
            mediatorMock
                .Setup(m => m.Send(It.IsAny<GetAllLicenseQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Pagination<LicenseDto>.Create([], 1, 10, 0));

            // Act
            var result = await controller.GetLicenses(criteria, CancellationToken.None);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.IsType<Pagination<LicenseDto>>(okResult.Value, exactMatch: false);
            mediatorMock.Verify(m => m.Send(It.IsAny<GetAllLicenseQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetLicenseById_ReturnsOkResult()
        {
            // Arrange
            var licenseId = Guid.NewGuid();
            mediatorMock
                .Setup(m => m.Send(It.IsAny<GetLicenseByIdQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new LicenseDto()
                {
                    Id = licenseId,
                    Name = "Test License",
                    Description = "Test Description",
                    Modules = [],
                    Prices = [PriceMonthlyRead, PriceAnnualyRead],
                    Icon = Icon.Create("icon", "#FFFFFF"),
                    TermsOfService = "Test Terms of Service",
                });

            // Act
            var result = await controller.GetLicenseById(licenseId, CancellationToken.None);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.IsType<LicenseDto>(okResult.Value);
            mediatorMock.Verify(m => m.Send(It.IsAny<GetLicenseByIdQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateLicense_ReturnsNoContentResult()
        {
            // Arrange
            var createLicenseDto = new CreateLicenseDto()
            {
                Name = "Test License",
                Description = "Test Description",
                Modules = [],
                Prices = [PriceMonthlyDto, PriceAnnualyDto],
                Icon = Icon.Create("icon", "#FFFFFF"),
                TermsOfService = "Test Terms of Service",
            };
            mapperMock
                .Setup(m => m.Map<CreateLicenseCommand>(It.IsAny<CreateLicenseDto>()))
                .Returns(new CreateLicenseCommand(Guid.NewGuid(), "Test License", "Short Description", "Test Description", [], [PriceAnnualyDto, PriceMonthlyDto], Icon.Create("icon", "#FFFFFF"), "Term of service", [], true, false, false, "Invoice concept", []));

            // Act
            var result = await controller.CreateLicense(createLicenseDto, CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task AddModules_ReturnsNoContentResult()
        {
            // Arrange
            var licenseId = Guid.NewGuid();
            var addModuleDto = new AddModuleDto();
            mapperMock
                .Setup(m => m.Map<AddModuleCommand>(It.IsAny<AddModuleDto>()))
                .Returns(new AddModuleCommand(licenseId, Guid.NewGuid(), "Test Module", "Description"));

            // Act
            var result = await controller.AddModules(licenseId, addModuleDto, CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task UpdateLicense_ReturnsNoContentResult()
        {
            // Arrange
            var licenseId = Guid.NewGuid();
            var updateLicenseDto = new UpdateLicenseDto();
            mapperMock
                .Setup(m => m.Map<UpdateLicenseCommand>(It.IsAny<UpdateLicenseDto>()))
                .Returns(new UpdateLicenseCommand(licenseId, "Test License", "Short Description", "Test Description", [], [PriceAnnualyDto, PriceMonthlyDto], Icon.Create("icon", "#FFFFFF"), "Term of service", [], true, false, false, "Invoice concept", []));

            // Act
            var result = await controller.UpdateLicense(licenseId, updateLicenseDto, CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task DeleteLicense_ReturnsNoContentResult()
        {
            // Arrange
            var licenseId = Guid.NewGuid();

            // Act
            var result = await controller.DeleteLicense(licenseId, CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task RemoveModule_ReturnsNoContentResult()
        {
            // Arrange
            var licenseId = Guid.NewGuid();
            var moduleId = Guid.NewGuid();

            // Act
            var result = await controller.RemoveModule(licenseId, moduleId, CancellationToken.None);

            // Assert
            Assert.IsType<NoContentResult>(result);
        }
    }
}
