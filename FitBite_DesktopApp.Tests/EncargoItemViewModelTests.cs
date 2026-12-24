using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.UI.Helpers;
using FitBite_DesktopApp.UI.ViewModels;

namespace FitBite_DesktopApp.Tests
{
    public class EncargoItemViewModelTests
    {
        private static readonly DateOnly Hoy = DateOnly.FromDateTime(DateTime.Now);

        private static Encargo EncargoConEntrega(DateOnly? fecha, EstadoEncargo estado = EstadoEncargo.Pendiente) =>
            new()
            {
                Id = 1,
                Cliente = "Ana Torres",
                Descripcion = "Torta",
                Cantidad = 1m,
                PrecioTotal = 380m,
                FechaPedido = Hoy.AddDays(-2),
                FechaEntrega = fecha,
                Estado = estado
            };

        [Fact]
        public void Pendiente_ConEntregaHoy_MuestraHoy()
        {
            var item = new EncargoItemViewModel(EncargoConEntrega(Hoy), "C$");

            Assert.Equal("Entrega: hoy", item.FechaEntregaTexto);
            Assert.False(item.EntregaVencida);
        }

        [Fact]
        public void Pendiente_ConEntregaManana_MuestraManana()
        {
            var item = new EncargoItemViewModel(EncargoConEntrega(Hoy.AddDays(1)), "C$");

            Assert.Equal("Entrega: mañana", item.FechaEntregaTexto);
            Assert.False(item.EntregaVencida);
        }

        [Fact]
        public void Pendiente_ConEntregaAtrasada_MuestraVencida()
        {
            var item = new EncargoItemViewModel(EncargoConEntrega(Hoy.AddDays(-1)), "C$");

            Assert.Equal("Entrega: vencida", item.FechaEntregaTexto);
            Assert.True(item.EntregaVencida);
        }

        [Fact]
        public void Entregado_ConFechaAnterior_MuestraLaFecha()
        {
            var ayer = Hoy.AddDays(-1);
            var item = new EncargoItemViewModel(EncargoConEntrega(ayer, EstadoEncargo.Entregado), "C$");

            Assert.Equal($"Entrega: {Formato.FechaCorta(ayer)}", item.FechaEntregaTexto);
            Assert.False(item.EntregaVencida);
        }

        [Fact]
        public void SinFecha_MuestraSinFecha()
        {
            var item = new EncargoItemViewModel(EncargoConEntrega(null), "C$");

            Assert.Equal("Entrega: sin fecha", item.FechaEntregaTexto);
            Assert.False(item.EntregaVencida);
        }
    }
}
