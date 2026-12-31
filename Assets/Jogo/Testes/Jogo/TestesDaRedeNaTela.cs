using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jogo.Apresentacao;
using Jogo.Interface;
using Jogo.Rede;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Jogo.Testes.MesaDeExemplo;

namespace Jogo.Testes
{
    /// <summary>A cena de verdade ligada pela rede a outras pessoas, que jogam sem tela.</summary>
    public sealed class TestesDaRedeNaTela
    {
        const string QuemSou = "Quem sou";

        readonly List<Pessoa> gente = new();
        readonly System.Random sorte = new(4);
        /// <summary>Se houver, só ele ataca.</summary>
        Pessoa atacante;
        string quemEra;

        Batalha Batalha => UnityEngine.Object.FindAnyObjectByType<Batalha>();
        Manobra Manobra => UnityEngine.Object.FindAnyObjectByType<Manobra>();
        static string Codigo => Texto("salaCodigo");
        static bool Some(string nome) => Hud.Q(nome).ClassListContains("sumido");

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            quemEra = PlayerPrefs.GetString(QuemSou);
            yield return AbrirOJogo();
            Comando.Rede = new NesteComputador();
            NaTela.Modo = ModoDasCenas.Desligadas;
            Time.timeScale = 6f;
        }

        [TearDown]
        public void Fechar()
        {
            Time.timeScale = 1f;
            foreach (var pessoa in gente) pessoa.Online.Dispose();
            gente.Clear();
            atacante = null;
            PlayerPrefs.SetString(QuemSou, quemEra);
        }

        IEnumerator Ate(Func<bool> aconteceu, string oQue, float segundos = 10f)
        {
            for (var prazo = Time.realtimeSinceStartup + segundos; !aconteceu(); )
            {
                foreach (var pessoa in gente) pessoa.Online.Andar();
                if (Time.realtimeSinceStartup > prazo) Assert.Fail($"Não aconteceu: {oQue}. Tela {Comando.Tela}, {string.Join("; ", gente.Select(p => $"{p.Nome} {p.Online.Situacao} {p.Motivo} rodada {p.Partida?.Rodada} vez {p.Partida?.Vez} {p.Partida?.Etapa} lance {p.Ultimo?.numero} {p.Esperando}"))}; aqui {NaTela.Partida?.Rodada} {NaTela.Partida?.Vez} {NaTela.Partida?.Etapa} eu {(NaTela.Partida == null ? -1 : NaTela.Eu)} ocupada {Batalha.Ocupada} travada {Batalha.Travada} esperando {Batalha.EsperandoArremesso}");
                yield return null;
            }
        }

        Pessoa Chega(string nome)
        {
            var pessoa = new Pessoa(nome);
            gente.Add(pessoa);
            return pessoa;
        }

        /// <summary>A tela abre a sala e os outros entram pelo código que ela mostra.</summary>
        IEnumerator AbrirSala(params string[] nomes)
        {
            Clicar("menuJogarOnline");
            Hud.Q<TextField>("onlineNome").value = "Romeu";
            Clicar("onlineCriar");
            yield return Ate(() => Comando.Tela == Tela.Selecao, "a sala abrir");
            foreach (var nome in nomes)
            {
                var pessoa = Chega(nome);
                _ = pessoa.Online.Entrar(Codigo, pessoa.Lugar);
                yield return Ate(() => pessoa.Sala != null, nome + " sentar");
            }
            yield return Ate(() => Hud.Query<TextField>(className: "campo").ToList().Any(c => c.value == nomes[^1]), "a tela mostrar todos");
        }

        /// <summary>Outra pessoa abre a sala, e a tela entra nela.</summary>
        IEnumerator EntrarNaSalaDe(string anfitriao, string outra)
        {
            var dono = Chega(anfitriao);
            _ = dono.Online.Criar(dono.Lugar, null);
            var terceira = Chega(outra);
            _ = terceira.Online.Entrar(dono.Online.Codigo, terceira.Lugar);
            yield return Ate(() => terceira.Sala != null, outra + " sentar");
            Clicar("menuJogarOnline");
            Hud.Q<TextField>("onlineNome").value = "Romeu";
            // O campo aceita letras e números, e a porta deste computador é o código aqui.
            Hud.Q<TextField>("onlineCodigo").value = $" {dono.Online.Codigo} ";
            Clicar("onlineEntrar");
            yield return Ate(() => Comando.Tela == Tela.Selecao, "a tela entrar na sala");
        }

