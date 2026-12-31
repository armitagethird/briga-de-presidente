using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using UnityEngine;

namespace Jogo.Dados
{
    /// <summary>Os dados que se veem: na mão de quem ataca, rolando na água e depois lado a lado, maior contra maior.</summary>
    public sealed class MaoDeDados : MonoBehaviour
    {
        public const float Lado = 0.6f;
        /// <summary>Espaço livre de que os dados precisam no mar.</summary>
        public static readonly Vector2 Espaco = new(3.8f, 3.2f);
        const float AlturaDaMao = 2.6f;
        /// <summary>Tempo em que o dado, já solto e girando, encontra a face que a física vai pôr para cima.</summary>
        const float Encaixe = 0.18f;
        /// <summary>Em frações da tela: a mão vai a todo lugar em que não some atrás de um painel, e os dados param entre o de cima e o de baixo.</summary>
        static readonly Rect DaMao = Rect.MinMaxRect(0.02f, 0.27f, 0.98f, 0.9f), DoChao = Rect.MinMaxRect(0.05f, 0.25f, 0.95f, 0.87f);
        /// <summary>Até onde vão, para dentro e para cima, os retratos dos dois comandantes.</summary>
        static readonly Vector2 Retrato = new(0.24f, 0.46f);
        /// <summary>A mão puxa cada dado por uma mola. Fechada, ela é bem mais firme.</summary>
        const float MolaFechada = 420f, MolaAberta = 90f, FreioFechada = 26f, FreioAberta = 13f;
        const float DistanciaNaMao = Lado * 1.08f, EntreColunas = 0.74f;
        const float VelocidadeMaxima = 26f * Lado, GiroMaximo = 34f;
        static readonly int Cor = Shader.PropertyToID("_Cor"), Apagado = Shader.PropertyToID("_Apagado");

        sealed class Dado
        {
            public Transform Corpo;
            public Transform Desenho;
            public Material Material;
            public Vector3 Velocidade, Giro;
            /// <summary>Quanto o chão debaixo dele está acima do nível em que a física rola.</summary>
            public float Chao;
        }

        [SerializeField] Mesh malha;
        [SerializeField] Material pintura;

        readonly List<Dado> dados = new();
        Curvatura curvatura;
        float nivelDoMar;

        public void Configurar(Mesh malha, Material pintura) => (this.malha, this.pintura) = (malha, pintura);

        /// <summary>Encosta a área dos dados na superfície do mar. As posições daqui em diante são medidas a partir dela.</summary>
        public void Pousar(Vector2 agua, Curvatura curvatura, float nivelDoMar)
        {
            (this.curvatura, this.nivelDoMar) = (curvatura, nivelDoMar);
            var lugar = curvatura.Apoiar(agua, nivelDoMar);
            transform.SetPositionAndRotation(lugar.position, lugar.rotation);
        }

        /// <summary>Onde o mouse aponta na altura da mão. Pode ser fora da área: o gesto conta mesmo assim, e só a mão fica contida.</summary>
        public Vector2 Apontar(Ray raio) => Apontar(raio, AlturaDaMao);

        Vector2 Apontar(Ray raio, float altura)
        {
            Vector3 origem = transform.InverseTransformPoint(raio.origin), direcao = transform.InverseTransformDirection(raio.direction);
            var toque = origem + direcao * ((altura - origem.y) / direcao.y);
            return new Vector2(toque.x, toque.z);
        }

        Vector2 Canto(float x, float y, float altura) => Apontar(Camera.main.ViewportPointToRay(new Vector3(x, y)), altura);

        /// <summary>O retângulo que aparece num pedaço da tela, medido na altura em que as coisas estão: quem está no alto aparece mais para cima.</summary>
        Rect Visivel(Rect naTela, float altura)
        {
            // De cima para baixo a tela mostra cada vez menos mundo, então quem manda na largura é a beirada de perto.
            var perto = Canto(naTela.xMin, naTela.yMin, altura);
            return Rect.MinMaxRect(perto.x, perto.y, Canto(naTela.xMax, naTela.yMin, altura).x, Canto(0.5f, naTela.yMax, altura).y);
        }

