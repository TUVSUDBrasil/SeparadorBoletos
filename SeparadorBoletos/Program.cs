using System;
using System.IO;
using System.Text.RegularExpressions;

// PDF texto
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;

// OCR
using Ghostscript.NET.Rasterizer;
using SkiaSharp;
using Tesseract;


class Program
{
    // ===== PASTAS =====
    static string PastaEntrada = @"C:\Automate\Entrada";
    static string PastaBoletos = @"C:\Automate\Saida\Boletos";
    static string PastaNotas = @"C:\Automate\Saida\NotasFiscais";
    static string PastaNaoIdentificado = @"C:\Automate\Saida\NaoIdentificado";

    // ===== TESSERACT =====
    static string TesseractPath = @"C:\Program Files\Tesseract-OCR\tessdata";

    static void Main()
    {
        Directory.CreateDirectory(PastaBoletos);
        Directory.CreateDirectory(PastaNotas);
        Directory.CreateDirectory(PastaNaoIdentificado);

        var arquivos = Directory.GetFiles(PastaEntrada, "*.pdf");

        if (arquivos.Length == 0)
        {
            Console.WriteLine("Nenhum PDF encontrado.");
            Console.ReadKey();
            return;
        }

        foreach (var pdf in arquivos)
        {
            Console.WriteLine($"\n?? Processando: {Path.GetFileName(pdf)}");

            using var reader = new PdfReader(pdf);
            using var pdfDoc = new PdfDocument(reader);

            int totalPaginas = pdfDoc.GetNumberOfPages();

            for (int i = 1; i <= totalPaginas; i++)
            {
                string tempPdf = Path.Combine(
                    Path.GetTempPath(),
                    $"temp_{Guid.NewGuid()}.pdf"
                );

                using (var writer = new PdfWriter(tempPdf))
                using (var novoPdf = new PdfDocument(writer))
                {
                    pdfDoc.CopyPagesTo(i, i, novoPdf);
                }

                // ===== BOLETO (PDF TEXTO) =====
                string textoPdf = PdfTextExtractor.GetTextFromPage(pdfDoc.GetPage(i));
                textoPdf = Regex.Replace(textoPdf, @"\s+", " ");

                var matchBoleto = Regex.Match(
                    textoPdf,
                    @"Nosso\s+Número\s+[\d\.]+\s+0*(\d+)-\d+",
                    RegexOptions.IgnoreCase
                );

                if (matchBoleto.Success)
                {
                    string nossoNumero = matchBoleto.Groups[1].Value;

                    string destino = Path.Combine(
                        PastaBoletos,
                        $"{nossoNumero}_Boleto.pdf"
                    );

                    File.Move(tempPdf, destino, true);
                    Console.WriteLine($"? Boleto identificado: {nossoNumero}");
                    continue;
                }

                // ===== NOTA FISCAL (OCR) =====
                if (i >= 2) // primeira página é capa
                {
                    string imagemTemp = Path.Combine(
                        Path.GetTempPath(),
                        $"{Guid.NewGuid()}.png"
                    );

                    ConverterPdfParaImagem(tempPdf, imagemTemp);

                    string textoOcr = ExecutarOcr(imagemTemp);
                    File.Delete(imagemTemp);

                    textoOcr = Regex.Replace(textoOcr, @"\s+", " ");

                    var matches = Regex.Matches(
                        textoOcr,
                        @"\b(\d{8})\b"
                    );

                    if (matches.Count > 0)
                    {
                        string numeroNota = matches[0].Groups[1].Value;

                        // ?? REMOVE ZEROS À ESQUERDA
                        numeroNota = numeroNota.TrimStart('0');
                        if (string.IsNullOrEmpty(numeroNota))
                            numeroNota = "0";

                        string destino = Path.Combine(
                            PastaNotas,
                            $"{numeroNota}_NotaFiscal.pdf"
                        );

                        File.Move(tempPdf, destino, true);
                        Console.WriteLine($"? Nota Fiscal identificada: {numeroNota}");
                        continue;
                    }
                }

                // ===== NÃO IDENTIFICADO =====
                string naoId = Path.Combine(
                    PastaNaoIdentificado,
                    $"NaoIdentificado_{Path.GetFileNameWithoutExtension(pdf)}_Pagina_{i}.pdf"
                );

                File.Move(tempPdf, naoId, true);
                Console.WriteLine($"? Página {i} não identificada");
            }
        }

        Console.WriteLine("\n? Processamento finalizado.");
        Console.ReadKey();
    }

    // ===== PDF ? IMAGEM =====
    static void ConverterPdfParaImagem(string pdf, string imagem)
    {
        using var rasterizer = new GhostscriptRasterizer();
        rasterizer.Open(pdf);

        using SKBitmap bitmap = rasterizer.GetPage(300, 1);
        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);

        using FileStream stream = File.OpenWrite(imagem);
        data.SaveTo(stream);
    }

    // ===== OCR =====
    static string ExecutarOcr(string imagem)
    {
        using var engine = new TesseractEngine(
            TesseractPath,
            "por",
            EngineMode.Default
        );

        using var img = Pix.LoadFromFile(imagem);
        using var page = engine.Process(img);

        return page.GetText();
    }
}
