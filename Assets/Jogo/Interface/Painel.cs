using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Jogo.Interface
{
    /// <summary>Tudo que o painel mostra num instante, do ponto de vista de um jogador. Cada jogador é a cor dele.</summary>
    public sealed class EstadoDoPainel
    {
        public readonly Partida Partida;
        /// <summary>Na ordem da mesa.</summary>
        public readonly IReadOnlyList<Ator> Elenco;
        public readonly int Eu;
        public readonly string Objetivo;
        /// <summary>A pessoa da vez ainda não disse que é ela: nada de cartas nem objetivo.</summary>
        public readonly bool Oculto;
        /// <summary>Só uma pessoa olha esta tela, então as cartas ficam sempre à vista.</summary>
        public readonly bool Particular;
        /// <summary>As cores de quem perdeu a conexão.</summary>
        public readonly IReadOnlyCollection<int> Ausentes;
        public readonly IReadOnlyList<Carta> Mao;
        /// <summary>Lugares na mão da trinca que mais rende. Vazio se nenhuma vale.</summary>
        public readonly int[] Sugestao;

        public EstadoDoPainel(Partida partida, IReadOnlyList<Ator> elenco, int eu, string objetivo, bool oculto, bool particular, IReadOnlyCollection<int> ausentes)
        {
            (Partida, Elenco, Eu, Objetivo, Oculto, Particular, Ausentes) = (partida, elenco, eu, objetivo, oculto, particular, ausentes);
            (Mao, Sugestao) = (partida.Cartas.Mao(eu), partida.Cartas.Sugerir(eu, partida.Tabuleiro));
        }

        public Tabuleiro Tabuleiro => Partida.Tabuleiro;
        public int Vez => Partida.Vez;
        public Etapa Etapa => Partida.Etapa;
        /// <summary>Reforço que ainda está na mão. Enquanto houver, a etapa não avança.</summary>
        public int PorColocar => Partida.Reforco?.Restam ?? 0;
    }

    /// <summary>O HUD: o comandante de quem joga, placar, etapas da vez, cartas, objetivo, informações e dicas.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Painel : MonoBehaviour
    {
        const float SegundosPorVolta = 40f;
        const float LarguraDaCarta = 102f, LarguraDaMao = 318f, FolgaEntreCartas = 5f, LarguraDaCasa = 10f;
        const string ObjetivoEscondido = "Clique para ver.", ObjetivoEntreOutros = "Clique para ver. Cuidado com quem está do lado.";
        static readonly int Giro = Shader.PropertyToID("_Giro"), Meus = Shader.PropertyToID("_Meus"), CorDoJogador = Shader.PropertyToID("_CorDoJogador");
        static readonly (string nome, string avancar, string[] dicas)[] Etapas =
        {
            ("Reforço", "Ir para o ataque", new[]
            {
                "Você recebe metade dos seus territórios, arredondada para baixo, e nunca menos de 3.",
                "O bônus de um continente só pode ser colocado dentro dele.",
                "Com 5 cartas ou mais, a troca é obrigatória.",
            }),
            ("Ataque", "Encerrar ataque", new[]
            {
                "O maior dado enfrenta o maior. No empate, quem defende ganha.",
                "Você joga no máximo 3 dados, e 1 exército sempre fica em casa.",
                "Conquiste pelo menos um território para ganhar uma carta no fim da vez.",
                "Linhas tracejadas no mar também são fronteiras.",
                "Botão direito do mouse desfaz a escolha.",
            }),
            ("Movimento", "Passar a vez", new[]
            {
                "Mova exércitos só entre territórios seus que se tocam.",
                "Cada exército anda uma vez, e 1 fica sempre para trás.",
                "Reforce a fronteira: território no meio dos seus não é atacado.",
            }),
        };

        static readonly (string botao, string gaveta)[] Gavetas = { ("abrirHistorico", "historico"), ("abrirInformacoes", "informacoes"), ("abrirDicas", "dicas") };

        [SerializeField] Material globo;

        DefinicaoDeMapa mapa;
        Continente[] continentes;
        Color[] cores;
        RenderTexture imagemDoGlobo;
        FontAsset fonte, fonteDeImpacto;
        VisualElement tela;
        Regua mundo;
        EstadoDoPainel estado;
        bool objetivoAberto, maoAberta, travado;
        int euAnterior = -1;
        Etapa etapaAnterior;
        /// <summary>As cartas que estão desenhadas, ou nulo se estão viradas para baixo.</summary>
        Carta[] maoAnterior;
        readonly HashSet<int> escolhidas = new();
        bool trocavaAntes;
        (VisualElement caixa, Label nome, Label territorios, Label cartas)[] jogadores;
        VisualElement[] etapas;
        (VisualElement linha, Label conta, Regua casas)[] barras;

        /// <summary>Um clique duplo não pode encerrar também a etapa seguinte.</summary>
        const float FolgaDoClique = 0.5f;
        /// <summary>Até aqui o nome cabe ao lado do número de territórios na letra normal.</summary>
        const int NomeCurto = 7, NomeLongo = 10;
        float ultimoAvanco = float.NegativeInfinity;

        public event Action Avancou, PediuMenu;
        /// <summary>O botão da faixa de quem caiu.</summary>
        public event Action ResolveuQueda;
        /// <summary>Os lugares na mão das três cartas trocadas.</summary>
        public event Action<int[]> TrocouCartas;

        public PainelDaBatalha Batalha { get; private set; }
        public PainelDasCenas Cenas { get; private set; }
        public PainelDoMenu Menu { get; private set; }

        public void Configurar(Material globo) => this.globo = globo;

        public void Abrir(DefinicaoDeMapa mapa, Color[] cores)
        {
            (this.mapa, this.cores, continentes) = (mapa, cores, mapa.Continentes());
            tela = GetComponent<UIDocument>().rootVisualElement.Q("tela");
            // Fontes do próprio Windows: não precisam ir junto no jogo.
            fonte = FontAsset.CreateFontAsset("Franklin Gothic Medium", "Regular");
            fonteDeImpacto = FontAsset.CreateFontAsset("Impact", "Regular");
            if (fonte != null) tela.style.unityFontDefinition = new StyleFontDefinition(fonte);

            // A mesma imagem aparece pequena no topo e enorme no menu.
            imagemDoGlobo = new RenderTexture(1024, 1024, 0) { name = "Globo", useMipMap = true, filterMode = FilterMode.Trilinear };
            foreach (var lugar in new[] { "terra", "menuGlobo" }) tela.Q(lugar).style.backgroundImage = Background.FromRenderTexture(imagemDoGlobo);
            mundo = new Regua();
            tela.Q("mundo").Add(mundo);
            tela.Query(className: "chapa").ForEach(elemento => Chapa.Vestir(elemento));
            Chapa.Vestir(tela.Q("fita"), Chapa.Fita);
            Chapa.Vestir(tela.Q("laje"), Chapa.Laje);
            Chapa.Vestir(tela.Q("rivalLaje"), Chapa.LajeDoRival);
            Chapa.Vestir(tela.Q("balao"), Chapa.Balao);
            Chapa.Vestir(tela.Q("contra"), Chapa.Estouro);
            Chapa.Vestir(tela.Q("aba"), Chapa.Aba);

            tela.Q<Button>("avancar").clicked += Avancar;
            tela.Q<Button>("abrirMenu").clicked += () => PediuMenu?.Invoke();
            tela.Q<Button>("redeResolver").clicked += () => ResolveuQueda?.Invoke();
            tela.Q<Button>("objetivo").clicked += () =>
            {
                objetivoAberto = !objetivoAberto;
                MostrarObjetivo();
            };
            tela.Q<Button>("trocar").clicked += () => TrocouCartas?.Invoke(escolhidas.ToArray());
            foreach (var (botao, gaveta) in Gavetas) tela.Q<Button>(botao).clicked += () => AlternarGaveta(gaveta);
            Batalha = new PainelDaBatalha(tela);
            Cenas = new PainelDasCenas(tela, cores, Encorpar);
            Menu = new PainelDoMenu(tela, Encorpar);
            // O jogo é só de mouse: sem isto, o Enter repetiria o último botão clicado.
            tela.Query<Button>().ForEach(botao =>
            {
                botao.focusable = false;
                // A espessura e o contorno ficam fora do botão, e ele afunda ao ser apertado: sem isto o clique na beirada iria para o mapa.
                botao.Insert(0, Novo<VisualElement>("pega"));
            });
            etapas = Array.ConvertAll(Etapas, e =>
            {
                var etapa = NovaChapa("etapa");
                etapa.Add(Texto("impacto etapa-texto", e.nome));
                return etapa;
            });
            foreach (var etapa in etapas) tela.Q("etapas").Add(etapa);
            MontarContinentes();
            Encorpar(tela);
            Esquecer();
        }

        /// <summary>Põe a letra pesada em tudo que leva a classe impacto.</summary>
        void Encorpar(VisualElement raiz)
        {
            if (fonteDeImpacto == null) return;
            raiz.Query(className: "impacto").ForEach(texto => texto.style.unityFontDefinition = new StyleFontDefinition(fonteDeImpacto));
        }

        void Avancar()
        {
            if (Time.unscaledTime < ultimoAvanco + FolgaDoClique) return;
            ultimoAvanco = Time.unscaledTime;
            Avancou?.Invoke();
        }

        /// <summary>Entre uma partida e outra não sobra nada na tela: nem segredo, nem gente.</summary>
        public void Esquecer()
        {
            (jogadores, maoAnterior, euAnterior, objetivoAberto, maoAberta) = (null, null, -1, false, false);
            Escrever("objetivoTexto", ObjetivoEscondido);
            tela.Q("cartas").Clear();
            AlternarGaveta(null);
            globo.SetFloatArray(Meus, new float[64]);
        }

        public void Mostrar(EstadoDoPainel novo)
        {
            estado = novo;
            // O objetivo é secreto: não pode continuar aberto quando a tela passa para outra pessoa.
            if (euAnterior != estado.Eu || estado.Oculto) objetivoAberto = false;
            if (euAnterior != estado.Eu || estado.Oculto || etapaAnterior != estado.Etapa) maoAberta = false;
            for (var i = 0; i < cores.Length; i++) tela.Q("mesa").EnableInClassList($"jogador-{i}", i == estado.Eu);
            var placares = estado.Elenco.Select(ator => Placar.Contar(estado.Tabuleiro, continentes, ator.Cor)).ToArray();
            var meu = placares[MeuLugar];

            Escrever("rodada", estado.Partida.Rodada.ToString());
            Escrever("territorios", meu.Territorios.ToString());
            Escrever("doMundo", $"de {mapa.territorios.Length}");
            Escrever("exercitos", meu.Exercitos.ToString());
            Escrever("reforco", $"+{meu.Reforco}");
            Escrever("contaDoReforco", (meu.Territorios >= 6 ? $"{meu.Territorios} ÷ 2 = {meu.ReforcoPorTerritorios}" : $"mínimo {meu.ReforcoPorTerritorios}")
                + (meu.ReforcoPorContinentes > 0 ? $", continentes +{meu.ReforcoPorContinentes}" : ""));
            Escrever("valorDaTroca", $"+{estado.Partida.Cartas.ValorDaTroca}");
            MostrarGlobo(placares);
            MostrarJogadores(placares);
            MostrarEtapas();
            MostrarCartas();
            MostrarObjetivo();
            MostrarContinentes(placares);
            (euAnterior, etapaAnterior) = (estado.Eu, estado.Etapa);
        }

        int MeuLugar => estado.Elenco.TakeWhile(ator => ator.Cor != estado.Eu).Count();

        public void MostrarComandante(RenderTexture imagem, string nome)
        {
            tela.Q("retratoImagem").style.backgroundImage = Background.FromRenderTexture(imagem);
            Escrever("retratoNome", nome);
        }

        public void MostrarRival(RenderTexture imagem, string nome, int jogador)
        {
            tela.Q("rivalImagem").style.backgroundImage = Background.FromRenderTexture(imagem);
            PainelDaBatalha.Pertencer(tela.Q("rival"), jogador);
            tela.Q("rival").RemoveFromClassList("retrato-fechado");
            Escrever("rivalNome", nome);
        }

        /// <summary>A faixa de quem caiu. Sem aviso, some; sem o texto do botão, fica só o aviso.</summary>
        public void MostrarRede(string aviso, string botao)
        {
            Escrever("redeTexto", aviso);
            Escrever("redeResolverTexto", botao);
            tela.Q("rede").EnableInClassList("sumido", aviso == "");
            tela.Q("redeResolver").EnableInClassList("sumido", botao == "");
        }

        public void EsconderRival() => tela.Q("rival").AddToClassList("retrato-fechado");

        /// <summary>Enquanto os dados rolam não dá para mudar de etapa.</summary>
        public void Travar(bool travar)
        {
            // "Encerrar ataque" volta bem onde estava "Atacar": quem vinha clicando não pode encerrar sem querer.
            if (travado && !travar) ultimoAvanco = Time.unscaledTime;
            travado = travar;
            MostrarEtapas();
        }

        void Update()
        {
            if (imagemDoGlobo == null) return;
            globo.SetFloat(Giro, Mathf.Repeat(-Time.unscaledTime / SegundosPorVolta, 1f));
            Graphics.Blit(null, imagemDoGlobo, globo);
        }

        void OnDestroy()
        {
            if (imagemDoGlobo != null) imagemDoGlobo.Release();
            Destroy(imagemDoGlobo);
            Destroy(fonte);
            Destroy(fonteDeImpacto);
        }

        /// <summary>Abre uma e fecha as outras. Se já estava aberta, ou com nulo, fecha todas.</summary>
        void AlternarGaveta(string escolhida)
        {
            foreach (var (botao, gaveta) in Gavetas)
            {
                var abrir = gaveta == escolhida && tela.Q(gaveta).ClassListContains("gaveta-fechada");
                tela.Q(gaveta).EnableInClassList("gaveta-fechada", !abrir);
                tela.Q(botao).EnableInClassList("botao-aberto", abrir);
            }
            tela.EnableInClassList("gaveta-aberta", Gavetas.Any(g => !tela.Q(g.gaveta).ClassListContains("gaveta-fechada")));
        }

        void MostrarGlobo(Placar[] placares)
        {
            var meus = new float[64];
            for (var i = 0; i < mapa.territorios.Length; i++)
                if (estado.Tabuleiro.Dono(mapa.territorios[i].id) == estado.Eu) meus[i + 1] = 1f;
            globo.SetFloatArray(Meus, meus);
            globo.SetColor(CorDoJogador, cores[estado.Eu]);
            mundo.Mostrar(Divisao(p => p.Territorios, placares));
        }

        /// <summary>As casas de cada jogador, começando pelas de quem está na tela.</summary>
        (Color cor, int casas, bool eu)[] Divisao(Func<Placar, int> quantas, Placar[] placares) =>
            estado.Elenco.Select((ator, i) => (cores[ator.Cor].gamma, quantas(placares[i]), ator.Cor == estado.Eu)).OrderBy(parte => !parte.Item3).ToArray();

        void MostrarJogadores(Placar[] placares)
        {
            if (jogadores == null) MontarJogadores();
            for (var i = 0; i < placares.Length; i++)
            {
                var (caixa, nome, territorios, cartas) = jogadores[i];
                var (ator, naMao) = (estado.Elenco[i], estado.Partida.Cartas.Mao(estado.Elenco[i].Cor).Count);
                caixa.EnableInClassList("jogador-da-vez", ator.Cor == estado.Vez);
                caixa.EnableInClassList("jogador-fora", estado.Partida.Eliminado(ator.Cor) || estado.Ausentes.Contains(ator.Cor));
                nome.text = ator.Nome;
                nome.EnableInClassList("jogador-nome-longo", ator.Nome.Length is > NomeCurto and <= NomeLongo);
                nome.EnableInClassList("jogador-nome-enorme", ator.Nome.Length > NomeLongo);
                territorios.text = placares[i].Territorios.ToString();
                cartas.text = estado.Ausentes.Contains(ator.Cor) ? "caiu" : naMao == 1 ? "1 carta" : $"{naMao} cartas";
            }
        }

        void MontarJogadores()
        {
            var lista = tela.Q("jogadores");
            lista.Clear();
            jogadores = estado.Elenco.Select(ator =>
            {
                var caixa = NovaChapa($"jogador jogador-{ator.Cor}");
                var janela = Novo<VisualElement>("jogador-janela");
                var cabeca = Novo<VisualElement>("jogador-cabeca");
                cabeca.style.backgroundImage = Background.FromRenderTexture(ator.Comandante.Retrato);
                janela.Add(cabeca);
                caixa.Add(janela);
                Label nome = Texto("jogador-nome", ""), territorios = Texto("impacto jogador-territorios", ""), cartas = Texto("jogador-dado", "");
                caixa.Add(nome);
                caixa.Add(territorios);
                caixa.Add(cartas);
                lista.Add(caixa);
                return (caixa, nome, territorios, cartas);
            }).ToArray();
            Encorpar(lista);
        }

        void MostrarEtapas()
        {
            if (estado == null) return;
            for (var i = 0; i < etapas.Length; i++)
            {
                etapas[i].EnableInClassList("etapa-atual", i == (int)estado.Etapa);
                etapas[i].EnableInClassList("etapa-fora", estado.Partida.SoReforco && i != (int)Etapa.Reforco);
            }
            var (nome, avancar, dicas) = Etapas[(int)estado.Etapa];
            var minhaVez = estado.Vez == estado.Eu;
            var faltaTrocar = Trocando && estado.Partida.Cartas.TrocaObrigatoria(estado.Eu);
            // Com os dados na mão a partida já sabe quem venceu, e a mesa ainda não.
            var acabou = !travado && estado.Partida.Vencedor != null;
            tela.Q("avancar").SetEnabled(minhaVez && !travado && !acabou && !estado.Oculto && estado.PorColocar == 0 && !faltaTrocar);
            Escrever("avancarTexto", acabou ? "Fim da partida" : !minhaVez ? $"Vez de {estado.Elenco.First(ator => ator.Cor == estado.Vez).Nome}" : estado.PorColocar > 0 ? $"Coloque {estado.PorColocar}" : faltaTrocar ? "Troque cartas" : estado.Partida.SoReforco ? "Passar a vez" : avancar);
            if (tela.Q<Label>("dicasTitulo").text == nome) return;
            Escrever("dicasTitulo", nome);
            var lista = tela.Q("listaDeDicas");
            lista.Clear();
            foreach (var texto in dicas)
            {
                var dica = Novo<VisualElement>("dica");
                dica.Add(Novo<VisualElement>("dica-marca"));
                dica.Add(Texto("dica-texto", texto));
                lista.Add(dica);
            }
        }

        void MostrarCartas()
        {
            var lista = tela.Q("cartas");
            // Todos olham a mesma tela durante a batalha: fora do reforço as cartas ficam viradas, e quem quiser espiar clica.
            var aVista = !estado.Oculto && (Trocando || maoAberta || estado.Particular);
            var outraMao = lista.childCount == 0 || euAnterior != estado.Eu || aVista != (maoAnterior != null) || !estado.Mao.SequenceEqual(maoAnterior ?? estado.Mao) || lista.childCount != Mathf.Max(1, estado.Mao.Count);
            if (outraMao)
            {
                maoAnterior = aVista ? estado.Mao.ToArray() : null;
                lista.Clear();
                for (var i = 0; i < estado.Mao.Count; i++) lista.Add(NovaCarta(estado.Mao[i], i, aVista));
                if (estado.Mao.Count == 0) lista.Add(MaoVazia());
            }
            if (outraMao || Trocando != trocavaAntes)
            {
                escolhidas.Clear();
                // Quem tem uma trinca já a vê levantada: basta confirmar, ou clicar para escolher outra.
                if (Trocando) escolhidas.UnionWith(estado.Sugestao);
                trocavaAntes = Trocando;
            }
            for (var i = 0; i < estado.Mao.Count; i++)
                lista[i].EnableInClassList("carta-minha", aVista && estado.Mao[i].Territorio is { } id && estado.Tabuleiro.Dono(id) == estado.Eu);
            MostrarTroca();
        }

        bool Trocando => estado.Etapa == Etapa.Reforco && estado.Vez == estado.Eu && !estado.Oculto;

        void Escolher(int lugar)
        {
            if (estado.Oculto || travado) return;
            if (!Trocando)
            {
                maoAberta = !maoAberta;
                MostrarCartas();
                return;
            }
            if (!escolhidas.Remove(lugar)) escolhidas.Add(lugar);
            MostrarTroca();
        }

        void MostrarTroca()
        {
            var lista = tela.Q("cartas");
            for (var i = 0; i < estado.Mao.Count; i++) lista[i].EnableInClassList("carta-escolhida", escolhidas.Contains(i));
            var combinam = Cartas.Combinam(escolhidas.Select(i => estado.Mao[i]).ToArray());
            var botao = tela.Q<Button>("trocar");
            var temTroca = Trocando && estado.Mao.Count >= 3;
            botao.EnableInClassList("sumido", !temTroca);
            tela.Q("mao").EnableInClassList("mao-sem-troca", !temTroca);
            botao.SetEnabled(combinam);
            Escrever("trocarTexto", combinam ? $"Trocar por {estado.Partida.Cartas.ValorDaTroca} exércitos"
                : estado.Sugestao.Length == 0 ? "Nenhuma trinca ainda"
                : escolhidas.Count == 3 ? "Essas não combinam" : "Escolha 3 cartas");
        }

        VisualElement NovaCarta(Carta dados, int lugar, bool aVista)
        {
            var carta = NovaChapa("carta");
            carta.RegisterCallback<ClickEvent>(_ => Escolher(lugar));
            var ultima = estado.Mao.Count - 1;
            carta.EnableInClassList("carta-esquerda", lugar == 0);
            carta.EnableInClassList("carta-direita", lugar > 0 && lugar == ultima);
            // Com muitas cartas elas se sobrepõem mais, para a mão não invadir o envelope do objetivo.
            if (lugar > 0) carta.style.marginLeft = Mathf.Min(FolgaEntreCartas, (LarguraDaMao - LarguraDaCarta) / ultima - LarguraDaCarta);
            if (!aVista)
            {
                carta.AddToClassList("carta-virada");
                carta.Add(Novo<VisualElement>("carta-pega"));
                var verso = Novo<VisualElement>("carta-verso");
                verso.Add(Texto("impacto carta-verso-texto", "?"));
                carta.Add(verso);
                Encorpar(carta);
                return carta;
            }
            var territorio = dados.Territorio is { } id ? mapa.Territorio(id) : null;
            carta.Add(Novo<VisualElement>("carta-pega"));
            carta.Add(Texto("carta-nome", territorio?.nome.Replace("/", " / ") ?? "Coringa"));
            var fundo = Novo<VisualElement>("carta-fundo");
            if (territorio != null) fundo.Add(new Silhueta(mapa.Contornos(territorio)));
            fundo.Add(new DesenhoDoSimbolo(dados.Simbolo));
            carta.Add(fundo);
            return carta;
        }

        static VisualElement MaoVazia()
        {
            var vazia = NovaChapa("carta carta-vazia");
            vazia.Add(Texto("carta-nome", "Sem cartas. Quem conquista um território ganha uma no fim da vez."));
            return vazia;
        }

        void MostrarObjetivo()
        {
            if (estado.Oculto) objetivoAberto = false;
            tela.Q("objetivo").EnableInClassList("objetivo-aberto", objetivoAberto);
            Escrever("objetivoTexto", objetivoAberto ? estado.Objetivo : estado.Particular ? ObjetivoEscondido : ObjetivoEntreOutros);
        }

        void MontarContinentes()
        {
            barras = continentes.Select(definicao =>
            {
                var linha = Novo<VisualElement>("continente");
                var casas = new Regua();
                casas.style.maxWidth = definicao.Territorios.Count() * LarguraDaCasa;
                var barra = Novo<VisualElement>("continente-casas");
                barra.Add(casas);
                var conta = Texto("continente-conta", "");
                var bonus = Novo<VisualElement>("continente-bonus");
                Chapa.Vestir(bonus, Chapa.Estouro);
                bonus.Add(Texto("impacto continente-bonus-texto", $"+{definicao.Bonus}"));
                linha.Add(Texto("continente-nome", definicao.Nome));
                linha.Add(barra);
                linha.Add(conta);
                linha.Add(bonus);
                tela.Q("continentes").Add(linha);
                return (linha, conta, casas);
            }).ToArray();
        }

        void MostrarContinentes(Placar[] placares)
        {
            for (var i = 0; i < barras.Length; i++)
            {
                var (linha, conta, casas) = barras[i];
                int meus = placares[MeuLugar].PorContinente[i], total = continentes[i].Territorios.Count(), qual = i;
                conta.text = $"{meus} de {total}";
                linha.EnableInClassList("continente-completo", meus == total);
                casas.Mostrar(Divisao(p => p.PorContinente[qual], placares));
            }
        }

        void Escrever(string nome, string texto) => tela.Q<Label>(nome).text = texto;

        internal static Label Texto(string classes, string texto)
        {
            var rotulo = Novo<Label>(classes);
            rotulo.text = texto;
            return rotulo;
        }

        static VisualElement NovaChapa(string classes)
        {
            var elemento = Novo<VisualElement>(classes);
            Chapa.Vestir(elemento);
            return elemento;
        }

        internal static T Novo<T>(string classes) where T : VisualElement, new()
        {
            var elemento = new T();
            foreach (var classe in classes.Split(' ')) elemento.AddToClassList(classe);
            return elemento;
        }
    }
}
