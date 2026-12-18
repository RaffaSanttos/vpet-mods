using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VPet_Simulator.Windows;

public sealed class UploadWorkshopRequest
{
	public int Version { get; init; }

	public string CheckKey { get; init; } = string.Empty;

	public long SteamId { get; init; }

	public long WorkshopId { get; init; }

	[Required]
	[MaxLength(256)]
	public required string ModId { get; init; }

	[MaxLength(256)]
	public string? ModNameEN { get; init; }

	[MaxLength(256)]
	public string? ModNameHans { get; init; }

	public long FileHash { get; init; }

	public List<string> DllFiles { get; init; } = new List<string>();
}
