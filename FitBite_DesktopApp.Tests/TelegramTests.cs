using FitBite_DesktopApp.Application.Abstractions;
using FitBite_DesktopApp.Application.Exceptions;
using FitBite_DesktopApp.Application.Models;
using FitBite_DesktopApp.Application.Services;
using FitBite_DesktopApp.Domain;
using FitBite_DesktopApp.Infrastructure.Bot;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text;

namespace FitBite_DesktopApp.Tests
{
    public class TelegramTests
    {
        // --- Configuracion en JSON ---

        [Fact]
        public async Task ConfigTelegram_GuardaYLeeElArchivo()
        {
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_tg_{Guid.NewGuid():N}");
            string ruta = Path.Combine(carpeta, "telegram.json");
            try
            {
                var store = new ArchivoConfiguracionTelegramStore(ruta, NullLogger<ArchivoConfiguracionTelegramStore>.Instance);
                Assert.Null(await store.ObtenerAsync());

                await store.GuardarAsync(new ConfiguracionTelegram
                {
                    Activo = true,
                    Token = "123:abc",
                    ChatsPermitidos = new List<long> { 111, 222 }
                });

                Assert.True(File.Exists(ruta));
                var leida = await store.ObtenerAsync();

                Assert.NotNull(leida);
                Assert.True(leida!.Activo);
                Assert.Equal("123:abc", leida.Token);
                Assert.Equal(new List<long> { 111, 222 }, leida.ChatsPermitidos);
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        [Fact]
        public async Task ConfigTelegram_JsonInvalido_DevuelveNullSinLanzar()
        {
            string carpeta = Path.Combine(Path.GetTempPath(), $"fitbite_tg_{Guid.NewGuid():N}");
            string ruta = Path.Combine(carpeta, "telegram.json");
            try
            {
                Directory.CreateDirectory(carpeta);
                await File.WriteAllTextAsync(ruta, "{ esto no es json");

                var store = new ArchivoConfiguracionTelegramStore(ruta, NullLogger<ArchivoConfiguracionTelegramStore>.Instance);

                Assert.Null(await store.ObtenerAsync());
            }
            finally
            {
                if (Directory.Exists(carpeta))
                    Directory.Delete(carpeta, recursive: true);
            }
        }

        // --- Cliente HTTP de la API de Telegram ---

        [Fact]
        public async Task TelegramApi_ObtenerActualizaciones_ParseaElMensaje()
        {
            string? urlVista = null;
            var handler = new FakeHttpHandler(request =>
            {
                urlVista = request.RequestUri!.ToString();
                return Json(HttpStatusCode.OK, """
                {
                  "ok": true,
                  "result": [
                    {
                      "update_id": 50,
                      "message": {
                        "chat": { "id": 987 },
                        "from": { "username": "diego" },
                        "text": "/ayuda"
                      }
                    }
                  ]
                }
                """);
            });

            var api = new TelegramBotApi(new HttpClient(handler));
            var actualizaciones = await api.ObtenerActualizacionesAsync("123:abc", 42, 30);

            Assert.Contains("/bot123:abc/getUpdates", urlVista);
            Assert.Contains("offset=42", urlVista);
            Assert.Contains("timeout=30", urlVista);

            var actualizacion = Assert.Single(actualizaciones);
            Assert.Equal(50, actualizacion.UpdateId);
            Assert.Equal(987, actualizacion.ChatId);
            Assert.Equal("/ayuda", actualizacion.Texto);
            Assert.Equal("diego", actualizacion.NombreUsuario);
        }

        [Fact]
        public async Task TelegramApi_EnviarMensaje_PosteaChatYTexto()
        {
            HttpMethod? metodo = null;
            string? cuerpo = null;
            var handler = new FakeHttpHandler(async request =>
            {
                metodo = request.Method;
                cuerpo = await request.Content!.ReadAsStringAsync();
                return Json(HttpStatusCode.OK, """{"ok":true,"result":{}}""");
            });

            var api = new TelegramBotApi(new HttpClient(handler));
            await api.EnviarMensajeAsync("123:abc", 987, "Hola desde FitBite");

            Assert.Equal(HttpMethod.Post, metodo);
            Assert.Contains("\"chat_id\":987", cuerpo);
            Assert.Contains("Hola desde FitBite", cuerpo);
        }

        [Fact]
        public async Task TelegramApi_ErrorDeTelegram_LanzaTelegramApiException()
        {
            var handler = new FakeHttpHandler(_ =>
                Json(HttpStatusCode.Unauthorized, """{"ok":false,"description":"Unauthorized"}"""));

            var api = new TelegramBotApi(new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<TelegramApiException>(() =>
                api.ObtenerActualizacionesAsync("token-malo", 0, 30));
            Assert.Contains("Unauthorized", ex.Message);
        }

        // --- Logica del bot ---

        [Fact]
        public async Task Bot_ChatNoAutorizado_NoRespondeNiConsultaElNegocio()
        {
            using var db = new TestDatabase();
            var api = new FakeTelegramApi();
            var bot = CrearBot(db, api);
            var config = new ConfiguracionTelegram
            {
                Activo = true,
                Token = "123:abc",
                ChatsPermitidos = new List<long> { 111 }
            };

            await bot.ProcesarActualizacionAsync(config, new ActualizacionTelegram
            {
                UpdateId = 1,
                ChatId = 999,
                Texto = "/ayuda",
                NombreUsuario = "intruso"
            });

            Assert.Empty(api.Enviados);
        }

        [Fact]
        public async Task Bot_BotInactivo_NoResponde()
        {
            using var db = new TestDatabase();
            var api = new FakeTelegramApi();
            var bot = CrearBot(db, api);
            var config = new ConfiguracionTelegram
            {
                Activo = false,
                Token = "123:abc",
                ChatsPermitidos = new List<long> { 111 }
            };

            await bot.ProcesarActualizacionAsync(config, new ActualizacionTelegram
            {
                UpdateId = 1,
                ChatId = 111,
                Texto = "/ayuda"
            });

            Assert.Empty(api.Enviados);
        }

        [Fact]
        public async Task Bot_ChatAutorizado_RespondeAyuda()
        {
            using var db = new TestDatabase();
            var api = new FakeTelegramApi();
            var bot = CrearBot(db, api);
            var config = new ConfiguracionTelegram
            {
                Activo = true,
                Token = "123:abc",
                ChatsPermitidos = new List<long> { 111 }
            };

            await bot.ProcesarActualizacionAsync(config, new ActualizacionTelegram
            {
                UpdateId = 1,
                ChatId = 111,
                Texto = "/ayuda@FitBiteBot"
            });

            var enviado = Assert.Single(api.Enviados);
            Assert.Equal(111, enviado.ChatId);
            Assert.Equal("123:abc", enviado.Token);
            Assert.Contains("/productos", enviado.Texto);
            Assert.Contains("/resumen", enviado.Texto);
            Assert.Contains("/encargos", enviado.Texto);
        }

        [Fact]
        public async Task Bot_ProductosYStockBajo_UsanLaMonedaDeLaConfiguracion()
        {
            using var db = new TestDatabase();
            var configNegocio = await new ConfiguracionNegocioService(db.UowFactory).ObtenerAsync();
            configNegocio.Moneda = "S/";
            await new ConfiguracionNegocioService(db.UowFactory).GuardarAsync(configNegocio);

            var categoria = await db.CrearCategoriaAsync();
            await db.CrearProductoAsync(categoria.Id, "Pudin de elote", precio: 12.5m, stock: 8m, stockMinimo: 3m);
            await db.CrearProductoAsync(categoria.Id, "Gelatina", precio: 5m, stock: 2m, stockMinimo: 4m);
            await db.CrearProductoAsync(categoria.Id, "Inactivo", precio: 7m, stock: 0m, stockMinimo: 5m, activo: false);

            var bot = CrearBot(db, new FakeTelegramApi());

            string productos = await bot.ConstruirRespuestaAsync("/productos");
            Assert.Contains("Pudin de elote", productos);
            Assert.Contains("S/12.50", productos);
            Assert.Contains("S/5.00", productos);
            Assert.Contains("Gelatina", productos);
            Assert.DoesNotContain("Inactivo", productos);

            string stockBajo = await bot.ConstruirRespuestaAsync("/stockbajo");
            Assert.Contains("Gelatina", stockBajo);
            Assert.Contains("2 / minimo 4", stockBajo);
            Assert.DoesNotContain("Pudin de elote", stockBajo);
            Assert.DoesNotContain("Inactivo", stockBajo);
        }

        [Fact]
        public async Task Bot_Resumen_AceptaPeriodosYRechazaInvalido()
        {
            using var db = new TestDatabase();
            var bot = CrearBot(db, new FakeTelegramApi());

            string diario = await bot.ConstruirRespuestaAsync("/resumen");
            Assert.Contains("Resumen diario", diario);
            Assert.Contains("Ventas: $0.00", diario);
            Assert.Contains("Balance: $0.00", diario);

            string semanal = await bot.ConstruirRespuestaAsync("/resumen semana");
            Assert.Contains("Resumen semanal", semanal);

            string anual = await bot.ConstruirRespuestaAsync("/resumen anio");
            Assert.Contains("Resumen anual", anual);

            string invalido = await bot.ConstruirRespuestaAsync("/resumen siempre");
            Assert.Contains("Periodo no valido", invalido);
        }

        [Fact]
        public async Task Bot_Encargos_MuestraSoloPendientes()
        {
            using var db = new TestDatabase();
            var encargos = new EncargoService(db.UowFactory);
            await encargos.AgregarAsync(new Encargo
            {
                Cliente = "Sra. Maria",
                Descripcion = "Dos docenas de gelatinas",
                Cantidad = 2m,
                PrecioTotal = 450m,
                FechaPedido = new DateOnly(2026, 12, 17),
                FechaEntrega = new DateOnly(2026, 12, 20)
            });
            var cancelado = await encargos.AgregarAsync(new Encargo
            {
                Cliente = "Cliente Cancelado",
                Descripcion = "Pedido cancelado",
                Cantidad = 1m,
                PrecioTotal = 100m,
                FechaPedido = new DateOnly(2026, 12, 17)
            });
            await encargos.CancelarAsync(cancelado.Id);

            var bot = CrearBot(db, new FakeTelegramApi());
            string respuesta = await bot.ConstruirRespuestaAsync("/encargos");

            Assert.Contains("Sra. Maria", respuesta);
            Assert.Contains("Dos docenas de gelatinas", respuesta);
            Assert.Contains("20/12/2026", respuesta);
            Assert.Contains("$450.00", respuesta);
            Assert.DoesNotContain("Cliente Cancelado", respuesta);

            // Sin encargos pendientes
            await encargos.EntregarAsync(1, new DateOnly(2026, 12, 20));
            string vacio = await bot.ConstruirRespuestaAsync("/encargos");
            Assert.Contains("No hay encargos pendientes", vacio);
        }

        [Fact]
        public async Task Bot_ProductoNuevoYStockActualizadoSeVenSinReiniciar()
        {
            using var db = new TestDatabase();
            var bot = CrearBot(db, new FakeTelegramApi());

            // El bot ya existe antes de que se cree el producto y aun asi lo ve.
            Assert.Contains("No hay productos activos", await bot.ConstruirRespuestaAsync("/productos"));

            var categoria = await db.CrearCategoriaAsync();
            var muffin = await db.CrearProductoAsync(categoria.Id, "Muffin de arandano", precio: 18m, stock: 6m);

            string productos = await bot.ConstruirRespuestaAsync("/productos");
            Assert.Contains("Muffin de arandano", productos);
            Assert.Contains("stock 6", productos);

            string buscar = await bot.ConstruirRespuestaAsync("/buscar muffin");
            Assert.Contains("disponible: 6 en stock", buscar);

            // Si se acaba el stock, el siguiente comando ya dice que no hay.
            await new InventarioService(db.UowFactory).AjustarStockAsync(muffin.Id, 0m, "Se agoto");

            string buscarAgotado = await bot.ConstruirRespuestaAsync("/buscar muffin");
            Assert.Contains("AGOTADO - no hay stock", buscarAgotado);

            string productosAgotado = await bot.ConstruirRespuestaAsync("/productos");
            Assert.Contains("AGOTADO - no hay stock", productosAgotado);
        }

        [Fact]
        public async Task Bot_Buscar_AceptaVariasPalabrasYReportaSinCoincidencias()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            await db.CrearProductoAsync(categoria.Id, "Pudin de elote", precio: 25m, stock: 3m);
            await db.CrearProductoAsync(categoria.Id, "Muffin inactivo", precio: 15m, stock: 5m, activo: false);
            var bot = CrearBot(db, new FakeTelegramApi());

            string encontrado = await bot.ConstruirRespuestaAsync("/buscar pudin de elote");
            Assert.Contains("Pudin de elote", encontrado);
            Assert.Contains("disponible: 3 en stock", encontrado);

            Assert.Contains("No encontre", await bot.ConstruirRespuestaAsync("/buscar muffin"));
            Assert.Contains("Uso: /buscar", await bot.ConstruirRespuestaAsync("/buscar"));
        }

        [Fact]
        public async Task Bot_Sell_RegistraVentaDescuentaStockYApareceEnFinanzas()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var muffin = await db.CrearProductoAsync(categoria.Id, "Muffin", precio: 15m, stock: 10m);
            var bot = CrearBot(db, new FakeTelegramApi());

            string respuesta = await bot.ConstruirRespuestaAsync("/sell muffin 4");

            Assert.Contains("Venta registrada", respuesta);
            Assert.Contains("4 x Muffin = $60.00", respuesta);
            Assert.Contains("pago: Efectivo", respuesta);
            Assert.Contains("Stock restante: 6", respuesta);

            var guardado = await db.LeerProductoAsync(muffin.Id);
            Assert.Equal(6m, guardado!.StockActual);

            var resumen = await new FinanzaService(db.UowFactory).ObtenerResumenAsync(PeriodoResumen.Diario);
            Assert.Equal(60m, resumen.TotalVentas);

            var historial = await new InventarioService(db.UowFactory).ObtenerHistorialAsync(productoId: muffin.Id);
            var salida = Assert.Single(historial);
            Assert.Equal(TipoMovimientoInventario.Salida, salida.Tipo);
            Assert.Equal(4m, salida.Cantidad);
            Assert.Contains("Venta", salida.Motivo);
        }

        [Fact]
        public async Task Bot_Sell_AceptaNombreConEspaciosYCantidadDecimal()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var pudin = await db.CrearProductoAsync(categoria.Id, "Pudin de elote", precio: 10m, stock: 5m);
            var bot = CrearBot(db, new FakeTelegramApi());

            string respuesta = await bot.ConstruirRespuestaAsync("/sell pudin de elote 1,5");

            Assert.Contains("1.5 x Pudin de elote = $15.00", respuesta);
            Assert.Contains("Stock restante: 3.5", respuesta);
            Assert.Equal(3.5m, (await db.LeerProductoAsync(pudin.Id))!.StockActual);
        }

