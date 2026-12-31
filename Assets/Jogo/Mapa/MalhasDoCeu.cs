using System.Collections.Generic;
using UnityEngine;
using static Jogo.Mapa.Miniaturas;

namespace Jogo.Mapa
{
    /// <summary>O que voa. Os aviões apontam para +Z e têm comprimento 1; o que cai ou flutua tem o peso em y = 0.</summary>
    public static class MalhasDoCeu
    {
        /// <summary>Deita o torneado: o que era altura vira comprimento, com o nariz em +Z.</summary>
        static readonly Quaternion Deitado = Quaternion.Euler(90f, 0f, 0f);
        /// <summary>Põe de pé uma chapa: o que era largura vira altura.</summary>
        static readonly Quaternion EmPe = Quaternion.Euler(0f, 0f, 90f);
        static readonly float[] Lados = { -1f, 1f };

        public static Mesh Comercial()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Marfim, Torno(20, 0.050f, -0.33f, 0.058f, -0.12f, 0.058f, 0.33f, 0.046f, 0.43f, 0.022f, 0.485f, 0f, 0.5f), Vector3.zero, Deitado);
            Juntar(partes, Pintura, Torno(20, 0f, -0.5f, 0.018f, -0.49f, 0.050f, -0.33f), Vector3.zero, Deitado);
            Juntar(partes, Marfim, Chapa(0.016f, new(-0.05f, 0.13f), new(-0.5f, -0.17f), new(-0.5f, -0.22f), new(-0.05f, -0.06f), new(0.05f, -0.06f), new(0.5f, -0.22f), new(0.5f, -0.17f), new(0.05f, 0.13f)), Vector3.down * 0.022f);
            Juntar(partes, Pintura, Chapa(0.012f, new(-0.02f, -0.36f), new(-0.19f, -0.46f), new(-0.19f, -0.49f), new(-0.02f, -0.45f), new(0.02f, -0.45f), new(0.19f, -0.49f), new(0.19f, -0.46f), new(0.02f, -0.36f)), Vector3.up * 0.012f);
            Juntar(partes, Pintura, Chapa(0.014f, new(0.03f, -0.31f), new(0.03f, -0.46f), new(0.21f, -0.52f), new(0.21f, -0.46f)), Vector3.right * 0.007f, EmPe);
            Juntar(partes, Metal, Caixa(0.062f, 0.024f, 0.045f, 0.010f), new Vector3(0f, 0.034f, 0.415f));
            foreach (var lado in Lados)
                Juntar(partes, Pintura, Torno(14, 0f, -0.07f, 0.020f, -0.06f, 0.034f, 0.01f, 0.034f, 0.07f, 0.022f, 0.075f, 0f, 0.05f), new Vector3(lado * 0.19f, -0.052f, 0.03f), Deitado);
            return Fechar("Comercial", partes, Quaternion.identity);
        }

        /// <summary>Pescoço comprido e dois motores no meio da asa, como os aviões espiões de verdade.</summary>
        public static Mesh Jato()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Chapa(0.020f,
                new(0f, 0.47f), new(-0.040f, 0.32f), new(-0.052f, 0.06f), new(-0.17f, -0.10f), new(-0.34f, -0.30f), new(-0.34f, -0.36f), new(-0.17f, -0.41f),
                new(0.17f, -0.41f), new(0.34f, -0.36f), new(0.34f, -0.30f), new(0.17f, -0.10f), new(0.052f, 0.06f), new(0.040f, 0.32f)), Vector3.down * 0.010f);
            Juntar(partes, Pintura, Torno(20, 0f, -0.46f, 0.022f, -0.40f, 0.040f, -0.15f, 0.040f, 0.22f, 0.030f, 0.38f, 0f, 0.5f), Vector3.zero, Deitado);
            Juntar(partes, Metal, Torno(14, 0f, -0.07f, 0.020f, -0.04f, 0.024f, 0f, 0.016f, 0.04f, 0f, 0.065f), new Vector3(0f, 0.026f, 0.30f), Deitado);
            foreach (var lado in Lados)
            {
                var motor = new Vector3(lado * 0.185f, 0.004f, -0.20f);
                Juntar(partes, Pintura, Torno(18, 0.036f, -0.23f, 0.047f, -0.12f, 0.047f, 0.12f, 0.038f, 0.20f), motor, Deitado);
                Juntar(partes, Metal, Torno(16, 0.036f, 0.18f, 0.020f, 0.21f, 0f, 0.28f), motor, Deitado);
                Juntar(partes, Pintura, Chapa(0.012f, new(0.02f, -0.21f), new(0.02f, -0.38f), new(0.17f, -0.41f), new(0.17f, -0.34f)), new Vector3(lado * 0.185f + 0.006f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 90f + lado * 14f));
            }
            return Fechar("Jato", partes, Quaternion.identity);
        }

        /// <summary>O fogo dos motores e as luzes das asas do jato, no mesmo lugar em que ele fica.</summary>
        public static Mesh FogoDoJato()
        {
            var partes = new List<CombineInstance>();
            foreach (var lado in Lados)
            {
                Juntar(partes, Aceso, Torno(14, 0f, -0.26f, 0.020f, -0.12f, 0.032f, 0f, 0f, 0.01f), new Vector3(lado * 0.185f, 0.004f, -0.43f), Deitado);
                Juntar(partes, Aceso, Caixa(0.014f, 0.014f, 0.030f, 0.006f), new Vector3(lado * 0.34f, 0.004f, -0.33f));
            }
            return Fechar("Fogo do jato", partes, Quaternion.identity);
        }

        public static Mesh Cargueiro()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Torno(20, 0f, -0.48f, 0.022f, -0.46f, 0.078f, -0.18f, 0.082f, 0.26f, 0.066f, 0.40f, 0.030f, 0.47f, 0f, 0.485f), Vector3.zero, Deitado);
            Juntar(partes, Pintura, Chapa(0.026f, new(-0.05f, 0.13f), new(-0.56f, 0.09f), new(-0.56f, 0.01f), new(-0.05f, -0.03f), new(0.05f, -0.03f), new(0.56f, 0.01f), new(0.56f, 0.09f), new(0.05f, 0.13f)), Vector3.up * 0.068f);
            Juntar(partes, Pintura, Chapa(0.018f, new(-0.03f, -0.35f), new(-0.22f, -0.38f), new(-0.22f, -0.45f), new(0.22f, -0.45f), new(0.22f, -0.38f), new(0.03f, -0.35f)), Vector3.up * 0.030f);
            Juntar(partes, Pintura, Chapa(0.020f, new(0.03f, -0.28f), new(0.03f, -0.46f), new(0.24f, -0.49f), new(0.24f, -0.40f)), Vector3.right * 0.010f, EmPe);
            Juntar(partes, Metal, Caixa(0.10f, 0.030f, 0.05f, 0.012f), new Vector3(0f, 0.052f, 0.385f));
            foreach (var x in new[] { -0.39f, -0.20f, 0.20f, 0.39f })
            {
                Juntar(partes, Metal, Torno(12, 0f, -0.09f, 0.026f, -0.05f, 0.028f, 0.05f, 0f, 0.085f), new Vector3(x, 0.066f, 0.11f), Deitado);
                Juntar(partes, Marfim, Torno(18, 0f, 0f, 0.078f, 0f, 0.078f, 0.004f, 0f, 0.004f), new Vector3(x, 0.066f, 0.17f), Deitado);
            }
            return Fechar("Cargueiro", partes, Quaternion.identity);
        }

        /// <summary>A lona e as cordas, com o caixote pendurado em y = 0.</summary>
        public static Mesh Paraquedas()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Torno(20, 0.19f, 0.30f, 0.20f, 0.32f, 0.18f, 0.38f, 0.13f, 0.43f), Vector3.zero);
            Juntar(partes, Marfim, Torno(20, 0.13f, 0.43f, 0.07f, 0.460f, 0f, 0.47f), Vector3.zero);
            for (var i = 0; i < 4; i++)
            {
                var beirada = Quaternion.Euler(0f, 45f + 90f * i, 0f) * new Vector3(0f, 0.31f, 0.18f);
                Juntar(partes, Marfim, Caixa(0.006f, beirada.magnitude, 0.006f, 0.002f), beirada / 2f, Quaternion.FromToRotation(Vector3.up, beirada));
            }
            return Fechar("Paraquedas", partes, Quaternion.identity);
        }

        public static Mesh Caixote()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Caixa(0.13f, 0.10f, 0.13f, 0.012f), Vector3.zero);
            Juntar(partes, Marfim, Caixa(0.134f, 0.104f, 0.026f, 0.006f), Vector3.zero);
            Juntar(partes, Marfim, Caixa(0.026f, 0.104f, 0.134f, 0.006f), Vector3.zero);
            return Fechar("Caixote", partes, Quaternion.identity);
        }

        public static Mesh Balao()
        {
            var partes = new List<CombineInstance>();
            float[] raios = { 0.06f, 0.15f, 0.225f, 0.255f, 0.24f, 0.17f, 0f }, alturas = { 0.17f, 0.28f, 0.40f, 0.54f, 0.67f, 0.76f, 0.80f };
            for (var i = 0; i + 1 < raios.Length; i++) Juntar(partes, i % 2 == 0 ? Pintura : Marfim, Torno(24, raios[i], alturas[i], raios[i + 1], alturas[i + 1]), Vector3.zero);
            Juntar(partes, Metal, Caixa(0.10f, 0.075f, 0.10f, 0.018f), Vector3.up * 0.03f);
            foreach (var lado in Lados) Juntar(partes, Metal, Caixa(0.007f, 0.13f, 0.007f, 0.002f), new Vector3(lado * 0.045f, 0.12f, 0f));
            return Fechar("Balão", partes, Quaternion.identity);
        }
    }
}
