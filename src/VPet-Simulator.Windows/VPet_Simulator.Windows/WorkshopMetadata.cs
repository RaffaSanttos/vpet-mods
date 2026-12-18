using System.Collections.Generic;

namespace VPet_Simulator.Windows;

internal class WorkshopMetadata
{
	public long SteamId { get; set; }

	public long WorkshopId { get; set; }

	public string ModId { get; set; } = string.Empty;

	public string ModNameEN { get; set; } = string.Empty;

	public string ModNameHans { get; set; } = string.Empty;

	public long FileHash { get; set; }

	public List<string> DllFiles { get; set; } = new List<string>();
}