        [Fact]
        public async Task Bot_Sell_SinStockOExcedido_NoRegistraVenta()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var muffin = await db.CrearProductoAsync(categoria.Id, "Muffin", precio: 15m, stock: 2m);
            var bot = CrearBot(db, new FakeTelegramApi());

            string excedido = await bot.ConstruirRespuestaAsync("/sell muffin 3");
            Assert.Contains("No hay suficiente stock", excedido);
            Assert.Contains("Disponible: 2", excedido);
            Assert.Contains("pediste: 3", excedido);
            Assert.Equal(2m, (await db.LeerProductoAsync(muffin.Id))!.StockActual);

            await new InventarioService(db.UowFactory).AjustarStockAsync(muffin.Id, 0m, "Se agoto");
            string agotado = await bot.ConstruirRespuestaAsync("/sell muffin 1");
            Assert.Contains("No hay stock de 'Muffin'", agotado);

            var resumen = await new FinanzaService(db.UowFactory).ObtenerResumenAsync(PeriodoResumen.Diario);
            Assert.Equal(0m, resumen.TotalVentas);
        }

        [Fact]
        public async Task Bot_Sell_FormatoIncorrecto_AdvierteSinVender()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            await db.CrearProductoAsync(categoria.Id, "Muffin", precio: 15m, stock: 10m);
            var bot = CrearBot(db, new FakeTelegramApi());

