using System;
using System.Linq;

namespace Keepus;

internal static class AutoTypeEntryMarker
{
	private const string Tag = "Keepus:Autotype";

	public static bool IsMarked(string? tags)
	{
		return (tags ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Contains(Tag, StringComparer.OrdinalIgnoreCase);
	}

	public static string Update(string? tags, bool isAutoType)
	{
		if (!isAutoType && !IsMarked(tags))
		{
			return tags ?? "";
		}
		string[] existingTags = (tags ?? "")
			.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Where(tag => !string.Equals(tag, Tag, StringComparison.OrdinalIgnoreCase))
			.ToArray();
		if (isAutoType)
		{
			existingTags = existingTags.Append(Tag).ToArray();
		}
		return string.Join(";", existingTags);
	}
}
