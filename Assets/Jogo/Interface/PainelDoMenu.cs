using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using UnityEngine;
using UnityEngine.UIElements;
using static Jogo.Interface.Painel;

namespace Jogo.Interface
{
    public enum Tela { Nenhuma, Abertura, Online, Selecao, Passagem, Pausa, Opcoes, Ajuda, Fim }

    /// <summary>As telas em volta da partida. Só mostra e avisa: quem decide é o <see cref="Principal"/>.</summary>
    public sealed class PainelDoMenu
    {
        /// <summary>Uma linha do fim de jogo.</summary>
        public readonly struct Resultado
        {
            public readonly Ator Ator;
            public readonly string Situacao, Objetivo, Tropas;

            public Resultado(Ator ator, string situacao, string objetivo, string tropas) => (Ator, Situacao, Objetivo, Tropas) = (ator, situacao, objetivo, tropas);
        }

        sealed class Coluna
        {
            public VisualElement Raiz, Retrato;
            public Label Comandante;
            public TextField Nome;
            public Button[] Cores;
        }

        /// <summary>Um clique duplo não pode confirmar a própria pergunta.</summary>
        const float FolgaDoClique = 0.5f, EsperaPelaConfirmacao = 3f;
        const long SumicoDoEspaco = 700;
        /// <summary>Até aqui o letreiro cabe na letra maior, mesmo com letras largas.</summary>
        const int LetreiroCurto = 15;
        const int TamanhoDoCodigo = 6;

        readonly VisualElement menu, espaco;
        readonly Action<VisualElement> encorpar;
        Coluna[] colunas = { };
        int? meuLugar;

        public event Action<int, string> MudouNome;
        /// <summary>O nome ou o código da tela de jogar online.</summary>
        public event Action Digitou;
        public event Action<int, int> TrocouPersonagem, EscolheuCor;

        public PainelDoMenu(VisualElement tela, Action<VisualElement> encorpar)
        {
            (menu, this.encorpar) = (tela.Q("menu"), encorpar);
            espaco = menu.Q("menuEspaco");
            espaco.Insert(0, new Estrelas());
            Limitar("onlineNome", Escalacao.LimiteDoNome, Escalacao.Limpar);
            Limitar("onlineCodigo", TamanhoDoCodigo, texto => string.Concat(texto.Where(char.IsLetterOrDigit)).ToUpperInvariant());
        }

        void Limitar(string campo, int letras, Func<string, string> limpar)
        {
            menu.Q<TextField>(campo).RegisterValueChangedCallback(mudanca =>
            {
                // Corta depois de limpar: um código colado com espaços em volta continua inteiro.
                var limpo = limpar(mudanca.newValue);
                menu.Q<TextField>(campo).SetValueWithoutNotify(limpo.Length > letras ? limpo[..letras] : limpo);
                Digitou?.Invoke();
            });
        }

        public string Ler(string campo) => menu.Q<TextField>(campo).value;

        public void Preencher(string campo, string texto) => menu.Q<TextField>(campo).SetValueWithoutNotify(texto);

        public void Habilitar(string nome, bool habilitado) => menu.Q(nome).SetEnabled(habilitado);

        public void Ao(string botao, Action fazer) => menu.Q<Button>(botao).clicked += fazer;

        /// <summary>O primeiro clique troca o texto do botão pela pergunta e só o segundo faz. Sem pergunta, faz no primeiro.</summary>
        public void Confirmar(string nome, Func<string> perguntar, Action fazer)
        {
            var botao = menu.Q<Button>(nome).Q<Label>(className: "botao-texto");
            var (texto, pergunta, desde) = ("", "", 0f);
            // Quando outra coisa escreve no botão, a pergunta saiu da tela e já não vale.
            bool Perguntando() => pergunta != "" && botao.text == pergunta;
            void Desistir()
            {
                if (Perguntando()) botao.text = texto;
                pergunta = "";
            }
            botao.schedule.Execute(() =>
            {
                if (Time.unscaledTime > desde + EsperaPelaConfirmacao) Desistir();
            }).Every(250);
            Ao(nome, () =>
            {
                if (!Perguntando() && perguntar() is { } nova)
                {
                    (texto, pergunta, desde, botao.text) = (botao.text, nova, Time.unscaledTime, nova);
                    return;
                }
                if (Perguntando() && Time.unscaledTime < desde + FolgaDoClique) return;
                Desistir();
                fazer();
            });
        }

