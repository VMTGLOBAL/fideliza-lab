using System.Text;

namespace Deprati.Dominio;

public record Barra(bool EsBarra, int Ancho);

/// <summary>Código de barras Interleaved 2 of 5 (ITF) para el código numérico del cliente.</summary>
public static class CodigoBarrasItf
{
    public const int AnchoAngosto = 1;
    public const int AnchoAncho = 3;

    // Patrón de cada dígito: 5 elementos, 'W' ancho y 'N' angosto.
    private static readonly string[] Patrones =
        ["NNWWN", "WNNNW", "NWNNW", "WWNNN", "NNWNW", "WNWNN", "NWWNN", "NNNWW", "WNNWN", "NWNWN"];

    public static IReadOnlyList<Barra> Generar(string digitos)
    {
        if (string.IsNullOrEmpty(digitos) || !digitos.All(char.IsAsciiDigit))
            throw new ErrorDominio("El código de barras solo admite dígitos.");
        if (digitos.Length % 2 != 0) digitos = "0" + digitos;

        var barras = new List<Barra>
        {
            new(true, AnchoAngosto), new(false, AnchoAngosto), new(true, AnchoAngosto), new(false, AnchoAngosto),
        };
        for (var i = 0; i < digitos.Length; i += 2)
        {
            var enBarras = Patrones[digitos[i] - '0'];
            var enEspacios = Patrones[digitos[i + 1] - '0'];
            for (var j = 0; j < 5; j++)
            {
                barras.Add(new(true, Ancho(enBarras[j])));
                barras.Add(new(false, Ancho(enEspacios[j])));
            }
        }
        barras.AddRange([new(true, AnchoAncho), new(false, AnchoAngosto), new(true, AnchoAngosto)]);
        return barras;

        static int Ancho(char c) => c == 'W' ? AnchoAncho : AnchoAngosto;
    }
}

/// <summary>Lector CSV mínimo: comillas dobles, comillas escapadas ("") y saltos de línea dentro de comillas.</summary>
public static class LectorCsv
{
    /// <summary>Devuelve una fila por registro, con los valores indexados por el nombre de la cabecera.</summary>
    public static List<Dictionary<string, string>> Leer(string texto)
    {
        var filas = LeerFilas(texto);
        if (filas.Count == 0) return [];

        var cabecera = filas[0];
        var registros = new List<Dictionary<string, string>>();
        foreach (var fila in filas.Skip(1))
        {
            if (fila.Count != cabecera.Count)
                throw new ErrorDominio($"Fila CSV con {fila.Count} columnas; se esperaban {cabecera.Count}: {string.Join(",", fila)}");
            var registro = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < cabecera.Count; i++) registro[cabecera[i]] = fila[i];
            registros.Add(registro);
        }
        return registros;
    }

    private static List<List<string>> LeerFilas(string texto)
    {
        var filas = new List<List<string>>();
        var fila = new List<string>();
        var campo = new StringBuilder();
        var entreComillas = false;
        texto = texto.TrimStart('﻿');

        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (entreComillas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"') { campo.Append('"'); i++; }
                else if (c == '"') entreComillas = false;
                else campo.Append(c);
            }
            else if (c == '"') entreComillas = true;
            else if (c == ',') { fila.Add(campo.ToString()); campo.Clear(); }
            else if (c == '\n') CerrarFila();
            else if (c != '\r') campo.Append(c);
        }
        if (campo.Length > 0 || fila.Count > 0) CerrarFila();
        return filas;

        void CerrarFila()
        {
            fila.Add(campo.ToString());
            campo.Clear();
            // Una línea en blanco no es un registro.
            if (fila.Count > 1 || fila[0].Length > 0) filas.Add(fila);
            fila = [];
        }
    }
}
