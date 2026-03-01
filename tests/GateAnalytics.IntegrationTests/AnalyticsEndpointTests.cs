using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using GateAnalytics.Application.Analytics.Dtos;
using GateAnalytics.Infrastructure.Persistence;
using GateAnalytics.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GateAnalytics.IntegrationTests;

public sealed class DatabaseFixture : IDisposable
{
    public SqliteConnection Connection { get; }

    public DatabaseFixture()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();
    }

    public void Dispose()
    {
        Connection?.Close();
        Connection?.Dispose();
    }
}

public sealed class AnalyticsEndpointTests
    : IClassFixture<CustomWebApplicationFactory>,
        IClassFixture<DatabaseFixture>,
        IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;
    private readonly DatabaseFixture _dbFixture;
    private readonly IServiceScope _scope;

    public AnalyticsEndpointTests(CustomWebApplicationFactory factory, DatabaseFixture dbFixture)
    {
        _factory = factory;
        _dbFixture = dbFixture;

        var webAppFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Remove the existing DbContext registration
                services.RemoveAll<DbContextOptions<GateAnalyticsDbContext>>();
                services.RemoveAll<GateAnalyticsDbContext>();

                // Add DbContext again with the in-memory SQLite connection for testing
                services.AddDbContext<GateAnalyticsDbContext>(options =>
                {
                    options.UseSqlite(_dbFixture.Connection);
                });
            });
        });

        _client = webAppFactory.CreateClient();
        _scope = webAppFactory.Services.CreateScope();

        // Ensure the database is created once
        var db = _scope.ServiceProvider.GetRequiredService<GateAnalyticsDbContext>();
        db.Database.EnsureCreated();
    }

    public async Task InitializeAsync()
    {
        // This runs before each test
        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        // Clean up database between tests
        var db = _scope.ServiceProvider.GetRequiredService<GateAnalyticsDbContext>();
        await db.Database.ExecuteSqlRawAsync("DELETE FROM SensorEvents");
    }

    [Fact]
    public async Task GetAnalytics_WithGateAndTypeFilter_ReturnsAggregatedResults()
    {
        // Arrange
        await SeedTestDataAsync();

        // Act
        var response = await _client.GetAsync("/analytics?gate=Gate%20A&type=enter");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var results = await response.Content.ReadFromJsonAsync<List<GateAnalyticsResultDto>>();

        results.Should().NotBeNull();
        results.Should().HaveCount(1);
        results![0].Gate.Should().Be("Gate A");
        results[0].Type.Should().Be("enter");
        results[0].NumberOfPeople.Should().Be(15); // From test data
    }

    [Fact]
    public async Task GetAnalytics_WithInvalidTimeRange_ReturnsBadRequest()
    {
        // Arrange
        var startTime = "2026-02-28T12:00:00Z";
        var endTime = "2026-02-28T10:00:00Z";

        // Act
        var response = await _client.GetAsync(
            $"/analytics?startTime={startTime}&endTime={endTime}"
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadAsStringAsync();
        problemDetails.Should().Contain("Invalid time range");
        problemDetails.Should().Contain("startTime cannot be greater than endTime");
    }

    [Fact]
    public async Task GetAnalytics_WithInvalidType_ReturnsBadRequest()
    {
        // Arrange & Act
        var response = await _client.GetAsync("/analytics?type=randomInvalidType");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problemDetails = await response.Content.ReadAsStringAsync();
        problemDetails.Should().Contain("Invalid event type");
        problemDetails.Should().Contain("must be either 'enter' or 'leave'");
    }

    [Fact]
    public async Task GetAnalytics_WithNoFilters_ReturnsAllAggregatedResults()
    {
        // Arrange
        await SeedTestDataAsync();

        // Act
        var response = await _client.GetAsync("/analytics");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var results = await response.Content.ReadFromJsonAsync<List<GateAnalyticsResultDto>>();

        results.Should().NotBeNull();
        results.Should().HaveCount(3); // From test data

        var gateAEnter = results!.Single(r => r.Gate == "Gate A" && r.Type == "enter");
        gateAEnter.NumberOfPeople.Should().Be(15);

        var gateALeave = results!.Single(r => r.Gate == "Gate A" && r.Type == "leave");
        gateALeave.NumberOfPeople.Should().Be(2);

        var gateBEnter = results!.Single(r => r.Gate == "Gate B" && r.Type == "enter");
        gateBEnter.NumberOfPeople.Should().Be(7);
    }

    private async Task SeedTestDataAsync()
    {
        var dbContext = _scope.ServiceProvider.GetRequiredService<GateAnalyticsDbContext>();

        var testEvents = new[]
        {
            new SensorEventEntity
            {
                Id = Guid.NewGuid(),
                Gate = "Gate A",
                Type = "enter",
                TimestampUtc = new DateTimeOffset(2026, 2, 28, 9, 0, 0, TimeSpan.Zero),
                NumberOfPeople = 10,
            },
            new SensorEventEntity
            {
                Id = Guid.NewGuid(),
                Gate = "Gate A",
                Type = "enter",
                TimestampUtc = new DateTimeOffset(2026, 2, 28, 10, 30, 0, TimeSpan.Zero),
                NumberOfPeople = 5,
            },
            new SensorEventEntity
            {
                Id = Guid.NewGuid(),
                Gate = "Gate A",
                Type = "leave",
                TimestampUtc = new DateTimeOffset(2026, 2, 28, 11, 0, 0, TimeSpan.Zero),
                NumberOfPeople = 2,
            },
            new SensorEventEntity
            {
                Id = Guid.NewGuid(),
                Gate = "Gate B",
                Type = "enter",
                TimestampUtc = new DateTimeOffset(2026, 2, 28, 12, 0, 0, TimeSpan.Zero),
                NumberOfPeople = 7,
            },
        };

        await dbContext.SensorEvents.AddRangeAsync(testEvents);
        await dbContext.SaveChangesAsync();
    }
}

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // stop background services from running during tests
            var hostedServices = services
                .Where(d => d.ServiceType.Name.Contains("HostedService"))
                .ToList();

            foreach (var service in hostedServices)
            {
                services.Remove(service);
            }
        });
    }
}
