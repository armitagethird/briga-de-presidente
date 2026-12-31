using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jogo.Apresentacao
{
    public enum Humor { Neutro, Feliz, Triunfante, Bravo, Assustado, Triste }

    /// <summary>
    /// O retrato vivo de um comandante, desenhado numa textura para o painel. Reage com um humor, segura a pose e volta sozinho ao neutro,
    /// onde pisca, respira, olha em volta e de vez em quando solta o cacoete que é só dele.
    /// </summary>
    public sealed class ComandanteVisual : MonoBehaviour
    {
        const int Lado = 640;
        const float Abertura = 20f, AlturaVisivel = 2.5f;
        const float Entrada = 0.28f, Volta = 0.55f, TrocaDaBoca = 0.12f;
        const int PasseDoBusto = 0, PasseDoContorno = 1;
        static readonly float[] Lados = { -1f, 1f };
        static readonly int CorDoJogador = Shader.PropertyToID("_CorDoJogador"), Rubor = Shader.PropertyToID("_Rubor"), Busto = Shader.PropertyToID("_Busto");
        static readonly Vector3 Pescoco = new(0f, -0.52f, 0.08f), RaizDoCabelo = new(0f, 0.30f, 0.05f), Centro = new(0f, -0.13f, 0f);
        /// <summary>De três quartos, com o corpo virado para o mapa e o rosto para quem joga.</summary>
        static readonly Quaternion GiroDoCorpo = Quaternion.Euler(0f, -16f, 0f);
        static readonly Vector3 GiroDoRosto = new(0f, 7f, 0f);

        /// <summary>Tudo que se mexe. Nos giros da cabeça, em graus, X positivo levanta o queixo e Y negativo vira para a direita da tela.</summary>
        struct Pose
        {
            public float Sobrancelha, Franzido, UmaSo;
            public float Palpebra, PalpebraDeBaixo, Olho;
            public Vector2 Olhar;
            public Vector3 Cabeca, Corpo;
            public float Uso, Erguido, GiroDoAcessorio;
            public float Rubor, Suor, Inflado;

            public static Pose Entre(in Pose a, in Pose b, float t) => new()
            {
                Sobrancelha = Mathf.LerpUnclamped(a.Sobrancelha, b.Sobrancelha, t), Franzido = Mathf.LerpUnclamped(a.Franzido, b.Franzido, t), UmaSo = Mathf.LerpUnclamped(a.UmaSo, b.UmaSo, t),
                Palpebra = Mathf.LerpUnclamped(a.Palpebra, b.Palpebra, t), PalpebraDeBaixo = Mathf.LerpUnclamped(a.PalpebraDeBaixo, b.PalpebraDeBaixo, t), Olho = Mathf.LerpUnclamped(a.Olho, b.Olho, t),
                Olhar = Vector2.LerpUnclamped(a.Olhar, b.Olhar, t), Cabeca = Vector3.LerpUnclamped(a.Cabeca, b.Cabeca, t), Corpo = Vector3.LerpUnclamped(a.Corpo, b.Corpo, t),
                Uso = Mathf.LerpUnclamped(a.Uso, b.Uso, t), Erguido = Mathf.LerpUnclamped(a.Erguido, b.Erguido, t), GiroDoAcessorio = Mathf.LerpUnclamped(a.GiroDoAcessorio, b.GiroDoAcessorio, t),
                Rubor = Mathf.LerpUnclamped(a.Rubor, b.Rubor, t), Suor = Mathf.LerpUnclamped(a.Suor, b.Suor, t), Inflado = Mathf.LerpUnclamped(a.Inflado, b.Inflado, t),
            };
        }

        [SerializeField] Material pintura;

        Material tinta;
        RenderTexture busto, retrato;
        CommandBuffer desenho;
        Comandante pecas;
        Personagem personagem;
        Humor humor;
        Pose pose, partida;
        Boca boca;
        float inicio, trocaDaBoca, proximoPiscar, proximoOlhar, proximoCacoete;
        Vector2 olhar;
        Vector3 giroDoCabelo, velocidadeDoCabelo;

        public RenderTexture Retrato => retrato;
        public Personagem Personagem => personagem;
        public string Nome => pecas.Nome;

        public void Configurar(Material pintura) => this.pintura = pintura;

        public void Abrir(Personagem personagem, Color corDoJogador)
        {
            if (pecas != null && personagem == this.personagem) return;
            this.personagem = personagem;
            pecas?.Destruir();
            pecas = Comandantes.Criar(personagem);
            if (retrato == null)
            {
                tinta = new Material(pintura);
                busto = new RenderTexture(Lado, Lado, 24) { name = "Busto", antiAliasing = 4 };
                // O mesmo retrato aparece grande no canto e pequeno na placa de cada jogador.
                retrato = new RenderTexture(Lado, Lado, 0) { name = "Retrato", useMipMap = true, filterMode = FilterMode.Trilinear };
                tinta.SetTexture(Busto, busto);
                desenho = new CommandBuffer { name = "Retrato" };
            }
            tinta.SetColor(CorDoJogador, corDoJogador);
            Sentir(Humor.Neutro);
            (pose, boca) = (Alvo(0f, out var primeira), primeira);
            partida = pose;
        }

        /// <summary>O humor mais novo sempre vence. Repetir o mesmo recomeça a pose de onde ela está.</summary>
        public void Sentir(Humor novo)
        {
            (humor, partida, inicio) = (novo, pose, Time.time);
            // Um cacoete nunca começa colado numa reação.
            proximoCacoete = Time.time + Random.Range(9f, 16f);
        }

        /// <summary>Faz agora a mania dele.</summary>
        public void Exibir()
        {
            Sentir(Humor.Neutro);
            proximoCacoete = Time.time;
        }

        /// <summary>O que quem está na tela sente ao ver os dados, do lado dele da mesa.</summary>
        public static Humor Reacao(AtaqueResolvido ataque, int eu, int atacante, int defensor)
        {
            if (eu != atacante && eu != defensor) return Humor.Neutro;
            var atacando = eu == atacante;
            if (ataque.Conquistou) return atacando ? Humor.Triunfante : Humor.Triste;
            var saldo = ataque.Baixas.BaixasDefesa - ataque.Baixas.BaixasAtaque;
            if (saldo == 0) return Humor.Neutro;
            return saldo > 0 == atacando ? Humor.Feliz : Humor.Bravo;
        }

        /// <summary>O que se sente enquanto os dados ainda estão na mão.</summary>
        public static Humor Expectativa(int eu, int atacante, int defensor) =>
            eu == atacante ? Humor.Bravo : eu == defensor ? Humor.Assustado : Humor.Neutro;

        static float Duracao(Humor humor) => humor switch
        {
            Humor.Feliz => 2.2f, Humor.Triunfante => 3.4f, Humor.Bravo => 2.4f, Humor.Assustado => 2.6f, Humor.Triste => 3.2f,
            _ => float.PositiveInfinity,
        };

        void OnDestroy()
        {
            if (pecas == null) return;
            pecas.Destruir();
            desenho.Release();
            foreach (var imagem in new[] { busto, retrato })
            {
                imagem.Release();
                Destroy(imagem);
            }
            Destroy(tinta);
        }

        void LateUpdate()
        {
            if (pecas == null) return;
            var tempo = Time.time - inicio;
            if (tempo > Duracao(humor))
            {
                Sentir(Humor.Neutro);
                tempo = 0f;
            }
            var alvo = Alvo(tempo, out var novaBoca);
            // Entra passando um pouco do ponto, como desenho animado, e volta devagar.
            pose = Pose.Entre(partida, alvo, humor == Humor.Neutro ? Mathf.SmoothStep(0f, 1f, tempo / Volta) : ComEmbalo(Mathf.Clamp01(tempo / Entrada)));
            if (novaBoca != boca) (boca, trocaDaBoca) = (novaBoca, Time.time);
            BalancarCabelo();
            Desenhar();
        }

        static float ComEmbalo(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);

        /// <summary>1 no miolo do intervalo e 0 fora dele, com beiradas macias.</summary>
        static float Janela(float t, float abre, float fecha, float beirada) =>
            Mathf.SmoothStep(0f, 1f, (t - abre) / beirada) * Mathf.SmoothStep(0f, 1f, (fecha - t) / beirada);

        Pose Alvo(float t, out Boca boca)
        {
            var onda = Mathf.Sin(t * 12f);
            var parado = Neutra();
            Pose alvo;
            switch (humor)
            {
                case Humor.Feliz:
                    boca = Boca.Sorriso;
                    alvo = new Pose
                    {
                        Sobrancelha = 0.05f, Palpebra = 0.12f, PalpebraDeBaixo = 0.55f, Olho = 1f, Olhar = parado.Olhar,
                        Cabeca = new(4f, 0f, 5f * onda * Mathf.Exp(-t)), Corpo = Vector3.up * (0.05f * Mathf.Abs(onda) * Mathf.Exp(-1.5f * t)),
                        Uso = 0.25f, Rubor = 0.12f,
                    };
                    break;
                case Humor.Triunfante:
                    boca = Boca.Gargalhada;
                    alvo = new Pose
                    {
                        Sobrancelha = 0.09f, Palpebra = 0.36f, PalpebraDeBaixo = 1.05f, Olho = 1f,
                        Cabeca = new(11f + 2.5f * Mathf.Sin(t * 20f), 0f, 5f * Mathf.Sin(t * 4.5f)), Corpo = Vector3.up * (0.03f + 0.035f * Mathf.Abs(Mathf.Sin(t * 9f))),
                        Erguido = 1f, GiroDoAcessorio = 8f * Mathf.Sin(t * 9f), Rubor = 0.15f, Inflado = 1f,
                    };
                    break;
                case Humor.Bravo:
                    boca = Boca.Dentes;
                    alvo = new Pose
                    {
                        Sobrancelha = -0.075f, Franzido = 26f, Palpebra = 0.34f, PalpebraDeBaixo = 0.30f, Olho = 1f,
                        Cabeca = new(-4f, 0f, 1.2f * Mathf.Sin(t * 47f)), Corpo = new(0.006f * Mathf.Sin(t * 61f), -0.02f, -0.10f),
                        Rubor = 0.60f, Inflado = 0.8f,
                    };
                    break;
                case Humor.Assustado:
                    boca = Boca.Grito;
                    alvo = new Pose
                    {
                        Sobrancelha = 0.12f, Franzido = -16f, Palpebra = -0.25f, Olho = 1.20f, Olhar = new(0.5f * Mathf.Sin(t * 7f), 0f),
                        Cabeca = new(3f, 1.5f * Mathf.Sin(t * 53f), 0f), Corpo = new(0.010f * Mathf.Sin(t * 67f), -0.07f, 0.12f),
                        Uso = -0.5f, Rubor = -0.75f, Suor = 1f, Inflado = -0.6f,
                    };
                    break;
                case Humor.Triste:
                    boca = Boca.Triste;
                    alvo = new Pose
                    {
                        Sobrancelha = 0.03f, Franzido = -24f, Palpebra = 0.50f, PalpebraDeBaixo = 0.12f, Olho = 1f, Olhar = new(0f, -0.7f),
                        Cabeca = new(-6f, 0f, 4f * Mathf.Sin(t * 1.6f)), Corpo = new(0f, -0.07f - 0.02f * Janela(Mathf.Repeat(t, 1.4f), 0f, 0.5f, 0.2f), 0f),
                        Uso = -0.35f, Rubor = -0.30f, Suor = 0.8f, Inflado = -1f,
                    };
                    break;
                default:
                    boca = Boca.Neutra;
                    alvo = parado;
                    Cacoete(ref alvo, ref boca);
                    return alvo;
            }
            return Pose.Entre(parado, alvo, pecas.Expressividade);
        }

        /// <summary>Respirar, piscar e olhar em volta.</summary>
        Pose Neutra()
        {
            var agora = Time.time;
            if (agora > proximoOlhar)
            {
                olhar = Random.value < 0.45f ? Vector2.zero : new Vector2(Random.Range(-0.7f, 0.9f), Random.Range(-0.35f, 0.35f));
                proximoOlhar = agora + Random.Range(1.2f, 3.8f);
            }
            if (agora > proximoPiscar + 0.16f) proximoPiscar = agora + (Random.value < 0.15f ? 0.1f : Random.Range(2.2f, 5.5f));
            var piscada = Janela(agora, proximoPiscar, proximoPiscar + 0.16f, 0.06f);
            var folego = Mathf.Sin(agora * 1.75f);
            return new Pose
            {
                Palpebra = Mathf.Lerp(pecas.PalpebraNoNeutro, 1f, piscada), PalpebraDeBaixo = 0.10f + 0.25f * piscada, Olho = 1f, Olhar = olhar,
                Cabeca = new(0.8f * Mathf.Sin(agora * 1.75f - 0.7f) + 2f * olhar.y, -4f * olhar.x, 1.2f * Mathf.Sin(agora * 0.6f)),
                Corpo = Vector3.up * (0.010f * folego), Inflado = 0.35f * folego,
            };
        }

        /// <summary>A mania de cada um. Só acontece no neutro, a cada 9 a 16 segundos.</summary>
        void Cacoete(ref Pose alvo, ref Boca boca)
        {
            const float duracao = 2.6f;
            var t = (Time.time - proximoCacoete) / duracao;
            if (t < 0f) return;
            if (t >= 1f)
            {
                proximoCacoete = Time.time + Random.Range(9f, 16f);
                return;
            }
            var uso = Janela(t, 0f, 1f, 0.16f);
            switch (personagem)
            {
                case Personagem.Topetao: // Faz bico, empina o topete e dá dois joinhas.
                    boca = uso > 0.4f ? Boca.Bico : boca;
                    alvo.Uso = uso * (0.75f + 0.25f * Mathf.Cos(t * 25f));
                    alvo.Cabeca += uso * new Vector3(7f, 6f * Mathf.Sin(t * 13f), 4f);
                    alvo.Palpebra = Mathf.Lerp(alvo.Palpebra, 0.55f, uso);
                    alvo.PalpebraDeBaixo = 0.45f * uso;
                    break;
                case Personagem.Friovski: // Só uma sobrancelha sobe. O ursinho aparece e ele confere de canto de olho.
                    alvo.UmaSo = uso;
                    alvo.Olhar = Vector2.Lerp(alvo.Olhar, new(1f, -0.2f), uso);
                    alvo.Cabeca = Vector3.Lerp(alvo.Cabeca, Vector3.zero, uso);
                    alvo.Uso = Janela(t, 0.2f, 0.95f, 0.1f) * (1f + 0.25f * Mathf.Abs(Mathf.Sin(t * 22f)));
                    break;
                case Personagem.Binoculo: // Procura inimigos de um lado ao outro e gosta do que viu.
                    boca = t > 0.35f && uso > 0.3f ? Boca.Gargalhada : boca;
                    alvo.Uso = Janela(t, 0f, 0.85f, 0.14f);
                    alvo.Cabeca = Vector3.Lerp(alvo.Cabeca, Vector3.zero, uso);
                    alvo.Corpo.x += 0.10f * uso * Mathf.Sin(t * 14f);
                    break;
                case Personagem.Jubao: // Puxa a cordinha duas vezes, a motosserra pega e treme ele inteiro.
                    var ligada = Janela(t, 0.38f, 0.95f, 0.06f);
                    boca = ligada > 0.4f ? Boca.Dentes : boca;
                    alvo.Uso = uso;
                    alvo.GiroDoAcessorio = -14f * (Janela(t, 0.12f, 0.24f, 0.05f) + Janela(t, 0.26f, 0.38f, 0.05f)) + 3f * ligada * Mathf.Sin(t * 190f);
                    alvo.Cabeca += new Vector3(0f, 0f, 2.6f * ligada * Mathf.Sin(t * 170f));
                    alvo.Corpo.x += 0.010f * ligada * Mathf.Sin(t * 210f);
                    alvo.Palpebra = Mathf.Lerp(alvo.Palpebra, -0.1f, ligada);
                    alvo.Sobrancelha = 0.09f * ligada;
                    break;
                case Personagem.Picanha: // Cheira o espeto de olhos fechados e aprova.
                    boca = uso > 0.4f ? Boca.Sorriso : boca;
                    alvo.Uso = uso;
                    alvo.Palpebra = Mathf.Lerp(alvo.Palpebra, 0.36f, uso);
                    alvo.PalpebraDeBaixo = Mathf.Lerp(alvo.PalpebraDeBaixo, 1.05f, uso);
                    alvo.Sobrancelha = 0.05f * uso;
                    alvo.Cabeca += uso * new Vector3(6f + 3f * Mathf.Sin(t * 26f), -9f, -6f);
                    alvo.Inflado = uso;
                    break;
                case Personagem.Condensado: // Vira a lata na boca, saboreia e confirma com a cabeça duas vezes.
                    var gole = Janela(t, 0f, 0.62f, 0.16f);
                    var aprova = Janela(t, 0.62f, 1f, 0.08f);
                    boca = gole > 0.4f ? Boca.Bico : aprova > 0.4f ? Boca.Sorriso : boca;
                    alvo.Uso = gole;
                    alvo.Palpebra = Mathf.Lerp(alvo.Palpebra, 0.62f, gole);
                    alvo.PalpebraDeBaixo = Mathf.Lerp(alvo.PalpebraDeBaixo, 0.7f, Mathf.Max(gole, aprova));
                    alvo.Sobrancelha = 0.06f * uso;
                    alvo.Cabeca += gole * new Vector3(8f, -6f, -4f) + aprova * new Vector3(7f * Mathf.Sin(t * 32f), 0f, 0f);
                    break;
                case Personagem.Bicornet: // Baixa os óculos espelhados, faz que sim e guarda.
                    boca = uso > 0.4f ? Boca.Sorriso : boca;
                    alvo.Uso = uso;
                    alvo.Cabeca += Janela(t, 0.2f, 0.85f, 0.1f) * new Vector3(5f * Mathf.Sin(t * 20f), -8f, 5f);
                    break;
            }
        }

        /// <summary>Uma mola por eixo: o cabelo persegue a cabeça e chega atrasado.</summary>
        void BalancarCabelo()
        {
            var passo = Mathf.Min(Time.deltaTime, 0.033f);
            velocidadeDoCabelo += ((pose.Cabeca - giroDoCabelo) * 220f - velocidadeDoCabelo * 13f) * passo;
            giroDoCabelo += velocidadeDoCabelo * passo;
        }

        void Desenhar()
        {
            tinta.SetFloat(Rubor, pose.Rubor);
            desenho.Clear();
            desenho.SetRenderTarget(busto);
            desenho.ClearRenderTarget(true, true, Color.clear);
            var distancia = AlturaVisivel / 2f / Mathf.Tan(Abertura / 2f * Mathf.Deg2Rad);
            // A vista do Unity olha para -Z, e o retrato fica em +Z da câmera.
            desenho.SetViewProjectionMatrices(Matrix4x4.Scale(new(1f, 1f, -1f)) * Matrix4x4.Translate(Vector3.forward * distancia - Centro), Matrix4x4.Perspective(Abertura, 1f, distancia - 2f, distancia + 2f));

            var corpo = Matrix4x4.TRS(pose.Corpo, GiroDoCorpo, Vector3.one);
            var cabeca = corpo * EmVoltaDe(Pescoco, Quaternion.Euler(GiroDoRosto + pose.Cabeca));
            Por(pecas.Corpo, corpo * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f + 0.03f * pose.Inflado, 1f + 0.02f * pose.Inflado, 1f + 0.05f * pose.Inflado)));
            Por(pecas.Cabeca, cabeca);
            Por(pecas.Cabelo, cabeca * EmVoltaDe(RaizDoCabelo, Quaternion.Euler((giroDoCabelo - pose.Cabeca) * pecas.Balanco)));
            Por(pecas.Acessorio, (pecas.AcessorioNaCabeca ? cabeca : corpo) * LugarDoAcessorio());
            var aberta = Mathf.Clamp01((Time.time - trocaDaBoca) / TrocaDaBoca);
            Por(pecas.Bocas[(int)boca], cabeca * Matrix4x4.TRS(pecas.LugarDaBoca, Quaternion.identity, new Vector3(pecas.LarguraDaBoca, Mathf.Lerp(0.3f, 1f, aberta), 1f)));
            foreach (var lado in Lados) MeioRosto(cabeca * Matrix4x4.Scale(new Vector3(lado, 1f, 1f)), lado);
            desenho.SetRenderTarget(retrato);
            desenho.DrawProcedural(Matrix4x4.identity, tinta, PasseDoContorno, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(desenho);
        }

        /// <summary>Tudo aqui é montado no lado direito da tela; o esquerdo chega já espelhado.</summary>
        void MeioRosto(Matrix4x4 cabeca, float lado)
        {
            var olho = cabeca * Matrix4x4.TRS(pecas.LugarDoOlho, Quaternion.identity, pecas.TamanhoDoOlho * pose.Olho);
            Por(pecas.Olho, olho);
            Por(pecas.Iris, olho * Matrix4x4.Rotate(Quaternion.Euler(24f * pose.Olhar.y, -28f * pose.Olhar.x * lado, 0f)));
            var deCima = Mathf.LerpUnclamped(68f, -72f, pose.Palpebra);
            // Para logo abaixo da pálpebra de cima: se passasse dela, cobriria os cílios e o olho rindo perderia o arco.
            var deBaixo = Mathf.Max(Mathf.LerpUnclamped(75f, -15f, pose.PalpebraDeBaixo), 6f - deCima);
            Por(pecas.Palpebra, olho * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, pose.Franzido * 0.7f) * Quaternion.Euler(deCima, 0f, 0f)));
            Por(pecas.Palpebra, olho * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 180f) * Quaternion.Euler(deBaixo, 0f, 0f)));

            var sobe = pose.Sobrancelha + pose.UmaSo * (lado < 0f ? 0.09f : -0.045f);
            Por(pecas.Sobrancelha, cabeca * Matrix4x4.TRS(pecas.LugarDaSobrancelha + Vector3.up * sobe, Quaternion.Euler(0f, 0f, pose.Franzido), Vector3.one));
            if (pose.Suor < 0.05f) return;
            // As gotas escorrem pela testa, uma de cada lado, fora de compasso.
            var queda = Mathf.Repeat(Time.time * 0.9f + 0.25f * lado, 1f);
            Por(pecas.Gota, cabeca * Matrix4x4.TRS(new Vector3(0.40f + 0.03f * queda, 0.20f - 0.42f * queda, -0.42f), Quaternion.identity, Vector3.one * (pose.Suor * Janela(queda, 0f, 1f, 0.2f))));
        }

        Matrix4x4 LugarDoAcessorio()
        {
            var lugar = Vector3.LerpUnclamped(Vector3.LerpUnclamped(pecas.Repouso.Lugar, pecas.Uso.Lugar, pose.Uso), pecas.Erguido.Lugar, pose.Erguido);
            var giro = Vector3.LerpUnclamped(Vector3.LerpUnclamped(pecas.Repouso.Giro, pecas.Uso.Giro, pose.Uso), pecas.Erguido.Giro, pose.Erguido);
            return Matrix4x4.TRS(lugar, Quaternion.Euler(giro + Vector3.forward * pose.GiroDoAcessorio), Vector3.one);
        }

        static Matrix4x4 EmVoltaDe(Vector3 ponto, Quaternion giro) => Matrix4x4.TRS(ponto - giro * ponto, giro, Vector3.one);

        void Por(Mesh malha, Matrix4x4 lugar) => desenho.DrawMesh(malha, lugar, tinta, 0, PasseDoBusto);
    }
}
