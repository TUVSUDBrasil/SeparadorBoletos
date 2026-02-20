# Separador de Boletos e Notas Fiscais em PDF

Automação desenvolvida em **C# (.NET 8)** para separação e renomeação de Boletos Bancários e Notas Fiscais Eletrônicas (NFS-e) a partir de arquivos PDF, incluindo OCR para documentos escaneados.

## Funcionalidades
- Separação de PDFs multipágina
- Identificação automática de boletos
- OCR para notas fiscais escaneadas
- Renomeação padronizada
- Tratamento de arquivos não identificados

## Tecnologias
- C#
- .NET 8
- iText 7
- Tesseract OCR
- Ghostscript
- SkiaSharp

## Estrutura de Pastas
C:\Automate
├─ Entrada
├─ Saida
│ ├─ Boletos
│ ├─ NotasFiscais
│ └─ NaoIdentificado

## Observações
- Necessário instalar Ghostscript e Tesseract OCR
- Arquivo por.traineddata deve estar presente