using System;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.gRpc.Clients.Abstractions;
using CodeDesignPlus.Net.Microservice.Licenses.Rest.Test.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.Enums;
using CodeDesignPlus.Net.Microservice.Licenses.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Test.Controllers;


public class LicenseControllerTest : ServerBase<Program>, IClassFixture<Server<Program>>
{
    // 100 USD en unidad mayor -> 10000 centavos. Afirmarlo verifica que el backend convirtio.
    private const long ExpectedBasePriceMinor = 10000;

    private readonly PriceInput PriceMonthlyDto = new(BillingType.Monthly, BillingModel.FlatRate, new MoneyInput(100m, "USD"), 0m, 19m);


    private readonly PriceInput PriceAnnualyDto = new(BillingType.Annually, BillingModel.FlatRate, new MoneyInput(100m, "USD"), 0m, 19m);


    private readonly ModuleDto module = new()
    {
        Id = Guid.NewGuid(),
        Name = "Module Test",
        Description = "Module Test Description"
    };

    public LicenseControllerTest(Server<Program> server) : base(server)
    {
        server.InMemoryCollection = (x) =>
        {
            x.Add("Vault:Enable", "false");
            x.Add("Vault:Address", "http://localhost:8200");
            x.Add("Vault:Token", "root");
            x.Add("Solution", "CodeDesignPlus");
            x.Add("AppName", "my-test");
            x.Add("RabbitMQ:UserName", "guest");
            x.Add("RabbitMQ:Password", "guest");
            x.Add("Security:ValidAudiences:0", Guid.NewGuid().ToString());
            x.Add("ServiceBus:Enable", "false");
            x.Add("RabbitMQ:Enable", "true");
            // The compose broker may still be starting when the first request arrives: retry for up to 50 seconds.
            x.Add("RabbitMQ:MaxRetry", "10");
            x.Add("RabbitMQ:RetryInterval", "5000");
            // SecurityOptions marca ValidIssuer como [Required] y el appsettings del REST lo trae vacio: en
            // el cluster lo inyecta el chart, asi que el host de pruebas tiene que ponerlo el mismo.
            x.Add("Security:ValidIssuer", "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0");
        };

        // Creating or updating a license asks ms-locations for the decimal digits of each price's currency.
        server.ConfigureServices = services => services.Replace(ServiceDescriptor.Singleton<ICurrencyGrpc, FakeCurrencyGrpc>());
    }

    [Fact]
    public async Task GetLicenses_ReturnOk()
    {
        var license = await this.CreateLicenseAsync();

        var response = await this.RequestAsync("http://localhost/api/License", null, HttpMethod.Get);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();

        var pagination = JsonSerializer.Deserialize<Pagination<LicenseDto>>(json);
        var licenses = pagination?.Data;

        Assert.NotNull(licenses);
        Assert.NotEmpty(licenses);
        Assert.Contains(licenses, x =>
            x.Id == license.Id
            && x.Name == license.Name
            && x.Description == license.Description
            && x.Prices.FirstOrDefault(o => o.BillingType == this.PriceMonthlyDto.BillingType && o.Currency == this.PriceMonthlyDto.BasePrice.Currency) != null
            && x.Prices.FirstOrDefault(o => o.BillingType == this.PriceAnnualyDto.BillingType && o.Currency == this.PriceAnnualyDto.BasePrice.Currency) != null
            && x.Icon.Name == "icon"
            && x.TermsOfService == license.TermsOfService
            && x.Modules.Any(y => y.Id == module.Id && y.Name == module.Name)
        );
    }