        /// <summary>Quem estiver na vez joga: a tela pelos mesmos caminhos do mouse, os outros direto pela rede.</summary>
        void Jogar()
        {
            foreach (var pessoa in gente)
            {
                if (!pessoa.MinhaVez) continue;
                var jogada = Escolher(pessoa.Partida, pessoa);
                pessoa.Pedir(jogada);
            }
            var mesa = NaTela;
            if (mesa.Partida == null || mesa.Partida.Vencedor != null || mesa.Partida.Vez != mesa.Eu || Batalha.Travada) return;
            if (Batalha.Ocupada)
            {
                if (!Batalha.EsperandoArremesso) Batalha.Jogar(new Vector2(2f, 6f));
                Batalha.Pular();
                return;
            }
            var quero = Escolher(mesa.Partida, null);
            switch (quero.tipo)
            {
                case TipoDeJogada.Reforcar: Manobra.Clicar(quero.origem); break;
                case TipoDeJogada.Trocar: mesa.TrocarCartas(quero.cartas); break;
                case TipoDeJogada.PassarEtapa: mesa.PassarEtapa(); break;
                case TipoDeJogada.Atacar:
                    Batalha.Escolher(null);
                    Batalha.Escolher(quero.origem);
                    Batalha.Escolher(quero.destino);
                    Batalha.Atacar();
                    break;
            }
        }

        Jogada Escolher(Partida partida, Pessoa quem) => atacante == null || quem == atacante ? Pessoa.Robo(partida, sorte) : partida.JogadaAutomatica(sorte.Next);

