namespace JabalClear.Models;

public static class UiText
{
    private static readonly IReadOnlyDictionary<string, string> Arabic = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Shipment Review"] = "مراجعة الشحنة",
        ["New Shipment"] = "شحنة جديدة",
        ["Golden Demo"] = "التجربة الذهبية",
        ["Dashboard"] = "لوحة التحكم",
        ["Details"] = "التفاصيل",
        ["Create"] = "إنشاء",
        ["Run Golden Demo"] = "تشغيل العرض التجريبي الذهبي",
        ["Upload Documents"] = "رفع المستندات",
        ["Shipment Portfolio"] = "محفظة الشحنات",
        ["Pre-Shipment Compliance"] = "امتثال ما قبل الشحن",
        ["Execution Timeline"] = "الخط الزمني للتنفيذ",
        ["Document Reconciliation"] = "مطابقة المستندات",
        ["Dual-Tariff Audit"] = "مراجعة التعرفة المزدوجة",
        ["Supplier Remediation"] = "معالجة المورد",
        ["Approve & Send"] = "اعتماد وإرسال",
        ["Execution History"] = "سجل التنفيذ",
        ["Awaiting Approval"] = "بانتظار الاعتماد",
        ["Critical"] = "حرج",
        ["Warning"] = "تحذير",
        ["Clear"] = "سليم",
        ["No shipments yet"] = "لا توجد شحنات بعد",
        ["Review"] = "مراجعة",
        ["Supplier"] = "المورد",
        ["Route"] = "المسار",
        ["Status"] = "الحالة",
        ["Invoice value"] = "قيمة الفاتورة",
        ["Estimated duty"] = "الرسوم المقدرة",
        ["Total duty"] = "إجمالي الرسوم",
        ["Compliance findings"] = "نتائج الامتثال",
        ["Reconciled items"] = "البنود المطابقة",
        ["Regulatory permits"] = "التصاريح التنظيمية",
        ["Human approval required"] = "اعتماد بشري مطلوب"
    };

    public static string Get(string english, bool isArabic)
        => isArabic && Arabic.TryGetValue(english, out var arabic) ? arabic : english;
}
