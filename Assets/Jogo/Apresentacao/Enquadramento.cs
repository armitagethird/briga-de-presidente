using Jogo.Mapa;
using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>Mantém o mundo inteiro na tela, entre a faixa de cima e os painéis de baixo, em qualquer proporção de monitor.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class Enquadramento : MonoBehaviour
    {
        const float Inclinacao = 62f;
        const float ProporcaoDeReferencia = 16f / 9f;

        [SerializeField] Rect area;

        Camera lente;
        /// <summary>Ponto que fica no meio da tela e quanto da distância total a câmera usa.</summary>
        Vector3 agora, destino;
        Vector3 velocidade;

        /// <summary>Acelera a câmera junto com a animação, para as baixas não acontecerem com a tela ainda correndo.</summary>
        public float Ritmo { get; set; } = 1f;

        public void Configurar(Rect area)
        {
            this.area = area;
            Awake();
        }

        void Awake()
        {
            lente = GetComponent<Camera>();
            Fixar(area.center, 1f);
        }

        /// <summary>Mostra o mundo inteiro.</summary>
        public void Abrir() => Focar(area.center, 1f);

        /// <summary>Aproxima até caber o espaço pedido em volta do ponto.</summary>
        public void Enquadrar(Vector2 centro, Vector2 espaco, float zoomMinimo) =>
            Focar(centro, Mathf.Clamp(Mathf.Max(espaco.x / (area.width * 1.1f), espaco.y / (area.height * 0.9f)), zoomMinimo, 1f));

        /// <summary>Vai direto ao ponto, sem deslizar.</summary>
        public void Fixar(Vector2 ponto, float zoom)
        {
            Focar(ponto, zoom);
            agora = destino;
            Ajustar();
        }

        void Focar(Vector2 ponto, float zoom) => destino = new Vector3(ponto.x, zoom, ponto.y);

        void LateUpdate()
        {
            agora = Vector3.SmoothDamp(agora, destino, ref velocidade, 0.28f / Ritmo);
            Ajustar();
        }

        void Ajustar()
        {
            var giro = Quaternion.Euler(Inclinacao, 0f, 0f);
            var distancia = area.width * 1.13f * Mathf.Max(1f, ProporcaoDeReferencia / lente.aspect) * agora.y;
            var alvo = new Vector3(agora.x, new Curvatura(area).Altura(new Vector2(agora.x, agora.z)), agora.z - area.height * 0.115f * agora.y);
            transform.SetPositionAndRotation(alvo - giro * Vector3.forward * distancia, giro);
        }
    }
}
