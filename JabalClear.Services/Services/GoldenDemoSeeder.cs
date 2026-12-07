using JabalClear.Data.EF;
using JabalClear.Data.Entities;
using JabalClear.Data.Enums;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace JabalClear.Services.Services;

public sealed class GoldenDemoSeeder : IGoldenDemoSeeder
{
    private readonly AppDbContext _db;
    private readonly IDemoPacketGenerator _packetGenerator;

    public GoldenDemoSeeder(AppDbContext db, IDemoPacketGenerator packetGenerator)
    {
        _db = db;
        _packetGenerator = packetGenerator;
    }

    public async Task<ShipmentUploadDto> SeedAsync(CancellationToken cancellationToken = default)
    {
        var packet = _packetGenerator.CreatePacket();
        _db.Shipments.Add(new Shipment
        {
            Id = packet.ShipmentId,
            OriginHub = packet.OriginHub,
            DestinationCountry = packet.DestinationCountry,
            DestinationPort = packet.DestinationPort,
            Incoterms = packet.Incoterms,
            TotalInvoiceValue = packet.TotalInvoiceValue,
            Currency = packet.Currency,
            Status = ShipmentStatus.Ingested,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return packet;
    }
}
