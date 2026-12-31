using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jogo.Dados;
using Jogo.Interface;
using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jogo.Apresentacao
{
    /// <summary>
    /// Conduz um ataque do clique à conquista. O ataque é só pedido: quem decide o resultado são as regras, e daqui para a frente é só apresentação.
    /// Também mostra os ataques que alguém faz em outro computador.
    /// </summary>
    public sealed class Batalha : MonoBehaviour
    {
        enum Fase { Desligada, Escolhendo, Assistindo, NaMao, Animando }

        const float PrazoParaJogar = 20f, EsperaNaBeirada = 0.25f;
        const float AlturaDaEscolha = 0.14f;
        const float ZoomNosDados = 0.42f, ZoomNoAtaque = 0.55f;
        /// <summary>Um clique duplo não pode jogar os dados nem começar outro ataque sem querer: os botões trocam de função no mesmo lugar.</summary>
        const float FolgaDoClique = 0.5f;
        static readonly int Cor = Shader.PropertyToID("_Cor");

        [SerializeField] float nivelDoMar;
        [SerializeField] MaoDeDados mao;
        [SerializeField] SetaDeAtaque seta;
        [SerializeField] Sons sons;
        [SerializeField] Enquadramento enquadramento;
        [SerializeField] Mesh soldado;
        [SerializeField] Material pintura;

        readonly Relogio relogio = new();
        readonly List<(GameObject objeto, Material material)> soldados = new();
        readonly List<(Transform corpo, TerritorioVisual de, Vector3 inicio, Vector3 lado)> quedas = new();
        DefinicaoDeMapa mapa;
        Partida partida;
        Tabuleiro tabuleiro;
        Color[] cores;
        Dictionary<string, TerritorioVisual> territorios;
        PainelDaBatalha painel;
        Rect[] aguas;
        Fase fase;
        int autor, dados;
        /// <summary>O nome de quem ataca em outro computador, ou nulo se for neste.</summary>
        string deFora;
        string alvoAnterior;
        /// <summary>Quem aceita clique agora: de onde dá para atacar ou, com a origem escolhida, os alvos.</summary>
        string[] acesos = { };
        AtaqueResolvido resultado;
        int exercitosDoAtaque, exercitosDaDefesa, donoDoAlvo;
        float prazo, proximoChocalho, fimDoUltimo = float.NegativeInfinity;
        bool segurando;
        Vector2 ponto, gesto, cursor;
        float cursorAndou;

        public ISorteio Sorteio { get; set; } = new SorteioCriptografico();
        public string Origem { get; private set; }
        public string Alvo { get; private set; }
        /// <summary>Do momento em que o ataque é confirmado até o fim da animação.</summary>
        public bool Ocupada => fase is Fase.NaMao or Fase.Animando;

        /// <summary>O pedido ainda não teve resposta: enquanto isso nenhum clique vale.</summary>
        public bool Travada { get; set; }
        /// <summary>Esperando os dados saírem da mão de alguém em outro computador.</summary>
        public bool EsperandoArremesso => fase == Fase.NaMao && deFora != null;

        /// <summary>Pedaço do mar reservado para os dados no ataque atual.</summary>
        public Rect AreaDosDados => new(new Vector2(mao.transform.position.x, mao.transform.position.z) - MaoDeDados.Espaco * 1.5f, MaoDeDados.Espaco * 3f);

        public event Action<Jogada> Pediu;
        /// <summary>Os dados saíram desta mão.</summary>
        public event Action<PedidoDeArremesso> Arremessou;
        public event Action Comecou;
        /// <summary>Os dados acabaram de ser comparados, antes das baixas: é a hora da emoção.</summary>
        public event Action<AtaqueResolvido> Revelou;
        public event Action<AtaqueResolvido> Terminou;
        public int Defensor => donoDoAlvo;

        public void Configurar(float nivelDoMar, MaoDeDados mao, SetaDeAtaque seta, Sons sons, Enquadramento enquadramento, Mesh soldado, Material pintura) =>
            (this.nivelDoMar, this.mao, this.seta, this.sons, this.enquadramento, this.soldado, this.pintura) = (nivelDoMar, mao, seta, sons, enquadramento, soldado, pintura);

        public void Abrir(DefinicaoDeMapa mapa, Color[] cores, IEnumerable<TerritorioVisual> territorios, PainelDaBatalha painel)
        {
            (this.mapa, this.cores, this.painel) = (mapa, cores, painel);
            this.territorios = territorios.ToDictionary(t => t.Id);
            aguas = AguaAberta.Areas(mapa, MaoDeDados.Espaco);
            painel.EscolheuDados += EscolherDados;
            painel.Avancou += Avancar;
            painel.Atacou += () =>
            {
                if (Time.unscaledTime > fimDoUltimo + FolgaDoClique) Atacar();
            };
            painel.JogouPorMim += () =>
            {
                if (prazo < PrazoParaJogar - FolgaDoClique) JogarSozinho();
            };
            painel.Acelerou += () => painel.MostrarRitmo(relogio.Dobrado = !relogio.Dobrado);
            painel.Pulou += Pular;
        }

        /// <summary>Libera os ataques de quem está na vez, ou desliga tudo. Interrompe o que estiver acontecendo.</summary>
        /// <param name="deFora">O nome de quem está na vez, se joga em outro computador: aqui só se assiste.</param>
        public void Preparar(Partida partida, bool ligada, string deFora = null)
        {
            StopAllCoroutines();
            mao.Guardar();
            quedas.Clear();
            Recolher();
            (this.partida, tabuleiro, autor, this.deFora, alvoAnterior, relogio.Pulando) = (partida, partida.Tabuleiro, partida.Vez, deFora, null, false);
            foreach (var territorio in territorios.Values) territorio.Endireitar();
            fase = ligada ? Livre : Fase.Desligada;
            Largar();
        }

        Fase Livre => deFora == null ? Fase.Escolhendo : Fase.Assistindo;

        void Update()
        {
            enquadramento.Ritmo = Ocupada ? relogio.Ritmo : 1f;
            if (fase == Fase.Escolhendo && !Travada) Apontar();
            else if (EsperandoArremesso)
            {
                mao.Segurar(mao.Apontar(Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.6f))), false);
                // Quem atacou tem o próprio prazo. No dobro dele, algo deu errado do outro lado, e o resultado já está aqui.
                if ((prazo -= Time.deltaTime) < -PrazoParaJogar) JogarSozinho();
            }
            else if (fase == Fase.NaMao) Segurar();
        }

        void OnApplicationFocus(bool comFoco)
        {
            // Sem a janela, o mouse solto nunca chegaria: abre a mão e espera a pessoa voltar.
            if (!comFoco) AbrirMao();
        }

        void OnDisable() => AbrirMao();

        /// <summary>Com um menu na frente, soltar o mouse não pode arremessar os dados.</summary>
        public void AbrirMao() => segurando = false;

        void Apontar()
        {
            if (Mouse.current is not { } mouse) return;
            var apontado = Mira.Territorio(mouse, painel);
            if (mouse.leftButton.wasPressedThisFrame && !painel.Cobre(mouse.position.ReadValue())) Escolher(apontado);
            else if (mouse.rightButton.wasPressedThisFrame) Largar();
            foreach (var id in acesos) territorios[id].Destacar(id == apontado || id == Alvo ? 1f : Mira.Convite);
        }

        /// <summary>Clique num território: escolhe a origem, depois o alvo. Fora deles, desfaz a escolha.</summary>
        public void Escolher(string id)
        {
            if (fase != Fase.Escolhendo || Travada) return;
            if (id != null && Origem != null && tabuleiro.PodeAtacar(Origem, id))
            {
                Alvo = id;
                dados = Maximo;
                sons.Tocar(Som.Seta, 0.6f);
                Mirar();
                Mostrar();
                return;
            }
            var desfazer = id == null || id == Origem;
            var recusa = desfazer || PodeSair(id) ? null : Recusa(id);
            Largar();
            if (recusa != null) painel.MostrarAviso(recusa);
            if (desfazer || recusa != null) return;
            Origem = id;
            territorios[id].Erguer(AlturaDaEscolha);
            sons.Tocar(Som.Escolha, 0.5f);
            Destacar();
            Mostrar();
        }

        /// <summary>A seta cresce da origem até o alvo.</summary>
        void Mirar()
        {
            StopAllCoroutines();
            seta.Apontar(mapa, Origem, Alvo, cores[autor]);
            StartCoroutine(relogio.Passar(0.35f, t => seta.Crescer(1f - (1f - t) * (1f - t))));
        }

        public void EscolherDados(int quantidade)
        {
            if (fase != Fase.Escolhendo || Travada || Alvo == null) return;
            dados = Mathf.Clamp(quantidade, 1, Maximo);
            sons.Tocar(Som.Escolha, 0.4f);
            Mostrar();
        }

        public void Atacar()
        {
            if (fase == Fase.Escolhendo && Alvo != null) Pediu?.Invoke(Jogada.Atacar(Origem, Alvo, dados));
        }

        /// <summary>Mostra um ataque que já está resolvido na partida.</summary>
        public void Comecar(AtaqueResolvido ataque)
        {
            if (Origem != ataque.Origem || Alvo != ataque.Alvo)
            {
                if (Origem != null) territorios[Origem].Erguer(0f);
                (Origem, Alvo) = (ataque.Origem, ataque.Alvo);
                territorios[Origem].Erguer(AlturaDaEscolha);
                sons.Tocar(Som.Seta, 0.6f);
                Mirar();
            }
            else
            {
                StopAllCoroutines();
                seta.Crescer(1f);
            }
            (resultado, dados, donoDoAlvo) = (ataque, ataque.Ataque.Length, ataque.Defensor);
            // A partida já está depois do ataque, e a tela ainda não: os números de antes são refeitos de trás para a frente.
            exercitosDoAtaque = tabuleiro.Exercitos(Origem) + ataque.Baixas.BaixasAtaque + ataque.Movidos;
            exercitosDaDefesa = ataque.Baixas.BaixasDefesa + (ataque.Conquistou ? 0 : tabuleiro.Exercitos(Alvo));
            relogio.Curto = Alvo == alvoAnterior;
            alvoAnterior = Alvo;
            foreach (var territorio in territorios.Values) territorio.Destacar(0f);
            var meio = mapa.LugarDaTropa(mapa.Territorio(Alvo));
            var agua = aguas.OrderBy(a => (a.center - meio).sqrMagnitude).First().center;
            enquadramento.Enquadrar((agua + meio) / 2f, new Vector2(Mathf.Abs(agua.x - meio.x), Mathf.Abs(agua.y - meio.y)) + MaoDeDados.Espaco * 1.3f, ZoomNosDados);
            mao.Pousar(agua, mapa.Curvatura, nivelDoMar);
            mao.Pegar(resultado.Ataque.Length, resultado.Defesa.Length, cores[autor], cores[donoDoAlvo]);
            (fase, prazo, segurando, ponto, gesto) = (Fase.NaMao, PrazoParaJogar, false, Vector2.zero, Vector2.zero);
            mao.Segurar(ponto, false);
            Comecou?.Invoke();
            Mostrar();
        }

        void Segurar()
        {
            // Com os dados na mão ninguém apressa: o prazo é para quem foi embora.
            prazo = segurando ? PrazoParaJogar : prazo - Time.deltaTime;
            if (Mouse.current is { } mouse)
            {
                var posicao = mouse.position.ReadValue();
                if (Time.deltaTime > 0f)
                {
                    var novo = mao.Apontar(Camera.main.ScreenPointToRay(posicao));
                    // Média curta do movimento: um único quadro parado antes de soltar não apaga o gesto.
                    // Na beirada do monitor o cursor para e a mão da pessoa continua: por um instante, vale a força que ela trazia.
                    if (posicao != cursor) (cursor, cursorAndou) = (posicao, Time.unscaledTime);
                    if (!NaBeirada(posicao) || Time.unscaledTime > cursorAndou + EsperaNaBeirada) gesto = Vector2.Lerp(gesto, (novo - ponto) / (Time.deltaTime * MaoDeDados.Lado), 1f - Mathf.Exp(-14f * Time.deltaTime));
                    ponto = novo;
                }
                if (mouse.leftButton.wasPressedThisFrame && !painel.Cobre(posicao)) segurando = true;
                else if (segurando && !mouse.leftButton.isPressed)
                {
                    Jogar(gesto);
                    return;
                }
            }
            var batida = mao.Segurar(ponto, segurando);
            if (batida > 0.8f && Time.time > proximoChocalho)
            {
                sons.Tocar(Som.Batida, Mathf.Clamp(batida / 16f, 0.08f, 0.35f));
                proximoChocalho = Time.time + 0.05f;
            }
            if (prazo <= 0f) JogarSozinho();
            else painel.MostrarPrazo(Mathf.CeilToInt(prazo));
        }

        static bool NaBeirada(Vector2 posicao) => posicao.x <= 1f || posicao.y <= 1f || posicao.x >= Screen.width - 2f || posicao.y >= Screen.height - 2f;

        public void JogarSozinho() => Jogar(UnityEngine.Random.insideUnitCircle.normalized * 11f);

        /// <summary>Solta os dados. O gesto dá direção e força ao arremesso, nunca ao resultado.</summary>
        public void Jogar(Vector2 gesto)
        {
            if (fase != Fase.NaMao) return;
            var pedido = mao.Soltar(gesto, mapa.territorios.Select(mapa.LugarDaTropa).ToArray());
            if (deFora == null) Arremessou?.Invoke(pedido);
            Rolar(pedido);
        }

        /// <summary>O arremesso que alguém fez em outro computador.</summary>
        public void Receber(PedidoDeArremesso pedido)
        {
            if (!EsperandoArremesso) return;
            if (pedido.Serve(resultado.Ataque.Length + resultado.Defesa.Length)) Rolar(pedido);
            else JogarSozinho();
        }

        /// <summary>Quem assiste ficou para trás: vai direto para o fim da animação.</summary>
        public void Pular() => relogio.Pulando = fase == Fase.Animando;

        void Rolar(PedidoDeArremesso pedido)
        {
            (fase, segurando) = (Fase.Animando, false);
            Mostrar();
            StartCoroutine(Resolver(pedido));
        }

        IEnumerator Resolver(PedidoDeArremesso pedido)
        {
            yield return mao.Rolar(pedido, resultado.Ataque.Concat(resultado.Defesa).ToArray(), relogio, forca => Soar(Som.Batida, Mathf.Clamp(forca / 14f, 0.05f, 0.9f)));
            yield return mao.Comparar(resultado.Ataque, resultado.Defesa, relogio, () => Soar(Som.Par, 0.7f), () =>
            {
                painel.MostrarAviso(Resumo(resultado));
                Revelou?.Invoke(resultado);
            });
            mao.Guardar();
            Vector2 daqui = mapa.LugarDaTropa(mapa.Territorio(Origem)), dali = mapa.LugarDaTropa(mapa.Territorio(Alvo));
            enquadramento.Enquadrar((daqui + dali) / 2f, new Vector2(Mathf.Abs(daqui.x - dali.x), Mathf.Abs(daqui.y - dali.y)) + Vector2.one * 4f, ZoomNoAtaque);
            yield return relogio.Passar(0.45f, _ => { });
            var baixas = resultado.Baixas;
            for (var i = 1; i <= Mathf.Max(baixas.BaixasAtaque, baixas.BaixasDefesa); i++)
            {
                if (i <= baixas.BaixasAtaque) Tombar(Origem, autor, --exercitosDoAtaque, i);
                if (i <= baixas.BaixasDefesa) Tombar(Alvo, donoDoAlvo, --exercitosDaDefesa, i);
                Soar(Som.Baixa, 0.8f);
                Mostrar();
                painel.MostrarAviso(Resumo(resultado));
                yield return relogio.Passar(0.42f, Cair);
                quedas.Clear();
                Recolher();
            }
            if (resultado.Conquistou) yield return Conquistar();
            yield return relogio.Passar(0.25f, _ => { });
            Encerrar();
        }

        /// <summary>Cada baixa é um soldado que tomba da base, com o número caindo junto. Os dois lados caem ao mesmo tempo.</summary>
        void Tombar(string id, int dono, int restam, int ordem)
        {
            territorios[id].MostrarTropa(cores[dono], restam);
            quedas.Add((NovoSoldado(cores[dono]).transform, territorios[id], territorios[id].LugarDaPeca, new Vector3(ordem % 2 == 0 ? -0.7f : 0.7f, 0f, 0.1f * ordem)));
        }

        void Cair(float t)
        {
            foreach (var (corpo, de, inicio, lado) in quedas)
            {
                corpo.SetPositionAndRotation(inicio + lado * t + Vector3.up * (1.8f * t * (1f - t) - 0.15f * t), Quaternion.Euler(0f, 0f, -lado.x * 170f * t));
                corpo.localScale = Vector3.one * (Miniaturas.Escala * Mathf.Clamp01((1f - t) * 3f));
                de.Tremer((1f - t) * 0.06f);
            }
        }

        IEnumerator Conquistar()
        {
            var territorio = territorios[Alvo];
            var contorno = mapa.Contornos(mapa.Territorio(Alvo)).SelectMany(c => c).ToArray();
            var deOnde = seta.Caminho(0.6f);
            var entrada = contorno.OrderBy(p => (p - new Vector2(deOnde.x, deOnde.z)).sqrMagnitude).First();
            var alcance = contorno.Max(p => Vector2.Distance(p, entrada)) + 0.5f;
            Soar(Som.Conquista, 0.8f);
            var marcha = Enumerable.Range(0, resultado.Movidos).Select(_ => NovoSoldado(cores[autor]).transform).ToArray();
            var virou = false;
            yield return relogio.Passar(1.25f, t =>
            {
                territorio.Invadir(cores[autor], entrada, alcance * Mathf.SmoothStep(0f, 1f, t));
                for (var i = 0; i < marcha.Length; i++)
                {
                    var andar = Mathf.Clamp01((t * 1.7f - i * 0.16f) / 1.1f);
                    var chao = seta.Caminho(andar);
                    marcha[i].position = chao + Vector3.up * Mathf.Abs(Mathf.Sin(andar * 22f)) * 0.07f;
                    marcha[i].localScale = Vector3.one * (Miniaturas.Escala * 0.75f * Mathf.Clamp01(Mathf.Min(andar, 1f - andar) * 8f));
                }
                var volta = Mathf.Clamp01((t - 0.55f) / 0.4f);
                if (volta >= 0.5f && !virou)
                {
                    virou = true;
                    Soar(Som.Passo, 1f);
                    territorios[Origem].MostrarTropa(cores[autor], tabuleiro.Exercitos(Origem));
                    territorio.MostrarTropa(cores[autor], tabuleiro.Exercitos(Alvo));
                }
                territorio.Virar(volta);
            });
            Recolher();
        }

        void Encerrar()
        {
            foreach (var id in new[] { Origem, Alvo }) territorios[id].Mostrar(cores[tabuleiro.Dono(id)], tabuleiro.Exercitos(id));
            territorios[Alvo].Endireitar();
            (fase, relogio.Pulando) = (Livre, false);
            var terminado = resultado;
            fimDoUltimo = Time.unscaledTime;
            if (deFora == null && tabuleiro.PodeAtacar(Origem, Alvo))
            {
                // Continua apontado, para insistir no mesmo alvo com um clique.
                dados = Mathf.Min(dados, Maximo);
                Destacar();
                Mostrar();
                painel.MostrarAviso(Resumo(terminado));
            }
            else
            {
                Largar();
                painel.MostrarAviso(Resumo(terminado) + (deFora == null ? " Escolha outro país." : ""));
            }
            Terminou?.Invoke(terminado);
        }

        /// <summary>Muda quantos exércitos ficam no país que acabou de ser conquistado.</summary>
        public void Avancar(int exercitos)
        {
            if (fase != Fase.Escolhendo || Origem != null || exercitos > partida.MaximoDoAvanco || Time.unscaledTime < fimDoUltimo + FolgaDoClique) return;
            Pediu?.Invoke(Jogada.Avancar(exercitos));
        }

        /// <summary>As tropas mudaram entre o país conquistado e o de onde elas saíram.</summary>
        public void MostrarAvanco()
        {
            foreach (var (id, territorio) in territorios) territorio.MostrarTropa(cores[tabuleiro.Dono(id)], tabuleiro.Exercitos(id));
            sons.Tocar(Som.Passo, 0.6f);
            Destacar();
            Mostrar();
        }

        void Largar()
        {
            if (Origem != null) territorios[Origem].Erguer(0f);
            (Origem, Alvo) = (null, null);
            seta.Esconder();
            enquadramento.Abrir();
            Destacar();
            Mostrar();
        }

        string Recusa(string id) =>
            tabuleiro.Dono(id) != autor ? Origem == null ? $"{Nome(id)} não é seu. Escolha antes um país seu, dos que estão piscando." : $"{Nome(id)} não faz fronteira com {Nome(Origem)}."
            : tabuleiro.Exercitos(id) == 1 ? $"{Nome(id)} só tem 1 exército, e ele precisa ficar."
            : $"{Nome(id)} não tem inimigo vizinho.";

        int Maximo => Combate.MaximoDeDadosDeAtaque(tabuleiro.Exercitos(Origem));

        bool PodeSair(string id) => tabuleiro.Dono(id) == autor && territorios.Keys.Any(alvo => tabuleiro.PodeAtacar(id, alvo));

        void Destacar()
        {
            acesos = fase != Fase.Escolhendo ? new string[0] : territorios.Keys.Where(id => Origem == null ? PodeSair(id) : tabuleiro.PodeAtacar(Origem, id)).ToArray();
            foreach (var (id, territorio) in territorios) territorio.Destacar(id == Origem ? 1f : 0f);
        }

        void Soar(Som som, float volume)
        {
            if (!relogio.Pulando) sons.Tocar(som, volume);
        }

        GameObject NovoSoldado(Color cor)
        {
            var objeto = new GameObject("Soldado em marcha");
            objeto.transform.SetParent(transform, false);
            objeto.transform.localScale = Vector3.zero;
            objeto.AddComponent<MeshFilter>().sharedMesh = soldado;
            var material = new Material(pintura);
            material.SetColor(Cor, cor);
            objeto.AddComponent<MeshRenderer>().sharedMaterial = material;
            soldados.Add((objeto, material));
            return objeto;
        }

        void Recolher()
        {
            foreach (var (objeto, material) in soldados)
            {
                objeto.SetActive(false);
                Destroy(objeto);
                Destroy(material);
            }
            soldados.Clear();
        }

        void Mostrar()
        {
            var atacante = Origem == null ? "" : $"{Nome(Origem)} {Antes(Origem, exercitosDoAtaque)}";
            var momento = fase switch
            {
                Fase.Desligada => Momento.Fechado, Fase.Animando => Momento.Animando,
                Fase.NaMao when deFora == null => Momento.NaMao, Fase.NaMao or Fase.Assistindo => Momento.Assistindo,
                _ => Alvo != null ? Momento.Pronto : Momento.Escolha,
            };
            painel.Mostrar(momento, Alvo != null ? "" : fase == Fase.Assistindo ? $"Vez de {deFora}" : atacante, Alvo == null || Ocupada ? 0 : Maximo, dados);
            var podeAvancar = fase == Fase.Escolhendo && Origem == null && partida.MaximoDoAvanco > 1;
            painel.MostrarAvanco(podeAvancar ? partida.MaximoDoAvanco : 0, podeAvancar ? tabuleiro.Exercitos(partida.AlvoDoAvanco) : 0, podeAvancar ? Nome(partida.AlvoDoAvanco) : "");
            if (Alvo == null) painel.EsconderDuelo();
            else painel.MostrarDuelo(atacante, autor, $"{Nome(Alvo)} {Antes(Alvo, exercitosDaDefesa)}", Ocupada ? donoDoAlvo : tabuleiro.Dono(Alvo));
            painel.MostrarAviso(momento switch
            {
                Momento.Escolha when Origem == null => acesos.Length > 0 ? "Clique num país seu que esteja piscando." : "Nenhum país seu pode atacar. Encerre o ataque.",
                Momento.Escolha => "Agora clique no vizinho que vai ser atacado.",
                Momento.Pronto => "Escolha quantos dados jogar.",
                Momento.Animando => "Os dados estão rolando.",
                Momento.Assistindo => fase == Fase.NaMao ? $"{deFora} está com os dados na mão." : $"{deFora} está escolhendo onde atacar.",
                _ => "",
            });

            // Durante o ataque as regras já têm o resultado, então o painel mostra o número de antes.
            int Antes(string id, int guardado) => Ocupada ? guardado : tabuleiro.Exercitos(id);
        }

        string Nome(string id) => mapa.Territorio(id).nome;

        static string Resumo(AtaqueResolvido ataque)
        {
            var (minhas, deles) = (ataque.Baixas.BaixasAtaque, ataque.Baixas.BaixasDefesa);
            var empate = ataque.Ataque.OrderByDescending(v => v).Zip(ataque.Defesa.OrderByDescending(v => v), (a, d) => a == d).Any(igual => igual);
            return (ataque.Conquistou ? "Território conquistado!" : $"Ataque perdeu {minhas}, defesa perdeu {deles}.") + (empate ? " Empate é da defesa." : "");
        }
    }
}
