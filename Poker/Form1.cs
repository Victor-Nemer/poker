using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Poker
{
    public partial class Form1 : Form
    {
        private const int PosicionYJugador = 484;
        private const int DesplazamientoSeleccion = 15;

        private Baraja baraja;
        private MotorIA motorIA;
        private DecisionIA decisionActualIA;
        private List<Carta> manoJugador;
        private List<Carta> manoIA;

        private PictureBox[] cuadrosJugador;
        private PictureBox[] cuadrosIA;
        private Label[] etiquetasSeleccion;

        private bool rondaActiva;
        private bool cambioRealizado;
        private bool faseApuesta;

        private readonly Mesa mesa = new Mesa();
        private int apuestaActual = 0;

        private int victoriasJugador = 0;
        private int victoriasIA = 0;
        private int empates = 0;

        public Form1()
        {
            InitializeComponent();
            baraja = new Baraja();
            motorIA = new MotorIA();
            manoJugador = new List<Carta>();
            manoIA = new List<Carta>();

            cuadrosJugador = new PictureBox[] { picJugador0, picJugador1, picJugador2, picJugador3, picJugador4 };
            cuadrosIA = new PictureBox[] { picIA0, picIA1, picIA2, picIA3, picIA4 };
            etiquetasSeleccion = new Label[] { lblSel0, lblSel1, lblSel2, lblSel3, lblSel4 };

            CargarImagenesInterfaz();
            CargarListaEscenarios();
        }

        private void CargarImagenesInterfaz()
        {
            AsignarImagenPictureBox(picPozo, CargarImagenCarta("ficha_pozo.png"));
            AsignarImagenPictureBox(picMazo, CargarImagenCarta("reverso.png"));
            AsignarImagenPictureBox(picFicha25, CargarImagenCarta("ficha_25.png"));
            AsignarImagenPictureBox(picFicha50, CargarImagenCarta("ficha_50.png"));
            AsignarImagenPictureBox(picFicha100, CargarImagenCarta("ficha_100.png"));
            AsignarImagenPictureBox(picFicha250, CargarImagenCarta("ficha_250.png"));
        }

        private void CargarListaEscenarios()
        {
            List<EscenarioDemo> escenarios = PruebasPoker.ObtenerEscenariosDemo();
            cmbEscenarios.Items.Clear();
            for (int i = 0; i < escenarios.Count; i++)
            {
                cmbEscenarios.Items.Add(escenarios[i]);
            }
            if (cmbEscenarios.Items.Count > 0)
            {
                cmbEscenarios.SelectedIndex = 0;
            }
        }

        private void btnRepartir_Click(object sender, EventArgs e)
        {
            if (rondaActiva)
            {
                return;
            }

            baraja.Reiniciar();
            baraja.Barajar();

            manoJugador = baraja.RepartirMano(5);
            manoIA = baraja.RepartirMano(5);

            IniciarRonda("Selecciona las cartas a cambiar y presiona 'Cambiar Cartas'.",
                "Esperando tu turno...");
        }

        private void btnCargarEscenario_Click(object sender, EventArgs e)
        {
            EscenarioDemo escenario = cmbEscenarios.SelectedItem as EscenarioDemo;
            if (escenario == null || rondaActiva)
            {
                return;
            }

            PruebasPoker.PrepararEscenarioEnBaraja(escenario, baraja, out manoJugador, out manoIA);
            IniciarRonda("Escenario cargado: " + escenario.Nombre,
                "IA lista para evaluar su mano.");
        }

        private void IniciarRonda(string mensajeEstado, string mensajeIA)
        {
            if (!mesa.PuedeIniciarMano)
            {
                ReiniciarPartida();
            }

            mesa.CobrarAnte();
            apuestaActual = 0;

            rondaActiva = true;
            cambioRealizado = false;
            faseApuesta = false;
            decisionActualIA = null;

            btnRepartir.Enabled = false;
            btnRepartir.Text = "Repartir Nueva Mano";
            btnCargarEscenario.Enabled = false;
            btnCambiar.Enabled = true;
            btnCambiar.Text = "Cambiar Cartas (0)";
            HabilitarControlesApuesta(false);
            ActualizarMarcador();

            MostrarCartasJugador();
            MostrarCartasIA(true);

            ResultadoEvaluacion evalInicial = EvaluadorManos.Evaluar(manoJugador);
            lblManoJugador.Text = "Tu jugada actual: " + evalInicial.DescripcionDetallada;
            lblEstado.Text = mensajeEstado;
            lblDecisionIA.Text = mensajeIA;
            ActualizarTextoApuesta();
            ActualizarTextoFichas();
            ActualizarTextoMazo();
        }

        private void CuadroJugador_Click(object sender, EventArgs e)
        {
            if (!rondaActiva || cambioRealizado)
            {
                return;
            }

            PictureBox cuadro = sender as PictureBox;
            int indice = Array.IndexOf(cuadrosJugador, cuadro);
            if (indice < 0 || indice >= manoJugador.Count)
            {
                return;
            }

            Carta carta = manoJugador[indice];
            carta.Seleccionada = !carta.Seleccionada;

            cuadro.Top = carta.Seleccionada ? PosicionYJugador - DesplazamientoSeleccion : PosicionYJugador;
            etiquetasSeleccion[indice].Visible = carta.Seleccionada;
            btnCambiar.Text = "Cambiar Cartas (" + ContarSeleccionadas() + ")";
        }

        private void btnCambiar_Click(object sender, EventArgs e)
        {
            if (!rondaActiva || cambioRealizado)
            {
                return;
            }

            for (int i = 0; i < manoJugador.Count; i++)
            {
                if (manoJugador[i].Seleccionada)
                {
                    manoJugador[i] = baraja.RepartirCarta();
                }
                manoJugador[i].Seleccionada = false;
                etiquetasSeleccion[i].Visible = false;
            }

            decisionActualIA = motorIA.DecidirCambios(manoIA);
            for (int i = 0; i < decisionActualIA.IndicesACambiar.Count; i++)
            {
                int idx = decisionActualIA.IndicesACambiar[i];
                manoIA[idx] = baraja.RepartirCarta();
            }

            cambioRealizado = true;
            faseApuesta = true;
            btnCambiar.Enabled = false;
            btnCambiar.Text = "Cambiar Cartas (0)";

            MostrarCartasJugador();
            MostrarCartasIA(true);
            ActualizarTextoMazo();

            ResultadoEvaluacion evalJugador = EvaluadorManos.Evaluar(manoJugador);
            lblManoJugador.Text = "Tu jugada actual: " + evalJugador.DescripcionDetallada;

            apuestaActual = Math.Min(50, mesa.MaximaSubidaJugador);
            ActualizarTextoApuesta();
            HabilitarControlesApuesta(true);

            lblDecisionIA.Text = "La IA cambio " + decisionActualIA.IndicesACambiar.Count + " carta(s). Esperando tu apuesta...";
            lblEstado.Text = "Usa las fichas para apostar o presiona 'Retirarse'.";
        }

        private void picFicha25_Click(object sender, EventArgs e)
        {
            AgregarApuesta(25);
        }

        private void picFicha50_Click(object sender, EventArgs e)
        {
            AgregarApuesta(50);
        }

        private void picFicha100_Click(object sender, EventArgs e)
        {
            AgregarApuesta(100);
        }

        private void picFicha250_Click(object sender, EventArgs e)
        {
            AgregarApuesta(250);
        }

        private void btnLimpiarApuesta_Click(object sender, EventArgs e)
        {
            if (!rondaActiva || !faseApuesta)
            {
                return;
            }

            apuestaActual = 0;
            ActualizarTextoApuesta();
        }

        private void AgregarApuesta(int monto)
        {
            if (!rondaActiva || !faseApuesta)
            {
                return;
            }

            apuestaActual = Math.Min(apuestaActual + monto, mesa.MaximaSubidaJugador);
            ActualizarTextoApuesta();
        }

        private void btnApostar_Click(object sender, EventArgs e)
        {
            if (!rondaActiva || !faseApuesta)
            {
                return;
            }

            RespuestaApuesta respuesta = mesa.JugadorApuesta(apuestaActual, manoIA, motorIA);

            if (respuesta.Estado == EstadoApuesta.TurnoJugador)
            {
                apuestaActual = 0;
                ActualizarTextoApuesta();
                ActualizarTextoFichas();
                lblDecisionIA.Text = "La IA sube $" + respuesta.SubidaIA + ".";
                lblEstado.Text = "Iguala, usa las fichas para volver a subir o retirate.";
                return;
            }

            if (respuesta.Estado == EstadoApuesta.IaSeRetira)
            {
                victoriasJugador++;
                lblDecisionIA.Text = TextoCambioIA() + respuesta.DecisionIA.Explicacion;
                lblEstado.Text = "La IA se retiro. Ganaste el pozo (+$" + respuesta.PozoGanado + ").";
                TerminarMano();
                return;
            }

            CompararManos(respuesta.DecisionIA);
        }

        private void CompararManos(DecisionApuestaIA decisionIA)
        {
            ResultadoEvaluacion evalJugador = EvaluadorManos.Evaluar(manoJugador);
            ResultadoEvaluacion evalIA = EvaluadorManos.Evaluar(manoIA);
            int comparacion = evalJugador.CompararCon(evalIA);
            int pozoGanado = mesa.RepartirPozo(comparacion);

            if (comparacion > 0)
            {
                victoriasJugador++;
                lblEstado.Text = string.Format("Ganaste +${0} con {1} contra {2}.",
                    pozoGanado, evalJugador.DescripcionDetallada, evalIA.DescripcionDetallada);
            }
            else if (comparacion < 0)
            {
                victoriasIA++;
                lblEstado.Text = string.Format("Gana la Computadora (+${0}) con {1} contra {2}.",
                    pozoGanado, evalIA.DescripcionDetallada, evalJugador.DescripcionDetallada);
            }
            else
            {
                empates++;
                lblEstado.Text = string.Format("Empate con {0}. Se reparte el pozo.", evalJugador.DescripcionDetallada);
            }

            string textoApuesta = decisionIA != null ? decisionIA.Explicacion + " | " : "La IA habia subido. | ";
            lblManoJugador.Text = "Tu jugada final: " + evalJugador.DescripcionDetallada;
            lblDecisionIA.Text = TextoCambioIA() + textoApuesta + "Mano final IA: " + evalIA.DescripcionDetallada;

            TerminarMano();
        }

        private string TextoCambioIA()
        {
            return decisionActualIA != null ? decisionActualIA.Explicacion + " | " : "";
        }

        private void TerminarMano()
        {
            HabilitarControlesApuesta(false);
            faseApuesta = false;
            rondaActiva = false;

            MostrarCartasIA(false);
            ActualizarTextoFichas();
            ActualizarMarcador();

            btnCambiar.Enabled = false;
            btnRepartir.Enabled = true;
            btnCargarEscenario.Enabled = true;

            if (!mesa.PuedeIniciarMano)
            {
                MostrarFinDePartida();
            }
        }

        private void MostrarFinDePartida()
        {
            string resultado = mesa.FichasJugador > mesa.FichasIA
                ? "GANASTE LA PARTIDA: la computadora se quedo sin fichas."
                : "PERDISTE LA PARTIDA: te quedaste sin fichas.";

            lblEstado.Text = resultado;
            btnRepartir.Text = "Nueva Partida";
        }

        private void ReiniciarPartida()
        {
            mesa.NuevaPartida();
            victoriasJugador = 0;
            victoriasIA = 0;
            empates = 0;
        }

        private void btnRetirarse_Click(object sender, EventArgs e)
        {
            if (!rondaActiva || !faseApuesta)
            {
                return;
            }

            mesa.JugadorSeRetira();
            victoriasIA++;

            lblDecisionIA.Text = decisionActualIA != null ? decisionActualIA.Explicacion : "La IA gana por retiro.";
            lblEstado.Text = "Te retiraste. La computadora gana el pozo.";
            TerminarMano();
        }

        private void btnPruebas_Click(object sender, EventArgs e)
        {
            string reporte;
            PruebasPoker.EjecutarBateriaPruebas(out reporte);
            MessageBox.Show(reporte, "Pruebas");
        }

        private int ContarSeleccionadas()
        {
            int total = 0;
            for (int i = 0; i < manoJugador.Count; i++)
            {
                if (manoJugador[i].Seleccionada)
                {
                    total++;
                }
            }
            return total;
        }

        private void HabilitarControlesApuesta(bool habilitar)
        {
            picFicha25.Enabled = habilitar;
            picFicha50.Enabled = habilitar;
            picFicha100.Enabled = habilitar;
            picFicha250.Enabled = habilitar;
            btnLimpiarApuesta.Enabled = habilitar;
            btnApostar.Enabled = habilitar;
            btnRetirarse.Enabled = habilitar;
        }

        private void MostrarCartasJugador()
        {
            for (int i = 0; i < 5; i++)
            {
                cuadrosJugador[i].Top = manoJugador[i].Seleccionada
                    ? PosicionYJugador - DesplazamientoSeleccion
                    : PosicionYJugador;
                etiquetasSeleccion[i].Visible = manoJugador[i].Seleccionada;
                AsignarImagenPictureBox(cuadrosJugador[i], CargarImagenCarta(manoJugador[i].ObtenerNombreArchivo()));
            }
        }

        private void MostrarCartasIA(bool bocaAbajo)
        {
            for (int i = 0; i < 5; i++)
            {
                string archivo = bocaAbajo ? "reverso.png" : manoIA[i].ObtenerNombreArchivo();
                AsignarImagenPictureBox(cuadrosIA[i], CargarImagenCarta(archivo));
            }
        }

        private Image CargarImagenCarta(string nombreArchivo)
        {
            string ruta = Path.Combine(Application.StartupPath, "Cartas", nombreArchivo);
            if (!File.Exists(ruta))
            {
                return null;
            }

            return Image.FromFile(ruta);
        }

        private void AsignarImagenPictureBox(PictureBox cuadro, Image nuevaImagen)
        {
            Image imagenAnterior = cuadro.Image;
            cuadro.Image = nuevaImagen;
            if (imagenAnterior != null)
            {
                imagenAnterior.Dispose();
            }
        }

        private void ActualizarTextoApuesta()
        {
            if (mesa.PorIgualar > 0)
            {
                lblApuestaActual.Text = "Igualar: $" + mesa.PorIgualar + "\r\nSubes: $" + apuestaActual;
                btnApostar.Text = (apuestaActual == 0) ? "Igualar" : "Subir";
            }
            else
            {
                lblApuestaActual.Text = "Apuesta:\r\n$" + apuestaActual;
                btnApostar.Text = (apuestaActual == 0) ? "Pasar" : "Apostar";
            }
        }

        private void ActualizarTextoMazo()
        {
            lblMazo.Text = "Baraja:\r\n" + baraja.CartasRestantes + " cartas";
        }

        private void ActualizarTextoFichas()
        {
            lblPozo.Text = "$" + mesa.Pozo;
            lblFichasJugador.Text = "Jugador: $" + mesa.FichasJugador;
            lblFichasIA.Text = "Computadora: $" + mesa.FichasIA;
        }

        private void ActualizarMarcador()
        {
            lblMarcador.Text = string.Format(
                "Jugador: {0}\r\nComputadora: {1}\r\nEmpates: {2}",
                victoriasJugador, victoriasIA, empates);
        }
    }
}