        /// <summary>A ligação some sem despedida, como quando o computador desliga.</summary>
        static void Desligar(Pessoa pessoa) => ((Linha)typeof(Online).GetField("linha", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(pessoa.Online)).Dispose();

        static void ClicarNaCena()
        {
            using var clique = PointerDownEvent.GetPooled();
            clique.target = Hud.Q("palco");
            Hud.Q("palco").SendEvent(clique);
        }

        IEnumerator JogarAte(Func<bool> aconteceu, string oQue, float segundos)
        {
            yield return Ate(() =>
            {
                if (aconteceu()) return true;
                Jogar();
                return false;
            }, oQue, segundos);
        }

        /// <summary>Depois que todos param, o mapa da tela é o mesmo que os outros têm.</summary>
        IEnumerator Conferir()
        {
            yield return Ate(() => !Batalha.Ocupada && !Batalha.Travada && gente.All(p => !p.Esperando && Mapa(p.Partida) == Mapa(NaTela.Partida)), "todos verem o mesmo mapa");
            foreach (var territorio in UnityEngine.Object.FindObjectsByType<TerritorioVisual>(FindObjectsSortMode.None))
                Assert.AreEqual(NaTela.Tabuleiro.Exercitos(territorio.Id).ToString(), territorio.GetComponentInChildren<TMPro.TMP_Text>().text, territorio.Id);
        }

        static string Mapa(Partida partida) => string.Join(" ", partida.Tabuleiro.Territorios.Select(t => $"{t}{partida.Tabuleiro.Dono(t)}:{partida.Tabuleiro.Exercitos(t)}")) + partida.Vez + partida.Etapa;

        [UnityTest]
        public IEnumerator OAnfitriaoAbreASalaEJogaComOsOutros()
        {
            yield return AbrirSala("Beto");
            Assert.IsFalse(Hud.Q("menuComecar").enabledSelf, "com dois não dá");
            var caio = Chega("Caio");
            _ = caio.Online.Entrar(Codigo, caio.Lugar);
            yield return Ate(() => Hud.Q("menuComecar").enabledSelf, "poder começar com três");
            Clicar("menuComecar");
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            Assert.IsFalse(NaTela.Escondida, "ninguém precisa dizer Sou eu");
            yield return JogarAte(() => NaTela.Partida.Rodada == 3, "chegar à terceira rodada", 25f);
            yield return Conferir();
            Assert.IsTrue(NaTela.Partida.ObjetivoSorteado(gente[0].Cor).secreto, "nem o anfitrião vê o objetivo dos outros");
            Assert.IsFalse(Arquivos.HaPartida, "a partida deste computador é outra");
            Assert.IsTrue(Arquivos.HaSala);
        }

        [UnityTest]
        public IEnumerator OConvidadoAssisteEJoga()
        {
            yield return EntrarNaSalaDe("Ana", "Beto");
            Assert.IsFalse(Hud.Q("menuComecar").enabledSelf, "só o anfitrião começa");
            StringAssert.Contains("Ana", Texto("menuComecarTexto"));
            gente[1].Online.Escolher(new Escolha { mudaNome = true, nome = "romeu" });
            yield return Ate(() => gente[0].Sala.escalacao.lugares[1].nome == "romeu", "outra pessoa pôr o mesmo nome");
            Assert.IsTrue(gente[0].Online.Comecar());
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            Assert.IsTrue(NaTela.Elenco.Any(a => a.Cor == NaTela.Eu && a.Nome == "Romeu 2"));
            StringAssert.Contains("\"Romeu\"", PlayerPrefs.GetString(QuemSou), "o número é só desta mesa");
            yield return JogarAte(() => NaTela.Partida.Rodada == 3, "chegar à terceira rodada", 25f);
            yield return Conferir();
            Assert.IsFalse(Arquivos.HaPartida || Arquivos.HaSala && gente[0].Online.Situacao == Situacao.Fora);
        }

        [UnityTest]
        public IEnumerator QuemAssisteEsperaOArremessoENaoFicaPreso()
        {
            yield return EntrarNaSalaDe("Ana", "Beto");
            gente[0].Online.Comecar();
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            yield return JogarAte(() => Batalha.EsperandoArremesso, "alguém atacar", 40f);
            Lance ataque = null;
            yield return Ate(() => (ataque = gente[0].Ultimo).jogada.tipo == TipoDeJogada.Atacar && !gente.Any(p => p.Esperando), "o ataque assentar");
            var atacante = gente.First(p => p.Cor == ataque.autor);
            for (var i = 0; i < 20; i++) yield return null;
            Assert.IsTrue(Batalha.EsperandoArremesso, "sem prazo próprio");
            Assert.IsFalse(Some("balao"));
            Assert.IsTrue(Some("jogarPorMim"), "os dados não são meus");
            atacante.Online.Arremessar(Pessoa.Arremesso(ataque.ataque.Ataque.Length + ataque.ataque.Defesa.Length));
            yield return Ate(() => Batalha.Ocupada && !Batalha.EsperandoArremesso, "os dados saírem");
            yield return Ate(() => !Batalha.Ocupada, "a batalha acabar");

            // Agora quem ataca cai com os dados na mão.
            yield return JogarAte(() => Batalha.EsperandoArremesso && gente.First(p => p.Cor == NaTela.Partida.Vez) == gente[1], "Beto atacar", 40f);
            gente[1].Online.Sair();
            yield return Ate(() => !Batalha.EsperandoArremesso, "os dados caírem sozinhos");
            yield return Ate(() => !Some("rede"), "a faixa avisar");
            StringAssert.Contains("Beto caiu", Texto("redeTexto"));
            Assert.IsTrue(Some("redeResolver"), "só o anfitrião passa a vez");
        }

        [UnityTest]
        public IEnumerator OAnfitriaoPassaAVezDeQuemCaiuEOJogoNaoPara()
        {
            yield return AbrirSala("Beto", "Caio");
            Clicar("menuComecar");
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            yield return JogarAte(() => gente.Any(p => p.Cor == NaTela.Partida.Vez), "a vez de outro", 20f);
            var quem = gente.First(p => p.Cor == NaTela.Partida.Vez);
            Comando.Voltar();
            Assert.AreEqual((Tela.Pausa, 1f), (Comando.Tela, Time.timeScale), "o jogo dos outros não para");
            StringAssert.Contains(quem.Online.Codigo, Texto("pausaNota"));
            Assert.IsTrue(Some("pausaRecomecar"));
            Comando.Voltar();
            quem.Online.Sair();
            yield return Ate(() => !Some("rede") && !Some("redeResolver"), "poder passar a vez");
            Clicar("redeResolver");
            yield return Ate(() => NaTela.Partida.Vez != quem.Cor, "a vez passar");
            _ = quem.Online.Entrar(Codigo, quem.Lugar);
            yield return Ate(() => quem.Online.Situacao == Situacao.Dentro && Some("rede"), "quem caiu voltar");
        }

        [UnityTest]
        public IEnumerator QuandoOAnfitriaoFechaATelaDizPorque()
        {
            yield return EntrarNaSalaDe("Ana", "Beto");
            gente[0].Online.Comecar();
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && NaTela.Partida != null, "a partida abrir");
            gente[0].Online.Sair();
            yield return Ate(() => Comando.Tela == Tela.Online, "voltar à tela de jogar online");
            StringAssert.Contains("Ana fechou a sala", Texto("onlineRecado"));
            Assert.IsNull(NaTela.Partida);
            Assert.AreEqual("Romeu", Hud.Q<TextField>("onlineNome").value);
        }

