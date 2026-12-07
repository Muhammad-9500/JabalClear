using JabalClear.Data.Enums;
using JabalClear.Services.Services.Interfaces;
using JabalClear.Shared.Dtos;

namespace JabalClear.Services.Services;

public sealed class DemoPacketGenerator : IDemoPacketGenerator
{
    public ShipmentUploadDto CreatePacket(Guid? shipmentId = null)
    {
        var id = shipmentId ?? Guid.NewGuid();
        return new ShipmentUploadDto(
            id,
            "Jebel Ali Free Zone, Dubai",
            "Nigeria",
            "Apapa Port",
            "FOB",
            28500m,
            "AED",
            [
                new ShipmentDocumentUploadDto(
                    DocumentType.Invoice,
                    $"demo://{id}/commercial-invoice.txt",
                    new Dictionary<string, object?>
                    {
                        ["document_role"] = "commercial_invoice",
                        ["supplier_trn"] = "100345678900003",
                        ["supplier_email"] = "export@dubaisolar.example"
                    },
                    "commercial-invoice-demo.txt",
                    "text/plain",
                    null,
                    $"Supplier TRN: 100345678900003\nInvoice No: DUB-NG-2026-0042\nCurrency: AED\nTotal Value: 28500\nIncoterms: FOB\n\nDescription | Qty | NetKg | GrossKg | Value | Cartons\nSolar inverter 5kW hybrid | qty: 10 | net: 220 | gross: 250 | value: 12000 | cartons: 500\nAssorted Phone & Solar Accessories | qty: 100 | net: 80 | gross: 95 | value: 4500 | cartons: 20"),
                new ShipmentDocumentUploadDto(
                    DocumentType.PackingList,
                    $"demo://{id}/packing-list.txt",
                    new Dictionary<string, object?>
                    {
                        ["document_role"] = "packing_list",
                        ["supplier_email"] = "export@dubaisolar.example"
                    },
                    "packing-list-demo.txt",
                    "text/plain",
                    null,
                    $"Supplier TRN: 100345678900003\nInvoice No: DUB-NG-2026-0042\nCurrency: AED\nIncoterms: FOB\n\nDescription | Qty | NetKg | GrossKg | Value | Cartons\nSolar inverter 5kW hybrid | qty: 10 | net: 220 | gross: 245 | value: 12000 | cartons: 480\nAssorted Phone & Solar Accessories | qty: 100 | net: 80 | gross: 95 | value: 4500 | cartons: 20")
            ],
            "Dubai Solar & Electronics Trading LLC",
            "export@dubaisolar.example",
            "+971501234567");
    }
}
