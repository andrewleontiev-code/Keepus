using System;
using System.Collections.Generic;

namespace Keepus;

public sealed class PasswordAttachment
{
	public string Name { get; set; } = "";
	public byte[] Data { get; set; } = [];
	public bool IsProtected { get; set; } = true;
}

public sealed class PasswordEntry
{
	public string Id { get; set; } = Guid.NewGuid().ToString("N");

	public string KeePassId { get; set; } = "";

	public bool IsAutoType { get; set; }

	public string Name { get; set; } = "";

	public string Username { get; set; } = "";

	public string Website { get; set; } = "";

	public string Password { get; set; } = "";

	public string Notes { get; set; } = "";

	public string Folder { get; set; } = "";

	public DateTime UpdatedAt { get; set; } = DateTime.Now;

	public List<PasswordAttachment> Attachments { get; set; } = new List<PasswordAttachment>();

	public string Initial
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(Name))
			{
				return Name.Trim().Substring(0, 1).ToUpperInvariant();
			}
			return "?";
		}
	}
}
