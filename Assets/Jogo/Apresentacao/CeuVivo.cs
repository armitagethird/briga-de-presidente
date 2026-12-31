using System;
using System.Collections;
using System.Linq;
using Jogo.Mapa;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Jogo.Apresentacao
{
    /// <summary>O que voa por cima do mapa: aviões de carreira e um balão o tempo todo, e o jato espião e o cargueiro quando o mundo vivo chama.</summary>
    public sealed class CeuVivo : MonoBehaviour
    {
        [Serializable]
        public sealed class Recursos
        {
            public Mesh Comercial, Jato, FogoDoJato, Cargueiro, Paraquedas, Caixote, Balao, Quadro;
            /// <summary>Uma pintura por companhia, e há um avião de cada.</summary>
            public Material[] Companhias;
            public Material Grafite, Fogo, Verde, Lona, Listrado, Esteira;
        }

        sealed class Viagem
        {
            public RotaAerea[] Rotas;
            public RotaAerea Rota;
            public Transform Corpo, Rasto;
            public Material Vapor;
            public float Andado, Velocidade, Altura, Tamanho;
        }

        const float AlturaDosAvioes = 1.9f, AlturaDoBalao = 1.1f, AlturaDoCargueiro = 1.7f, InclinacaoDaCamera = 62f;
        const float DuracaoDoJato = 3.4f, TamanhoDoJato = 2.6f, DistanciaDoJato = 9.5f;
        const float DuracaoDoCargueiro = 13f, DuracaoDaQueda = 5.5f, DuracaoNoMar = 6f;
        const int Caixotes = 3, RotasPorAltura = 14;
        static readonly int Presenca = Shader.PropertyToID("_Presenca"), Aceso = Shader.PropertyToID("_Aceso");

        [SerializeField] float nivelDoMar;
        [SerializeField] Recursos recursos;

        Curvatura curvatura;
        Rect area;
        Viagem[] viagens;
        Transform jato, cargueiro;
        (Transform caixote, Transform lona)[] carga;
        Material fogo, vaporDoJato, vaporDoCargueiro;
        bool livre = true;
        float presenca = 1f;

        public void Configurar(float nivelDoMar, Recursos recursos) => (this.nivelDoMar, this.recursos) = (nivelDoMar, recursos);

        /// <summary>Na batalha a câmera chega perto da água, e um avião no caminho taparia os dados.</summary>
        public void Liberar(bool livre) => this.livre = livre;

        void Awake() => enabled = false;

        public void Abrir(DefinicaoDeMapa mapa)
        {
            (area, curvatura) = (mapa.Area, mapa.Curvatura);
            RotaAerea[] altas = RotaAerea.Livres(mapa, AlturaDosAvioes, InclinacaoDaCamera, RotasPorAltura), baixas = RotaAerea.Livres(mapa, AlturaDoBalao, InclinacaoDaCamera, RotasPorAltura);
            viagens = recursos.Companhias.Select((pintura, i) =>
                Partir(new Viagem { Rotas = altas, Corpo = Criar("Avião de carreira", recursos.Comercial, pintura, transform), Velocidade = 0.75f + 0.12f * i, Altura = AlturaDosAvioes, Tamanho = 0.72f }))
                .Append(Partir(new Viagem { Rotas = baixas, Corpo = Criar("Balão", recursos.Balao, recursos.Listrado, transform), Velocidade = 0.14f, Altura = AlturaDoBalao, Tamanho = 0.85f })).ToArray();
            foreach (var viagem in viagens)
            {
                // Já espalhados quando a partida abre.
                viagem.Andado = Random.Range(0.3f, 0.7f) * viagem.Rota.Comprimento;
                if (viagem.Altura == AlturaDosAvioes) (viagem.Rasto, viagem.Vapor) = Esticar(viagem.Corpo, 0.44f, 3.4f);
            }
            jato = Criar("Jato espião", recursos.Jato, recursos.Grafite, transform);
            fogo = new Material(recursos.Fogo);
            Criar("Fogo", recursos.FogoDoJato, fogo, jato);
            (_, vaporDoJato) = Esticar(jato, 0.82f, 1.8f);
            cargueiro = Criar("Cargueiro", recursos.Cargueiro, recursos.Verde, transform);
            (_, vaporDoCargueiro) = Esticar(cargueiro, 0.7f, 1.4f);
            carga = Enumerable.Range(0, Caixotes).Select(_ =>
            {
                var caixote = Criar("Caixote", recursos.Caixote, recursos.Verde, transform);
                return (caixote, Criar("Paraquedas", recursos.Paraquedas, recursos.Lona, caixote));
            }).ToArray();
            foreach (var coisa in carga.Select(c => c.caixote).Append(jato).Append(cargueiro)) coisa.gameObject.SetActive(false);
            enabled = true;
        }

        void OnDestroy()
        {
            if (viagens == null) return;
            foreach (var material in viagens.Select(v => v.Vapor).Append(fogo).Append(vaporDoJato).Append(vaporDoCargueiro)) Destroy(material);
        }

        void Update()
        {
            presenca = Mathf.MoveTowards(presenca, livre ? 1f : 0f, 2.5f * Time.deltaTime);
            foreach (var viagem in viagens) Seguir(viagem);
        }

        static Viagem Partir(Viagem viagem)
        {
            (viagem.Rota, viagem.Andado) = (viagem.Rotas[Random.Range(0, viagem.Rotas.Length)], 0f);
            return viagem;
        }

        void Seguir(Viagem viagem)
        {
            viagem.Andado += viagem.Velocidade * Time.deltaTime;
            if (viagem.Andado > viagem.Rota.Comprimento) Partir(viagem);
            var t = viagem.Andado / viagem.Rota.Comprimento;
            var pose = Voando(viagem.Rota.Em(t), viagem.Rota.Em(t + 0.01f) - viagem.Rota.Em(t - 0.01f), viagem.Altura);
            // O balão não vira para onde o vento leva: só balança.
            var balanco = viagem.Vapor == null ? Quaternion.Euler(4f * Mathf.Sin(Time.time * 0.7f), 12f * Time.time, 3f * Mathf.Sin(Time.time * 0.9f)) : pose.rotation;
            viagem.Corpo.SetPositionAndRotation(pose.position, balanco);
            viagem.Corpo.localScale = Vector3.one * (viagem.Tamanho * presenca);
            if (viagem.Vapor != null) viagem.Vapor.SetFloat(Presenca, presenca);
        }

        /// <summary>O jato rasga a tela colado na câmera, inclinado para olhar o mapa, e some do outro lado.</summary>
        public IEnumerator Espionar()
        {
            var lado = Random.value < 0.5f ? -1f : 1f;
            float entrada = Random.Range(0.35f, 0.75f), saida = Random.Range(0.45f, 0.85f);
            jato.gameObject.SetActive(true);
            for (var tempo = 0f; tempo < DuracaoDoJato && presenca > 0f; tempo += Time.deltaTime)
            {
                var camera = Camera.main;
                var t = tempo / DuracaoDoJato;
                Vector3 de = Ponto(0.5f - lado * 0.95f, entrada, 1.15f), ate = Ponto(0.5f + lado * 0.95f, saida, 0.85f);
                var olhada = Mathf.Sin(t * Mathf.PI);
                jato.position = Vector3.Lerp(de, ate, t) + camera.transform.up * (0.5f * Mathf.Sin(t * Mathf.PI));
                jato.rotation = Quaternion.LookRotation(ate - de, Vector3.up) * Quaternion.Euler(-3f * olhada, 0f, lado * (10f + 26f * olhada));
                jato.localScale = Vector3.one * (TamanhoDoJato * presenca);
                fogo.SetFloat(Aceso, 5f + 1.5f * Mathf.Sin(tempo * 60f));
                vaporDoJato.SetFloat(Presenca, 0.7f * presenca);
                yield return null;

                Vector3 Ponto(float x, float y, float longe) => camera.ViewportToWorldPoint(new Vector3(x, y, DistanciaDoJato * longe));
            }
            jato.gameObject.SetActive(false);
        }

        /// <summary>O cargueiro passa por cima deste ponto do mar e solta caixotes de paraquedas, que boiam um pouco e afundam.</summary>
        public IEnumerator Abastecer(Vector2 lugar)
        {
            var angulo = Random.Range(-0.35f, 0.35f);
            var rumo = new Vector2(Random.value < 0.5f ? -1f : 1f, 0f);
            rumo = new Vector2(rumo.x * Mathf.Cos(angulo), Mathf.Sin(angulo));
            var alcance = area.width + 6f;
            // Um atrás do outro, no ritmo em que o avião avança, para todos saírem da cauda.
            const float espaco = 0.55f;
            var intervalo = espaco * DuracaoDoCargueiro / (2f * alcance);
            cargueiro.gameObject.SetActive(true);
            for (var tempo = 0f; tempo < DuracaoDoCargueiro / 2f + Caixotes * intervalo + DuracaoDaQueda + DuracaoNoMar && presenca > 0f; tempo += Time.deltaTime)
            {
                // No meio da travessia ele está bem em cima do lugar.
                var pose = Voando(lugar + rumo * (alcance * (tempo / DuracaoDoCargueiro - 0.5f) * 2f), rumo, AlturaDoCargueiro);
                cargueiro.SetPositionAndRotation(pose.position, pose.rotation);
                cargueiro.localScale = Vector3.one * (1.05f * presenca);
                vaporDoCargueiro.SetFloat(Presenca, 0.35f * presenca);
                for (var i = 0; i < Caixotes; i++) Cair(carga[i], tempo - DuracaoDoCargueiro / 2f - i * intervalo, lugar + rumo * (espaco * (i - 1)));
                yield return null;
            }
            cargueiro.gameObject.SetActive(false);
            foreach (var (caixote, _) in carga) caixote.gameObject.SetActive(false);
        }

        void Cair((Transform caixote, Transform lona) peca, float tempo, Vector2 lugar)
        {
            peca.caixote.gameObject.SetActive(tempo > 0f);
            if (tempo <= 0f) return;
            var queda = Mathf.Clamp01(tempo / DuracaoDaQueda);
            var noMar = Mathf.Max(0f, tempo - DuracaoDaQueda);
            var afunda = Mathf.SmoothStep(0f, 1f, (noMar - DuracaoNoMar * 0.6f) / (DuracaoNoMar * 0.4f));
            var altura = Mathf.Lerp(AlturaDoCargueiro - 0.15f, nivelDoMar + 0.03f, queda) + (noMar > 0f ? 0.015f * Mathf.Sin(noMar * 3f) - 0.2f * afunda : 0f);
            peca.caixote.position = curvatura.Apoiar(lugar, altura).position;
            peca.caixote.rotation = Quaternion.Euler(0f, 40f * queda, (noMar > 0f ? 9f : 7f) * Mathf.Sin(tempo * 1.9f));
            peca.caixote.localScale = Vector3.one * (0.95f * presenca);
            // Abre depois de soltar e murcha em cima do caixote quando ele toca a água.
            var aberto = Mathf.SmoothStep(0.05f, 1f, tempo / 0.8f);
            var murcha = Mathf.Clamp01(noMar / 0.7f);
            peca.lona.localScale = new Vector3(aberto * (1f + 0.25f * murcha), Mathf.Lerp(aberto, 0.12f, murcha), aberto * (1f + 0.25f * murcha));
        }

        Pose Voando(Vector2 lugar, Vector2 rumo, float altura)
        {
            var pose = curvatura.Apoiar(lugar, altura);
            return new Pose(pose.position, pose.rotation * Quaternion.LookRotation(new Vector3(rumo.x, 0f, rumo.y)));
        }

        /// <summary>Prende dois riscos de vapor atrás do avião. Medidas em comprimentos dele.</summary>
        (Transform, Material) Esticar(Transform aviao, float largura, float comprimento)
        {
            var vapor = new Material(recursos.Esteira);
            var rasto = Criar("Rasto", recursos.Quadro, vapor, aviao);
            rasto.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rasto.localScale = new Vector3(largura * 1.4f, 1f, comprimento);
            rasto.localPosition = Vector3.back * (0.12f + comprimento / 2f);
            return (rasto, vapor);
        }

        static Transform Criar(string nome, Mesh malha, Material material, Transform pai) => MundoVivo.Criar(nome, malha, material, pai);
    }
}
