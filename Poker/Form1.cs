using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Poker
{
    public partial class Form1 : Form
    {
        private enum Fase
        {
            Inicio,
            Descarte,
            Apuesta,
            FinMano,
            FinPartida
        }

        private const int DesplazamientoSeleccion = 15;
        private const int ApuestaSugerida = 50;
        private const int PasoApuesta = 25;
        private const int PasosVolteo = 4;
        private const int MilisegundosPorPaso = 15;
        private const int BordeResalte = 5;
        private static readonly Color ColorResalte = Color.FromArgb(255, 199, 44);

        private Baraja baraja;
        private readonly MotorIA motorJuego = new MotorIA(new Random());
        private readonly MotorIA motorDemo = new MotorIA();
        private MotorIA motorIA;
        private string fraseIA;
        private string analisisIA;
        private DecisionIA decisionActualIA;
        private List<Carta> manoJugador;
        private List<Carta> manoIA;

        private PictureBox[] cuadrosJugador;
        private PictureBox[] cuadrosIA;
        private Label[] etiquetasSeleccion;

        private readonly Mesa mesa = new Mesa();
        private Fase fase = Fase.Inicio;
        private int apuestaActual = 0;

        private int victoriasJugador = 0;
        private int victoriasIA = 0;
        private int empates = 0;
        private int racha = 0;
        private int mejorRacha = 0;

        // Mientras las cartas se voltean no se aceptan acciones
        private bool animando = false;

        // Controles de demostracion, ocultos hasta presionar F12
        private bool modoPruebas = false;

        public Form1()
        {
            InitializeComponent();
            baraja = new Baraja();
            motorIA = motorJuego;
            manoJugador = new List<Carta>();
            manoIA = new List<Carta>();

            cuadrosJugador = new PictureBox[] { picJugador0, picJugador1, picJugador2, picJugador3, picJugador4 };
            cuadrosIA = new PictureBox[] { picIA0, picIA1, picIA2, picIA3, picIA4 };
            etiquetasSeleccion = new Label[] { lblSel0, lblSel1, lblSel2, lblSel3, lblSel4 };

            CargarImagenesInterfaz();
            CargarListaEscenarios();
            fraseIA = lblDecisionIA.Text;
            ActualizarControles();
            ActiveControl = btnAccion;
        }

        private void CargarImagenesInterfaz()
        {
            AsignarImagenPictureBox(picPozo, CargarImagenCarta("ficha_pozo.png"));
            AsignarImagenPictureBox(picMazo, CargarImagenCarta("reverso.png"));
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

        // ---------- Controles principales ----------

        private void btnAccion_Click(object sender, EventArgs e)
        {
            EjecutarAccionPrincipal();
        }

        private async void EjecutarAccionPrincipal()
        {
            if (animando)
            {
                return;
            }

            switch (fase)
            {
                case Fase.Inicio:
                case Fase.FinMano:
                case Fase.FinPartida:
                    await RepartirMano();
                    break;
                case Fase.Descarte:
                    await CambiarCartas();
                    break;
                case Fase.Apuesta:
                    await Apostar();
                    break;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F12)
            {
                AlternarModoPruebas();
                return true;
            }

            // La lista de escenarios usa el teclado para si misma
            if (cmbEscenarios.Focused)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            // Un boton con el foco responde a Espacio y Enter con su propia accion
            bool confirmar = keyData == Keys.Space || keyData == Keys.Enter;
            if (confirmar && ActiveControl is Button && (ActiveControl != btnAccion || keyData == Keys.Space))
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (keyData == Keys.Space || keyData == Keys.Enter)
            {
                EjecutarAccionPrincipal();
                return true;
            }

            if (keyData == Keys.Escape)
            {
                Retirarse();
                return true;
            }

            if (fase == Fase.Apuesta && (keyData == Keys.Right || keyData == Keys.Up))
            {
                MoverDeslizador(1);
                return true;
            }

            if (fase == Fase.Apuesta && (keyData == Keys.Left || keyData == Keys.Down))
            {
                MoverDeslizador(-1);
                return true;
            }

            if (keyData >= Keys.D1 && keyData <= Keys.D5)
            {
                AlternarCarta(keyData - Keys.D1);
                return true;
            }

            if (keyData >= Keys.NumPad1 && keyData <= Keys.NumPad5)
            {
                AlternarCarta(keyData - Keys.NumPad1);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ActualizarControles()
        {
            switch (fase)
            {
                case Fase.Inicio:
                    btnAccion.Text = "Repartir";
                    break;
                case Fase.Descarte:
                    int n = ContarSeleccionadas();
                    btnAccion.Text = n == 0 ? "No cambiar" : n == 1 ? "Cambiar 1 carta" : "Cambiar " + n + " cartas";
                    break;
                case Fase.Apuesta:
                    btnAccion.Text = TextoBotonApuesta();
                    break;
                case Fase.FinMano:
                    btnAccion.Text = "Siguiente mano";
                    break;
                case Fase.FinPartida:
                    btnAccion.Text = "Nueva partida";
                    break;
            }

            btnRetirarse.Visible = fase == Fase.Apuesta;
            pnlApuestas.Visible = fase == Fase.Apuesta;
            btnCargarEscenario.Enabled = fase != Fase.Descarte && fase != Fase.Apuesta;

            string titulo = mesa.PorIgualar > 0 ? "Subes:" : "Apuesta:";
            lblApuestaActual.Text = titulo + "\r\n$" + apuestaActual;
        }

        private string TextoBotonApuesta()
        {
            if (mesa.PorIgualar > 0)
            {
                return apuestaActual == 0
                    ? "Igualar $" + mesa.PorIgualar
                    : "Igualar y subir $" + apuestaActual;
            }

            if (apuestaActual == 0)
            {
                return "Pasar";
            }

            return apuestaActual == mesa.MaximaSubidaJugador
                ? "Apostar todo ($" + apuestaActual + ")"
                : "Apostar $" + apuestaActual;
        }

        // ---------- Flujo de la mano ----------

        private async Task RepartirMano()
        {
            baraja.Reiniciar();
            baraja.Barajar();

            manoJugador = baraja.RepartirMano(5);
            manoIA = baraja.RepartirMano(5);

            motorIA = motorJuego;
            await IniciarRonda("Elige las cartas que quieras cambiar.", "La IA espera tu turno...");
        }

        private async void btnCargarEscenario_Click(object sender, EventArgs e)
        {
            EscenarioDemo escenario = cmbEscenarios.SelectedItem as EscenarioDemo;
            if (animando || escenario == null || fase == Fase.Descarte || fase == Fase.Apuesta)
            {
                return;
            }

            PruebasPoker.PrepararEscenarioEnBaraja(escenario, baraja, out manoJugador, out manoIA);
            motorIA = motorDemo;
            btnAccion.Focus();
            await IniciarRonda("Escenario cargado: " + escenario.Nombre, "IA lista para evaluar su mano.");
        }

        private async Task IniciarRonda(string mensajeEstado, string mensajeIA)
        {
            if (!mesa.PuedeIniciarMano)
            {
                ReiniciarPartida();
            }

            mesa.CobrarAnte();
            apuestaActual = 0;
            decisionActualIA = null;
            fase = Fase.Descarte;

            QuitarResaltado();
            OcultarCartasIA();
            for (int i = 0; i < 5; i++)
            {
                cuadrosJugador[i].Top = PosicionCarta(i, false);
                etiquetasSeleccion[i].Visible = false;
                AsignarImagenPictureBox(cuadrosJugador[i], CargarImagenCarta("reverso.png"));
            }

            lblManoJugador.Text = "";
            lblEstado.Text = mensajeEstado;
            MostrarMensajeIA(mensajeIA);
            ActualizarTextoFichas();
            ActualizarTextoMazo();
            ActualizarMarcador();
            ActualizarControles();

            animando = true;
            for (int i = 0; i < 5; i++)
            {
                await VoltearCarta(cuadrosJugador[i], manoJugador[i].ObtenerNombreArchivo());
            }
            if (IsDisposed)
            {
                return;
            }
            animando = false;

            ResultadoEvaluacion evalInicial = EvaluadorManos.Evaluar(manoJugador);
            lblManoJugador.Text = "Tu jugada actual: " + evalInicial.DescripcionDetallada;
        }

        private void CuadroJugador_Click(object sender, EventArgs e)
        {
            AlternarCarta(Array.IndexOf(cuadrosJugador, sender as PictureBox));
        }

        private void AlternarCarta(int indice)
        {
            if (animando || fase != Fase.Descarte || indice < 0 || indice >= manoJugador.Count)
            {
                return;
            }

            Carta carta = manoJugador[indice];
            carta.Seleccionada = !carta.Seleccionada;

            cuadrosJugador[indice].Top = PosicionCarta(indice, carta.Seleccionada);
            etiquetasSeleccion[indice].Visible = carta.Seleccionada;
            ActualizarControles();
        }

        private async Task CambiarCartas()
        {
            animando = true;
            for (int i = 0; i < manoJugador.Count; i++)
            {
                if (manoJugador[i].Seleccionada)
                {
                    manoJugador[i] = baraja.RepartirCarta();
                    await VoltearCarta(cuadrosJugador[i], manoJugador[i].ObtenerNombreArchivo());
                    if (IsDisposed)
                    {
                        return;
                    }
                }
                manoJugador[i].Seleccionada = false;
                etiquetasSeleccion[i].Visible = false;
                cuadrosJugador[i].Top = PosicionCarta(i, false);
            }
            animando = false;

            decisionActualIA = motorIA.DecidirCambios(manoIA);
            for (int i = 0; i < decisionActualIA.IndicesACambiar.Count; i++)
            {
                int idx = decisionActualIA.IndicesACambiar[i];
                manoIA[idx] = baraja.RepartirCarta();
            }

            fase = Fase.Apuesta;
            PrepararDeslizador(ApuestaSugerida);

            ActualizarTextoMazo();

            ResultadoEvaluacion evalJugador = EvaluadorManos.Evaluar(manoJugador);
            lblManoJugador.Text = "Tu jugada actual: " + evalJugador.DescripcionDetallada;

            MostrarMensajeIA("La IA cambio " + decisionActualIA.IndicesACambiar.Count + " carta(s). Esperando tu apuesta...");
            lblEstado.Text = "Elige cuanto apostar.";
            ActualizarControles();
        }

        // ---------- Apuestas ----------

        private void trkApuesta_ValueChanged(object sender, EventArgs e)
        {
            // El ultimo paso del deslizador apuesta todo, aunque no sea multiplo de 25
            apuestaActual = Math.Min(trkApuesta.Value * PasoApuesta, mesa.MaximaSubidaJugador);
            ActualizarControles();
        }

        private void PrepararDeslizador(int apuestaInicial)
        {
            int maximo = mesa.MaximaSubidaJugador;
            trkApuesta.Value = 0;
            trkApuesta.Maximum = (maximo + PasoApuesta - 1) / PasoApuesta;
            trkApuesta.Value = Math.Min(apuestaInicial / PasoApuesta, trkApuesta.Maximum);
            apuestaActual = Math.Min(trkApuesta.Value * PasoApuesta, maximo);
            lblMaximo.Text = "Maximo:\r\n$" + maximo;
        }

        private void MoverDeslizador(int pasos)
        {
            trkApuesta.Value = Math.Max(trkApuesta.Minimum, Math.Min(trkApuesta.Maximum, trkApuesta.Value + pasos));
        }

        private async Task Apostar()
        {
            RespuestaApuesta respuesta = mesa.JugadorApuesta(apuestaActual, manoIA, motorIA);
            apuestaActual = 0;

            if (respuesta.Estado == EstadoApuesta.TurnoJugador)
            {
                PrepararDeslizador(0);
                ActualizarTextoFichas();
                MostrarMensajeIA("IA: " + respuesta.DecisionIA.Frase);
                lblEstado.Text = "La IA subio $" + respuesta.SubidaIA + ". Iguala, vuelve a subir o retirate.";
                ActualizarControles();
                return;
            }

            if (respuesta.Estado == EstadoApuesta.IaSeRetira)
            {
                MostrarMensajeIA("IA: " + respuesta.DecisionIA.Frase,
                    TextoCambioIA() + respuesta.DecisionIA.Explicacion);
                await TerminarMano("La IA se retiro. Ganaste el pozo (+$" + respuesta.PozoGanado + ").", 1, false);
                return;
            }

            await CompararManos(respuesta.DecisionIA);
        }

        private async Task CompararManos(DecisionApuestaIA decisionIA)
        {
            ResultadoEvaluacion evalJugador = EvaluadorManos.Evaluar(manoJugador);
            ResultadoEvaluacion evalIA = EvaluadorManos.Evaluar(manoIA);
            int comparacion = evalJugador.CompararCon(evalIA);
            int pozoGanado = mesa.RepartirPozo(comparacion);

            string resultado;

            if (comparacion > 0)
            {
                resultado = string.Format("Ganaste +${0} con {1} contra {2}.",
                    pozoGanado, evalJugador.DescripcionDetallada, evalIA.DescripcionDetallada);
            }
            else if (comparacion < 0)
            {
                resultado = string.Format("Gana la Computadora (+${0}) con {1} contra {2}.",
                    pozoGanado, evalIA.DescripcionDetallada, evalJugador.DescripcionDetallada);
            }
            else
            {
                resultado = string.Format("Empate con {0}. Se reparte el pozo.", evalJugador.DescripcionDetallada);
            }

            string textoApuesta = decisionIA != null ? decisionIA.Explicacion + " | " : "La IA habia subido. | ";
            lblManoJugador.Text = "Tu jugada final: " + evalJugador.DescripcionDetallada;
            MostrarMensajeIA("IA: " + (decisionIA != null ? decisionIA.Frase : "Veamos las cartas."),
                TextoCambioIA() + textoApuesta + "Mano final IA: " + evalIA.DescripcionDetallada);

            await TerminarMano(resultado, comparacion, true);
        }

        private string TextoCambioIA()
        {
            return decisionActualIA != null ? decisionActualIA.Explicacion + " | " : "";
        }

        private void btnRetirarse_Click(object sender, EventArgs e)
        {
            Retirarse();
        }

        private async void Retirarse()
        {
            if (animando || fase != Fase.Apuesta)
            {
                return;
            }

            mesa.JugadorSeRetira();

            MostrarMensajeIA("IA: Gracias por el pozo.",
                decisionActualIA != null ? decisionActualIA.Explicacion : null);
            await TerminarMano("Te retiraste. La computadora gana el pozo.", -1, false);
        }

        // resultado: positivo gana el jugador, negativo la computadora, cero empate
        private async Task TerminarMano(string mensaje, int resultado, bool resaltarGanador)
        {
            fase = Fase.FinMano;
            apuestaActual = 0;
            lblEstado.Text = "Cartas sobre la mesa...";
            ActualizarControles();
            btnAccion.Focus();

            animando = true;
            for (int i = 0; i < 5; i++)
            {
                await VoltearCarta(cuadrosIA[i], manoIA[i].ObtenerNombreArchivo());
            }
            if (IsDisposed)
            {
                return;
            }
            animando = false;

            RegistrarResultado(resultado);
            lblEstado.Text = racha >= 2 && resultado > 0
                ? mensaje + " ¡" + racha + " seguidas!"
                : mensaje;

            if (resaltarGanador)
            {
                if (resultado >= 0)
                {
                    Resaltar(cuadrosJugador, manoJugador);
                }
                if (resultado <= 0)
                {
                    Resaltar(cuadrosIA, manoIA);
                }
            }

            ActualizarTextoFichas();
            ActualizarMarcador();

            if (!mesa.PuedeIniciarMano)
            {
                fase = Fase.FinPartida;
                lblEstado.Text = mesa.FichasJugador > mesa.FichasIA
                    ? "GANASTE LA PARTIDA: la computadora se quedo sin fichas."
                    : "PERDISTE LA PARTIDA: te quedaste sin fichas.";
            }

            ActualizarControles();
        }

        // Un empate no rompe la racha
        private void RegistrarResultado(int resultado)
        {
            if (resultado > 0)
            {
                victoriasJugador++;
                racha++;
                mejorRacha = Math.Max(mejorRacha, racha);
            }
            else if (resultado < 0)
            {
                victoriasIA++;
                racha = 0;
            }
            else
            {
                empates++;
            }
        }

        private void ReiniciarPartida()
        {
            mesa.NuevaPartida();
            victoriasJugador = 0;
            victoriasIA = 0;
            empates = 0;
            racha = 0;
            mejorRacha = 0;
        }

        private void btnPruebas_Click(object sender, EventArgs e)
        {
            string reporte;
            PruebasPoker.EjecutarBateriaPruebas(out reporte);
            MessageBox.Show(reporte, "Pruebas");
        }

        private void AlternarModoPruebas()
        {
            modoPruebas = !modoPruebas;
            lblModoDemo.Visible = modoPruebas;
            cmbEscenarios.Visible = modoPruebas;
            btnCargarEscenario.Visible = modoPruebas;
            btnPruebas.Visible = modoPruebas;
            ActualizarMensajeIA();
            btnAccion.Focus();
        }

        // El analisis tecnico solo existe al terminar la mano y solo se ve en modo pruebas
        private void MostrarMensajeIA(string frase, string analisis = null)
        {
            fraseIA = frase;
            analisisIA = analisis;
            ActualizarMensajeIA();
        }

        private void ActualizarMensajeIA()
        {
            lblDecisionIA.Text = modoPruebas && analisisIA != null ? analisisIA : fraseIA;
        }

        // ---------- Presentacion ----------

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

        // Se calcula a partir de la etiqueta para respetar el escalado de pantalla de Windows
        private int PosicionCarta(int indice, bool seleccionada)
        {
            int baseY = etiquetasSeleccion[indice].Top - cuadrosJugador[indice].Height - 3;
            return seleccionada ? baseY - DesplazamientoSeleccion : baseY;
        }

        private void OcultarCartasIA()
        {
            for (int i = 0; i < 5; i++)
            {
                AsignarImagenPictureBox(cuadrosIA[i], CargarImagenCarta("reverso.png"));
            }
        }

        // Encoge la carta hacia su centro, cambia la imagen y la vuelve a abrir
        private async Task VoltearCarta(PictureBox cuadro, string archivo)
        {
            if (IsDisposed)
            {
                return;
            }

            int izquierda = cuadro.Left;
            int ancho = cuadro.Width;

            for (int paso = PasosVolteo - 1; paso >= -PasosVolteo; paso--)
            {
                if (paso == -1)
                {
                    AsignarImagenPictureBox(cuadro, CargarImagenCarta(archivo));
                }

                int nuevoAncho = Math.Max(1, ancho * (paso >= 0 ? paso : -paso) / PasosVolteo);
                cuadro.SetBounds(izquierda + (ancho - nuevoAncho) / 2, cuadro.Top, nuevoAncho, cuadro.Height);
                await Task.Delay(MilisegundosPorPaso);

                if (IsDisposed)
                {
                    return;
                }
            }

            cuadro.SetBounds(izquierda, cuadro.Top, ancho, cuadro.Height);
        }

        private void Resaltar(PictureBox[] cuadros, List<Carta> mano)
        {
            foreach (int i in EvaluadorManos.IndicesDeLaJugada(mano))
            {
                cuadros[i].Padding = new Padding(BordeResalte);
                cuadros[i].BackColor = ColorResalte;
            }
        }

        private void QuitarResaltado()
        {
            for (int i = 0; i < 5; i++)
            {
                cuadrosJugador[i].Padding = Padding.Empty;
                cuadrosJugador[i].BackColor = Color.Transparent;
                cuadrosIA[i].Padding = Padding.Empty;
                cuadrosIA[i].BackColor = Color.Transparent;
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
                "Jugador: {0}\r\nComputadora: {1}\r\nEmpates: {2}\r\n\r\nRacha: {3}\r\nMejor racha: {4}",
                victoriasJugador, victoriasIA, empates, racha, mejorRacha);
        }
    }
}
