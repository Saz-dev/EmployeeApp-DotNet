namespace EmployeeApp.OrderManagement;

/// <summary>Value type (struct): small, immutable, compared by value, no identity.</summary>
public readonly record struct Money(decimal Amount)
{
    public static Money Zero => new(0m);
    public static Money operator +(Money a, Money b) => new(a.Amount + b.Amount);
    public static Money operator -(Money a, Money b) => new(a.Amount - b.Amount);
    public static Money operator *(Money a, int quantity) => new(a.Amount * quantity);
    public override string ToString() => Amount.ToString("N2");
}
