namespace EmployeeApp.OrderManagement;

/// <summary>Interface = a CAPABILITY contract with no shared state. Many unrelated types can implement it.</summary>
public interface IDiscountPolicy
{
    Money DiscountFor(Order order);
}

public interface IOrderRepository
{
    void Save(Order order);
    Order? Find(int id);
    IReadOnlyList<Order> All();
}

/// <summary>Abstract class = a shared BASE with common state/behaviour and abstract parts subclasses must fill in.</summary>
public abstract class ShippingMethod
{
    protected ShippingMethod(string name) => Name = name;
    public string Name { get; }
    public abstract Money CostFor(Order order);                       // each subclass decides
    public virtual string Describe(Order order) => $"{Name}: {CostFor(order)}"; // shared default, may be overridden
}
