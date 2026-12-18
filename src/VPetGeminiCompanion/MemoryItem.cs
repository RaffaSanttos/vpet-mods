using System;

namespace VPetGeminiCompanion;

public class MemoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Fact { get; set; } = "";
    public string Category { get; set; } = "fato"; // "perfil", "preferencia", "rotina", "plano", "emocao", "fato"
    public int Importance { get; set; } = 3; // 1 a 5
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime LastRecalledAt { get; set; } = DateTime.MinValue;
    public int RecallCount { get; set; } = 0;
    public string? FollowUpHint { get; set; } = null;
    public bool IsFollowUpPending { get; set; } = false;
    public int FollowUpRecalledCount { get; set; } = 0;

    public override string ToString() => $"[{Category.ToUpper()}] {Fact} (Imp: {Importance})";
}
