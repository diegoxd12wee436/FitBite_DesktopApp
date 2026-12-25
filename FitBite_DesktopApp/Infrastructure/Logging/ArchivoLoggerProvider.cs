using Microsoft.Extensions.Logging;
using System.IO;

namespace FitBite_DesktopApp.Infrastructure.Logging
{
    public static class RutaLogs
    {
        public static string CarpetaPorDefecto() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fitbite",
                "logs");
    }

    // Logger sencillo a archivo de texto: un archivo por dia dentro de la carpeta de logs.
    // No usamos paquetes externos para mantener la app ligera.
    public sealed class ArchivoLoggerProvider : ILoggerProvider
    {
        private readonly string _carpeta;
        private readonly object _candado = new();
        private StreamWriter? _writer;
        private DateOnly _fechaArchivo;

        public ArchivoLoggerProvider(string carpeta)
        {
            _carpeta = carpeta;
            Directory.CreateDirectory(_carpeta);
        }

        public ILogger CreateLogger(string categoryName) => new ArchivoLogger(this, categoryName);

        public void Dispose()
        {
            lock (_candado)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }

        internal void Escribir(string categoria, LogLevel nivel, string mensaje, Exception? excepcion)
        {
            try
            {
                lock (_candado)
                {
                    var hoy = DateOnly.FromDateTime(DateTime.Now);

                    // Cambia de archivo cuando pasa el dia.
                    if (_writer != null && _fechaArchivo != hoy)
                    {
                        _writer.Dispose();
                        _writer = null;
                    }

                    if (_writer == null)
                    {
                        Directory.CreateDirectory(_carpeta);
                        string ruta = Path.Combine(_carpeta, $"fitbite_{hoy:yyyy-MM-dd}.log");
                        var archivo = new FileStream(ruta, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                        _writer = new StreamWriter(archivo) { AutoFlush = true };
                        _fechaArchivo = hoy;
                    }

                    _writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{Abreviatura(nivel)}] {categoria}: {mensaje}");
                    if (excepcion != null)
                        _writer.WriteLine(excepcion.ToString());
                }
            }
            catch
            {
                // El logging nunca debe tumbar la aplicacion.
            }
        }

        private static string Abreviatura(LogLevel nivel) => nivel switch
        {
            LogLevel.Trace => "TRC",
            LogLevel.Debug => "DBG",
            LogLevel.Information => "INF",
            LogLevel.Warning => "WRN",
            LogLevel.Error => "ERR",
            LogLevel.Critical => "CRT",
            _ => "NON"
        };
    }

    internal sealed class ArchivoLogger : ILogger
    {
        private readonly ArchivoLoggerProvider _provider;
        private readonly string _categoria;

        public ArchivoLogger(ArchivoLoggerProvider provider, string categoria)
        {
            _provider = provider;
            _categoria = categoria;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            string mensaje = formatter(state, exception);
            _provider.Escribir(_categoria, logLevel, mensaje, exception);
        }
    }
}
