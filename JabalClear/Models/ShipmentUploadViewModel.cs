using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace JabalClear.Models;

public sealed class ShipmentUploadViewModel
{
    [Required, Display(Name = "Origin hub")]
    public string OriginHub { get; set; } = "Jebel Ali Free Zone, Dubai";

    [Required, Display(Name = "Destination country")]
    public string DestinationCountry { get; set; } = "Nigeria";

    [Required, Display(Name = "Destination port")]
    public string DestinationPort { get; set; } = "Apapa Port";

    [Required]
    public string Incoterms { get; set; } = "FOB";

    [Range(typeof(decimal), "0.01", "999999999999")]
    [Display(Name = "Invoice value")]
    public decimal TotalInvoiceValue { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "AED";

    [Display(Name = "Supplier name")]
    public string? SupplierName { get; set; }

    [EmailAddress, Display(Name = "Supplier email")]
    public string? SupplierEmail { get; set; }

    [Display(Name = "Supplier phone")]
    public string? SupplierPhone { get; set; }

    [Required, Display(Name = "Commercial invoice")]
    public IFormFile? InvoiceFile { get; set; }

    [Required, Display(Name = "Packing list")]
    public IFormFile? PackingListFile { get; set; }
}
