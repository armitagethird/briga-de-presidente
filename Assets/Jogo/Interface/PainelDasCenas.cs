using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using UnityEngine;
using UnityEngine.UIElements;
using static Jogo.Interface.Painel;

namespace Jogo.Interface
{
    /// <summary>
    /// O palco dos comandantes, por cima do resto do painel. Cada cena monta os seus elementos e devolve o que fazer em cada instante,
    /// em segundos desde que abriu.
    /// </summary>
    public sealed class PainelDasCenas
    {
        const float Saida = 0.22f, SemPular = 0.25f, FolgaDoClique = 0.5f;

        readonly VisualElement tela, palco;
        readonly Color[] cores;
        readonly Action<VisualElement> encorpar;
        /// <summary>Elementos do painel de sempre que uma cena pequena mexe ou onde ela pendura algo.</summary>
        VisualElement saltando, pendurado;
        Action<float> quadro;
        float tempo, duracao, seguraAte;
        IReadOnlyList<Ator> elenco;

        public PainelDasCenas(VisualElement tela, Color[] cores, Action<VisualElement> encorpar)
        {
            (this.tela, this.cores, this.encorpar) = (tela, cores, encorpar);
            palco = tela.Q("palco");
            // Fecha andando até a saída, e não na hora: assim o palco ainda segura o clique, que não chega ao mapa.
            palco.RegisterCallback<PointerDownEvent>(_ => Pular());
        }

        public bool Aberto => quadro != null;
        public bool Saindo => tempo >= duracao - Saida;
        /// <summary>No primeiro quadro do jogo a tela ainda não tem tamanho, e a cena abriria sem saber para onde ir.</summary>
        public bool Pronto => tela.layout.height > 0f;

        /// <summary>Quando cada jogador entra na abertura, em segundos.</summary>
        public float Entrada(int lugar) => 0.07f * lugar * duracao;

        public void Mostrar(Cena cena, float duracao, IReadOnlyList<Ator> elenco)
        {
            Fechar();
            (this.duracao, this.elenco, tempo) = (duracao, elenco, 0f);
            quadro = cena.Ocasiao switch
            {
                Ocasiao.Vez => Estalo(tela.Q(className: "heroi"), "retratoImagem", cena.Titulo),
                // Quem defende no próprio computador é o comandante da tela, e o rival é quem atacou.
                Ocasiao.DefesaSegurou when tela.Q("rival").ClassListContains($"jogador-{cena.Autor}") => Estalo(tela.Q("rival"), "rivalImagem", cena.Titulo),
                Ocasiao.DefesaSegurou => Estalo(tela.Q(className: "heroi"), "retratoImagem", cena.Titulo),
                Ocasiao.Troca => Troca(cena),
                Ocasiao.Conquista => Conquista(cena),
                Ocasiao.Continente => ContinenteFechado(cena),
                Ocasiao.Eliminacao => Eliminacao(cena),
                Ocasiao.Inicio => Inicio(cena),
                _ => Vitoria(cena),
            };
            // As cenas pequenas não param o jogo: o clique passa por elas.
            palco.pickingMode = cena.Ocasiao < Ocasiao.Conquista ? PickingMode.Ignore : PickingMode.Position;
            palco.AddToClassList("palco-aberto");
            encorpar(palco);
            quadro(0f);
        }

        public void Andar(float passo)
        {
            tempo += passo;
            if (tempo < duracao) quadro(tempo);
            // O segundo clique de quem clicou duas vezes para pular não pode cair no mapa.
            else if (Time.unscaledTime < seguraAte) palco.Clear();
            else Fechar();
        }

        void Pular()
        {
            if (!Aberto || tempo < SemPular) return;
            if (float.IsInfinity(duracao)) duracao = tempo + Saida;
            tempo = Mathf.Max(tempo, duracao - Saida);
            seguraAte = Time.unscaledTime + FolgaDoClique;
        }

        public void Fechar()
        {
            quadro = null;
            palco.Clear();
            palco.RemoveFromClassList("palco-aberto");
            palco.style.opacity = StyleKeyword.Null;
            pendurado?.RemoveFromHierarchy();
            if (saltando != null) saltando.style.translate = StyleKeyword.Null;
            (pendurado, saltando) = (null, null);
        }

