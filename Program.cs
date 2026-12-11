// Topic: Sign PDF pages with barcodes for real-life tasks - parcel tracking, retail product codes, per-page contract
// tracking and warehouse labels. Uses GroupDocs.Signature for .NET with different barcode types, sizes, colours,
// rotation, borders and page selection. All names and numbers in this sample are fictional (GS1 in-store prefix 2).

using System.Drawing;
using GroupDocs.Signature;
using GroupDocs.Signature.Domain;
using GroupDocs.Signature.Options;

namespace Demo.BarcodesOnPdf;

internal static class Program
{
    private const string DocsFolder = "documents";
    private const string ResultFolder = "Result";

    private static readonly Color BrandBlue = Color.FromArgb(31, 78, 121);

    private const string TrackingNumber = "SPX447120938810";
    private const string Sscc = "(00)020012340000004176";
    private const string Ean13 = "200123400002";   // 12 digits, the check digit (4) is added by the library
    private const string UpcA = "20012340005";     // 11 digits, check digit 7 is added
    private const string Itf14 = "1200123400002";  // 13 digits, check digit 1 is added
    private const string ContractId = "CTR-2026-0042";

    private static int Main()
    {
        Directory.CreateDirectory(ResultFolder);
        ApplyLicense();

        string label = Path.Combine(DocsFolder, "shipping-label.pdf");
        string productSheet = Path.Combine(DocsFolder, "product-sheet.pdf");
        string contract = Path.Combine(DocsFolder, "contract.pdf");
        string pickList = Path.Combine(DocsFolder, "pick-list.pdf");

        foreach (string file in new[] { label, productSheet, contract, pickList })
        {
            if (!File.Exists(file))
            {
                Console.Error.WriteLine($"Missing input: {Path.GetFullPath(file)}");
                return 1;
            }
        }

        string signedLabel = Path.Combine(ResultFolder, "shipping-label-with-barcodes.pdf");
        string signedSheet = Path.Combine(ResultFolder, "product-sheet-with-ean-upc.pdf");
        string signedContract = Path.Combine(ResultFolder, "contract-with-page-tracking.pdf");
        string signedPickList = Path.Combine(ResultFolder, "pick-list-with-warehouse-barcodes.pdf");

        Report("Shipping label: Code 128 tracking + GS1-128 SSCC", AddTrackingBarcodesToShippingLabel(label, signedLabel), signedLabel);
        Report("Product sheet: EAN-13 + UPC-A", AddRetailBarcodesToProductSheet(productSheet, signedSheet), signedSheet);
        Report("Contract: Code 39 per page + archive code on last page", AddPageTrackingBarcodes(contract, signedContract), signedContract);
        Report("Pick list: ITF-14, Code 93, rotated order code", AddWarehouseBarcodesToPickList(pickList, signedPickList), signedPickList);

        Console.WriteLine();
        int labelCodes = ReadBarcodes(signedLabel);
        int pageCodes = ReadBarcodes(signedContract);
        int warehouseCodes = ReadBarcodes(signedPickList);

        // Evaluation mode truncates decoded texts and may skip codes, so only check that each file has codes.
        return labelCodes > 0 && pageCodes > 0 && warehouseCodes > 0 ? 0 : 2;
    }

    private static void ApplyLicense()
    {
        // Point this at your .lic file to remove evaluation limits.
        // Get a free temporary licence: https://purchase.groupdocs.com/temporary-license
        const string licensePath = "REPLACE_WITH_YOUR_LICENSE_PATH";
        if (File.Exists(licensePath))
        {
            new License().SetLicense(licensePath);
            Console.WriteLine("[license] applied");
        }
        else
        {
            Console.WriteLine("[license] no licence set - running in evaluation mode");
        }
    }

    private static void Report(string caseName, int count, string output)
    {
        Console.WriteLine($"{caseName}: {count} barcode(s) -> {output}");
    }

    /// <summary>
    /// Adds a large Code 128 tracking barcode and a GS1-128 SSCC barcode to a parcel shipping label.
    /// </summary>
    /// <remarks>
    /// Carriers scan labels from a distance, so both codes are wide and tall, with the human-readable number printed
    /// below the bars (<c>CodeTextAlignment.Below</c>) in a set <see cref="SignatureFont"/>.
    /// The SSCC uses <see cref="BarcodeTypes.GS1Code128"/>; its text is written in the "(AI)value" form, here
    /// application identifier 00.
    /// </remarks>
    private static int AddTrackingBarcodesToShippingLabel(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        var tracking = new BarcodeSignOptions(TrackingNumber, BarcodeTypes.Code128)
        {
            Left = 70,
            Top = 320,
            Width = 455,
            Height = 130,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 14, Bold = true }
        };