            Assert.Contains("Uso: /sell", await bot.ConstruirRespuestaAsync("/sell"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/sell muffin"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/sell muffin mucho"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/sell muffin 0"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/sell muffin -2"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/sell 2"));

            string sinPrefijo = await bot.ConstruirRespuestaAsync("sell muffin 2");
            Assert.Contains("/ayuda", sinPrefijo);
            Assert.Contains("/sell muffin 2", sinPrefijo);

            var resumen = await new FinanzaService(db.UowFactory).ObtenerResumenAsync(PeriodoResumen.Diario);
            Assert.Equal(0m, resumen.TotalVentas);
        }

        [Fact]
        public async Task Bot_Sell_ProductoInexistenteOAmbiguo_NoVende()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            await db.CrearProductoAsync(categoria.Id, "Muffin de arandano", precio: 18m, stock: 5m);
            await db.CrearProductoAsync(categoria.Id, "Muffin de chocolate", precio: 20m, stock: 5m);
            var bot = CrearBot(db, new FakeTelegramApi());

            Assert.Contains("No encontre", await bot.ConstruirRespuestaAsync("/sell galleta 1"));

            string ambiguo = await bot.ConstruirRespuestaAsync("/sell muffin 1");
            Assert.Contains("Hay varios productos", ambiguo);
            Assert.Contains("Muffin de arandano", ambiguo);
            Assert.Contains("Muffin de chocolate", ambiguo);

            string exacto = await bot.ConstruirRespuestaAsync("/sell muffin de chocolate 2");
            Assert.Contains("Venta registrada", exacto);
            Assert.Contains("$40.00", exacto);
        }