        /// <summary>Por onde os dados rolam.</summary>
        Rect Chao()
        {
            var visivel = Visivel(DoChao, 0f);
            // O lugar onde os dados se comparam cabe sempre, mesmo com a câmera ainda chegando.
            return Rect.MinMaxRect(Mathf.Min(visivel.xMin, -Espaco.x / 2f), Mathf.Min(visivel.yMin, -Espaco.y / 2f), Mathf.Max(visivel.xMax, Espaco.x / 2f), Mathf.Max(visivel.yMax, Espaco.y / 2f));
        }

        Rect[] Tapados(Rect chao)
        {
            var topo = Canto(0.5f, Retrato.y, 0f).y;
            float esquerda = Mathf.Min(Canto(Retrato.x, DoChao.yMin, 0f).x, -Espaco.x / 2f), direita = Mathf.Max(Canto(1f - Retrato.x, DoChao.yMin, 0f).x, Espaco.x / 2f);
            return new[] { Rect.MinMaxRect(chao.xMin, chao.yMin, esquerda, topo), Rect.MinMaxRect(direita, chao.yMin, chao.xMax, topo) }.Where(r => r.width > 0f && r.height > 0f).ToArray();
        }

        /// <summary>Os primeiros dados são do ataque, os outros da defesa.</summary>
        public void Pegar(int ataque, int defesa, Color corDoAtaque, Color corDaDefesa)
        {
            Guardar();
            for (var i = 0; i < ataque + defesa; i++)
            {
                var corpo = new GameObject("Dado").transform;
                corpo.SetParent(transform, false);
                corpo.localScale = Vector3.one * Lado;
                corpo.rotation = Quaternion.Euler(i * 73f, i * 131f, i * 47f);
                var desenho = new GameObject("Desenho").transform;
                desenho.SetParent(corpo, false);
                desenho.gameObject.AddComponent<MeshFilter>().sharedMesh = malha;
                var material = new Material(pintura);
                material.SetColor(Cor, i < ataque ? corDoAtaque : corDaDefesa);
                desenho.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                dados.Add(new Dado { Corpo = corpo, Desenho = desenho, Material = material });
            }
        }

        public void Guardar()
        {
            foreach (var dado in dados)
            {
                // Some já neste quadro; o Destroy só acontece no fim dele.
                dado.Corpo.gameObject.SetActive(false);
                Destroy(dado.Corpo.gameObject);
                Destroy(dado.Material);
            }
            dados.Clear();
        }

        void OnDestroy() => Guardar();

