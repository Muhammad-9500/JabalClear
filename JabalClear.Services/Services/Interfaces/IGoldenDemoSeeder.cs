using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services.Interfaces;

public interface IGoldenDemoSeeder
{
    Task<ShipmentUploadDto> SeedAsync(CancellationToken cancellationToken = default);
}
