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
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Protocolo
{
    // internal: solo visible dentro del proyecto Protocolo.
    internal class Pedido
    {
        public string Comando { get; set; }
        public string[] Parametros { get; set; }

        public static Pedido Procesar(string mensaje)
        {
            var partes = mensaje.Split(' ');
            return new Pedido
            {
                Comando = partes[0].ToUpper(),
                Parametros = partes.Skip(1).ToArray()
            };
        }

        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}";
        }
    }

    // internal: solo visible dentro del proyecto Protocolo.
    internal class Respuesta
    {
        public string Estado { get; set; }
        public string Mensaje { get; set; }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }
    }

    /// <summary>
    /// Única clase pública del proyecto. Hace uso de Pedido y Respuesta
    /// internamente, pero hacia afuera (Cliente y Servidor) expone un
    /// único tipo, Protocolo, que representa tanto el pedido enviado
    /// como la respuesta recibida/calculada.
    /// </summary>
    public class Protocolo
    {
        // Número de pedidos de tipo CALCULO atendidos por cada cliente.
        // Antes vivía como campo estático dentro de la clase Servidor.
        private static readonly Dictionary<string, int> listadoClientes
            = new Dictionary<string, int>();

        public string Comando { get; private set; }
        public string[] Parametros { get; private set; }
        public string Estado { get; private set; }
        public string Mensaje { get; private set; }

        private Protocolo() { }

        /// <summary>
        /// Construye, del lado del cliente, el pedido que se va a enviar.
        /// </summary>
        public static Protocolo CrearPedido(string comando, string[] parametros)
        {
            return new Protocolo { Comando = comando, Parametros = parametros };
        }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}";
        }

        // ---------------------------------------------------------------
        // Lado cliente
        // ---------------------------------------------------------------

        /// <summary>
        /// Envía la solicitud al servidor a través del flujo (NetworkStream)
        /// indicado y devuelve un nuevo Protocolo con la respuesta ya
        /// incorporada. Antes implementado de forma independiente en
        /// Cliente.FrmValidador.HazOperacion.
        /// </summary>
        public static Protocolo HazOperacion(NetworkStream flujo, Protocolo solicitud)
        {
            if (flujo == null)
            {
                return null;
            }

            try
            {
                // Se arma el Pedido internamente a partir de la solicitud.
                Pedido pedido = new Pedido
                {
                    Comando = solicitud.Comando,
                    Parametros = solicitud.Parametros
                };

                byte[] bufferTx = Encoding.UTF8.GetBytes(pedido.ToString());
                flujo.Write(bufferTx, 0, bufferTx.Length);

                byte[] bufferRx = new byte[1024];
                int bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length);
                string mensaje = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);

                var partes = mensaje.Split(' ');
                Respuesta respuesta = new Respuesta
                {
                    Estado = partes[0],
                    Mensaje = string.Join(" ", partes.Skip(1).ToArray())
                };

                // Se combina la solicitud original con la respuesta recibida.
                return new Protocolo
                {
                    Comando = solicitud.Comando,
                    Parametros = solicitud.Parametros,
                    Estado = respuesta.Estado,
                    Mensaje = respuesta.Mensaje
                };
            }
            catch (SocketException)
            {
                return null;
            }
        }

        // ---------------------------------------------------------------
        // Lado servidor
        // ---------------------------------------------------------------

        /// <summary>
        /// Recibe el mensaje crudo leído del socket, lo interpreta como
        /// Pedido, resuelve la Respuesta correspondiente y devuelve
        /// ambos combinados en un Protocolo. Antes implementado de forma
        /// independiente en Servidor.Servidor.ResolverPedido.
        /// </summary>
        public static Protocolo ResolverPedido(string mensajeRecibido, string direccionCliente)
        {
            Pedido pedido = Pedido.Procesar(mensajeRecibido);

            Respuesta respuesta = new Respuesta
            { Estado = "NOK", Mensaje = "Comando no reconocido" };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    if (pedido.Parametros.Length == 2 &&
                        pedido.Parametros[0] == "root" &&
                        pedido.Parametros[1] == "admin20")
                    {
                        respuesta = new Random().Next(2) == 0
                            ? new Respuesta { Estado = "OK", Mensaje = "ACCESO_CONCEDIDO" }
                            : new Respuesta { Estado = "NOK", Mensaje = "ACCESO_NEGADO" };
                    }
                    else
                    {
                        respuesta.Mensaje = "ACCESO_NEGADO";
                    }
                    break;

                case "CALCULO":
                    if (pedido.Parametros.Length == 3)
                    {
                        string modelo = pedido.Parametros[0];
                        string marca = pedido.Parametros[1];
                        string placa = pedido.Parametros[2];
                        if (ValidarPlaca(placa))
                        {
                            byte indicadorDia = ObtenerIndicadorDia(placa);
                            respuesta = new Respuesta
                            { Estado = "OK", Mensaje = $"{placa} {indicadorDia}" };
                            ContadorCliente(direccionCliente);
                        }
                        else
                        {
                            respuesta.Mensaje = "Placa no válida";
                        }
                    }
                    break;

                case "CONTADOR":
                    if (listadoClientes.ContainsKey(direccionCliente))
                    {
                        respuesta = new Respuesta
                        { Estado = "OK", Mensaje = listadoClientes[direccionCliente].ToString() };
                    }
                    else
                    {
                        respuesta.Mensaje = "No hay solicitudes previas";
                    }
                    break;
            }

            // Se combina el pedido recibido con la respuesta calculada.
            return new Protocolo
            {
                Comando = pedido.Comando,
                Parametros = pedido.Parametros,
                Estado = respuesta.Estado,
                Mensaje = respuesta.Mensaje
            };
        }

        // Valida que la placa tenga el formato AAA1234 (3 letras, 4 dígitos).
        private static bool ValidarPlaca(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        // Determina, a partir del último dígito de la placa, el día de
        // restricción vehicular (pico y placa) que corresponde.
        private static byte ObtenerIndicadorDia(string placa)
        {
            int ultimoDigito = int.Parse(placa.Substring(6, 1));
            switch (ultimoDigito)
            {
                case 1:
                case 2:
                    return 0b00100000; // Lunes
                case 3:
                case 4:
                    return 0b00010000; // Martes
                case 5:
                case 6:
                    return 0b00001000; // Miércoles
                case 7:
                case 8:
                    return 0b00000100; // Jueves
                case 9:
                case 0:
                    return 0b00000010; // Viernes
                default:
                    return 0;
            }
        }

        // Lleva la cuenta de cuántos pedidos CALCULO ha hecho cada cliente.
        private static void ContadorCliente(string direccionCliente)
        {
            if (listadoClientes.ContainsKey(direccionCliente))
            {
                listadoClientes[direccionCliente]++;
            }
            else
            {
                listadoClientes[direccionCliente] = 1;
            }
        }
    }
}
