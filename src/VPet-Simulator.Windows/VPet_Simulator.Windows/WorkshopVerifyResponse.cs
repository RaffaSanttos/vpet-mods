using System.Diagnostics.CodeAnalysis;

namespace VPet_Simulator.Windows;

public sealed class WorkshopVerifyResponse
{
	public sealed class WorkshopVerifyDetailsResponse
	{
		public bool ModIdMatched { get; init; }

		public bool ModNameENMatched { get; init; }

		public bool ModNameHansMatched { get; init; }

		public bool? FileHashMatched { get; init; }

		public bool SteamIdMatched { get; init; }
	}

	public bool Ok { get; init; }

	public bool Consistent { get; init; }

	public string CheckedBy { get; init; } = string.Empty;

	public bool Risk { get; init; }

	public string RiskType { get; init; } = string.Empty;

	public string Message { get; init; } = string.Empty;

	public required WorkshopVerifyDetailsResponse Details { get; init; }

	[SetsRequiredMembers]
	public WorkshopVerifyResponse()
	{
		Details = new WorkshopVerifyDetailsResponse();
	}
}
