# Barcodes on Shipping, Retail and Warehouse PDFs in .NET

[![Product Page](https://img.shields.io/badge/Product%20Page-2865E0?style=for-the-badge&logo=appveyor&logoColor=white)](https://products.groupdocs.com/signature/net/)
[![Docs](https://img.shields.io/badge/Docs-2865E0?style=for-the-badge&logo=Hugo&logoColor=white)](https://docs.groupdocs.com/signature/net/)
[![Blog](https://img.shields.io/badge/Blog-2865E0?style=for-the-badge&logo=WordPress&logoColor=white)](https://blog.groupdocs.com/categories/groupdocs.signature-product-family/)
[![Free Support](https://img.shields.io/badge/Free%20Support-2865E0?style=for-the-badge&logo=Discourse&logoColor=white)](https://forum.groupdocs.com/c/signature/13)
[![Temporary License](https://img.shields.io/badge/Temporary%20License-2865E0?style=for-the-badge&logo=rocket&logoColor=white)](https://purchase.groupdocs.com/temp-license/100124)

## About This Repository

Barcode signing is a GroupDocs.Signature capability for .NET that draws a linear barcode of a
chosen symbology onto a page of an existing document, with the human-readable text, colours and
frame you ask for. This repository applies it to four documents that move physical goods and
paper: a parcel shipping label, a retail product data sheet, a multi-page contract and a
warehouse pick list.

Seven symbologies appear across the four documents - Code 128, GS1-128, EAN-13, UPC-A, Code 39,
Code 93 and ITF-14 - because the symbology is dictated by whoever scans the code, not by
preference. The run finishes by reading every code back out of the signed files, printing page,
type and text for each.

Everything was run with GroupDocs.Signature 26.12.0 on .NET 10. All tracking numbers, article
numbers and contract ids in the inputs are fictional.

## The Challenge

A barcode on a label has to satisfy a scanner that somebody else owns. A carrier expects Code 128
for a tracking number and GS1-128 for an SSCC written in the `(AI)value` form. A retailer expects
EAN-13 in Europe and UPC-A in North America, each with a correct check digit. A warehouse expects
ITF-14 on an outer carton. Get the symbology or the digits wrong and the document looks finished
while the scan fails at the far end, which is the worst kind of defect: silent, and discovered by
somebody else.

The second difficulty is placement across pages. A contract needs a different code on every page
so a scanned stack can be sorted back into documents, plus one archive code on the last page
whatever the page count turns out to be.

### What This Repository Shows

How to pick the symbology per scanner, let the library compute check digits, print or suppress
the human-readable text, style a code so a picker spots it, rotate one into a narrow margin,
address pages individually and by rule, and read everything back.

## Prerequisites

- .NET 10 SDK; the project is a console application
- GroupDocs.Signature 26.12.0 from NuGet
- The font Arial, used for the printed code text; on a bare Linux image install it first
- Optional licence: without one, evaluation mode accepts documents of up to 2 pages, which is
  enough for every input here except the contract

## Repository Structure

```
pdf-barcodes-shipping-retail-warehouse-dotnet/
|
├── Program.cs                      five methods: four documents plus a reader
├── BarcodesOnPdf.csproj            net10.0, GroupDocs.Signature 26.12.0
└── documents/
    ├── shipping-label.pdf          parcel label with space for two wide codes
    ├── product-sheet.pdf           retail sheet with two framed areas
    ├── contract.pdf                multi-page agreement
    └── pick-list.pdf               warehouse pick list
```

Running the project writes four signed files into `Result/`, which is gitignored because it is
regenerated on every run.

## Code Examples

### A tracking code and an SSCC on a shipping label

```csharp
var tracking = new BarcodeSignOptions(TrackingNumber, BarcodeTypes.Code128)
{
    Left = 70, Top = 320, Width = 455, Height = 130,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 14, Bold = true }
};

var sscc = new BarcodeSignOptions(Sscc, BarcodeTypes.GS1Code128)
{
    Left = 70, Top = 505, Width = 455, Height = 125,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 11 }
};

return signature.Sign(outputPath, new List<SignOptions> { tracking, sscc }).Succeeded.Count;
```

Carrier labels are scanned from a distance, so both codes are wide and tall and both print the
number below the bars through `CodeTextAlignment.Below` with an explicit `SignatureFont`. The
SSCC uses `BarcodeTypes.GS1Code128` and its text is written in the `(AI)value` form, here
application identifier 00: `(00)020012340000004176`.

### Retail codes with computed check digits

```csharp
var ean = new BarcodeSignOptions(Ean13, BarcodeTypes.EAN13)
{
    Left = 70, Top = 605, Width = 185, Height = 115,
    ForeColor = BrandBlue,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
};

var upc = new BarcodeSignOptions(UpcA, BarcodeTypes.UPCA)
{
    Left = 318, Top = 605, Width = 228, Height = 115,
    ForeColor = Color.Black,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
};
```

Only the data digits are passed: 12 for EAN-13 and 11 for UPC-A. The library calculates the check
digit and prints it with the rest, so there is no modulo arithmetic to get wrong. Retail codes
have a fixed shape, which is why both get exact sizes and coordinates inside their frames on the
sheet rather than alignment.

### A code per page, and one on the last page

```csharp
int pageCount = signature.GetDocumentInfo().PageCount;

var options = new List<SignOptions>();
for (int page = 1; page <= pageCount; page++)
{
    options.Add(new BarcodeSignOptions($"{ContractId}-P{page}", BarcodeTypes.Code39)
    {
        PageNumber = page,
        Left = 395, Top = 78, Width = 160, Height = 34,
        CodeTextAlignment = CodeTextAlignment.None
    });
}

options.Add(new BarcodeSignOptions($"ARCH-{ContractId}", BarcodeTypes.Code128)
{
    PagesSetup = new PagesSetup { LastPage = true },
    Left = 40, Top = 590, Width = 340, Height = 70,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 12 }
});
```

Each page gets its own text, contract id plus page number, so a page that comes back from a
scanner can be matched to its document and its position. `GetDocumentInfo().PageCount` drives
the loop, and the header codes print no text at all with `CodeTextAlignment.None` because they
are small and the text would not be read anyway. The archive code uses
`PagesSetup { LastPage = true }`, which lands correctly whatever the page count is.

### Warehouse codes, including a rotated one

```csharp
// ITF-14 draws a bearer frame; keep the height low.
var caseCode = new BarcodeSignOptions(Itf14, BarcodeTypes.ITF14)
{
    Left = 130, Top = 410, Width = 200, Height = 56,
    CodeTextAlignment = CodeTextAlignment.None
};

var binCode = new BarcodeSignOptions("A-12-03", BarcodeTypes.Code93)
{
    Left = 100, Top = 592, Width = 260, Height = 76,
    ForeColor = BrandBlue,
    CodeTextAlignment = CodeTextAlignment.Below,
    Font = new SignatureFont { FamilyName = "Arial", Size = 12, Bold = true },
    Border = new Border
    {
        Visible = true, Color = BrandBlue, Weight = 1.5, DashStyle = DashStyle.Dash
    },
    Background = new Background { Color = Color.FromArgb(234, 241, 248) },
    InnerMargins = new Padding(6)
};
```

The third code on the list has to fit a margin rather than a box, so it is turned on its side:

```csharp
var orderCode = new BarcodeSignOptions("SO-2026-77104", BarcodeTypes.Code128)
{
    Left = 10, Top = 360, Width = 220, Height = 46,
    RotationAngle = 90,
    Transparency = 0.25,
    CodeTextAlignment = CodeTextAlignment.None
};
```

One measured detail is worth repeating, because it is the kind of thing nobody expects: ITF-14
draws a bearer frame around the bars, and at a height of 60 points or more the frame fills in and
the code renders as a solid black block. A height of 56 is fine. The bin code is the opposite
problem - it has to be found fast by a human, so it gets a dashed border, a light background and
an inner margin. The order code is rotated 90 degrees into the narrow left margin and dimmed with
`Transparency` so it stays in the background.

### Reading the codes back

```csharp
var found = signature.Search<BarcodeSignature>(new BarcodeSearchOptions { AllPages = true });
Console.WriteLine($"{Path.GetFileName(signedPath)}: {found.Count} barcode(s) found");
foreach (BarcodeSignature code in found)
{
    Console.WriteLine($"  page {code.PageNumber}, {code.EncodeType.TypeName}: {code.Text}");
}
```

`EncodeType.TypeName` names the symbology that was detected, and `Text` is the data as it was
passed in. For EAN-13, UPC-A and ITF-14 that means without the check digit: the library computes
it and prints it in the readable line under the bars, but the search gives back the digits you
supplied. An archive or receiving system needs both values, because the right digits encoded as
the wrong symbology are still rejected at the far end.

I would run this reader over one document from every batch rather than treating it as a test
step. It is the only part of the job that reports what a scanner will see, and the defects it
catches - a wrong symbology, a check digit that never got added - are invisible on the page.

## What goes wrong most often with barcodes on documents?

Height and quiet zone, before anything to do with the data. ITF-14 above 56 points fills its
bearer frame and prints as a black block; a styled code without `InnerMargins` loses the clear
band a scanner needs; a code squeezed below its symbology's minimum width scans from a screen and
fails from paper. Check the printed page, not the PDF viewer.

## Related Topics to Explore

For more about barcodes with GroupDocs.Signature for .NET:

* **Which Barcode Type for Which Job: Four Documents Compared** - the same build with the
  symbology choices explained:
  [Read the article](https://blog.groupdocs.com/signature/barcodes-on-pdf-shipping-retail-warehouse-net/)

* **Barcodes on Shipping, Retail and Warehouse PDFs: Method Comparison** - five methods with a
  decision matrix:
  [Read the article](https://docs.groupdocs.com/signature/net/use-cases/barcodes-on-pdf-shipping-retail-warehouse/)

* **eSign a Document with a Barcode Signature in .NET** - the full `BarcodeSignOptions` surface:
  [Read the article](https://docs.groupdocs.com/signature/net/esign-document-with-barcode-signature/)

* **Search for Barcode e-Signatures** - reading codes out of a finished document:
  [Read the article](https://docs.groupdocs.com/signature/net/search-for-barcode-e-signatures/)

* **Advanced Search for Barcode Signatures** - page selection, text matching and symbology
  filters:
  [Read the article](https://docs.groupdocs.com/signature/net/advanced-search-for-barcode-signatures/)

* **Delete Barcode Signatures from Documents** - removing a code you added:
  [Read the article](https://docs.groupdocs.com/signature/net/delete-barcode-signatures-from-documents/)

## Keywords

`barcode pdf`, `barcode c#`, `groupdocs signature`, `code 128`, `gs1-128`, `sscc`, `ean-13`,
`upc-a`, `itf-14`, `code 39`, `code 93`, `check digit`, `shipping label barcode`, `retail
barcode`, `warehouse barcode`, `page tracking barcode`, `pagessetup`, `barcode search`,
`codetextalignment`, `dotnet pdf barcode`

## Support

For technical support, visit:
- [Free Support Forum](https://forum.groupdocs.com/c/signature/13)
- [Product Documentation](https://docs.groupdocs.com/signature/net/)
- [API Reference](https://reference.groupdocs.com/signature/net/)
- [Get Temporary License](https://purchase.groupdocs.com/temp-license/100124)