        // ---- cenas pequenas

        /// <summary>O retrato dá dois pulinhos e um estouro abre do lado da cabeça.</summary>
        Action<float> Estalo(VisualElement lugar, string imagem, string texto, float atraso = 0f)
        {
            saltando = tela.Q(imagem);
            pendurado = Estouro(lugar, "cena-estalo", texto);
            encorpar(pendurado);
            var (retrato, estouro) = (saltando, pendurado);
            return t =>
            {
                var aberto = Mathf.Max(0f, t - atraso);
                Mover(retrato, 0f, -46f * Mathf.Abs(Mathf.Sin(aberto * 9f)) * Mathf.Exp(-3.2f * aberto));
                Crescer(estouro, Pulo(aberto, 0.05f, 0.25f) * (1f - Suave(t, duracao - Saida, Saida)));
            };
        }

        /// <summary>As três cartas voam da mão para o comandante e viram exércitos.</summary>
        Action<float> Troca(Cena cena)
        {
            const float voo = 0.45f, espera = 0.09f;
            var chegada = palco.WorldToLocal(tela.Q("retrato").worldBound.center);
            var saida = palco.WorldToLocal(tela.Q("cartas").worldBound.center);
            var cartas = Enumerable.Range(0, 3).Select(_ => Vestida(palco, "cena-carta")).ToArray();
            var estalo = Estalo(tela.Q(className: "heroi"), "retratoImagem", cena.Titulo, voo);
            return t =>
            {
                for (var i = 0; i < cartas.Length; i++)
                {
                    var s = Suave(t, i * espera, voo);
                    var lugar = Vector2.Lerp(saida + Vector2.right * (110f * (i - 1)), chegada, s) + Vector2.down * (260f * Mathf.Sin(s * Mathf.PI));
                    Mover(cartas[i], lugar.x, lugar.y);
                    Girar(cartas[i], 360f * s);
                    Crescer(cartas[i], s < 1f ? 1f - 0.6f * s : 0f);
                }
                estalo(t);
            };
        }

        // ---- a faixa no meio da tela

        /// <summary>Os dois frente a frente. Quem conquistou empurra o outro para fora e a cor dele toma a faixa.</summary>
        Action<float> Conquista(Cena cena)
        {
            Por(palco, "cena-veu");
            var faixa = Por(palco, "cena-faixa");
            VisualElement corDoAlvo = Vestida(faixa, $"cena-metade cena-metade-alvo jogador-{cena.Alvo}"), corDoAutor = Vestida(faixa, $"cena-metade jogador-{cena.Autor}");
            var janela = Por(faixa, "cena-janela");
            VisualElement perdedor = Retrato(janela, cena.Alvo, "cena-retrato cena-retrato-alvo"), vencedor = Retrato(janela, cena.Autor, "cena-retrato");
            VisualElement nomeDoAlvo = Plaqueta(faixa, "cena-plaqueta-alvo", Quem(cena.Alvo).Comandante.Nome), nomeDoAutor = Plaqueta(faixa, "cena-plaqueta-autor", Quem(cena.Autor).Comandante.Nome);
            var estouro = Estouro(faixa, "cena-estouro", cena.Titulo);
            var lugar = Plaqueta(faixa, "cena-lugar", cena.Detalhe);
            var largura = tela.layout.width;
            return t =>
            {
                // Na versão curta tudo acontece mais cedo, na mesma ordem.
                var ritmo = duracao / 2f;
                var entra = 1f - Pulo(t, 0f, 0.30f * ritmo);
                var avanca = Suave(t, 0.85f * ritmo, 0.14f * ritmo) - Suave(t, 1.05f * ritmo, 0.30f * ritmo);
                var voa = Suave(t, 0.95f * ritmo, 0.42f * ritmo);
                corDoAutor.style.width = Length.Percent(Mathf.Lerp(52f, 104f, voa));
                Mover(corDoAutor, -largura * 0.7f * entra, 0f);
                Mover(corDoAlvo, largura * 0.7f * entra, 0f);
                Mover(vencedor, -largura * 0.6f * entra + 170f * avanca, 0f);
                Mover(nomeDoAutor, -largura * 0.6f * entra, 0f);
                Mover(perdedor, largura * (0.6f * entra + 0.7f * voa), -190f * Mathf.Sin(voa * Mathf.PI));
                Girar(perdedor, 75f * voa);
                Mover(nomeDoAlvo, largura * (0.6f * entra + 0.7f * voa), 0f);
                Crescer(estouro, Pulo(t, 0.26f * ritmo, 0.26f * ritmo));
                Girar(estouro, 5f * Mathf.Sin(t * 26f) * Mathf.Exp(-3f * t));
                Crescer(lugar, Pulo(t, 0.42f * ritmo, 0.24f * ritmo));
                Mover(faixa, largura * 1.2f * Suave(t, duracao - Saida, Saida), 0f);
            };
        }

