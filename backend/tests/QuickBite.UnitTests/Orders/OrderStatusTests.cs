using QuickBite.Domain.Common;
using QuickBite.Domain.Orders;

namespace QuickBite.UnitTests.Orders;

public class OrderStatusTests
{
    private static readonly DateTimeOffset Later = Make.Now.AddMinutes(10);

    private static readonly (OrderStatus From, OrderStatus To)[] AllowedMoves =
    [
        (OrderStatus.Placed, OrderStatus.Preparing),
        (OrderStatus.Preparing, OrderStatus.OutForDelivery),
        (OrderStatus.OutForDelivery, OrderStatus.Delivered)
    ];

    /// <summary>All 25 pairs of statuses, so no combination is left to luck.</summary>
    public static TheoryData<OrderStatus, OrderStatus> EveryPair()
    {
        var pairs = new TheoryData<OrderStatus, OrderStatus>();
        foreach (var from in Enum.GetValues<OrderStatus>())
            foreach (var to in Enum.GetValues<OrderStatus>())
                pairs.Add(from, to);
        return pairs;
    }

    [Theory, MemberData(nameof(EveryPair))]
    public void MoveTo_AllowsOnlyTheNextStep(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);

        if (AllowedMoves.Contains((from, to)))
        {
            order.MoveTo(to, Later);
            Assert.Equal((to, Later), (order.Status, order.StatusChangedAt));
        }
        else
        {
            Assert.Throws<ConflictException>(() => order.MoveTo(to, Later));
            Assert.Equal((from, Make.Now), (order.Status, order.StatusChangedAt));
        }
    }

    [Fact]
    public void Cancel_PlacedOrder_IsAllowed()
    {
        var order = OrderIn(OrderStatus.Placed);

        order.Cancel(" Ordered by mistake ", Later);

        Assert.Equal((OrderStatus.Cancelled, Later), (order.Status, order.StatusChangedAt));
        Assert.Equal(("Ordered by mistake", Later), (order.CancellationReason, order.CancelledAt));
    }

    [Fact]
    public void Cancel_WithoutAReason_IsRefusedAndChangesNothing()
    {
        var order = OrderIn(OrderStatus.Placed);

        Assert.Throws<ArgumentException>(() => order.Cancel("  ", Later));
        Assert.Equal((OrderStatus.Placed, null), (order.Status, order.CancelledAt));
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Cancel_AnyOtherStatus_IsRefusedWithTheReason(OrderStatus status)
    {
        var error = Assert.Throws<ConflictException>(() => OrderIn(status).Cancel("Too slow", Later));

        Assert.Contains($"is {status}", error.Message);
    }

    /// <summary>Walks a new order to a status using only the moves the domain allows.</summary>
    private static Order OrderIn(OrderStatus status)
    {
        var order = Make.Order();
        if (status == OrderStatus.Cancelled)
        {
            order.Cancel("Ordered by mistake", Make.Now);
            return order;
        }
        while (order.Status != status)
            order.MoveTo(order.Status + 1, Make.Now);
        return order;
    }
}
