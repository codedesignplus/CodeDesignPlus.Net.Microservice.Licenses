using CodeDesignPlus.Net.Core.Abstractions;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.OpenApi;
using CodeDesignPlus.Net.PubSub.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace CodeDesignPlus.Net.Microservice.Licenses.Rest.Test.OpenApi;

/// <summary>
/// The OpenAPI documents describe what the microservice really sends and receives: the generator of Microsoft reads
/// the types with System.Text.Json, the microservice serializes with Newtonsoft, and a difference would give the
/// clients and the MCP gateway a wrong contract (plan 785).
/// </summary>
public class OpenApiContractTest : ServerBase<Program>, IClassFixture<Server<Program>>
{
    public OpenApiContractTest(Server<Program> server) : base(server)
    {
        server.InMemoryCollection = x =>
        {
            x.Add("Vault:Enable", "false");
            x.Add("Vault:Address", "http://localhost:8200");
            x.Add("Vault:Token", "root");
            x.Add("Solution", "CodeDesignPlus");
            x.Add("AppName", "my-test");
            x.Add("RabbitMQ:UserName", "guest");
            x.Add("RabbitMQ:Password", "guest");
            x.Add("ServiceBus:Enable", "false");
            x.Add("Security:ValidAudiences:0", Guid.NewGuid().ToString());
            x.Add("Security:ValidIssuer", "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0");
        };
        server.ConfigureServices = services => services.AddSingleton<IPubSub, NoBus>();
    }

    private sealed class NoBus : IPubSub
    {
        public Task PublishAsync(IDomainEvent @event, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task PublishAsync(IReadOnlyList<IDomainEvent> @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Theory]
    [InlineData(OpenApiDocuments.Main)]
    [InlineData(OpenApiDocuments.Mcp)]
    public async Task Document_MatchesTheNewtonsoftContract(string document)
    {
        // Act
        var mismatches = await OpenApiContractVerifier.VerifyAsync(this.Services, document);

        // Assert
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
    }

    [Theory]
    [InlineData("openapi/v1.json", "3.1")]
    [InlineData("openapi/mcp.json", "3.0")]
    public async Task Document_IsServedWithItsVersion(string path, string version)
    {
        // Act
        var response = await this.Client.GetAsync(path);
        var json = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith(version, Newtonsoft.Json.Linq.JObject.Parse(json)["openapi"]!.ToString());
    }
}
