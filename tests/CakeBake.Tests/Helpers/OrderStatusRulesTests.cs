using CakeBake.Enums;
using CakeBake.Services.Helpers;
using FluentAssertions;

namespace CakeBake.Tests.Helpers;

public class OrderStatusRulesTests
{
    public static TheoryData<OrderStatus, OrderStatus, bool> Transitions => new()
    {
        { OrderStatus.Pending, OrderStatus.Pending, false },
        { OrderStatus.Pending, OrderStatus.Preparing, true },
        { OrderStatus.Pending, OrderStatus.OutForDelivery, false },
        { OrderStatus.Pending, OrderStatus.Delivered, false },
        { OrderStatus.Pending, OrderStatus.Cancelled, true },
        { OrderStatus.Preparing, OrderStatus.Pending, false },
        { OrderStatus.Preparing, OrderStatus.Preparing, false },
        { OrderStatus.Preparing, OrderStatus.OutForDelivery, true },
        { OrderStatus.Preparing, OrderStatus.Delivered, false },
        { OrderStatus.Preparing, OrderStatus.Cancelled, true },
        { OrderStatus.OutForDelivery, OrderStatus.Pending, false },
        { OrderStatus.OutForDelivery, OrderStatus.Preparing, false },
        { OrderStatus.OutForDelivery, OrderStatus.OutForDelivery, false },
        { OrderStatus.OutForDelivery, OrderStatus.Delivered, true },
        { OrderStatus.OutForDelivery, OrderStatus.Cancelled, true },
        { OrderStatus.Delivered, OrderStatus.Pending, false },
        { OrderStatus.Delivered, OrderStatus.Preparing, false },
        { OrderStatus.Delivered, OrderStatus.OutForDelivery, false },
        { OrderStatus.Delivered, OrderStatus.Delivered, false },
        { OrderStatus.Delivered, OrderStatus.Cancelled, false },
        { OrderStatus.Cancelled, OrderStatus.Pending, false },
        { OrderStatus.Cancelled, OrderStatus.Preparing, false },
        { OrderStatus.Cancelled, OrderStatus.OutForDelivery, false },
        { OrderStatus.Cancelled, OrderStatus.Delivered, false },
        { OrderStatus.Cancelled, OrderStatus.Cancelled, false }
    };

    [Theory]
    [MemberData(nameof(Transitions))]
    public void CanTransition_ReturnsExpectedValue_ForEveryStatusPair(OrderStatus from, OrderStatus to, bool expected)
    {
        // Arrange
        // Act
        var actual = OrderStatusRules.CanTransition(from, to);

        // Assert
        actual.Should().Be(expected);
    }

    public static TheoryData<OrderStatus, OrderStatus[]> NextStatuses => new()
    {
        { OrderStatus.Pending, new[] { OrderStatus.Preparing, OrderStatus.Cancelled } },
        { OrderStatus.Preparing, new[] { OrderStatus.OutForDelivery, OrderStatus.Cancelled } },
        { OrderStatus.OutForDelivery, new[] { OrderStatus.Delivered, OrderStatus.Cancelled } },
        { OrderStatus.Delivered, Array.Empty<OrderStatus>() },
        { OrderStatus.Cancelled, Array.Empty<OrderStatus>() }
    };

    [Theory]
    [MemberData(nameof(NextStatuses))]
    public void GetAllowedNext_ReturnsExactStatuses_ForEachCurrentStatus(OrderStatus current, OrderStatus[] expected)
    {
        // Arrange
        // Act
        var actual = OrderStatusRules.GetAllowedNext(current);

        // Assert
        actual.Should().Equal(expected);
    }
}
