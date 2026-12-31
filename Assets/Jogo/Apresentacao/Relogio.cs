using System;
using System.Collections;
using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>O ritmo das animações deste computador: normal, dobrado, curto para ataques repetidos ou pulando até o fim.</summary>
    public sealed class Relogio
    {
        public bool Dobrado, Curto, Pulando;

        public float Ritmo => (Dobrado ? 2f : 1f) * (Curto ? 1.6f : 1f);

        public float Passo => Time.deltaTime * (Pulando ? 60f : Ritmo);

        /// <summary>Chama <paramref name="quadro"/> com o andamento de 0 a 1. O último quadro é sempre 1.</summary>
        public IEnumerator Passar(float duracao, Action<float> quadro)
        {
            for (var tempo = 0f; tempo < duracao; tempo += Passo)
            {
                quadro(tempo / duracao);
                yield return null;
            }
            quadro(1f);
        }
    }
}