    [Fact]
    public async Task GetLicenseById_ReturnOk()
    {
        var licenseCreated = await this.CreateLicenseAsync();

        var response = await this.RequestAsync($"http://localhost/api/License/{licenseCreated.Id}", null, HttpMethod.Get);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();

        var license = JsonSerializer.Deserialize<LicenseDto>(json);

        Assert.NotNull(license);
        Assert.Equal(licenseCreated.Id, license.Id);
        Assert.Equal(licenseCreated.Name, license.Name);
        Assert.Equal(licenseCreated.Description, license.Description);
        Assert.Contains(licenseCreated.Modules, x =>
            x.Id == module.Id
            && x.Name == module.Name
        );
    }

    [Fact]
    public async Task CreateLicense_ReturnNoContent()
    {
        var data = new CreateLicenseDto()
        {
            Id = Guid.NewGuid(),
            Name = "License Test",
            Description = "License Test Description",
            ShortDescription = "License Test Short",
            Attributes = new Dictionary<string, string>()
            {
                { "UserLimit", "3" },
                { "InvoiceLimit", "5" }
            },
            Prices =
            [
                PriceMonthlyDto,
                PriceAnnualyDto
            ],
            Icon = Icon.Create("icon", "#FFFFFF"),
            TermsOfService = "Terms of service for License Test",
            InvoiceConcept = "License Test cloud subscription",
            // The public endpoints answer a private or inactive license as not found (pendings/464).
            IsActive = true,
            ShowInLandingPage = true,
            Modules = [module]
        };

        var json = JsonSerializer.Serialize(data);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await this.RequestAsync("http://localhost/api/License", content, HttpMethod.Post);

        var license = await this.GetRecordAsync(data.Id);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Equal(data.Id, license.Id);
        Assert.Equal(data.Name, license.Name);
        Assert.Equal(data.Description, license.Description);
        Assert.Contains(license.Prices, x => x.BasePrice == ExpectedBasePriceMinor && x.BillingType == PriceMonthlyDto.BillingType && x.Currency == PriceMonthlyDto.BasePrice.Currency);
        Assert.Contains(license.Prices, x => x.BasePrice == ExpectedBasePriceMinor && x.BillingType == PriceAnnualyDto.BillingType && x.Currency == PriceAnnualyDto.BasePrice.Currency);
        Assert.Equal(data.Icon, license.Icon);
        Assert.Equal(data.TermsOfService, license.TermsOfService);
        Assert.Contains(data.Modules, x =>
            x.Id == module.Id
            && x.Name == module.Name
        );
    }

    [Fact]
    public async Task AddModules_ReturnNoContent()
    {
        var data = await this.CreateLicenseAsync();

        var moduleNew = new AddModuleDto()
        {
            IdModule = Guid.NewGuid(),
            Name = "Module Test New",
            // Description se volvio obligatoria en el comando despues de escribirse este test.
            Description = "Module Test New Description",
        };

        var json = JsonSerializer.Serialize(moduleNew);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await this.RequestAsync($"http://localhost/api/License/{data.Id}/module", content, HttpMethod.Post);

        var license = await this.GetRecordAsync(data.Id);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Equal(data.Id, license.Id);
        Assert.Equal(data.Name, license.Name);
        Assert.Equal(data.Description, license.Description);

        Assert.Contains(license.Modules, x =>
            x.Id == moduleNew.IdModule
            && x.Name == moduleNew.Name
        );
    }

    [Fact]
    public async Task UpdateLicense_ReturnNoContent()
    {
        var licenseCreated = await this.CreateLicenseAsync();

        var data = new UpdateLicenseDto()
        {
            Id = licenseCreated.Id,
            Name = "License Test Updated",
            Description = "License Test Description Updated",
            ShortDescription = "License Test Short Updated",
            // Prices, Icon y TermsOfService se volvieron obligatorios en el comando despues de escribirse este
            // test, que llevaba desde entonces devolviendo 400 sin que nadie lo mirara.
            Prices =
            [
                PriceMonthlyDto,
                PriceAnnualyDto
            ],
            Icon = Icon.Create("icon-updated", "#000000"),
            TermsOfService = "Terms of service for License Test Updated",
            InvoiceConcept = "License Test Updated cloud subscription",
            // The public endpoints answer a private or inactive license as not found (pendings/464).
            IsActive = true,
            ShowInLandingPage = true,
            Modules = [module]
        };

        var json = JsonSerializer.Serialize(data);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await this.RequestAsync($"http://localhost/api/License/{licenseCreated.Id}", content, HttpMethod.Put);

        var license = await this.GetRecordAsync(data.Id);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Equal(data.Id, license.Id);
        Assert.Equal(data.Name, license.Name);
        Assert.Equal(data.Description, license.Description);
        Assert.Contains(data.Modules, x =>
            x.Id == module.Id
            && x.Name == module.Name
        );
    }

