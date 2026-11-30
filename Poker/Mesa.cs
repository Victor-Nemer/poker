using System;
using System.Collections.Generic;

namespace Poker
{
    public enum EstadoApuesta
    {
        TurnoJugador,   // La IA subio: el jugador debe igualar, volver a subir o retirarse
        Comparar,       // Apuestas igualadas: se muestran las cartas
        IaSeRetira      // El jugador se lleva el pozo
    }

    public class RespuestaApuesta
    {
        public EstadoApuesta Estado { get; set; }
        public DecisionApuestaIA DecisionIA { get; set; }
        public int SubidaIA { get; set; }
        public int PozoGanado { get; set; }
    }

    /// <summary>
    /// Fichas, pozo y turnos de apuesta. No depende de la interfaz.
    /// </summary>
    public class Mesa
    {
        public const int FichasIniciales = 1000;
        public const int Ante = 50;
        public const int MaximoSubidasIA = 2;

        public int FichasJugador { get; private set; }
        public int FichasIA { get; private set; }
        public int Pozo { get; private set; }

        /// <summary>Fichas que el jugador debe poner para igualar la ultima subida de la IA.</summary>
        public int PorIgualar { get; private set; }

        private int subidasIA;

        public Mesa()
        {
            NuevaPartida();
        }

        public bool PuedeIniciarMano
        {
            get { return FichasJugador >= Ante && FichasIA >= Ante; }
        }

        /// <summary>Lo maximo que el jugador puede subir sin que alguien quede en negativo.</summary>
        public int MaximaSubidaJugador
        {
            get { return Math.Max(0, Math.Min(FichasJugador - PorIgualar, FichasIA)); }
        }

        public void NuevaPartida()
        {
            FichasJugador = FichasIniciales;
            FichasIA = FichasIniciales;
            Pozo = 0;
            PorIgualar = 0;
            subidasIA = 0;
        }

        public void CobrarAnte()
        {
            FichasJugador -= Ante;
            FichasIA -= Ante;
            Pozo = Ante * 2;
            PorIgualar = 0;
            subidasIA = 0;
        }

        /// <summary>
        /// El jugador iguala lo pendiente y, si quiere, sube. Con subida 0 pasa o iguala.
        /// </summary>
        public RespuestaApuesta JugadorApuesta(int subida, List<Carta> manoIA, MotorIA motor)
        {
            subida = Math.Max(0, Math.Min(subida, MaximaSubidaJugador));
            bool soloIguala = PorIgualar > 0 && subida == 0;

            int pago = PorIgualar + subida;
            FichasJugador -= pago;
            Pozo += pago;
            PorIgualar = 0;

            if (soloIguala)
            {
                return new RespuestaApuesta { Estado = EstadoApuesta.Comparar };
            }

            int maximoIA = Math.Max(0, Math.Min(FichasIA - subida, FichasJugador));
            if (subidasIA >= MaximoSubidasIA)
            {
                maximoIA = 0;
            }

            DecisionApuestaIA decision = motor.DecidirApuesta(manoIA, subida, maximoIA);

            // Sin apuesta que igualar no tiene sentido retirarse
            if (decision.Accion == AccionApuesta.Retirarse && subida > 0)
            {
                return new RespuestaApuesta
                {
                    Estado = EstadoApuesta.IaSeRetira,
                    DecisionIA = decision,
                    PozoGanado = EntregarPozoAJugador()
                };
            }

            FichasIA -= subida;
            Pozo += subida;

            int subidaIA = decision.Accion == AccionApuesta.Subir
                ? Math.Max(0, Math.Min(decision.MontoSubida, maximoIA))
                : 0;

            if (subidaIA > 0)
            {
                FichasIA -= subidaIA;
                Pozo += subidaIA;
                PorIgualar = subidaIA;
                subidasIA++;
                return new RespuestaApuesta
                {
                    Estado = EstadoApuesta.TurnoJugador,
                    DecisionIA = decision,
                    SubidaIA = subidaIA
                };
            }

            return new RespuestaApuesta { Estado = EstadoApuesta.Comparar, DecisionIA = decision };
        }

        /// <summary>El jugador se retira y la IA se lleva el pozo.</summary>
        public int JugadorSeRetira()
        {
            return EntregarPozoAIA();
        }

        /// <summary>Reparte el pozo segun el resultado: positivo gana el jugador, negativo la IA.</summary>
        public int RepartirPozo(int comparacion)
        {
            if (comparacion > 0)
            {
                return EntregarPozoAJugador();
            }
            if (comparacion < 0)
            {
                return EntregarPozoAIA();
            }

            int total = Pozo;
            FichasJugador += total / 2;
            FichasIA += total - total / 2;
            Pozo = 0;
            PorIgualar = 0;
            return total;
        }

        private int EntregarPozoAJugador()
        {
            int total = Pozo;
            FichasJugador += total;
            Pozo = 0;
            PorIgualar = 0;
            return total;
        }

        private int EntregarPozoAIA()
        {
            int total = Pozo;
            FichasIA += total;
            Pozo = 0;
            PorIgualar = 0;
            return total;
        }
    }
}