        Action<float> ContinenteFechado(Cena cena)
        {
            Por(palco, "cena-veu");
            var faixa = Por(palco, "cena-faixa");
            var cor = Vestida(faixa, $"cena-metade cena-metade-inteira jogador-{cena.Autor}");
            var janela = Por(faixa, "cena-janela");
            var retrato = Retrato(janela, cena.Autor, "cena-retrato");
            var titulo = Escrito(faixa, "cena-continente", cena.Titulo);
            var fechado = Plaqueta(faixa, "cena-continente-fechado", "Continente fechado");
            var bonus = Estouro(faixa, "cena-bonus", cena.Detalhe);
            var largura = tela.layout.width;
            return t =>
            {
                Mover(cor, -largura * 1.1f * (1f - Pulo(t, 0f, 0.30f)), 0f);
                Mover(retrato, -largura * 0.6f * (1f - Pulo(t, 0.06f, 0.34f)), 0f);
                Mover(titulo, largura * (1f - Pulo(t, 0.16f, 0.34f)), 0f);
                Mover(fechado, largura * (1f - Pulo(t, 0.24f, 0.34f)), 0f);
                Crescer(bonus, Pulo(t, 0.55f, 0.28f) * (1f + 0.04f * Mathf.Sin(t * 8f)));
                Mover(faixa, largura * 1.2f * Suave(t, duracao - Saida, Saida), 0f);
            };
        }

        // ---- tela cheia

        /// <summary>O retrato de quem caiu rasga ao meio, a cor dele se apaga e as cartas passam para o outro lado.</summary>
        Action<float> Eliminacao(Cena cena)
        {
            Por(palco, "cena-veu cena-veu-cheio");
            var autor = Vestida(palco, $"cena-lado jogador-{cena.Autor}");
            var alvo = Por(palco, "cena-lado-alvo");
            Vestida(alvo, "cena-cinza");
            var cor = Vestida(alvo, $"cena-cinza cena-cor jogador-{cena.Alvo}");
            Retrato(Por(autor, "cena-lado-janela"), cena.Autor, "cena-lado-retrato");
            var janela = Por(alvo, "cena-lado-janela");
            VisualElement esquerda = Por(janela, "cena-rasgo cena-rasgo-esquerda"), direita = Por(janela, "cena-rasgo cena-rasgo-direita");
            Retrato(esquerda, cena.Alvo, "cena-rasgo-retrato");
            Retrato(direita, cena.Alvo, "cena-rasgo-retrato cena-rasgo-retrato-direita");
            var carimbo = Por(alvo, "cena-carimbo");
            Escrito(carimbo, "cena-carimbo-texto", "Eliminado");
            var cartas = Enumerable.Range(0, cena.Cartas).Select(_ => Vestida(palco, "cena-carta")).ToArray();
            var legenda = Vestida(palco, "cena-legenda");
            Escrito(legenda, "cena-legenda-titulo", cena.Titulo);
            legenda.Add(Texto("cena-legenda-detalhe", cena.Detalhe));
            float largura = tela.layout.width, altura = tela.layout.height;
            return t =>
            {
                var ritmo = duracao / 3.5f;
                var entra = 1f - Pulo(t, 0f, 0.35f * ritmo);
                Mover(autor, -largura * 0.7f * entra, 0f);
                Mover(alvo, largura * 0.7f * entra, 0f);
                cor.style.opacity = 1f - Suave(t, 0.8f * ritmo, 0.7f * ritmo);
                var bate = Suave(t, 0.75f * ritmo, 0.14f * ritmo);
                carimbo.style.opacity = bate;
                Crescer(carimbo, Mathf.Lerp(3.2f, 1f, bate));
                var cai = Mathf.Max(0f, t / ritmo - 1.35f);
                Mover(esquerda, -190f * cai, 640f * cai * cai);
                Girar(esquerda, -24f * cai);
                Mover(direita, 190f * cai, 520f * cai * cai);
                Girar(direita, 28f * cai);
                for (var i = 0; i < cartas.Length; i++)
                {
                    var s = Suave(t, (1.6f + 0.12f * i) * ritmo, 0.6f * ritmo);
                    Mover(cartas[i], largura * Mathf.Lerp(0.75f, 0.25f, s), altura * 0.45f - 240f * Mathf.Sin(s * Mathf.PI));
                    Girar(cartas[i], -300f * s);
                    Crescer(cartas[i], s is > 0f and < 1f ? 1.3f : 0f);
                }
                Mover(legenda, 0f, 260f * (1f - Pulo(t, 0.4f * ritmo, 0.35f * ritmo)));
                palco.style.opacity = 1f - Suave(t, duracao - Saida, Saida);
            };
        }