        /// <summary>
        /// Leva a mão até um ponto. Os dados vão atrás dela com peso próprio: atrasam, balançam, giram e se batem.
        /// Devolve a força da maior batida entre eles.
        /// </summary>
        public float Segurar(Vector2 ponto, bool fechada)
        {
            var alcance = Visivel(DaMao, AlturaDaMao);
            // De lado cabem as três colunas de dados da mão.
            const float folga = EntreColunas + Lado / 2f;
            // Nos cantos de baixo estão os comandantes, e a mão passa por cima deles.
            var naFrenteDeUm = ponto.x < Canto(Retrato.x, Retrato.y, AlturaDaMao).x || ponto.x > Canto(1f - Retrato.x, Retrato.y, AlturaDaMao).x;
            if (naFrenteDeUm) alcance.yMin = Canto(0.5f, Retrato.y, AlturaDaMao).y;
            ponto = new Vector2(Mathf.Clamp(ponto.x, alcance.xMin + folga, alcance.xMax - folga), Mathf.Clamp(ponto.y, alcance.yMin + Lado, alcance.yMax - Lado));
            var (mola, freio) = fechada ? (MolaFechada, FreioFechada) : (MolaAberta, FreioAberta);
            // Passos curtos: com a tela lenta, uma mola firme calculada de uma vez dispararia.
            var passos = Mathf.Clamp(Mathf.CeilToInt(Time.deltaTime * 240f), 1, 24);
            var passo = Mathf.Min(Time.deltaTime, 0.1f) / passos;
            var batida = 0f;
            for (var i = 0; i < dados.Count; i++)
                if (dados[i].Corpo.localPosition == Vector3.zero) dados[i].Corpo.localPosition = NaMao(ponto, i);
            for (var n = 0; n < passos && passo > 0f; n++)
            {
                for (var i = 0; i < dados.Count; i++)
                {
                    var dado = dados[i];
                    var puxao = (NaMao(ponto, i) - dado.Corpo.localPosition) * mola - dado.Velocidade * freio;
                    dado.Velocidade += puxao * passo;
                    dado.Giro = Vector3.ClampMagnitude((dado.Giro + Vector3.Cross(Vector3.up, puxao) * (0.30f * passo)) * Mathf.Exp(-1.6f * passo), GiroMaximo);
                    dado.Corpo.localPosition += dado.Velocidade * passo;
                    Girar(dado, passo);
                }
                batida = Mathf.Max(batida, Bater());
            }
            return batida;
        }

        Vector3 NaMao(Vector2 ponto, int i) =>
            new(ponto.x + (i % 3 - 1f) * EntreColunas, AlturaDaMao + i / 3 * EntreColunas + Mathf.Sin(Time.time * 2.2f + i) * 0.05f, ponto.y + (i % 2 - 0.5f) * 0.3f);

        static void Girar(Dado dado, float passo) =>
            dado.Corpo.localRotation = Quaternion.AngleAxis(dado.Giro.magnitude * Mathf.Rad2Deg * passo, dado.Giro) * dado.Corpo.localRotation;

        /// <summary>Na mão os dados se tratam como bolas: separa quem encostou e troca a velocidade dos dois.</summary>
        float Bater()
        {
            var maior = 0f;
            for (var i = 0; i < dados.Count; i++)
                for (var j = 0; j < i; j++)
                {
                    Dado a = dados[i], b = dados[j];
                    var entre = a.Corpo.localPosition - b.Corpo.localPosition;
                    var distancia = entre.magnitude;
                    if (distancia >= DistanciaNaMao || distancia == 0f) continue;
                    var normal = entre / distancia;
                    a.Corpo.localPosition += normal * ((DistanciaNaMao - distancia) / 2f);
                    b.Corpo.localPosition -= normal * ((DistanciaNaMao - distancia) / 2f);
                    var encontro = Vector3.Dot(b.Velocidade - a.Velocidade, normal);
                    if (encontro <= 0f) continue;
                    a.Velocidade += normal * (encontro * 0.8f);
                    b.Velocidade -= normal * (encontro * 0.8f);
                    a.Giro += Vector3.Cross(normal, b.Velocidade) * 0.6f;
                    maior = Mathf.Max(maior, encontro);
                }
            return maior;
        }

        /// <summary>Abre a mão com os dados onde estão. O gesto, em lados de dado por segundo, dá a direção e a força.</summary>
        public PedidoDeArremesso Soltar(Vector2 gesto, Vector2[] pecas)
        {
            var chao = Chao();
            var tapados = Tapados(chao);
            return new PedidoDeArremesso(Soltar(gesto, chao, tapados), chao, pecas.Select(Aqui).ToArray(), tapados, Lado, UnityEngine.Random.Range(0, 100000));
        }

