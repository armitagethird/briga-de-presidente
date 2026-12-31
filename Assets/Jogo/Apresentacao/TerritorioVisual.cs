using TMPro;
using UnityEngine;

namespace Jogo.Apresentacao
{
    public enum Tropa { Soldado, Tanque, Aviao }

    /// <summary>O que se vê de um território: borda na cor do dono e uma única peça, que muda de forma conforme a tropa cresce.</summary>
    public sealed class TerritorioVisual : MonoBehaviour
    {
        const int ExercitosPorTanque = 5;
        const int ExercitosPorAviao = 10;
        static readonly int Cor = Shader.PropertyToID("_Cor"), CorNova = Shader.PropertyToID("_CorNova"), Frente = Shader.PropertyToID("_Frente"), Destaque = Shader.PropertyToID("_Destaque");

        [SerializeField] string id;
        [SerializeField] Material terreno;
        [SerializeField] Material pintura;
        [SerializeField] MeshFilter peca;
        /// <summary>Na ordem de <see cref="Tropa"/>.</summary>
        [SerializeField] Mesh[] formas;
        [SerializeField] TMP_Text numero;

        Transform tropa;
        Vector3 lugarDaTropa;
        Quaternion giroDaTropa;
        /// <summary>Quanto a tropa sai do lugar dela, somado: o que a batalha pede e o que o balanço do mapa dá.</summary>
        Vector3 desvio, subida;

        public string Id => id;
        public Vector3 LugarDaPeca => peca.transform.position;

        public void Configurar(string id, Material terreno, Material pintura, MeshFilter peca, Mesh[] formas, TMP_Text numero) =>
            (this.id, this.terreno, this.pintura, this.peca, this.formas, this.numero) = (id, terreno, pintura, peca, formas, numero);

        /// <summary>Durante o jogo a cor muda numa cópia, para o arquivo do material continuar como o montador deixou.</summary>
        void Awake()
        {
            Material terrenoDoJogo = new(terreno), pinturaDoJogo = new(pintura);
            foreach (var desenho in GetComponentsInChildren<MeshRenderer>())
            {
                if (desenho.sharedMaterial == terreno) desenho.sharedMaterial = terrenoDoJogo;
                else if (desenho.sharedMaterial == pintura) desenho.sharedMaterial = pinturaDoJogo;
            }
            (terreno, pintura) = (terrenoDoJogo, pinturaDoJogo);
            tropa = peca.transform.parent;
            (lugarDaTropa, giroDaTropa) = (tropa.localPosition, tropa.localRotation);
        }

        void OnDestroy()
        {
            Destroy(terreno);
            Destroy(pintura);
        }

        public void Mostrar(Color cor, int exercitos)
        {
            terreno.SetColor(Cor, cor);
            terreno.SetVector(Frente, Vector4.zero);
            MostrarTropa(cor, exercitos);
        }

        public void MostrarTropa(Color cor, int exercitos)
        {
            pintura.SetColor(Cor, cor);
            // Sem ninguém: a última peça tombou e a placa mostra 0 até quem conquistou chegar.
            peca.sharedMesh = exercitos == 0 ? null : formas[(int)PecaPara(exercitos)];
            numero.text = exercitos.ToString();
        }

        /// <summary>A cor de quem conquista se espalha a partir de um ponto da fronteira.</summary>
        public void Invadir(Color cor, Vector2 entrada, float raio)
        {
            terreno.SetColor(CorNova, cor);
            terreno.SetVector(Frente, new Vector4(entrada.x, entrada.y, raio));
        }

        public void Destacar(float forca) => terreno.SetFloat(Destaque, forca);

        public void Erguer(float altura) => transform.localPosition = Vector3.up * altura;

        public void Tremer(float forca) => Desviar(new Vector3(Random.Range(-forca, forca), 0f, Random.Range(-forca, forca)));

        /// <summary>Sobe a tropa junto com o terreno, que o shader ergue pela mesma conta.</summary>
        public void Balancar(Balanco balanco)
        {
            subida = Vector3.up * balanco.Altura(new Vector2(lugarDaTropa.x, lugarDaTropa.z));
            Desviar(desvio);
        }

        public void Saltar(float altura) => Desviar(Vector3.up * altura);

        /// <summary>O marcador vira como uma moeda: em 0.5 está de lado, que é a hora de trocar a peça.</summary>
        public void Virar(float volta)
        {
            Desviar(Vector3.up * (0.55f * Mathf.Sin(volta * Mathf.PI)));
            tropa.localRotation = giroDaTropa * Quaternion.Euler(volta < 0.5f ? volta * 180f : volta * 180f - 180f, 0f, 0f);
        }

        public void Endireitar()
        {
            Erguer(0f);
            Desviar(Vector3.zero);
            tropa.localRotation = giroDaTropa;
        }

        void Desviar(Vector3 desvio)
        {
            this.desvio = desvio;
            tropa.localPosition = lugarDaTropa + desvio + subida;
        }

        public static Tropa PecaPara(int exercitos) =>
            exercitos >= ExercitosPorAviao ? Tropa.Aviao : exercitos >= ExercitosPorTanque ? Tropa.Tanque : Tropa.Soldado;
    }
}
