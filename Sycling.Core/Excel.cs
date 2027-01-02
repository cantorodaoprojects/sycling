using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Sycling.Core;

/// <summary>Una pestana: la primera fila es la cabecera. Celdas de texto, numero o TimeSpan.</summary>
public sealed record Hoja(string Nombre, IReadOnlyList<object[]> Filas);

/// <summary>
/// Escribe un .xlsx con varias pestanas. Un xlsx es un zip con unos pocos XML, asi
/// que no hace falta ninguna libreria.
/// </summary>
public static class Excel
{
    private const string Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static void Escribir(Stream destino, IReadOnlyList<Hoja> hojas)
    {
        using var zip = new ZipArchive(destino, ZipArchiveMode.Create, leaveOpen: true);
        void Parte(string ruta, string xml)
        {
            using var escritor = new StreamWriter(zip.CreateEntry(ruta).Open(), new UTF8Encoding(false));
            escritor.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
        }
        string Cada(Func<Hoja, int, string> texto) => string.Concat(hojas.Select((h, i) => texto(h, i + 1)));
        const string Tipo = "application/vnd.openxmlformats-officedocument.spreadsheetml";

        Parte("[Content_Types].xml",
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            $"<Override PartName=\"/xl/workbook.xml\" ContentType=\"{Tipo}.sheet.main+xml\"/>" +
            $"<Override PartName=\"/xl/styles.xml\" ContentType=\"{Tipo}.styles+xml\"/>" +
            Cada((_, n) => $"<Override PartName=\"/xl/worksheets/sheet{n}.xml\" ContentType=\"{Tipo}.worksheet+xml\"/>") +
            "</Types>");
        Parte("_rels/.rels",
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            $"<Relationship Id=\"rId1\" Type=\"{Rel}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Parte("xl/workbook.xml",
            $"<workbook xmlns=\"{Ns}\" xmlns:r=\"{Rel}\"><sheets>" +
            Cada((h, n) => $"<sheet name=\"{Escapar(h.Nombre)}\" sheetId=\"{n}\" r:id=\"rId{n}\"/>") +
            "</sheets></workbook>");
        Parte("xl/_rels/workbook.xml.rels",
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            Cada((_, n) => $"<Relationship Id=\"rId{n}\" Type=\"{Rel}/worksheet\" Target=\"worksheets/sheet{n}.xml\"/>") +
            $"<Relationship Id=\"rId{hojas.Count + 1}\" Type=\"{Rel}/styles\" Target=\"styles.xml\"/></Relationships>");
        // Estilos: 0 normal, 1 cabecera en negrita, 2 tiempo h:mm:ss.
        Parte("xl/styles.xml",
            $"<styleSheet xmlns=\"{Ns}\">" +
            "<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
            "<borders count=\"1\"><border/></borders><cellStyleXfs count=\"1\"><xf/></cellStyleXfs>" +
            "<cellXfs count=\"3\"><xf/><xf fontId=\"1\" applyFont=\"1\"/><xf numFmtId=\"46\" applyNumberFormat=\"1\"/></cellXfs>" + "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>");

        for (int n = 0; n < hojas.Count; n++)
        {
            var x = new StringBuilder($"<worksheet xmlns=\"{Ns}\"><cols>" +
                "<col min=\"1\" max=\"1\" width=\"8\" customWidth=\"1\"/><col min=\"2\" max=\"3\" width=\"26\" customWidth=\"1\"/>" +
                "<col min=\"4\" max=\"8\" width=\"13\" customWidth=\"1\"/></cols><sheetData>");
            for (int f = 0; f < hojas[n].Filas.Count; f++)
            {
                x.Append($"<row r=\"{f + 1}\">");
                for (int c = 0; c < hojas[n].Filas[f].Length; c++)
                {
                    string donde = $"{(char)('A' + c)}{f + 1}";
                    x.Append(hojas[n].Filas[f][c] switch
                    {
                        TimeSpan t => $"<c r=\"{donde}\" s=\"2\"><v>{t.TotalDays.ToString("R", CultureInfo.InvariantCulture)}</v></c>",
                        int i => $"<c r=\"{donde}\"><v>{i}</v></c>",
                        var otro => $"<c r=\"{donde}\" t=\"inlineStr\"{(f == 0 ? " s=\"1\"" : "")}><is><t>{Escapar($"{otro}")}</t></is></c>",
                    });
                }
                x.Append("</row>");
            }
            Parte($"xl/worksheets/sheet{n + 1}.xml", x.Append("</sheetData></worksheet>").ToString());
        }
    }

    private static string Escapar(string texto) => SecurityElement.Escape(texto);

    /// <summary>Excel no admite mas de 31 letras ni ciertos signos en el nombre de una pestana.</summary>
    public static string NombreDePestana(string nombre)
    {
        var limpio = new string(nombre.Where(c => !"[]:*?/\\".Contains(c)).ToArray()).Trim();
        return limpio.Length > 31 ? limpio[..31] : limpio;
    }
}