        /// <summary>Rola os dados até pararem nos números sorteados, tenham saído desta mão ou da de outro computador.</summary>
        public IEnumerator Rolar(PedidoDeArremesso pedido, IReadOnlyList<int> valores, Relogio relogio, Action<float> bateu)
        {
            var arremesso = SimuladorDeArremesso.Simular(pedido);
            var naMao = new Pose[dados.Count];
            for (var i = 0; i < dados.Count; i++)
            {
                // O desenho gira dentro do corpo para terminar no número sorteado, e o corpo compensa para nada pular na tela.
                var giro = OrientacaoDoDado.Girar(arremesso.Faces[i], valores[i]);
                naMao[i] = new Pose(dados[i].Corpo.localPosition - pedido.Dados[i].Lugar.position, dados[i].Corpo.localRotation * dados[i].Desenho.localRotation * Quaternion.Inverse(giro));
                (dados[i].Desenho.localRotation, dados[i].Chao) = (giro, 0f);
            }
            var batida = 0;
            for (var tempo = 0f; ; tempo += relogio.Passo)
            {
                var mistura = Mathf.SmoothStep(0f, 1f, tempo / Encaixe);
                for (var i = 0; i < dados.Count; i++)
                {
                    var pose = arremesso.Em(i, tempo);
                    dados[i].Chao = Mathf.MoveTowards(dados[i].Chao, AlturaDoChao(pose.position), 1.6f * relogio.Passo);
                    // A mão alcança mais longe que o chão: quem foi solto fora dele entra deslizando, sem pulo.
                    dados[i].Corpo.localPosition = pose.position + Vector3.up * dados[i].Chao + naMao[i].position * (1f - mistura);
                    dados[i].Corpo.localRotation = Quaternion.Slerp(naMao[i].rotation, pose.rotation, mistura);
                }
                for (; batida < arremesso.Batidas.Count && arremesso.Batidas[batida].Tempo <= tempo; batida++) bateu(arremesso.Batidas[batida].Forca);
                if (tempo >= arremesso.Duracao) yield break;
                yield return null;
            }
        }

        Largada[] Soltar(Vector2 gesto, Rect chao, Rect[] tapados)
        {
            var embalo = Vector3.ClampMagnitude(new Vector3(gesto.x, 0f, gesto.y) * Lado, VelocidadeMaxima);
            var media = dados.Aggregate(Vector3.zero, (soma, dado) => soma + dado.Velocidade) / dados.Count;
            return dados.Select(dado =>
            {
                var lugar = dado.Corpo.localPosition;
                lugar = new Vector3(Mathf.Clamp(lugar.x, chao.xMin + Lado, chao.xMax - Lado), lugar.y, Mathf.Clamp(lugar.z, chao.yMin + Lado, chao.yMax - Lado));
                foreach (var tapado in tapados)
                    if (lugar.x > tapado.xMin - Lado && lugar.x < tapado.xMax + Lado) lugar.z = Mathf.Max(lugar.z, tapado.yMax + Lado);
                // Cada um sai um pouco diferente, do jeito que balançava na mão, e rola para o lado em que vai.
                var solto = Vector3.ClampMagnitude(dado.Velocidade - media, 4f * Lado) + UnityEngine.Random.insideUnitSphere * (1.5f * Lado);
                var giro = Vector3.Cross(Vector3.up, embalo / Lado) * 1.1f + dado.Giro * 0.5f + UnityEngine.Random.insideUnitSphere * 7f;
                return new Largada(new Pose(lugar, dado.Corpo.localRotation), embalo + solto, Vector3.ClampMagnitude(giro, GiroMaximo));
            }).ToArray();
        }

        Vector2 Aqui(Vector2 noMapa)
        {
            var ponto = transform.InverseTransformPoint(new Vector3(noMapa.x, curvatura.Altura(noMapa), noMapa.y));
            return new Vector2(ponto.x, ponto.z);
        }

