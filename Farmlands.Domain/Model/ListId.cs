namespace Farmlands.Domain.Model;

public sealed record ListId
{
    private ListId(Guid value) => Value = value;

    public Guid Value { get; }

    public static ListId New() => new(Guid.NewGuid());

    public static ListId Create(Guid value) =>
        value != Guid.Empty ? new ListId(value) : throw new ArgumentException("A list id must not be an empty GUID.", nameof(value));

    public override string ToString() => Value.ToString();
}
