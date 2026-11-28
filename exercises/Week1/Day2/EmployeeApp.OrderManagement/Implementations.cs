namespace EmployeeApp.OrderManagement;

public sealed class NoDiscount : IDiscountPolicy
{
    public Money DiscountFor(Order order) => Money.Zero;
}

public sealed class PercentageDiscount : IDiscountPolicy
{
    private readonly decimal _percent;
    public PercentageDiscount(decimal percent)
    {
        if (percent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(percent));
        _percent = percent;
    }
    public Money DiscountFor(Order order) => new(Math.Round(order.Subtotal.Amount * _percent / 100m, 2));
}

/// <summary>Chooses a discount from the customer's state: polymorphism through the interface, not if/else on type.</summary>
public sealed class LoyaltyDiscount : IDiscountPolicy
{
    private readonly IDiscountPolicy _member;
    private readonly IDiscountPolicy _guest;
    public LoyaltyDiscount(IDiscountPolicy member, IDiscountPolicy guest) { _member = member; _guest = guest; }
    public Money DiscountFor(Order order) => (order.Customer.IsLoyaltyMember ? _member : _guest).DiscountFor(order);
}

public sealed class StandardShipping : ShippingMethod
{
    public StandardShipping() : base("Standard") { }
    public override Money CostFor(Order order) => order.Subtotal.Amount >= 100m ? Money.Zero : new Money(5m);
}

public sealed class ExpressShipping : ShippingMethod
{
    public ExpressShipping() : base("Express") { }
    public override Money CostFor(Order order) => new(15m + order.Lines.Sum(l => l.Quantity));
    public override string Describe(Order order) => base.Describe(order) + " (next day)";
}

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<int, Order> _orders = new();
    public void Save(Order order) => _orders[order.Id] = order;
    public Order? Find(int id) => _orders.GetValueOrDefault(id);
    public IReadOnlyList<Order> All() => _orders.Values.OrderBy(o => o.Id).ToList();
}
