using System;
using UnityEngine;

namespace Jogo.Dados
{
    /// <summary>
    /// Liga as faces do cubo aos números. As faces seguem a ordem +X, -X, +Y, -Y, +Z, -Z e as opostas somam 7.
    /// </summary>
    public static class OrientacaoDoDado
    {
        static readonly int[] Valores = { 3, 4, 1, 6, 2, 5 };
        static readonly Vector3[] Normais = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        public static Vector3 Normal(int face) => Normais[face];

        public static int FaceDo(int valor) => Array.IndexOf(Valores, valor);

        /// <summary>Onde ficam os pontos de um número, num dado de lado 1 centrado na origem.</summary>
        public static Vector3[] Pontos(int valor)
        {
            const float d = 0.25f;
            Vector2[] lugares = valor switch
            {
                1 => new Vector2[] { new(0, 0) },
                2 => new Vector2[] { new(-d, d), new(d, -d) },
                3 => new Vector2[] { new(-d, d), new(0, 0), new(d, -d) },
                4 => new Vector2[] { new(-d, d), new(d, d), new(-d, -d), new(d, -d) },
                5 => new Vector2[] { new(-d, d), new(d, d), new(0, 0), new(-d, -d), new(d, -d) },
                _ => new Vector2[] { new(-d, d), new(d, d), new(-d, 0), new(d, 0), new(-d, -d), new(d, -d) },
            };
            var normal = Normais[FaceDo(valor)];
            Vector3 u = new(normal.y, normal.z, normal.x), v = Vector3.Cross(normal, u);
            return Array.ConvertAll(lugares, p => normal * 0.5f + u * p.x + v * p.y);
        }

        public static int FaceParaCima(Quaternion rotacao)
        {
            var melhor = 0;
            for (var face = 1; face < 6; face++)
                if ((rotacao * Normais[face]).y > (rotacao * Normais[melhor]).y) melhor = face;
            return melhor;
        }

        /// <summary>
        /// Giro do desenho dentro do cubo da física: o resultado já está sorteado, então o número é que vai para a face que caiu para cima.
        /// </summary>
        public static Quaternion Girar(int faceQueCaiu, int valorSorteado)
        {
            Vector3 de = Normais[FaceDo(valorSorteado)], para = Normais[faceQueCaiu];
            // Em faces opostas o FromToRotation escolhe um eixo qualquer, que poderia entortar o cubo.
            return Vector3.Dot(de, para) < -0.5f ? Quaternion.AngleAxis(180f, new Vector3(de.y, de.z, de.x)) : Quaternion.FromToRotation(de, para);
        }
    }
}
