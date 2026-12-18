using System.Collections.Generic;

namespace VPet_Simulator.Windows;

public sealed class WorkshopUploadResponse
{
	public sealed class WorkshopConflictResponse
	{
		public required string Type { get; init; }

		public required string Value { get; init; }

		public long WorkshopId { get; init; }

		public long SteamId { get; init; }
	}

	public bool Ok { get; init; }

	public bool CanUpload { get; init; }

	public string Action { get; init; } = string.Empty;

	public long WorkshopId { get; init; }

	public long? SessionId { get; init; }

	public List<WorkshopConflictResponse> Conflicts { get; init; } = new List<WorkshopConflictResponse>();

	public string Message { get; init; } = string.Empty;
}
