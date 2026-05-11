
using FluentAssertions;
using Moq;
using Xunit;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Services;

namespace MaxInno.BankService.Tests.Services;

public class StatsServiceTests
{
    private readonly Mock<ITransactionRepository> _repoMock = new();
    private readonly StatsService _sut;

    public StatsServiceTests()
    {
        _sut = new StatsService(_repoMock.Object);
    }

    [Fact]
    public async Task GetSummaryAsync_delegates_to_repository()
    {
        var expected = new StatsSummaryDto
        {
            TotalTransactions = 42,
            UniqueCustomers = 10,
            VolumesByCurrency = [new CurrencyVolume { Currency = "USD", TotalAmount = 9999.99m, Count = 42 }],
            CountsByChannel = [new ChannelCount { SourceChannel = "web", Count = 42 }],
            DailyTrend = [new DailyTrend { Date = new DateOnly(2026, 5, 10), Count = 5, TotalAmount = 500m }]
        };
        _repoMock.Setup(repository => repository.GetSummaryAsync(default)).ReturnsAsync(expected);

        StatsSummaryDto result = await _sut.GetSummaryAsync();

        result.TotalTransactions.Should().Be(42);
        result.UniqueCustomers.Should().Be(10);
        result.VolumesByCurrency.Should().HaveCount(1);
        result.VolumesByCurrency[0].Currency.Should().Be("USD");
        result.DailyTrend.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetSummaryAsync_returns_empty_when_no_data()
    {
        _repoMock.Setup(repository => repository.GetSummaryAsync(default)).ReturnsAsync(new StatsSummaryDto());

        StatsSummaryDto result = await _sut.GetSummaryAsync();

        result.TotalTransactions.Should().Be(0);
        result.VolumesByCurrency.Should().BeEmpty();
        result.DailyTrend.Should().BeEmpty();
    }
}
