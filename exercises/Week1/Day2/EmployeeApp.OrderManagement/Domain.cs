namespace EmployeeApp.OrderManagement;

/// <summary>Immutable record: equality by value; a catalogue item.</summary>
public sealed record Product(int Id, string Name, Money UnitPrice);

public sealed class Customer
{
    public Customer(int id, string name, bool isLoyaltyMember = false)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Customer name is required.", nameof(name));
        Id = id;
        Name = name;
        IsLoyaltyMember = isLoyaltyMember;
    }

    public int Id { get; }
    public string Name { get; }
    public bool IsLoyaltyMember { get; }
}

public sealed class OrderLine
{
    public OrderLine(Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        Product = product;
        Quantity = quantity;
    }

    public Product Product { get; }
    public int Quantity { get; }
    public Money Total => Product.UnitPrice * Quantity;
}

public enum OrderStatus { Draft, Placed, Shipped }

/// <summary>
/// Aggregate root. Encapsulation: the line list and status are private state, changed only through methods
/// that enforce the rules (cannot edit a placed order, cannot place an empty order).
/// </summary>
public class Order
{
    private readonly List<OrderLine> _lines = new();

    public Order(int id, Customer customer)
    {
        Id = id;
        Customer = customer ?? throw new ArgumentNullException(nameof(customer));
    }

    public int Id { get; }
    public Customer Customer { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    // AsReadOnly() wraps the list so callers cannot cast it back to List<T> and mutate our private state.
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public Money Subtotal => _lines.Aggregate(Money.Zero, (sum, l) => sum + l.Total);

    public void AddLine(Product product, int quantity)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed.");
        _lines.Add(new OrderLine(product, quantity));
    }

    internal void MarkPlaced()
    {
        if (_lines.Count == 0) throw new InvalidOperationException("Cannot place an empty order.");
        Status = OrderStatus.Placed;
    }
}