        /// <summary>Os jogadores entram um a um, cada um na sua cor, e no fim sobem para o topo, onde ficam as placas deles.</summary>
        Action<float> Inicio(Cena cena)
        {
            Por(palco, "cena-veu cena-veu-cheio");
            float largura = tela.layout.width, altura = tela.layout.height;
            var colunas = elenco.Select((ator, i) =>
            {
                var coluna = Vestida(palco, $"cena-coluna jogador-{ator.Cor}");
                coluna.style.left = Length.Percent(100f * i / elenco.Count);
                coluna.style.width = Length.Percent(100f / elenco.Count);
                Retrato(Por(coluna, "cena-coluna-janela"), ator.Cor, "cena-coluna-retrato");
                var placa = Vestida(coluna, "cena-coluna-placa");
                Escrito(placa, "cena-coluna-comandante", ator.Comandante.Nome);
                placa.Add(Texto("cena-coluna-nome", ator.Nome));
                return coluna;
            }).ToArray();
            var titulo = Vestida(palco, "cena-titulo");
            Escrito(titulo, "cena-titulo-texto", cena.Titulo);
            return t =>
            {
                for (var i = 0; i < colunas.Length; i++)
                {
                    var entra = 1f - Pulo(t, Entrada(i), 0.42f);
                    var sai = Suave(t, duracao - 0.85f + 0.09f * i, 0.5f);
                    Mover(colunas[i], 0f, altura * (1.15f * entra * (i % 2 == 0 ? -1f : 1f) - 1.15f * sai));
                }
                Crescer(titulo, Pulo(t, 0.36f * duracao, 0.32f) * (1f - Suave(t, duracao - 0.95f, 0.25f)));
                palco[0].style.opacity = 1f - Suave(t, duracao - 0.8f, 0.6f);
            };
        }

