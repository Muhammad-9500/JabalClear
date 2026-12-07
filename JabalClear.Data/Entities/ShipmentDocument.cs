using System.Text.Json;
using JabalClear.Data.Enums;

namespace JabalClear.Data.Entities;

public class ShipmentDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ShipmentId { get; set; }
    public DocumentType DocType { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public JsonDocument? Metadata { get; set; }
    public JsonDocument? RawOcrJson { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
}