        /// <summary>A física rola num chão reto. Aqui o dado acompanha o mundo: a curva do mar e o degrau de cada país.</summary>
        float AlturaDoChao(Vector3 lugar)
        {
            var mundo = transform.TransformPoint(new Vector3(lugar.x, 0f, lugar.z));
            var altura = Physics.Raycast(mundo + Vector3.up * 8f, Vector3.down, out var toque, 16f) && toque.collider is MeshCollider
                ? toque.point.y : curvatura.Altura(new Vector2(mundo.x, mundo.z)) + nivelDoMar;
            return altura - mundo.y;
        }

        /// <summary>Alinha os dados em pares, do maior para o menor, e apaga quem perdeu.</summary>
        public IEnumerator Comparar(int[] ataque, int[] defesa, Relogio relogio, Action comparou, Action decidiu)
        {
            var doAtaque = Enumerable.Range(0, ataque.Length).OrderByDescending(i => ataque[i]).ToArray();
            var daDefesa = Enumerable.Range(0, defesa.Length).OrderByDescending(i => defesa[i]).ToArray();
            var linhas = Mathf.Max(ataque.Length, defesa.Length);
            var inicio = dados.Select(d => new Pose(d.Corpo.localPosition, d.Corpo.localRotation)).ToArray();
            var fim = new Pose[dados.Count];
            for (var linha = 0; linha < linhas; linha++)
            {
                if (linha < doAtaque.Length) fim[doAtaque[linha]] = Lugar(doAtaque[linha], linha, -1f);
                if (linha < daDefesa.Length) fim[ataque.Length + daDefesa[linha]] = Lugar(ataque.Length + daDefesa[linha], linha, 1f);
            }
            yield return relogio.Passar(0.45f, t =>
            {
                var s = Mathf.SmoothStep(0f, 1f, t);
                for (var i = 0; i < dados.Count; i++)
                {
                    dados[i].Corpo.localPosition = Vector3.Lerp(inicio[i].position, fim[i].position, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * 0.5f);
                    dados[i].Corpo.localRotation = Quaternion.Slerp(inicio[i].rotation, fim[i].rotation, s);
                }
            });
            var pares = Mathf.Min(ataque.Length, defesa.Length);
            // Dado sem par fica fora da conta.
            foreach (var i in doAtaque.Skip(pares).Concat(daDefesa.Skip(pares).Select(i => ataque.Length + i))) dados[i].Material.SetFloat(Apagado, 0.65f);
            for (var linha = 0; linha < pares; linha++)
            {
                var atacanteVenceu = ataque[doAtaque[linha]] > defesa[daDefesa[linha]];
                Dado atacante = dados[doAtaque[linha]], defensor = dados[ataque.Length + daDefesa[linha]];
                var (venceu, perdeu) = atacanteVenceu ? (atacante, defensor) : (defensor, atacante);
                comparou();
                yield return relogio.Passar(0.32f, t =>
                {
                    venceu.Corpo.localScale = Vector3.one * (Lado * (1f + 0.1f * t + 0.22f * Mathf.Sin(t * Mathf.PI)));
                    perdeu.Corpo.localScale = Vector3.one * (Lado * (1f - 0.18f * t));
                    perdeu.Material.SetFloat(Apagado, t);
                });
            }
            decidiu();
            yield return relogio.Passar(0.8f, _ => { });

            Pose Lugar(int dado, int linha, float coluna)
            {
                var giro = inicio[dado].rotation;
                var eixo = Mathf.Abs((giro * Vector3.forward).y) < 0.5f ? giro * Vector3.forward : giro * Vector3.right;
                var torto = Mathf.Atan2(eixo.x, eixo.z) * Mathf.Rad2Deg;
                var posicao = new Vector3(coluna * 0.55f, Lado * 0.9f, ((linhas - 1) / 2f - linha) * 1.02f);
                // Inclinado para a câmera, só a face que vale fica virada para quem joga.
                return new Pose(posicao, Quaternion.Euler(-28f, 0f, 0f) * Quaternion.AngleAxis(Mathf.Round(torto / 90f) * 90f - torto, Vector3.up) * giro);
            }
        }
    }
}
