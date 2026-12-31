using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.UIElements;
using static Jogo.Interface.Painel;

namespace Jogo.Interface
{
    /// <summary>Em Assistindo quem age está em outro computador, e aqui não há nada para clicar.</summary>
    public enum Momento { Fechado, Escolha, Pronto, NaMao, Animando, Assistindo }

    /// <summary>A barra do ataque e o histórico das rolagens.</summary>
    public sealed class PainelDaBatalha
    {
        const int LinhasDoHistorico = 7;

        readonly VisualElement tela;
        readonly Button[] dados, avancos;
        readonly int[] saidas = new int[6];
        Momento momento;

        public event Action<int> EscolheuDados;
        /// <summary>Quantos exércitos ficam no país recém-conquistado.</summary>
        public event Action<int> Avancou;
        public event Action Atacou, JogouPorMim, Acelerou, Pulou;

        public PainelDaBatalha(VisualElement tela)
        {
            this.tela = tela;
            dados = Escolhas("quantosDados", quantidade => EscolheuDados?.Invoke(quantidade));
            avancos = Escolhas("quantosAvancam", quantidade => Avancou?.Invoke(quantidade));
            tela.Q<Button>("atacar").clicked += () => Atacou?.Invoke();
            tela.Q<Button>("jogarPorMim").clicked += () => JogouPorMim?.Invoke();
            tela.Q<Button>("acelerar").clicked += () => Acelerou?.Invoke();
            tela.Q<Button>("pular").clicked += () => Pulou?.Invoke();
            LimparHistorico();
        }

        Button[] Escolhas(string lugar, Action<int> escolher) => Enumerable.Range(1, Combate.MaximoDeDados).Select(quantidade =>
        {
            var botao = new Button(() => escolher(quantidade));
            botao.AddToClassList("escolha-de-dados");
            botao.Add(Texto("impacto escolha-texto", quantidade.ToString()));
            Chapa.Vestir(botao);
            tela.Q(lugar).Add(botao);
            return botao;
        }).ToArray();

        /// <summary>Se o ponto da tela está em cima de algum painel, para o clique não atravessar para o mapa.</summary>
        public bool Cobre(Vector2 posicaoNaTela)
        {
            if (tela.panel == null) return false;
            var ponto = RuntimePanelUtils.ScreenToPanel(tela.panel, new Vector2(posicaoNaTela.x, Screen.height - posicaoNaTela.y));
            return tela.panel.Pick(ponto) != null;
        }

        public void Mostrar(Momento momento, string titulo, int maximoDeDados, int escolhidos)
        {
            this.momento = momento;
            Aparecer("balao", momento != Momento.Fechado);
            tela.Q<Label>("confronto").text = titulo;
            Aparecer("confronto", titulo != "");
            Aparecer("quantosDados", momento == Momento.Pronto);
            Aparecer("atacar", momento == Momento.Pronto);
            Aparecer("jogarPorMim", momento == Momento.NaMao);
            Aparecer("acelerar", momento == Momento.Animando);
            Aparecer("pular", momento == Momento.Animando);
            // Com o alvo escolhido, a ação principal da tela é só uma: Atacar.
            tela.Q("avancar").EnableInClassList("avancar-discreto", momento == Momento.Pronto);
            tela.Q("falas").EnableInClassList("falas-com-avanco", momento == Momento.Pronto);
            for (var i = 0; i < dados.Length; i++)
            {
                dados[i].SetEnabled(i < maximoDeDados);
                dados[i].EnableInClassList("escolha-de-dados-atual", i + 1 == escolhidos);
            }
        }

        /// <summary>Com máximo zero, some.</summary>
        public void MostrarAvanco(int maximo, int atual, string pais)
        {
            Aparecer("avanco", maximo > 0);
            tela.Q<Label>("avancoTexto").text = $"Exércitos que ficam em {pais.Replace("/", " / ")}";
            for (var i = 0; i < avancos.Length; i++)
            {
                avancos[i].SetEnabled(i < maximo);
                avancos[i].EnableInClassList("escolha-de-dados-atual", i + 1 == atual);
            }
        }