    [Fact]
    public async Task DeleteLicense_ReturnNoContent()
    {
        var licenseCreated = await this.CreateLicenseAsync();

        var response = await this.RequestAsync($"http://localhost/api/License/{licenseCreated.Id}", null, HttpMethod.Delete);

        Assert.NotNull(response);
        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }


    [Fact]
    public async Task RemoveModules_ReturnNoContent()
    {
        var data = await this.CreateLicenseAsync();

        var moduleNew = new AddModuleDto()
        {
            IdModule = Guid.NewGuid(),
            Name = "Module Test New",
            // Description se volvio obligatoria en el comando despues de escribirse este test.
            Description = "Module Test New Description",
        };

        var json = JsonSerializer.Serialize(moduleNew);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await this.RequestAsync($"http://localhost/api/License/{data.Id}/module", content, HttpMethod.Post);

        var responseRemove = await this.RequestAsync($"http://localhost/api/License/{data.Id}/module/{moduleNew.IdModule}", null, HttpMethod.Delete);

        var license = await this.GetRecordAsync(data.Id);

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.NotNull(responseRemove);
        Assert.Equal(HttpStatusCode.NoContent, responseRemove.StatusCode);

        Assert.Equal(data.Id, license.Id);
        Assert.Equal(data.Name, license.Name);
        Assert.Equal(data.Description, license.Description);
        Assert.DoesNotContain(license.Modules, x =>
            x.Id == moduleNew.IdModule
            && x.Name == moduleNew.Name
        );
    }


    private async Task<CreateLicenseDto> CreateLicenseAsync()
    {
        var data = new CreateLicenseDto()
        {
            Id = Guid.NewGuid(),
            Name = "License Test",
            Description = "License Test Description",
            ShortDescription = "License Test Short",
            Attributes = new Dictionary<string, string>()
            {
                { "UserLimit", "3" },
                { "InvoiceLimit", "5" }
            },
            Prices =
            [
                PriceMonthlyDto,
                PriceAnnualyDto
            ],
            Icon = Icon.Create("icon", "#FFFFFF"),
            TermsOfService = "Terms of service for License Test",
            InvoiceConcept = "License Test cloud subscription",
            // The public endpoints answer a private or inactive license as not found (pendings/464).
            IsActive = true,
            ShowInLandingPage = true,
            Modules = [module]
        };

        var json = JsonSerializer.Serialize(data);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        await this.RequestAsync("http://localhost/api/License", content, HttpMethod.Post);

        return data;
    }

    private async Task<LicenseDto> GetRecordAsync(Guid id)
    {
        var response = await this.RequestAsync($"http://localhost/api/License/{id}", null, HttpMethod.Get);

        var json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<LicenseDto>(json)!;
    }

    private async Task<HttpResponseMessage> RequestAsync(string uri, HttpContent? content, HttpMethod method)
    {
        var httpRequestMessage = new HttpRequestMessage()
        {
            RequestUri = new Uri(uri),
            Content = content,
            Method = method
        };
        httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("TestAuth");

        var response = await Client.SendAsync(httpRequestMessage);

        if (!response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadAsStringAsync();
            throw new Exception(data);
        }

        return response;
    }

}