        [Fact]
        public async Task Bot_Stock_MuestraDisponibleOAgotado()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var muffin = await db.CrearProductoAsync(categoria.Id, "Muffin", precio: 15m, stock: 8m);
            var bot = CrearBot(db, new FakeTelegramApi());

            string conStock = await bot.ConstruirRespuestaAsync("/stock muffin");
            Assert.Equal("Muffin: stock 8 (precio $15.00)", conStock);

            await bot.ConstruirRespuestaAsync("/sell muffin 8");

            string agotado = await bot.ConstruirRespuestaAsync("/stock muffin");
            Assert.Equal("Muffin: AGOTADO - no hay stock (precio $15.00)", agotado);

            Assert.Contains("Uso: /stock", await bot.ConstruirRespuestaAsync("/stock"));
            Assert.Contains("No encontre", await bot.ConstruirRespuestaAsync("/stock galleta"));
            Assert.Equal(0m, (await db.LeerProductoAsync(muffin.Id))!.StockActual);
        }

        [Fact]
        public async Task Bot_Entrada_AgregaStockEnBloqueYDejaMovimiento()
        {
            using var db = new TestDatabase();
            var categoria = await db.CrearCategoriaAsync();
            var muffin = await db.CrearProductoAsync(categoria.Id, "Muffin", precio: 15m, stock: 3m);
            var bot = CrearBot(db, new FakeTelegramApi());

            string respuesta = await bot.ConstruirRespuestaAsync("/entrada muffin 20");

            Assert.Contains("Entrada registrada: +20 Muffin", respuesta);
            Assert.Contains("Stock actual: 23", respuesta);
            Assert.Equal(23m, (await db.LeerProductoAsync(muffin.Id))!.StockActual);

            var historial = await new InventarioService(db.UowFactory).ObtenerHistorialAsync(productoId: muffin.Id);
            var movimiento = Assert.Single(historial);
            Assert.Equal(TipoMovimientoInventario.Entrada, movimiento.Tipo);
            Assert.Equal(20m, movimiento.Cantidad);
            Assert.Equal("Entrada por Telegram", movimiento.Motivo);

            // Alias y validaciones de formato.
            string alias = await bot.ConstruirRespuestaAsync("/reponer muffin 2");
            Assert.Contains("Stock actual: 25", alias);
            Assert.Contains("Uso: /entrada", await bot.ConstruirRespuestaAsync("/entrada"));
            Assert.Contains("Formato incorrecto", await bot.ConstruirRespuestaAsync("/entrada muffin 0"));
            Assert.Contains("No encontre", await bot.ConstruirRespuestaAsync("/entrada galleta 5"));
        }

        [Fact]
        public async Task Bot_ComandoDesconocidoOTextoSinComando_DaPista()
        {
            using var db = new TestDatabase();
            var bot = CrearBot(db, new FakeTelegramApi());

            Assert.Contains("/ayuda", await bot.ConstruirRespuestaAsync("/noexiste"));
            Assert.Contains("/ayuda", await bot.ConstruirRespuestaAsync("hola"));
            Assert.Contains("/productos", await bot.ConstruirRespuestaAsync("/start"));
        }

        private static TelegramBotService CrearBot(TestDatabase db, ITelegramBotApi api) =>
            new(
                api,
                new ProductoService(db.UowFactory),
                new VentaService(db.UowFactory),
                new InventarioService(db.UowFactory),
                new MetodoPagoService(db.UowFactory),
                new FinanzaService(db.UowFactory),
                new EncargoService(db.UowFactory),
                new ConfiguracionNegocioService(db.UowFactory),
                NullLogger<TelegramBotService>.Instance);

        private sealed class FakeTelegramApi : ITelegramBotApi
        {
            public List<(string Token, long ChatId, string Texto)> Enviados { get; } = new();

            public Task<List<ActualizacionTelegram>> ObtenerActualizacionesAsync(
                string token, long offset, int timeoutSegundos, CancellationToken ct = default) =>
                Task.FromResult(new List<ActualizacionTelegram>());

            public Task EnviarMensajeAsync(string token, long chatId, string texto, CancellationToken ct = default)
            {
                Enviados.Add((token, chatId, texto));
                return Task.CompletedTask;
            }
        }

        private sealed class FakeHttpHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _responder;

            public FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            {
                _responder = request => Task.FromResult(responder(request));
            }

            public FakeHttpHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder)
            {
                _responder = responder;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                _responder(request);
        }

        private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
            new(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
    }
}
