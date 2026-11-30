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
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Net.Sockets;
using Protocolo;

namespace Cliente
{
    public partial class FrmValidador : Form
    {
        private TcpClient remoto;
        private NetworkStream flujo;

        public FrmValidador()
        {
            InitializeComponent();
        }

        private void FrmValidador_Load(object sender, EventArgs e)
        {
            try
            {
                remoto = new TcpClient("127.0.0.1", 8080);
                flujo = remoto.GetStream();
            }
            catch (SocketException ex)
            {
                MessageBox.Show("No se puedo establecer conexión " + ex.Message,
                    "ERROR");
            }

            panPlaca.Enabled = false;
            chkLunes.Enabled = false;
            chkMartes.Enabled = false;
            chkMiercoles.Enabled = false;
            chkJueves.Enabled = false;
            chkViernes.Enabled = false;
            chkDomingo.Enabled = false;
            chkSabado.Enabled = false;
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            string usuario = txtUsuario.Text;
            string contraseña = txtPassword.Text;
            if (usuario == "" || contraseña == "")
            {
                MessageBox.Show("Se requiere el ingreso de usuario y contraseña",
                    "ADVERTENCIA");
                return;
            }

            // Se arma la solicitud a través de Protocolo, ya no con "new Pedido".
            Protocolo.Protocolo pedido = Protocolo.Protocolo.CrearPedido(
                "INGRESO", new[] { usuario, contraseña });

            Protocolo.Protocolo respuesta = HazOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            if (respuesta.Estado == "OK" && respuesta.Mensaje == "ACCESO_CONCEDIDO")
            {
                panPlaca.Enabled = true;
                panLogin.Enabled = false;
                MessageBox.Show("Acceso concedido", "INFORMACIÓN");
                txtModelo.Focus();
            }
            else if (respuesta.Estado == "NOK" && respuesta.Mensaje == "ACCESO_NEGADO")
            {
                panPlaca.Enabled = false;
                panLogin.Enabled = true;
                MessageBox.Show("No se pudo ingresar, revise credenciales",
                    "ERROR");
                txtUsuario.Focus();
            }
        }

        /// <summary>
        /// Envoltorio sobre Protocolo.HazOperacion: conserva en Cliente
        /// únicamente el manejo de errores propio de la UI; el envío y la
        /// recepción por socket se implementan íntegramente en Protocolo.
        /// </summary>
        private Protocolo.Protocolo HazOperacion(Protocolo.Protocolo pedido)
        {
            if (flujo == null)
            {
                MessageBox.Show("No hay conexión", "ERROR");
                return null;
            }

            Protocolo.Protocolo respuesta = Protocolo.Protocolo.HazOperacion(flujo, pedido);

            if (respuesta == null)
            {
                MessageBox.Show("Error al intentar transmitir", "ERROR");
            }

            return respuesta;
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            string modelo = txtModelo.Text;
            string marca = txtMarca.Text;
            string placa = txtPlaca.Text;

            Protocolo.Protocolo pedido = Protocolo.Protocolo.CrearPedido(
                "CALCULO", new[] { modelo, marca, placa });

            Protocolo.Protocolo respuesta = HazOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");
                chkLunes.Checked = false;
                chkMartes.Checked = false;
                chkMiercoles.Checked = false;
                chkJueves.Checked = false;
                chkViernes.Checked = false;
            }
            else
            {
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("Se recibió: " + respuesta.Mensaje,
                    "INFORMACIÓN");
                byte resultado = Byte.Parse(partes[1]);
                switch (resultado)
                {
                    case 0b00100000:
                        chkLunes.Checked = true;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00010000:
                        chkMartes.Checked = true;
                        chkLunes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00001000:
                        chkMiercoles.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000100:
                        chkJueves.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000010:
                        chkViernes.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        break;
                    default:
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                }
            }
        }

        private void btnNumConsultas_Click(object sender, EventArgs e)
        {
            String mensaje = "hola";

            Protocolo.Protocolo pedido = Protocolo.Protocolo.CrearPedido(
                "CONTADOR", new[] { mensaje });

            Protocolo.Protocolo respuesta = HazOperacion(pedido);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error", "ERROR");
                return;
            }

            if (respuesta.Estado == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");
            }
            else
            {
                var partes = respuesta.Mensaje.Split(' ');
                MessageBox.Show("El número de pedidos recibidos en este cliente es " + partes[0],
                    "INFORMACIÓN");
            }
        }

        private void FrmValidador_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (flujo != null)
                flujo.Close();
            if (remoto != null)
                if (remoto.Connected)
                    remoto.Close();
        }
    }
}