        public void Escrever(string nome, string texto) => menu.Q<Label>(nome).text = texto;

        public void Aparecer(string nome, bool visivel) => menu.Q(nome).EnableInClassList("sumido", !visivel);

        /// <summary>Marca o botão como o escolhido.</summary>
        public void Acender(string botao, bool aceso) => menu.Q(botao).EnableInClassList("botao-aberto", aceso);

        /// <summary>Troca de tela. Fora da partida, o espaço com a Terra girando cobre o mapa; ao entrar nela, ele se abre.</summary>
        public void Mostrar(Tela tela, bool noEspaco)
        {
            foreach (Tela outra in Enum.GetValues(typeof(Tela)))
                if (outra != Tela.Nenhuma) Aparecer($"menu{outra}", outra == tela);
            Aparecer("menuVeu", !noEspaco && tela is Tela.Passagem or Tela.Pausa or Tela.Opcoes or Tela.Ajuda or Tela.Fim);
            if (tela != Tela.Selecao) meuLugar = null;
            var estava = !espaco.ClassListContains("espaco-aberto");
            espaco.EnableInClassList("espaco-aberto", !noEspaco);
            if (noEspaco) espaco.RemoveFromClassList("sumido");
            else if (estava) espaco.schedule.Execute(() => espaco.EnableInClassList("sumido", espaco.ClassListContains("espaco-aberto"))).StartingIn(SumicoDoEspaco);
        }

        /// <summary>Os comandantes da última mesa posam na abertura.</summary>
        public void MostrarElenco(IEnumerable<RenderTexture> retratos)
        {
            var lista = menu.Q("menuElenco");
            lista.Clear();
            foreach (var retrato in retratos)
            {
                var busto = Novo<VisualElement>("abertura-busto");
                busto.pickingMode = PickingMode.Ignore;
                busto.style.backgroundImage = Background.FromRenderTexture(retrato);
                lista.Add(busto);
            }
        }

        // ---- quem vai jogar

        /// <param name="lugares">Quantos cabem na tela. Os que ninguém ocupou esperam alguém.</param>
        /// <param name="meu">O lugar de quem está neste computador, ou nulo se todos se arrumam nele.</param>
        public void MostrarEscalacao(Escalacao escalacao, int lugares, Func<int, ComandanteVisual> comandante, int? meu)
        {
            if (colunas.Length != lugares)
            {
                MontarColunas(lugares);
                meuLugar = null;
            }
            for (var i = 0; i < colunas.Length; i++)
            {
                var coluna = colunas[i];
                var alheio = meu != null && meu != i;
                coluna.Raiz.EnableInClassList("lugar-alheio", alheio);
                coluna.Raiz.EnableInClassList("lugar-vazio", i >= escalacao.lugares.Length);
                (coluna.Nome.isReadOnly, coluna.Nome.focusable) = (alheio, !alheio);
                if (i >= escalacao.lugares.Length)
                {
                    coluna.Comandante.text = "Esperando alguém";
                    continue;
                }
                var lugar = escalacao.lugares[i];
                PainelDaBatalha.Pertencer(coluna.Raiz, lugar.cor);
                coluna.Retrato.style.backgroundImage = Background.FromRenderTexture(comandante(lugar.cor).Retrato);
                coluna.Comandante.text = comandante(lugar.cor).Nome;
                // O próprio nome a pessoa pode estar escrevendo agora, e o que volta da rede é sempre mais velho.
                if (meu != i || meuLugar != meu) coluna.Nome.SetValueWithoutNotify(lugar.nome);
                for (var cor = 0; cor < coluna.Cores.Length; cor++)
                {
                    coluna.Cores[cor].EnableInClassList("tinta-atual", cor == lugar.cor);
                    coluna.Cores[cor].SetEnabled(meu == null || cor == lugar.cor || escalacao.lugares.All(l => l.cor != cor));
                }
            }
            meuLugar = meu;
        }

        public void MostrarComeco(string falta, string pronto)
        {
            menu.Q("menuComecar").SetEnabled(falta == null);
            Escrever("menuComecarTexto", falta ?? pronto);
        }