        /// <summary>Quem ganhou no pódio, os outros atrás, confete e o objetivo revelado. Fica até alguém clicar.</summary>
        Action<float> Vitoria(Cena cena)
        {
            var fundo = Vestida(palco, $"cena-fundo jogador-{cena.Autor}");
            var outros = elenco.Where(ator => ator.Cor != cena.Autor).ToArray();
            float largura = tela.layout.width, altura = tela.layout.height;
            var derrotados = outros.Select((ator, i) =>
            {
                var derrotado = Por(palco, "cena-derrotado");
                // Metade de cada lado do pódio, do mais perto para o mais longe.
                var lado = i % 2 == 0 ? -1f : 1f;
                derrotado.style.left = largura / 2f + lado * (520f + 285f * (i / 2)) - 150f;
                Retrato(derrotado, ator.Cor, "cena-derrotado-retrato");
                var placa = Vestida(derrotado, $"cena-derrotado-placa jogador-{ator.Cor}");
                placa.Add(Texto("cena-derrotado-nome", ator.Nome));
                return derrotado;
            }).ToArray();
            var podio = Por(palco, "cena-podio");
            var campeao = Retrato(podio, cena.Autor, "cena-campeao");
            var degrau = Vestida(podio, "cena-degrau");
            Escrito(degrau, "cena-degrau-texto", Quem(cena.Autor).Comandante.Nome);
            var confete = new Confete(cores.Select(c => c.gamma).ToArray());
            palco.Add(confete);
            var titulo = Vestida(palco, "cena-titulo cena-titulo-da-vitoria");
            Escrito(titulo, "cena-titulo-texto", cena.Titulo);
            var objetivo = Vestida(palco, "cena-objetivo");
            objetivo.Add(Texto("cena-legenda-detalhe", cena.Detalhe));
            var convite = Texto("cena-convite", "Clique para ver o fim da partida.");
            palco.Add(convite);
            return t =>
            {
                fundo.style.opacity = Suave(t, 0f, 0.25f);
                Mover(podio, 0f, altura * (1f - Pulo(t, 0.15f, 0.45f)));
                Girar(campeao, 2.5f * Mathf.Sin(t * 4f));
                for (var i = 0; i < derrotados.Length; i++) Mover(derrotados[i], 0f, 460f * (1f - Pulo(t, 0.55f + 0.12f * i, 0.4f)));
                Crescer(titulo, Pulo(t, 0.5f, 0.35f));
                Crescer(objetivo, Pulo(t, 0.9f, 0.3f));
                convite.style.opacity = Suave(t, 1.8f, 0.5f);
                confete.Mostrar(t);
                palco.style.opacity = 1f - Suave(t, duracao - Saida, Saida);
            };
        }

        // ---- peças

        static VisualElement Por(VisualElement pai, string classes)
        {
            var elemento = Novo<VisualElement>(classes);
            elemento.pickingMode = PickingMode.Ignore;
            pai.Add(elemento);
            return elemento;
        }

        static VisualElement Vestida(VisualElement pai, string classes)
        {
            var elemento = Por(pai, classes);
            Chapa.Vestir(elemento);
            return elemento;
        }

        static VisualElement Estouro(VisualElement pai, string classes, string texto)
        {
            var estouro = Por(pai, classes);
            Chapa.Vestir(estouro, Chapa.Estouro);
            Escrito(estouro, "cena-estouro-texto", texto);
            return estouro;
        }

        static VisualElement Plaqueta(VisualElement pai, string classes, string texto)
        {
            var plaqueta = Vestida(pai, "cena-plaqueta " + classes);
            Escrito(plaqueta, "cena-plaqueta-texto", texto);
            return plaqueta;
        }

        static VisualElement Escrito(VisualElement pai, string classes, string texto)
        {
            var rotulo = Texto("impacto " + classes, texto);
            rotulo.pickingMode = PickingMode.Ignore;
            pai.Add(rotulo);
            return rotulo;
        }

        Ator Quem(int cor) => elenco.First(ator => ator.Cor == cor);

        VisualElement Retrato(VisualElement pai, int jogador, string classes)
        {
            var retrato = Por(pai, classes);
            retrato.style.backgroundImage = Background.FromRenderTexture(Quem(jogador).Comandante.Retrato);
            return retrato;
        }

        static void Mover(VisualElement elemento, float x, float y) => elemento.style.translate = new Translate(x, y);

        static void Crescer(VisualElement elemento, float escala) => elemento.style.scale = new Scale(new Vector2(escala, escala));

        static void Girar(VisualElement elemento, float graus) => elemento.style.rotate = new Rotate(Angle.Degrees(graus));

        static float Suave(float t, float inicio, float quanto) => Mathf.SmoothStep(0f, 1f, (t - inicio) / quanto);

        /// <summary>De 0 a 1 passando um pouco do ponto, como desenho animado.</summary>
        static float Pulo(float t, float inicio, float quanto)
        {
            var x = Mathf.Clamp01((t - inicio) / quanto) - 1f;
            return 1f + 2.7f * x * x * x + 1.7f * x * x;
        }
    }
}
