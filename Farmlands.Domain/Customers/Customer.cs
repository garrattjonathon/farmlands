using Farmlands.Domain.ValueObjects;

namespace Farmlands.Domain.Customers;

public sealed class Customer
{
    public const int MaxNameLength = 100;

    /// <summary>Until sign-in exists, every saved list belongs to this customer.</summary>
    public static readonly CustomerId DefaultId = CustomerId.Create(1);

    private Customer()
    {
    }

    public CustomerId Id { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public static Customer Create(CustomerId id, string name)
    {
        var trimmed = Guard.NotBlank(name, nameof(name));
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"A customer name can be at most {MaxNameLength} characters.", nameof(name));
        }

        return new Customer { Id = id, Name = trimmed };
    }

    public static Customer CreateDefault() => Create(DefaultId, "Bob");
}