        void MontarColunas(int quantas)
        {
            var lista = menu.Q("menuColunas");
            lista.Clear();
            colunas = Enumerable.Range(0, quantas).Select(lugar =>
            {
                var coluna = new Coluna { Raiz = Novo<VisualElement>("lugar"), Retrato = Novo<VisualElement>("lugar-retrato"), Comandante = Texto("impacto lugar-comandante", ""), Nome = Novo<TextField>("campo") };
                var janela = Novo<VisualElement>("lugar-janela");
                janela.Add(coluna.Retrato);
                coluna.Raiz.Add(Vestida("lugar-laje"));
                coluna.Raiz.Add(janela);
                var placa = Vestida("lugar-placa");
                placa.Add(Seta("‹", () => TrocouPersonagem?.Invoke(lugar, -1)));
                placa.Add(coluna.Comandante);
                placa.Add(Seta("›", () => TrocouPersonagem?.Invoke(lugar, 1)));
                coluna.Raiz.Add(placa);
                coluna.Nome.maxLength = Escalacao.LimiteDoNome;
                coluna.Nome.RegisterValueChangedCallback(mudanca => MudouNome?.Invoke(lugar, mudanca.newValue));
                coluna.Raiz.Add(coluna.Nome);
                var tintas = Novo<VisualElement>("tintas");
                coluna.Cores = Enumerable.Range(0, Escalacao.Cores).Select(cor =>
                {
                    var tinta = Botao($"tinta jogador-{cor}", () => EscolheuCor?.Invoke(lugar, cor));
                    tintas.Add(tinta);
                    return tinta;
                }).ToArray();
                coluna.Raiz.Add(tintas);
                lista.Add(coluna.Raiz);
                return coluna;
            }).ToArray();
            encorpar(lista);
        }

        // ---- entre uma vez e outra, e o fim

        public void MostrarPassagem(Ator ator, string recado)
        {
            PainelDaBatalha.Pertencer(menu.Q("menuPassagem"), ator.Cor);
            menu.Q("passagemRetrato").style.backgroundImage = Background.FromRenderTexture(ator.Comandante.Retrato);
            Letreiro("passagemNome", $"Vez de {ator.Nome}");
            Escrever("passagemRecado", recado);
        }

        /// <summary>Quem venceu vem primeiro.</summary>
        public void MostrarFim(IReadOnlyList<Resultado> resultados)
        {
            PainelDaBatalha.Pertencer(menu.Q("menuFim"), resultados[0].Ator.Cor);
            Letreiro("fimTitulo", $"{resultados[0].Ator.Nome} venceu");
            var lista = menu.Q("fimLista");
            lista.Clear();
            foreach (var resultado in resultados)
            {
                var linha = Vestida($"resultado jogador-{resultado.Ator.Cor}");
                linha.EnableInClassList("resultado-vencedor", lista.childCount == 0);
                var janela = Novo<VisualElement>("resultado-janela");
                var cabeca = Novo<VisualElement>("resultado-cabeca");
                cabeca.style.backgroundImage = Background.FromRenderTexture(resultado.Ator.Comandante.Retrato);
                janela.Add(cabeca);
                linha.Add(janela);
                var quem = Novo<VisualElement>("resultado-quem");
                quem.Add(Texto("impacto resultado-nome", resultado.Ator.Nome));
                quem.Add(Texto("resultado-situacao", resultado.Situacao));
                linha.Add(quem);
                linha.Add(Texto("resultado-objetivo", resultado.Objetivo));
                linha.Add(Texto("resultado-tropas", resultado.Tropas));
                lista.Add(linha);
            }
            encorpar(lista);
        }

        // ---- peças

        void Letreiro(string nome, string texto)
        {
            Escrever(nome, texto);
            menu.Q(nome).EnableInClassList("letreiro-longo", texto.Length > LetreiroCurto);
        }

        static Button Seta(string desenho, Action fazer)
        {
            var botao = Botao("seta", fazer);
            var texto = Texto("impacto seta-texto", desenho);
            texto.pickingMode = PickingMode.Ignore;
            botao.Add(texto);
            return botao;
        }

        static Button Botao(string classes, Action fazer)
        {
            var botao = Novo<Button>(classes);
            botao.focusable = false;
            botao.clicked += fazer;
            Chapa.Vestir(botao);
            return botao;
        }

        static VisualElement Vestida(string classes)
        {
            var elemento = Novo<VisualElement>(classes);
            Chapa.Vestir(elemento);
            return elemento;
        }
    }
}
