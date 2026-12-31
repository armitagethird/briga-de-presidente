using Jogo.Interface;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jogo.Apresentacao
{
    static class Mira
    {
        /// <summary>Brilho de um país que aceita clique agora.</summary>
        public static float Convite => 0.3f + 0.25f * Mathf.Sin(Time.time * 4f);

        /// <summary>O território debaixo do mouse, ou nulo se ali houver mar ou painel.</summary>
        public static string Territorio(Mouse mouse, PainelDaBatalha painel)
        {
            var posicao = mouse.position.ReadValue();
            return !painel.Cobre(posicao) && Physics.Raycast(Camera.main.ScreenPointToRay(posicao), out var toque)
                ? toque.collider.GetComponentInParent<TerritorioVisual>().Id : null;
        }
    }
}
