using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IDemoPacketGenerator
{
    ShipmentUploadDto CreatePacket(Guid? shipmentId = null);
}
