namespace DapperMany.Trace.Sample.Models;

/// <summary>Represents a customer record used by the sample application.</summary>
public sealed class Customer
{
    /// <summary>Gets or sets the customer identifier.</summary>
    public int Id { get; set; }
    /// <summary>Gets or sets the customer name.</summary>
    public string Name { get; set; } = "";
}
