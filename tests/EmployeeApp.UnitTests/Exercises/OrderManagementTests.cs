using EmployeeApp.OrderManagement;

namespace EmployeeApp.UnitTests.Exercises;

public class OrderManagementTests
{
    private static readonly Product Pen = new(1, "Pen", new Money(2m));
    private static readonly Product Desk = new(2, "Desk", new Money(150m));

    private static Order OrderFor(bool loyal, params (Product, int)[] lines)
    {
        var order = new Order(1, new Customer(1, "Asha", loyal));
        foreach (var (p, q) in lines) order.AddLine(p, q);
        return order;
    }

    [Fact] public void Subtotal_SumsLineTotals() => Assert.Equal(new Money(154m), OrderFor(false, (Pen, 2), (Desk, 1)).Subtotal);

    [Fact] public void AddLine_ZeroQuantity_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => OrderFor(false, (Pen, 0)));

    [Fact] public void Lines_CannotBeChangedFromOutside() => Assert.False(OrderFor(false, (Pen, 1)).Lines is List<OrderLine>);

    [Fact]
    public void Place_EmptyOrder_Throws()
    {
        var service = new OrderService(new InMemoryOrderRepository(), new NoDiscount(), new StandardShipping());
        Assert.Throws<InvalidOperationException>(() => service.Place(OrderFor(false)));
    }

    [Fact]
    public void Place_ThenEdit_IsRejected_AndOrderIsSaved()
    {
        var repo = new InMemoryOrderRepository();
        var order = OrderFor(false, (Pen, 1));
        new OrderService(repo, new NoDiscount(), new StandardShipping()).Place(order);

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Same(order, repo.Find(1));
        Assert.Throws<InvalidOperationException>(() => order.AddLine(Desk, 1));
    }

    [Fact] // polymorphism: same call, behaviour chosen by the injected policy
    public void Place_UsesInjectedDiscountPolicy()
    {
        IDiscountPolicy policy = new LoyaltyDiscount(member: new PercentageDiscount(10), guest: new NoDiscount());
        var member = new OrderService(new InMemoryOrderRepository(), policy, new StandardShipping()).Place(OrderFor(true, (Desk, 1)));
        var guest = new OrderService(new InMemoryOrderRepository(), policy, new StandardShipping()).Place(OrderFor(false, (Desk, 1)));

        Assert.Equal(new Money(15m), member.Discount);
        Assert.Equal(Money.Zero, guest.Discount);
        Assert.Equal(new Money(135m), member.Total);   // 150 - 15 + free standard shipping (>= 100)
    }

    [Fact]
    public void Shipping_StandardIsFreeAtThreshold_ExpressNever()
    {
        var order = OrderFor(false, (Desk, 1));
        Assert.Equal(Money.Zero, new StandardShipping().CostFor(order));
        Assert.Equal(new Money(16m), new ExpressShipping().CostFor(order));
        Assert.EndsWith("(next day)", new ExpressShipping().Describe(order));
    }

    [Fact] public void PercentageDiscount_OutOfRange_Throws() => Assert.Throws<ArgumentOutOfRangeException>(() => new PercentageDiscount(101));

    [Fact] public void Money_IsAValueType_WithValueEquality() => Assert.Equal(new Money(5m), new Money(2m) + new Money(3m));
}