        [UnityTest]
        public IEnumerator CodigoErradoNaoTravaATela()
        {
            Clicar("menuJogarOnline");
            Hud.Q<TextField>("onlineNome").value = "Romeu";
            Assert.IsFalse(Hud.Q("onlineEntrar").enabledSelf, "falta o código");
            Hud.Q<TextField>("onlineCodigo").value = "sumiu";
            Clicar("onlineEntrar");
            yield return null;
            Assert.AreEqual(Tela.Online, Comando.Tela);
            StringAssert.Contains("código", Texto("onlineRecado"));
            Assert.IsTrue(Hud.Q("onlineCriar").enabledSelf);
            // Uma porta em que ninguém atende: dá para desistir no meio.
            Hud.Q<TextField>("onlineCodigo").value = "9";
            Clicar("onlineEntrar");
            Assert.AreEqual("Cancelar", Texto("onlineVoltarTexto"));
            Clicar("onlineVoltar");
            Assert.AreEqual("", Texto("onlineRecado"), "o erro era do outro código");
            Assert.IsTrue(Hud.Q("onlineEntrar").enabledSelf);
            Clicar("onlineVoltar");
            Assert.AreEqual(Tela.Abertura, Comando.Tela);
        }

        [UnityTest]
        public IEnumerator NoFimCadaUmVoltaASalaQuandoQuer([Values] bool anfitriao)
        {
            if (anfitriao) yield return AbrirSala("Beto", "Caio");
            else yield return EntrarNaSalaDe("Ana", "Beto");
            if (anfitriao) Clicar("menuComecar");
            else gente[0].Online.Comecar();
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            yield return QuaseGanhar(anfitriao, _ => new Objetivo { territorios = 1, exercitos = 4 });
            yield return JogarAte(() => NaTela.Partida.Vencedor != null && !Batalha.Ocupada, "alguém vencer", 40f);
            var clicar = Time.time + 1f;
            yield return Ate(() => Time.time > clicar, "a cena da vitória abrir");
            ClicarNaCena();
            yield return Ate(() => Comando.Tela == Tela.Fim, "a tela do fim");
            if (anfitriao)
            {
                Assert.IsFalse(Arquivos.HaSala, "acabou, não há o que continuar");
                Clicar("fimDeNovo");
            }
            else
            {
                Assert.IsFalse(Hud.Q("fimDeNovo").enabledSelf);
                Assert.AreEqual("Esperando o anfitrião", Texto("fimDeNovoTexto"));
                gente[0].Online.VoltarASala();
                yield return Ate(() => Hud.Q("fimDeNovo").enabledSelf, "o anfitrião chamar");
                gente[0].Online.Escolher(new Escolha { passo = 1 });
                var personagem = gente[1].Sala.escalacao.lugares[0].personagem;
                yield return Ate(() => gente[1].Sala.escalacao.lugares[0].personagem != personagem, "a sala mudar outra vez");
                for (var i = 0; i < 20; i++) yield return null;
                Assert.AreEqual(Tela.Fim, Comando.Tela, "ninguém é arrancado do fim");
                Assert.AreEqual("Voltar à sala", Texto("fimDeNovoTexto"));
                Clicar("fimDeNovo");
            }
            yield return Ate(() => Comando.Tela == Tela.Selecao && gente.All(p => p.Partida == null), "todos na sala");
            Assert.IsNull(NaTela.Partida);
        }

