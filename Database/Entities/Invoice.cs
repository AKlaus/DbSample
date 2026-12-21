using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable ClassWithVirtualMembersNeverInherited.Global
#pragma warning disable CS8618

namespace AK.DbSample.Database.Entities;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
public class Invoice
{
	/// <summary> Keep it equal to the size in the column type </summary>
	public const int NumberMaxLength = 100;

	[Key, Column(TypeName = "nvarchar(100)")]
	public string Number { get; set; }

	public long ClientId { get; set; }
	[Column(TypeName = "date")]
	public DateOnly Date { get; set; }
	
	/// <summary> The largest value the column type holds </summary>
	public const decimal MaxAmount = 9_999_999_999_999_999.99m;

	[Column(TypeName = "decimal(18,2)")]
	public decimal Amount { get; set; }
	
	public virtual Client Client { get; set; }
}