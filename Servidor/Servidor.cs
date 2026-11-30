//***********************************************************
// Práctica 07 - Gestión de Versiones e Integración Continua (GitHub)
// Johnny Kirby
// Fecha de realización: 30/11/2026
// Fecha de entrega: 30/11/2026
//
// RESULTADOS
//
// 1. Integración con GitHub y Visual Studio 2022:
// Se realizó la bifurcación (fork) del repositorio base
// AD_PA01_2024A hacia la cuenta personal de GitHub y se clonó
// la solución en Visual Studio 2022. Se modificaron los tres
// proyectos (Protocolo, Cliente y Servidor) encapsulando las
// clases Pedido y Respuesta como internal dentro de la
// biblioteca Protocolo y exponiendo únicamente la clase pública
// Protocolo para gestionar toda la comunicación por sockets.
//
// 2. Detección y corrección de errores durante las pruebas:
// - Al iniciar primero el Servidor y luego el Cliente, y pulsar
//   el botón "Iniciar", el programa lanzó la excepción no
//   controlada System.ObjectDisposedException en Protocolo.cs
//   ("No se puede obtener acceso al objeto desechado:
//   System.Net.Sockets.NetworkStream"). Se identificó que el
//   error ocurría porque Form1.cs cerraba el flujo (flujo.Close)
//   en el bloque finally al cargar el formulario y al finalizar
//   cada operación. Se eliminaron ambos cierres prematuros para
//   mantener la sesión activa hasta cerrar la ventana.
// - Tras corregir el flujo y recompilar, al volver a ejecutar y
//   pulsar "Iniciar" con las credenciales por defecto del
//   formulario ("root" / "admin20"), el Cliente estableció
//   conexión con el Servidor y mostró el mensaje de error:
//   "No se pudo ingresar, revise credenciales", confirmando que
//   el protocolo transmitía y validaba la respuesta NOK.
//
// 3. Verificación funcional exitosa:
// - Al ingresar las credenciales válidas configuradas en el
//   protocolo ([USUARIO] / [CONTRASEÑA]) y pulsar "Iniciar",
//   el Servidor respondió con OK ACCESO_CONCEDIDO, mostrando
//   el mensaje "Acceso concedido" y habilitando el panel de
//   consulta vehicular.
// - Se ingresaron datos de prueba (Modelo, Marca y Placa) y al
//   pulsar "Consultar", el Cliente recibió la respuesta del
//   Servidor con el byte de restricción y marcó automáticamente
//   la casilla del día de la semana correspondiente.
// - Al pulsar "Número de consultas", el sistema consultó al
//   Servidor mediante el comando CONTADOR y mostró en pantalla
//   la cantidad exacta de pedidos procesados para ese cliente.
// - Finalmente, se confirmaron los cambios mediante commit y se
//   subieron al repositorio remoto en GitHub mediante push.
//
// Conclusiones:
//
// Johnny Kirby:
//
// Se concluye que la integración de Git y GitHub dentro de
// Visual Studio 2022 facilita el control de versiones y la
// trazabilidad de los cambios realizados sobre proyectos
// distribuidos, permitiendo trabajar sobre una copia aislada
// mediante bifurcaciones (forks) sin alterar el repositorio
// base original.
//
// Además, se comprobó que centralizar la lógica de serialización,
// envío y resolución de mensajes dentro de una única clase pública
// Protocolo reduce el acoplamiento entre el cliente y el servidor,
// ocultando los detalles internos de representación de pedidos y
// respuestas y mejorando la mantenibilidad del código.
//
// Recomendaciones:
//
// Johnny Kirby:
//
// Realizar confirmaciones (commits) atómicas y descriptivas por
// cada cambio funcional probado, verificando siempre la
// compilación sin errores antes de ejecutar el push hacia el
// repositorio remoto en GitHub.
//
// Mantener el flujo de red (NetworkStream) abierto durante toda
// la sesión activa del cliente y cerrarlo únicamente al finalizar
// la aplicación, evitando excepciones por acceso a objetos
// desechados (ObjectDisposedException) entre consultas sucesivas.
//***********************************************************
using System;
using System.Text;
using System.Threading;
using System.Net;
using System.Net.Sockets;
using Protocolo;

namespace Servidor
{
    class Servidor
    {
        private static TcpListener escuchador;

        static void Main(string[] args)
        {
            try
            {
                escuchador = new TcpListener(IPAddress.Any, 8080);
                escuchador.Start();
                Console.WriteLine("Servidor inició en el puerto 5000...");

                while (true)
                {
                    TcpClient cliente = escuchador.AcceptTcpClient();
                    Console.WriteLine("Cliente conectado, puerto: {0}", cliente.Client.RemoteEndPoint.ToString());
                    Thread hiloCliente = new Thread(ManipuladorCliente);
                    hiloCliente.Start(cliente);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al iniciar el servidor: " +
                    ex.Message);
            }
            finally
            {
                escuchador?.Stop();
            }
        }

        private static void ManipuladorCliente(object obj)
        {
            TcpClient cliente = (TcpClient)obj;
            NetworkStream flujo = null;
            try
            {
                flujo = cliente.GetStream();
                byte[] bufferTx;
                byte[] bufferRx = new byte[1024];
                int bytesRx;

                while ((bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length)) > 0)
                {
                    string mensajeRx =
                        Encoding.UTF8.GetString(bufferRx, 0, bytesRx);

                    string direccionCliente =
                        cliente.Client.RemoteEndPoint.ToString();

                   
                    Protocolo.Protocolo resultado =
                        Protocolo.Protocolo.ResolverPedido(mensajeRx, direccionCliente);

                    Console.WriteLine("Se recibio: " + resultado.Comando + " " +
                        string.Join(" ", resultado.Parametros));
                    Console.WriteLine("Se envió: " + resultado);

                    bufferTx = Encoding.UTF8.GetBytes(resultado.ToString());
                    flujo.Write(bufferTx, 0, bufferTx.Length);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al manejar el cliente: " + ex.Message);
            }
            finally
            {
                flujo?.Close();
                cliente?.Close();
            }
        }
    }
}