        [UnityTest]
        public IEnumerator SemOAnfitriaoAUltimaBatalhaTerminaEOFimAparece()
        {
            yield return EntrarNaSalaDe("Ana", "Beto");
            gente[0].Online.Comecar();
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && gente.All(p => p.Partida != null), "a partida abrir");
            var paises = Pessoa.Regras.Territorios.Count(t => gente[1].Partida.Tabuleiro.Dono(t) == gente[1].Cor);
            var beto = gente[1].Cor;
            yield return QuaseGanhar(false, cor => new Objetivo { territorios = cor == beto ? paises + 1 : 42, exercitos = 1 });
            atacante = gente[1];
            yield return JogarAte(() => NaTela.Partida.Vencedor != null, "Beto ganhar num ataque", 40f);
            Assert.IsTrue(Batalha.EsperandoArremesso, "os dados ainda estão na mão dele");
            Desligar(gente[0]);
            yield return Ate(() => NaTela.Acabando, "os dados caírem e a vitória aparecer");
            var clicar = Time.time + 1f;
            yield return Ate(() => Time.time > clicar, "a cena da vitória abrir");
            ClicarNaCena();
            yield return Ate(() => Comando.Tela == Tela.Fim, "a tela do fim");
            Assert.IsTrue(Hud.Q("fimDeNovo").enabledSelf, "dá para tentar voltar");
            Clicar("fimDeNovo");
            Assert.AreEqual(Tela.Online, Comando.Tela);
            Assert.AreEqual(gente[0].Online.Codigo, Hud.Q<TextField>("onlineCodigo").value.Trim());
        }

        [UnityTest]
        public IEnumerator NaSalaAQuedaApareceETravaAsEscolhas()
        {
            yield return EntrarNaSalaDe("Ana", "Beto");
            Assert.IsTrue(Hud.Q("menuColunas").enabledSelf);
            Desligar(gente[0]);
            yield return Ate(() => Texto("selecaoAviso").Contains("conexão caiu"), "o aviso");
            Assert.IsFalse(Hud.Q("menuColunas").enabledSelf, "a escolha se perderia");
            Clicar("selecaoVoltar");
            yield return new WaitForSecondsRealtime(0.6f);
            Clicar("selecaoVoltar");
            Clicar("onlineVoltar");
            Clicar("menuNova");
            Assert.IsTrue(Hud.Q("menuColunas").enabledSelf, "neste computador não há o que esperar");
        }

        /// <summary>Reabre a sala com outros objetivos.</summary>
        IEnumerator QuaseGanhar(bool anfitriao, Func<int, Objetivo> objetivo)
        {
            var (guardada, partida) = Arquivos.LerSala(Pessoa.Regras, sorte.Next, out _).Value;
            var estado = partida.Estado();
            foreach (var jogador in estado.jogadores) jogador.objetivo = objetivo(jogador.cor);
            guardada.partida = estado;
            if (anfitriao)
            {
                Comando.Voltar();
                Clicar("pausaSair");
                yield return new WaitForSecondsRealtime(0.6f);
                Clicar("pausaSair");
                Assert.AreEqual(Tela.Online, Comando.Tela);
                yield return Ate(() => gente.All(p => p.Motivo != null), "os outros saberem");
                Assert.IsTrue(Arquivos.GravarSala(guardada));
                Clicar("onlineVoltar");
                Clicar("menuJogarOnline");
                StringAssert.Contains("Rodada 1", Texto("onlineGuardada"));
                Clicar("onlineContinuar");
            }
            else
            {
                gente[0].Online.Sair();
                yield return Ate(() => Comando.Tela == Tela.Online, "a tela sair");
                gente[0].Partida = null;
                _ = gente[0].Online.Criar(gente[0].Lugar, (guardada, Partida.Retomar(Pessoa.Regras, estado, sorte.Next)));
                Hud.Q<TextField>("onlineCodigo").value = gente[0].Online.Codigo;
                Clicar("onlineEntrar");
            }
            yield return Ate(() => Comando.Tela == Tela.Nenhuma && NaTela.Partida != null, "a tela voltar à partida");
            foreach (var pessoa in gente.Skip(anfitriao ? 0 : 1))
            {
                (pessoa.Partida, pessoa.Motivo) = (null, null);
                _ = pessoa.Online.Entrar(anfitriao ? Codigo : gente[0].Online.Codigo, pessoa.Lugar);
            }
            yield return Ate(() => gente.All(p => p.Partida != null), "todos voltarem");
        }
    }
}
