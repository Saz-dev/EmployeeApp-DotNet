namespace EmployeeApp.OrderManagement;

public sealed record OrderSummary(int OrderId, Money Subtotal, Money Discount, Money Shipping, Money Total);

/// <summary>
/// COMPOSITION over inheritance: OrderService HAS-A discount policy, shipping method and repository, all
/// injected through abstractions, so behaviour changes by swapping parts - no subclassing OrderService.
/// SOLID: S (one job: place orders), O/L/D (new policies need no edits here; depends on abstractions).
/// </summary>
public sealed class OrderService
{
    private readonly IOrderRepository _repository;
    private readonly IDiscountPolicy _discount;
    private readonly ShippingMethod _shipping;

    public OrderService(IOrderRepository repository, IDiscountPolicy discount, ShippingMethod shipping)
    {
        _repository = repository;
        _discount = discount;
        _shipping = shipping;
    }

    public OrderSummary Place(Order order)
    {
        order.MarkPlaced();
        _repository.Save(order);
        var discount = _discount.DiscountFor(order);
        var shipping = _shipping.CostFor(order);
        return new OrderSummary(order.Id, order.Subtotal, discount, shipping, order.Subtotal - discount + shipping);
    }
}
