using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jogo.Dados
{
    /// <summary>Como um dado sai da mão.</summary>
    [Serializable]
    public struct Largada
    {
        public Pose Lugar;
        /// <summary>Por segundo: a velocidade na medida do mapa e o giro em radianos.</summary>
        public Vector3 Velocidade, Giro;

        public Largada(Pose lugar, Vector3 velocidade, Vector3 giro) => (Lugar, Velocidade, Giro) = (lugar, velocidade, giro);
    }

    /// <summary>Tudo de que a física precisa. É o que viaja pela rede, para cada computador refazer o mesmo arremesso.</summary>
    [Serializable]
    public struct PedidoDeArremesso
    {
        /// <summary>Bem mais longe e mais rápido do que qualquer mão alcança.</summary>
        const float Absurdo = 200f;

        public Largada[] Dados;
        /// <summary>O retângulo de onde os dados não saem. O ponto zero, dentro dele, é água livre.</summary>
        public Rect Area;
        /// <summary>Lugar das peças do mapa: os dados batem nelas e desviam.</summary>
        public Vector2[] Pecas;
        /// <summary>Os pedaços da área que ficam atrás dos comandantes na tela: nenhum dado entra neles.</summary>
        public Rect[] Tapados;
        public float Lado;
        public int Semente;

        public PedidoDeArremesso(Largada[] dados, Rect area, Vector2[] pecas, Rect[] tapados, float lado, int semente) =>
            (Dados, Area, Pecas, Tapados, Lado, Semente) = (dados, area, pecas, tapados, lado, semente);

        /// <summary>Se o que veio de outro computador dá para simular.</summary>
        public bool Serve(int dados) => Dados?.Length == dados && Pecas is { Length: < 100 } && Tapados is { Length: < 10 } && Lado == MaoDeDados.Lado
            && Dados.SelectMany(d => new[] { d.Lugar.position, d.Velocidade, d.Giro }).All(Existe) && Dados.All(d => Mathf.Abs(Quaternion.Dot(d.Lugar.rotation, d.Lugar.rotation) - 1f) < 0.01f)
            && Area.Contains(Vector2.zero) && Tapados.Append(Area).SelectMany(r => new Vector3[] { r.min, r.max }).All(Existe) && Pecas.All(p => Existe(p));

        // Comparação com NaN é sempre falsa, então ele também não passa.
        static bool Existe(Vector3 v) => Mathf.Abs(v.x) < Absurdo && Mathf.Abs(v.y) < Absurdo && Mathf.Abs(v.z) < Absurdo;
    }

    public readonly struct Batida
    {
        public readonly float Tempo, Forca;

        public Batida(float tempo, float forca) => (Tempo, Forca) = (tempo, forca);
    }

    /// <summary>Um arremesso gravado: onde cada dado está em cada instante, quando bate e qual face para em cima.</summary>
    public sealed class Arremesso
    {
        public const float Passo = 1f / 60f;

        readonly List<Pose[]> quadros;

        public readonly IReadOnlyList<Batida> Batidas;
        public readonly int[] Faces;
        public readonly int Tentativas;
        /// <summary>Verdadeiro quando a física não acomodou os dados e o final foi conduzido.</summary>
        public readonly bool Arrumado;

        public Arremesso(List<Pose[]> quadros, List<Batida> batidas, int[] faces, int tentativas, bool arrumado) =>
            (this.quadros, Batidas, Faces, Tentativas, Arrumado) = (quadros, batidas, faces, tentativas, arrumado);

        public float Duracao => (quadros.Count - 1) * Passo;

        public Pose Em(int dado, float tempo)
        {
            var posicao = Mathf.Clamp(tempo / Passo, 0f, quadros.Count - 1);
            var i = Mathf.Min((int)posicao, quadros.Count - 2);
            Pose a = quadros[i][dado], b = quadros[i + 1][dado];
            return new Pose(Vector3.Lerp(a.position, b.position, posicao - i), Quaternion.Slerp(a.rotation, b.rotation, posicao - i));
        }
    }
}