        /// <summary>Cada lado na cor do seu dono.</summary>
        public void MostrarDuelo(string atacante, int autor, string defensor, int donoDoAlvo)
        {
            tela.Q<Label>("atacanteNome").text = atacante.Replace("/", " / ");
            tela.Q<Label>("defensorNome").text = defensor.Replace("/", " / ");
            Pertencer(tela.Q("atacante"), autor);
            Pertencer(tela.Q("defensor"), donoDoAlvo);
            tela.Q("duelo").RemoveFromClassList("duelo-fechado");
        }

        public void EsconderDuelo() => tela.Q("duelo").AddToClassList("duelo-fechado");

        /// <summary>Dá ao elemento e a tudo dentro dele a cor de um jogador.</summary>
        internal static void Pertencer(VisualElement elemento, int jogador)
        {
            foreach (var classe in elemento.GetClasses().Where(c => c.StartsWith("jogador-")).ToArray()) elemento.RemoveFromClassList(classe);
            elemento.AddToClassList($"jogador-{jogador}");
        }

        public void MostrarAviso(string texto)
        {
            tela.Q<Label>("aviso").text = texto;
            Aparecer("aviso", texto != "");
        }

        public void MostrarPrazo(int segundos)
        {
            if (momento == Momento.NaMao) MostrarAviso(segundos > 10 ? "Segure o mouse, balance e solte para arremessar." : $"Segure o mouse, balance e solte. Joga sozinho em {segundos} s.");
        }

        public bool Dobrado { get; private set; }

        public void MostrarRitmo(bool dobrado)
        {
            Dobrado = dobrado;
            tela.Q("acelerar").EnableInClassList("botao-aberto", dobrado);
        }

        public void Registrar(string origem, string alvo, int autor, AtaqueResolvido ataque)
        {
            foreach (var valor in ataque.Ataque.Concat(ataque.Defesa)) saidas[valor - 1]++;
            var linha = new VisualElement();
            linha.AddToClassList("rolagem");
            linha.AddToClassList($"jogador-{autor}");
            linha.Add(Texto("rotulo", $"{origem} contra {alvo}"));
            var numeros = new VisualElement();
            numeros.AddToClassList("rolagem-numeros");
            numeros.Add(Texto("valor-dono rolagem-dados", Juntar(ataque.Ataque)));
            numeros.Add(Texto("rolagem-dados", Juntar(ataque.Defesa)));
            numeros.Add(Texto("rotulo rolagem-fim", ataque.Conquistou ? "conquistou" : $"perdeu {ataque.Baixas.BaixasAtaque}, tirou {ataque.Baixas.BaixasDefesa}"));
            linha.Add(numeros);
            var lista = tela.Q("rolagens");
            lista.Insert(0, linha);
            if (lista.childCount > LinhasDoHistorico) lista.RemoveAt(LinhasDoHistorico);
            MostrarSaidas();

            static string Juntar(IEnumerable<int> valores) => string.Join("  ", valores.OrderByDescending(v => v));
        }

        public void LimparHistorico()
        {
            Array.Clear(saidas, 0, saidas.Length);
            tela.Q("rolagens").Clear();
            MostrarSaidas();
        }

        void MostrarSaidas()
        {
            var contagem = tela.Q("saidas");
            contagem.Clear();
            var maior = Mathf.Max(1, saidas.Max());
            for (var i = 0; i < saidas.Length; i++)
            {
                var coluna = new VisualElement();
                coluna.AddToClassList("saida");
                var barra = new VisualElement();
                barra.AddToClassList("saida-barra");
                barra.style.height = 3f + 34f * saidas[i] / maior;
                coluna.Add(Texto("saida-vezes", saidas[i].ToString()));
                coluna.Add(barra);
                coluna.Add(Texto("saida-face", (i + 1).ToString()));
                contagem.Add(coluna);
            }
        }

        void Aparecer(string nome, bool visivel) => tela.Q(nome).EnableInClassList("sumido", !visivel);
    }
}