        var sscc = new BarcodeSignOptions(Sscc, BarcodeTypes.GS1Code128)
        {
            Left = 70,
            Top = 505,
            Width = 455,
            Height = 125,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 11 }
        };

        var options = new List<SignOptions> { tracking, sscc };
        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds an EAN-13 code for Europe and a UPC-A code for North America to a retail product data sheet.
    /// </summary>
    /// <remarks>
    /// Retail codes have a fixed shape, so each one gets a fixed <c>Width</c>/<c>Height</c> and an exact
    /// <c>Left</c>/<c>Top</c> inside its frame on the sheet. The EAN-13 is printed in the brand colour with
    /// <c>ForeColor</c>; the UPC-A stays black. Only the data digits are passed: the check digit is calculated and printed by the library.
    /// </remarks>
    private static int AddRetailBarcodesToProductSheet(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        var ean = new BarcodeSignOptions(Ean13, BarcodeTypes.EAN13)
        {
            Left = 70,
            Top = 605,
            Width = 185,
            Height = 115,
            ForeColor = BrandBlue,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
        };

        var upc = new BarcodeSignOptions(UpcA, BarcodeTypes.UPCA)
        {
            Left = 318,
            Top = 605,
            Width = 228,
            Height = 115,
            ForeColor = Color.Black,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
        };

        var options = new List<SignOptions> { ean, upc };
        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds a page tracking barcode with its own text to each page of a contract and an archive barcode to the last page.
    /// </summary>
    /// <remarks>
    /// One <see cref="BarcodeSignOptions"/> per page with <c>PageNumber</c> gives every page a different Code 39 text
    /// (contract id plus page number), so a scanned page can be matched back to its document. These small header codes
    /// have no printed text (<c>CodeTextAlignment.None</c>). The archive code uses <see cref="PagesSetup"/> with
    /// <c>LastPage = true</c>, which works for any page count.
    /// </remarks>
    private static int AddPageTrackingBarcodes(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);
        int pageCount = signature.GetDocumentInfo().PageCount;

        var options = new List<SignOptions>();
        for (int page = 1; page <= pageCount; page++)
        {
            options.Add(new BarcodeSignOptions($"{ContractId}-P{page}", BarcodeTypes.Code39)
            {
                PageNumber = page,
                Left = 395,
                Top = 78,
                Width = 160,
                Height = 34,
                CodeTextAlignment = CodeTextAlignment.None
            });
        }

        options.Add(new BarcodeSignOptions($"ARCH-{ContractId}", BarcodeTypes.Code128)
        {
            PagesSetup = new PagesSetup { LastPage = true },
            Left = 40,
            Top = 590,
            Width = 340,
            Height = 70,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
        });

        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Adds warehouse barcodes to a pick list: an ITF-14 case code, a framed Code 93 bin code and an order code
    /// turned 90 degrees along the left margin.
    /// </summary>
    /// <remarks>
    /// ITF-14 is the usual code on outer cartons. The bin code gets a dashed <see cref="Border"/>, a light
    /// <see cref="Background"/> and <c>InnerMargins</c>, so pickers spot it fast. The order code uses
    /// <c>RotationAngle = 90</c> to fit the narrow margin and <c>Transparency</c> so it stays in the background.
    /// </remarks>
    private static int AddWarehouseBarcodesToPickList(string sourcePath, string outputPath)
    {
        using var signature = new Signature(sourcePath);

        // ITF-14 draws a bearer frame; keep it low (measured: 56 is fine, 60 and more turns solid black).
        var caseCode = new BarcodeSignOptions(Itf14, BarcodeTypes.ITF14)
        {
            Left = 130,
            Top = 410,
            Width = 200,
            Height = 56,
            CodeTextAlignment = CodeTextAlignment.None
        };

        var binCode = new BarcodeSignOptions("A-12-03", BarcodeTypes.Code93)
        {
            Left = 100,
            Top = 592,
            Width = 260,
            Height = 76,
            ForeColor = BrandBlue,
            CodeTextAlignment = CodeTextAlignment.Below,
            Font = new SignatureFont { FamilyName = "Arial", Size = 12, Bold = true },
            Border = new Border { Visible = true, Color = BrandBlue, Weight = 1.5, DashStyle = DashStyle.Dash },
            Background = new Background { Color = Color.FromArgb(234, 241, 248) },
            InnerMargins = new Padding(6)
        };

        var orderCode = new BarcodeSignOptions("SO-2026-77104", BarcodeTypes.Code128)
        {
            Left = 10,
            Top = 360,
            Width = 220,
            Height = 46,
            RotationAngle = 90,
            Transparency = 0.25,
            CodeTextAlignment = CodeTextAlignment.None
        };

        var options = new List<SignOptions> { caseCode, binCode, orderCode };
        return signature.Sign(outputPath, options).Succeeded.Count;
    }

    /// <summary>
    /// Finds all barcodes in a signed document and prints the page, type and text of each.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="BarcodeSearchOptions"/> with <c>AllPages</c>. This is how a scanning or archive system can read
    /// the codes back to check a label or sort scanned contract pages. Returns the number of barcodes found.
    /// </remarks>
    private static int ReadBarcodes(string signedPath)
    {
        using var signature = new Signature(signedPath);

        var found = signature.Search<BarcodeSignature>(new BarcodeSearchOptions { AllPages = true });
        Console.WriteLine($"{Path.GetFileName(signedPath)}: {found.Count} barcode(s) found");
        foreach (BarcodeSignature code in found)
        {
            Console.WriteLine($"  page {code.PageNumber}, {code.EncodeType.TypeName}: {code.Text}");
        }

        return found.Count;
    }
}
