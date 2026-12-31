using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>
    /// A respiração do mapa: duas ondas lentas que passam por todos os países. A altura depende só do lugar, então dois
    /// vizinhos sobem juntos na fronteira. O terreno sobe no shader (Balanco.hlsl) e a tropa aqui, com a mesma conta.
    /// </summary>
    public readonly struct Balanco
    {
        static readonly int NomeDaLonga = Shader.PropertyToID("_OndaLonga"), NomeDaCurta = Shader.PropertyToID("_OndaCurta");

        /// <summary>Direção vezes número de onda em x e z, fase e altura. Nunca desce, para o terreno não afundar no mar.</summary>
        readonly Vector4 longa, curta;

        public const float Maximo = 2f * (AlturaDaLonga + AlturaDaCurta);
        /// <summary>Se a soma passar de 0.06, a base da tropa sobe até a ponta da seta de ataque.</summary>
        const float AlturaDaLonga = 0.042f, AlturaDaCurta = 0.018f;

        public Balanco(float tempo)
        {
            longa = new Vector4(0.62f, 0.30f, Mathf.Repeat(-tempo * 0.95f, 2f * Mathf.PI), AlturaDaLonga);
            curta = new Vector4(-0.70f, 1.45f, Mathf.Repeat(-tempo * 2.1f, 2f * Mathf.PI), AlturaDaCurta);
        }

        public float Altura(Vector2 ponto) => Onda(longa, ponto) + Onda(curta, ponto);

        public void MandarAosShaders()
        {
            Shader.SetGlobalVector(NomeDaLonga, longa);
            Shader.SetGlobalVector(NomeDaCurta, curta);
        }

        static float Onda(Vector4 onda, Vector2 p) => onda.w * (1f + Mathf.Sin(onda.x * p.x + onda.y * p.y + onda.z));
    }
}
