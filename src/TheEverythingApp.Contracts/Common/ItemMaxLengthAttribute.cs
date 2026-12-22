using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace TheEverythingApp.Contracts.Common;

// Validates the length of every string in a collection, for example each label of an entry.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter | AttributeTargets.Field)]
public class ItemMaxLengthAttribute : ValidationAttribute
{
	public ItemMaxLengthAttribute(int length)
	{
		Length = length;
	}

	public int Length { get; }

	public override bool IsValid(object? value) =>
		value is not IEnumerable items || items.OfType<string>().All(item => item.Length <= Length);
}
